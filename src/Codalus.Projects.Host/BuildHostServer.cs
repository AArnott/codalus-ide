using System.Threading.Channels;
using Codalus.Projects.Protocol;
using Codalus.Rpc;

namespace Codalus.Projects.Host;

/// <summary>
/// The build host's side of the protocol (docs/project-protocol.md). One solution session at a time; the shell
/// starts one host per solution. Notifications to the shell go through one ordered queue.
/// </summary>
internal sealed class BuildHostServer : IAsyncDisposable, IHostEvents, IProjectsRpc
{
    private readonly JsonRpcConnection _connection;
    private readonly string _msbuildPath;
    private readonly TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Channel<Func<Task>> _outgoing = Channel.CreateUnbounded<Func<Task>>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Task _outgoingLoop;
    private SolutionSession? _session;

    public BuildHostServer(JsonRpcConnection connection, string msbuildPath)
    {
        _connection = connection;
        _msbuildPath = msbuildPath;
        _outgoingLoop = Task.Run(PumpOutgoingAsync);
    }

    public Task ExitRequested => _exit.Task;

    /// <summary>Why the SDK the solution's folder resolves to isn't the one in use (ADR 0025), or null.</summary>
    public string? SdkWarning { get; init; }

    /// <summary><c>&lt;dotnet root&gt;/sdk/&lt;version&gt;/</c> → <c>&lt;dotnet root&gt;/dotnet</c>.</summary>
    private string DotnetExecutable
    {
        get
        {
            var root = Directory.GetParent(Path.TrimEndingDirectorySeparator(_msbuildPath))?.Parent?.FullName;
            var exe = OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";
            return root is not null && File.Exists(Path.Combine(root, exe)) ? Path.Combine(root, exe) : exe;
        }
    }

    private SolutionSession Session => _session ?? throw new JsonRpcHandlerException(ProjectErrorCodes.NoSolution, "No solution is open.");

    public void RegisterHandlers()
    {
        _connection.AddRpcTarget<IProjectsRpc>(this);
    }

    /// <summary>
    /// Like <see cref="Guard{T}"/>, and a NuGet API that this SDK's NuGet lacks (the host compiles against an older
    /// one, ADR 0012) becomes a readable error instead of a crash.
    /// </summary>
    private static Task<T> GuardNuGet<T>(Func<Task<T>> action) => Guard(async () =>
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is MissingMethodException or MissingFieldException or TypeLoadException or FileNotFoundException { FileName: not null } && ex.Message.Contains("NuGet", StringComparison.Ordinal))
        {
            throw new JsonRpcHandlerException(ProjectErrorCodes.InvalidOperation, $"The NuGet client in this .NET SDK is not supported: {ex.Message}");
        }
    });

    /// <summary>Maps expected failures (missing files, conflicts, invalid edits) to protocol errors with readable messages.</summary>
    private static async Task<T> Guard<T>(Func<Task<T>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new JsonRpcHandlerException(ProjectErrorCodes.FileSystem, ex.Message);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or Microsoft.Build.Exceptions.InvalidProjectFileException)
        {
            if (ex is ArgumentNullException || (ex is not Microsoft.Build.Exceptions.InvalidProjectFileException && !ThrownByHost(ex)))
            {
                // A bug, not a user's mistake (the host's own refusals are thrown here; this came from MSBuild, NuGet or
                // .NET): the stack goes to the host's log (and CI output) and to the error's data, where the shell's
                // JsonRpcRemoteException shows it.
                await Console.Error.WriteLineAsync("[host] [error] " + ex).ConfigureAwait(false);
                throw new JsonRpcHandlerException(ProjectErrorCodes.InvalidOperation, ex.Message) { Details = ex.ToString() };
            }

            throw new JsonRpcHandlerException(ProjectErrorCodes.InvalidOperation, ex.Message);
        }
    }

    /// <summary>Whether the build host's own code threw <paramref name="exception"/> (a refusal with a readable message).</summary>
    internal static bool ThrownByHost(Exception exception) =>
        exception.TargetSite?.DeclaringType?.Assembly == typeof(BuildHostServer).Assembly;

    private static Task<EmptyResult> GuardEmpty(Func<Task> action) => Guard(async () =>
    {
        await action().ConfigureAwait(false);
        return new EmptyResult();
    });

    private static Task<EmptyResult> Sync(Action action) => GuardEmpty(() =>
    {
        action();
        return Task.CompletedTask;
    });

    private static Task<EmptyResult> Sync(Func<bool> action) => Sync(() => { _ = action(); });

    // ------------------------------------------------------------------ events to the shell

    public Task SolutionChangedAsync(SolutionInfo solution) => Post(rpc => rpc.SolutionChanged(solution));

    public Task ProjectEvaluatedAsync(ProjectInfo project) => Post(rpc => rpc.ProjectEvaluated(project));

    public Task ProgressAsync(EvaluationProgressParams progress) => Post(rpc => rpc.EvaluationProgress(progress));

    public Task RestoreOutputAsync(string line) => Post(rpc => rpc.RestoreOutput(new RestoreOutputParams(line)));

    public Task RestoreStateAsync(string state, string? message) => Post(rpc => rpc.RestoreState(new RestoreStateParams(state, message)));

    public Task CompilerInputsAsync(CompilerInputsInfo inputs) => Post(rpc => rpc.CompilerInputs(inputs));

    public Task DesignTimeProgressAsync(DesignTimeProgressParams progress) => Post(rpc => rpc.DesignTimeProgress(progress));

    public Task FilesChangedAsync(FilesChangedParams changes) => Post(rpc => rpc.ItemFilesChanged(changes));

    public Task BuildOutputAsync(string line) => Post(rpc => rpc.BuildOutput(new BuildOutputParams(line)));

    public Task BuildDiagnosticAsync(BuildDiagnosticInfo diagnostic) => Post(rpc => rpc.BuildDiagnostic(diagnostic));

    public Task EfOutputAsync(EfOutputParams output) => Post(rpc => rpc.EfOutput(output));

    public Task ScaffoldOutputAsync(ScaffoldOutputParams output) => Post(rpc => rpc.ScaffoldOutput(output));

    public Task WcfOutputAsync(ScaffoldOutputParams output) => Post(rpc => rpc.WcfReferenceOutput(output));

    /// <summary>
    /// Registers a request whose response is sent after the notifications queued before it, error or not. Notifications
    /// go through the queue and a response doesn't, so it overtook them: an item edit's result reached the shell before
    /// the project it had evaluated, and Solution Explorer showed the old items until then (macOS CI, PR #75). Builds
    /// flushed their output this way; every request does now, as the shell's <c>SolutionService.RequestAsync</c> expects.
    /// </summary>
    private async Task<TResult> CompleteRequestAsync<TResult>(Func<Task<TResult>> handler)
    {
        try
        {
            return await _connection.HandleRequestAsync(handler).ConfigureAwait(false);
        }
        finally
        {
            await FlushAsync().ConfigureAwait(false);
        }
    }

    private async Task CompleteRequestAsync(Func<Task> handler)
    {
        try
        {
            await handler().ConfigureAwait(false);
        }
        finally
        {
            await FlushAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Completes once every notification queued so far has been sent (a response must not overtake them), or once the
    /// queue has stopped (the connection was lost: nothing more is sent).
    /// </summary>
    private async Task FlushAsync()
    {
        var sent = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_outgoing.Writer.TryWrite(() =>
            {
                sent.TrySetResult();
                return Task.CompletedTask;
            }))
        {
            sent.TrySetResult();
        }

        await Task.WhenAny(sent.Task, _outgoingLoop).ConfigureAwait(false);
    }

    public Task LogAsync(string level, string message) => Post(rpc => rpc.Log(new LogParams(level, message)));

    private Task Post(Action<IProjectsCallbacks> notification)
    {
        _outgoing.Writer.TryWrite(() => _connection.SendAsync(() => notification(_connection.Attach<IProjectsCallbacks>())));
        return Task.CompletedTask;
    }

    private async Task PumpOutgoingAsync()
    {
        await foreach (var send in _outgoing.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            try
            {
                await send().ConfigureAwait(false);
            }
            catch (JsonRpcConnectionLostException)
            {
                return;
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_session is { } session)
        {
            await session.DisposeAsync().ConfigureAwait(false);
        }

        _outgoing.Writer.TryComplete();
        await _outgoingLoop.ConfigureAwait(false);
    }

    Task<InitializeResult> IProjectsRpc.InitializeAsync(InitializeParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() =>
    {
        if (p.ProtocolVersion != ProjectMethods.ProtocolVersion)
        {
            throw new JsonRpcHandlerException(JsonRpcConnection.InvalidParams, $"Unsupported project protocol {p.ProtocolVersion}; expected {ProjectMethods.ProtocolVersion}.");
        }
        var version = typeof(BuildHostServer).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        var msbuild = typeof(Microsoft.Build.Evaluation.Project).Assembly.GetName().Version?.ToString() ?? "?";
        return Task.FromResult(new InitializeResult("codalus-buildhost", version, ProjectMethods.ProtocolVersion, msbuild, _msbuildPath, SdkWarning));
    });

    Task<SolutionInfo> IProjectsRpc.OpenSolutionAsync(OpenSolutionParams p, CancellationToken cancellationToken) => CompleteRequestAsync(async () =>
    {
        if (_session is { } previous)
        {
            await previous.DisposeAsync().ConfigureAwait(false);
        }

        _session = new SolutionSession(this, DotnetExecutable) { SdkPath = _msbuildPath, SdkWarning = SdkWarning };
        return await Guard(() => _session.OpenAsync(p, cancellationToken)).ConfigureAwait(false);
    });

    Task<EmptyResult> IProjectsRpc.CloseSolutionAsync(EmptyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(async () =>
    {
        if (_session is { } session)
        {
            _session = null;
            await session.DisposeAsync().ConfigureAwait(false);
        }

        return new EmptyResult();
    });

    Task<EmptyResult> IProjectsRpc.TrustAsync(TrustParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.Trust(p.Restore)));

    Task<EmptyResult> IProjectsRpc.SetConfigurationAsync(SetConfigurationParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.SetConfiguration(p)));

    Task<EmptyResult> IProjectsRpc.ReevaluateAsync(ProjectPathParams p, CancellationToken cancellationToken) => CompleteRequestAsync(async () =>
    {
        await Session.ReevaluateAsync([Path.GetFullPath(p.Path)]).ConfigureAwait(false);
        return new EmptyResult();
    });

    Task<EmptyResult> IProjectsRpc.RestoreAsync(RestoreParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.StartRestore(p.Path)));

    Task<ListDirectoryResult> IProjectsRpc.ListDirectoryAsync(ListDirectoryParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.FromResult(Session.ListDirectory(p))));

    Task<FileOperationResult> IProjectsRpc.CreateFileAsync(CreateFileParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.FromResult(Session.CreateFile(p))));

    Task<FileOperationResult> IProjectsRpc.CreateFolderAsync(CreateFolderParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.FromResult(Session.CreateFolder(p))));

    Task<FileOperationResult> IProjectsRpc.RenameAsync(RenameParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.RenameAsync(p, cancellationToken)));

    Task<FileOperationResult> IProjectsRpc.MoveAsync(MoveParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.MoveAsync(p, cancellationToken)));

    Task<FileOperationResult> IProjectsRpc.DeleteAsync(DeleteParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.DeleteAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.AddProjectAsync(AddProjectParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.AddProjectAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.RemoveProjectAsync(ProjectPathParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.RemoveProjectAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.AddSolutionFolderAsync(SolutionFolderParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.AddFolderAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.RenameSolutionFolderAsync(RenameSolutionFolderParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.RenameFolderAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.RemoveSolutionFolderAsync(RemoveSolutionFolderParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.RemoveFolderAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.MoveInSolutionAsync(MoveInSolutionParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.MoveInSolutionAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.AddProjectReferenceAsync(ProjectReferenceParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.AddProjectReference(p)));

    Task<EmptyResult> IProjectsRpc.RemoveProjectReferenceAsync(ProjectReferenceParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.RemoveProjectReference(p)));

    Task<EmptyResult> IProjectsRpc.SetActiveFrameworkAsync(SetActiveFrameworkParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.SetActiveFramework(p)));

    Task<EmptyResult> IProjectsRpc.DesignTimeBuildAsync(DesignTimeBuildParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.RequestDesignTimeBuild(p.Path)));

    Task<BuildResultInfo> IProjectsRpc.BuildAsync(BuildParams p, CancellationToken cancellationToken) => CompleteRequestAsync(async () =>
    {
        return await Guard(() => Session.BuildAsync(p, this, cancellationToken)).ConfigureAwait(false);
    });

    Task<EmptyResult> IProjectsRpc.CancelBuildAsync(EmptyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => _session?.CancelBuild()));

    Task<RunInfo> IProjectsRpc.RunInfoAsync(RunInfoParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.Run(() => Session.GetRunInfo(p.Path, p.TargetFramework, cancellationToken), cancellationToken)));

    Task IProjectsRpc.ShutdownAsync(CancellationToken cancellationToken) => CompleteRequestAsync(async () =>
    {
        if (_session is { } session)
        {
            _session = null;
            await session.DisposeAsync().ConfigureAwait(false);
        }

        return;
    });

    void IProjectsRpc.ExitNotification() => _exit.TrySetResult();

    Task<ProjectPropertiesResult> IProjectsRpc.ProjectManagementGetPropertiesAsync(GetPropertiesParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.Run(() => Session.GetProperties(p))));

    Task<SetPropertyResult> IProjectsRpc.ProjectManagementSetPropertyAsync(SetPropertyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.SetPropertyAsync(p)));

    Task<EmptyResult> IProjectsRpc.ProjectManagementAddReferenceAsync(ReferenceEditParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.AddReference(p)));

    Task<EmptyResult> IProjectsRpc.ProjectManagementRemoveReferenceAsync(ReferenceEditParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.RemoveReference(p)));

    Task<SolutionConfigurationsResult> IProjectsRpc.ProjectManagementConfigurationsAsync(EmptyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.Run(Session.GetConfigurations)));

    Task<EmptyResult> IProjectsRpc.ProjectManagementSetProjectConfigurationAsync(SetProjectConfigurationParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.SetProjectConfigurationAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.ProjectManagementAddConfigurationAsync(SolutionConfigurationEditParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.AddConfigurationAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.ProjectManagementRemoveConfigurationAsync(SolutionConfigurationEditParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.RemoveConfigurationAsync(p, cancellationToken)));

    Task<SolutionDependenciesResult> IProjectsRpc.ProjectManagementDependenciesAsync(EmptyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.FromResult(Session.GetDependencies())));

    Task<EmptyResult> IProjectsRpc.ProjectManagementSetDependenciesAsync(SetDependenciesParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.SetDependenciesAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.ProjectManagementUnloadAsync(ProjectPathParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.UnloadAsync(p.Path)));

    Task<EmptyResult> IProjectsRpc.ProjectManagementReloadAsync(ProjectPathParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.ReloadAsync(p.Path)));

    Task<EmptyResult> IProjectsRpc.ProjectManagementSaveFilterAsync(SaveFilterParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.SaveFilter(p)));

    Task<SdkInfoResult> IProjectsRpc.ProjectManagementSdkInfoAsync(EmptyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.GetSdkInfoAsync(cancellationToken)));

    Task<EmptyResult> IProjectsRpc.ProjectManagementSetGlobalJsonAsync(SetGlobalJsonParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.SetGlobalJson(p)));

    Task<BatchBuildResult> IProjectsRpc.BuildDepthBatchAsync(BatchBuildParams p, CancellationToken cancellationToken) => CompleteRequestAsync(async () =>
    {
        return await Guard(() => Session.BatchBuildAsync(p, this, cancellationToken)).ConfigureAwait(false);
    });

    Task<UpToDateResult> IProjectsRpc.BuildDepthUpToDateAsync(UpToDateParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.CheckUpToDateAsync(p, cancellationToken)));

    Task<BuildTimingsResult> IProjectsRpc.BuildDepthTimingsAsync(EmptyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.FromResult(Session.GetTimings())));

    Task<BuildEventsResult> IProjectsRpc.BuildDepthGetBuildEventsAsync(BuildEventsParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.Run(() => Session.GetBuildEvents(p))));

    Task<BuildEventsResult> IProjectsRpc.BuildDepthSetBuildEventsAsync(SetBuildEventsParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.SetBuildEventsAsync(p)));

    Task<BinaryLogInfo> IProjectsRpc.BuildDepthOpenBinaryLogAsync(OpenBinaryLogParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.OpenBinaryLogAsync(p, cancellationToken)));

    Task<BinaryLogChildrenResult> IProjectsRpc.BuildDepthBinaryLogChildrenAsync(BinaryLogChildrenParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.FromResult(Session.BinaryLogChildren(p))));

    Task<SearchBinaryLogResult> IProjectsRpc.BuildDepthSearchBinaryLogAsync(SearchBinaryLogParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.SearchBinaryLogAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.BuildDepthCloseBinaryLogAsync(CloseBinaryLogParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Sync(() => Session.CloseBinaryLog(p)));

    Task<ItemInfoResult> IProjectsRpc.ItemGetAsync(ItemParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.Run(() => Session.GetItem(p))));

    Task<ItemEditResult> IProjectsRpc.ItemSetAsync(ItemSetParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.SetItemAsync(p)));

    Task<ItemEditResult> IProjectsRpc.ItemExcludeAsync(ItemPathsParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.ExcludeAsync(p)));

    Task<ItemEditResult> IProjectsRpc.ItemIncludeAsync(ItemPathsParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.IncludeAsync(p)));

    Task<ItemEditResult> IProjectsRpc.ItemMoveAsync(MoveItemParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.MoveItemAsync(p)));

    Task<FileOperationResult> IProjectsRpc.ItemAddExistingAsync(AddExistingItemsParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.AddExistingAsync(p)));

    Task<ListTreeResult> IProjectsRpc.ItemListTreeAsync(ListTreeParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.Run(() => Session.ListTree(p))));

    Task<DiscoverProjectsResult> IProjectsRpc.ItemDiscoverAsync(EmptyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.Run(Session.DiscoverProjects)));

    Task<EmptyResult> IProjectsRpc.ItemSetFolderProjectsAsync(SetFolderProjectsParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardEmpty(() => Session.SetFolderProjectsAsync(p, cancellationToken)));

    Task<InstantiateTemplateResult> IProjectsRpc.ItemInstantiateAsync(InstantiateTemplateParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.InstantiateTemplateAsync(p, cancellationToken)));

    Task<EfStatusResult> IProjectsRpc.EfStatusAsync(EfStatusParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfStatusAsync(p, cancellationToken)));

    Task<EfContextsResult> IProjectsRpc.EfContextsAsync(EfTarget p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfContextsAsync(p, cancellationToken)));

    Task<EfContextInfoResult> IProjectsRpc.EfContextInfoAsync(EfTarget p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfContextInfoAsync(p, cancellationToken)));

    Task<EfMigrationsResult> IProjectsRpc.EfMigrationsAsync(EfTarget p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfMigrationsAsync(p, cancellationToken)));

    Task<EfFilesResult> IProjectsRpc.EfAddMigrationAsync(EfAddMigrationParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfAddMigrationAsync(p, cancellationToken)));

    Task<EfFilesResult> IProjectsRpc.EfRemoveMigrationAsync(EfRemoveMigrationParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfRemoveMigrationAsync(p, cancellationToken)));

    Task<EfScriptResult> IProjectsRpc.EfScriptAsync(EfScriptParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfScriptAsync(p, cancellationToken)));

    Task<EmptyResult> IProjectsRpc.EfUpdateDatabaseAsync(EfUpdateDatabaseParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfUpdateDatabaseAsync(p, cancellationToken)));

    Task<EfFilesResult> IProjectsRpc.EfBundleAsync(EfBundleParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfBundleAsync(p, cancellationToken)));

    Task<EfFilesResult> IProjectsRpc.EfScaffoldAsync(EfScaffoldParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfScaffoldAsync(p, cancellationToken)));

    Task<EfFilesResult> IProjectsRpc.EfOptimizeAsync(EfOptimizeParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfOptimizeAsync(p, cancellationToken)));

    Task<EfModelResult> IProjectsRpc.EfModelAsync(EfTarget p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.EfModelAsync(p, cancellationToken)));

    Task<ScaffoldStatusResult> IProjectsRpc.ScaffoldStatusAsync(ScaffoldStatusParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.ScaffoldStatusAsync(p, cancellationToken)));

    Task<ScaffoldStatusResult> IProjectsRpc.ScaffoldInstallAsync(ScaffoldInstallParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.ScaffoldInstallAsync(p, cancellationToken)));

    Task<ScaffoldRunResult> IProjectsRpc.ScaffoldRunAsync(ScaffoldRunParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.ScaffoldRunAsync(p, cancellationToken)));

    Task<ServiceReferencesResult> IProjectsRpc.ServiceReferenceListAsync(ServiceReferencesParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.Run(() => Session.ServiceReferencesOf(p))));

    Task<ServiceReferenceEditResult> IProjectsRpc.ServiceReferenceAddAsync(ServiceReferenceParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.AddServiceReferenceAsync(p, cancellationToken)));

    Task<ServiceReferenceEditResult> IProjectsRpc.ServiceReferenceUpdateAsync(ServiceReferenceParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.UpdateServiceReferenceAsync(p)));

    Task<ServiceReferenceEditResult> IProjectsRpc.ServiceReferenceRemoveAsync(ServiceReferenceRemoveParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.RemoveServiceReferenceAsync(p)));

    Task<WcfToolStatusResult> IProjectsRpc.WcfReferenceStatusAsync(WcfToolStatusParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.WcfStatusAsync(p, cancellationToken)));

    Task<WcfToolStatusResult> IProjectsRpc.WcfReferenceInstallAsync(WcfToolInstallParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.WcfInstallAsync(p, cancellationToken)));

    Task<WcfReferencesResult> IProjectsRpc.WcfReferenceListAsync(WcfReferencesParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.Run(() => Session.WcfReferencesOf(p))));

    Task<WcfReferenceRunResult> IProjectsRpc.WcfReferenceAddAsync(WcfReferenceParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.AddWcfReferenceAsync(p, cancellationToken)));

    Task<WcfReferenceRunResult> IProjectsRpc.WcfReferenceUpdateAsync(WcfReferenceParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.UpdateWcfReferenceAsync(p, cancellationToken)));

    Task<WcfReferencesResult> IProjectsRpc.WcfReferenceRemoveAsync(WcfReferenceRemoveParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.RemoveWcfReferenceAsync(p)));

    Task<PackageSearchResult> IProjectsRpc.PackageSearchAsync(PackageSearchParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardNuGet(() => Session.NuGet.SearchAsync(p, cancellationToken)));

    Task<PackageDetails> IProjectsRpc.PackageDetailsAsync(PackageDetailsParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardNuGet(() => Session.NuGet.DetailsAsync(p, cancellationToken)));

    Task<PackageStatusResult> IProjectsRpc.PackageStatusAsync(PackageStatusParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardNuGet(() => Session.NuGet.StatusAsync(p, cancellationToken)));

    Task<InstalledPackagesResult> IProjectsRpc.PackageInstalledAsync(InstalledPackagesParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.InstalledPackagesAsync(p, cancellationToken)));

    Task<PackageWhyResult> IProjectsRpc.PackageWhyAsync(PackageWhyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Task.Run(() => Session.WhyPackage(p))));

    Task<PackageEditResult> IProjectsRpc.PackageInstallAsync(PackageInstallParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.InstallPackageAsync(p, cancellationToken)));

    Task<PackageEditResult> IProjectsRpc.PackageUninstallAsync(PackageUninstallParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.UninstallPackageAsync(p, cancellationToken)));

    Task<PackageSourcesResult> IProjectsRpc.PackageSourcesAsync(EmptyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardNuGet(() => Task.FromResult(Session.NuGet.GetSources())));

    Task<EmptyResult> IProjectsRpc.PackageSetSourcesAsync(SetPackageSourcesParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardNuGet(() =>
        {
            Session.NuGet.SetSources(p);
            return Task.FromResult(new EmptyResult());
        }));

    Task<PackageSignInResult> IProjectsRpc.PackageSignInAsync(PackageSignInParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => GuardNuGet(() =>
            Session.NuGet.SignInAsync(p, message => Post(rpc => rpc.PackageSignInMessage(new PackageSignInMessage(p.Source, message))), cancellationToken)));

    Task<ToolsResult> IProjectsRpc.PackageToolsAsync(EmptyParams p, CancellationToken cancellationToken) => CompleteRequestAsync(() => Guard(() => Session.Tools.ListAsync(cancellationToken)));

    Task<ToolCommandResult> IProjectsRpc.PackageToolCommandAsync(ToolCommandParams p, CancellationToken cancellationToken) => CompleteRequestAsync(async () =>
    {
        var (succeeded, output) = await Guard(() => Session.Tools.RunActionAsync(p, cancellationToken)).ConfigureAwait(false);
        return new ToolCommandResult(succeeded, output);
    });
}
