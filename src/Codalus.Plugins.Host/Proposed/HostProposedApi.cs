using System.Collections.Concurrent;
using Codalus.Plugins.Proposed;
using Codalus.Plugins.Protocol;
using Codalus.Rpc;

namespace Codalus.Plugins.Host.Proposed;

/// <summary>
/// The host-wide side of the proposed APIs: the test registry, and the shell's workspace, build and debug
/// notifications, fanned out to each plugin's facade.
/// </summary>
internal sealed class ProposedHost : IDisposable, IPluginProposedRpc
{
    private readonly PluginHostServer _server;
    private readonly ConcurrentDictionary<string, TaskCompletionSource<int?>> _debugSessions = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, HostTerminal> _terminals = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Func<IDebugVisualizerContext, CancellationToken, Task<VisualizerView>>> _visualizers = new(StringComparer.Ordinal);

    public ProposedHost(PluginHostServer server)
    {
        _server = server;
        Tests = new HostTestRegistry(server);
        Hosting = new HostHostingRegistry(server);
        LanguageModels = new HostLanguageModelRegistry(server);
        AiTools = new HostAiToolRegistry(server);
    }

    public HostTestRegistry Tests { get; }

    public HostHostingRegistry Hosting { get; }

    public HostLanguageModelRegistry LanguageModels { get; }

    public HostAiToolRegistry AiTools { get; }

    internal PluginHostServer Server => _server;

    public event EventHandler? SolutionChanged;

    public event EventHandler<DocumentsChangedEventArgs>? DocumentsChanged;

    public event EventHandler<BuildFinishedEventArgs>? BuildFinished;

    public void RegisterHandlers()
    {
        _server.Connection.AddRpcTarget<IPluginProposedRpc>(this);
        var connection = _server.Connection;
        Hosting.RegisterHandlers(connection);
        LanguageModels.RegisterHandlers(connection);
        AiTools.RegisterHandlers(connection);

        // Output and exit can arrive before the create response is handled: the terminal is created on first sight.
    }

    private HostTerminal Terminal(string id) => _terminals.GetOrAdd(id, i => new HostTerminal(this, i));

    internal ITerminal TrackTerminal(TerminalDto dto)
    {
        var terminal = Terminal(dto.TerminalId);
        terminal.ProcessId = dto.ProcessId;
        if (terminal.Exited.IsCompleted)
        {
            _terminals.TryRemove(dto.TerminalId, out _);
        }

        return terminal;
    }

    internal static BuildResult ToResult(BuildResultDto dto) => new(dto.Succeeded, dto.Canceled, dto.Errors, dto.Warnings);

    internal Task<T> RequestAsync<T>(Func<JsonRpcConnection, CancellationToken, Task<T>> operation, CancellationToken cancellationToken) =>
        _server.RequestAsync(operation, cancellationToken);

    /// <summary>Offers a plugin's visualizer to the shell (as <c>pluginId/id</c>) until the result is disposed.</summary>
    internal IDisposable AddVisualizer(string pluginId, DebugVisualizerOptions options, Func<IDebugVisualizerContext, CancellationToken, Task<VisualizerView>> visualize)
    {
        var id = pluginId + "/" + options.Id;
        _visualizers[id] = visualize;
        _server.Post(rpc => rpc.ProposedDebugRegisterVisualizer(new DebugVisualizerDto(id, pluginId, options.Title, [.. options.Types])));
        return new Registration(() =>
        {
            if (_visualizers.TryRemove(id, out _))
            {
                _server.Post(rpc => rpc.ProposedDebugUnregisterVisualizer(new DebugVisualizerIdParams(id)));
            }
        });
    }

    private sealed class Registration(Action dispose) : IDisposable
    {
        private Action? _dispose = dispose;

        public void Dispose() => Interlocked.Exchange(ref _dispose, null)?.Invoke();
    }

    private sealed class VisualizerContext(ProposedHost host, DebugVisualizeParams request) : IDebugVisualizerContext
    {
        public string Expression => request.Expression;

        public string? Type => request.Type;

        public string Value => request.Value;

        public async Task<DebugValue> EvaluateAsync(string expression, CancellationToken cancellationToken)
        {
            try
            {
                var value = await host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedDebugEvaluateAsync(new DebugEvaluateParams(expression), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
                return new DebugValue(value.Value, value.Type);
            }
            catch (Codalus.Rpc.JsonRpcRemoteException ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }
        }
    }

    internal IDebugSession TrackSession(DebugSessionDto session)
    {
        var ended = _debugSessions.GetOrAdd(session.SessionId, _ => new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously));
        return new DebugSession(this, session.SessionId, session.ProcessId, ended.Task);
    }

    public void Dispose()
    {
        Tests.Dispose();
        foreach (var session in _debugSessions.Values)
        {
            session.TrySetResult(null);
        }

        foreach (var terminal in _terminals.Values)
        {
            terminal.Ended(null);
        }
    }

    /// <summary>A plugin's terminal. Output that arrives before anyone subscribes is kept and delivered to the first subscriber.</summary>
    private sealed class HostTerminal(ProposedHost host, string id) : ITerminal
    {
        private readonly TaskCompletionSource<int?> _exited = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Lock _gate = new();
        private System.Text.StringBuilder? _early = new();
        private EventHandler<TerminalOutputEventArgs>? _output;

        public string Id { get; } = id;

        public int ProcessId { get; set; }

        public Task<int?> Exited => _exited.Task;

        public event EventHandler<TerminalOutputEventArgs>? Output
        {
            add
            {
                string? early;
                lock (_gate)
                {
                    _output += value;
                    early = _early is { Length: > 0 } buffer ? buffer.ToString() : null;
                    _early = null;
                }

                if (early is not null)
                {
                    value?.Invoke(this, new TerminalOutputEventArgs(early));
                }
            }

            remove
            {
                lock (_gate)
                {
                    _output -= value;
                }
            }
        }

        public void Received(string text)
        {
            EventHandler<TerminalOutputEventArgs>? handler;
            lock (_gate)
            {
                if (_early is not null)
                {
                    _early.Append(text);
                    return;
                }

                handler = _output;
            }

            handler?.Invoke(this, new TerminalOutputEventArgs(text));
        }

        public void Ended(int? exitCode) => _exited.TrySetResult(exitCode);

        public Task SendTextAsync(string text, CancellationToken cancellationToken) =>
            host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedTerminalSendTextAsync(new TerminalTextParams(Id, text), rpcCancellationToken), cancellationToken);

        public Task KillAsync(CancellationToken cancellationToken) =>
            host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedTerminalKillAsync(new TerminalIdParams(Id), rpcCancellationToken), cancellationToken);

        public async ValueTask DisposeAsync()
        {
            if (!_exited.Task.IsCompleted)
            {
                await KillAsync(CancellationToken.None).ConfigureAwait(false);
            }
        }
    }

    private sealed class DebugSession(ProposedHost host, string id, int processId, Task<int?> ended) : IDebugSession
    {
        public int ProcessId { get; } = processId;

        public Task<int?> Ended { get; } = ended;

        public Task StopAsync(CancellationToken cancellationToken = default) =>
            host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedDebugStopAsync(new DebugSessionParams(id), rpcCancellationToken), cancellationToken);
    }

    async Task<TestRunResultDto> IPluginProposedRpc.ProposedTestsRunAsync(TestRunParams p, CancellationToken cancellationToken) => new TestRunResultDto([.. await Tests.RunAsync(p, cancellationToken).ConfigureAwait(false)]);

    async Task<EmptyResult> IPluginProposedRpc.ProposedTestsRefreshAsync(TestControllerIdParams p, CancellationToken cancellationToken)
    {
        await Tests.RefreshAsync(p.ControllerId, cancellationToken).ConfigureAwait(false);
        return new EmptyResult();
    }

    async Task<DebugVisualizerViewDto> IPluginProposedRpc.ProposedDebugVisualizeAsync(DebugVisualizeParams p, CancellationToken cancellationToken)
    {
        if (!_visualizers.TryGetValue(p.VisualizerId, out var visualize))
        {
            throw new Codalus.Rpc.JsonRpcHandlerException(PluginErrorCodes.ViewNotFound, $"No visualizer {p.VisualizerId}.");
        }

        var view = await visualize(new VisualizerContext(this, p), cancellationToken).ConfigureAwait(false);
        return new DebugVisualizerViewDto(view.Text, view.LanguageId, view.Columns is null ? null : [.. view.Columns], view.Rows is null ? null : [.. view.Rows.Select(r => r.ToArray())]);
    }

    void IPluginProposedRpc.ProposedWorkspaceSolutionChanged(EmptyParams p) => SolutionChanged?.Invoke(this, EventArgs.Empty);

    void IPluginProposedRpc.ProposedWorkspaceDocumentsChanged(DocumentUrisParams p) => DocumentsChanged?.Invoke(this, new DocumentsChangedEventArgs(p.Uris));

    void IPluginProposedRpc.ProposedBuildFinished(BuildFinishedParams p) => BuildFinished?.Invoke(this, new BuildFinishedEventArgs(p.Target, p.Project, ToResult(p.Result)));

    void IPluginProposedRpc.ProposedDebugEnded(DebugEndedParams p)
    {
        if (_debugSessions.TryRemove(p.SessionId, out var ended))
        {
            ended.TrySetResult(p.ExitCode);
        }
    }

    void IPluginProposedRpc.ProposedTerminalOutput(TerminalOutputParams p) => Terminal(p.TerminalId).Received(p.Text);

    void IPluginProposedRpc.ProposedTerminalExited(TerminalExitedParams p)
    {
        if (_terminals.TryRemove(p.TerminalId, out var terminal))
        {
            terminal.Ended(p.ExitCode);
        }
        else
        {
            Terminal(p.TerminalId).Ended(p.ExitCode); // exited before the create response arrived
        }
    }
}

/// <summary>One plugin's view of the proposed APIs. Its event subscriptions end when the plugin is deactivated.</summary>
internal sealed class PluginProposedApi : IProposedApi, ITests, IWorkspace, IBuild, IDebug, ITerminals, IHosting, IDisposable
{
    private readonly ProposedHost _host;
    private readonly string _pluginId;
    private readonly List<HostTestController> _controllers = [];
    private readonly List<IDisposable> _visualizers = [];

    public PluginProposedApi(ProposedHost host, string pluginId)
    {
        _host = host;
        _pluginId = pluginId;
        _host.SolutionChanged += OnSolutionChanged;
        _host.DocumentsChanged += OnDocumentsChanged;
        _host.BuildFinished += OnBuildFinished;
    }

    public ITests Tests => this;

    public IWorkspace Workspace => this;

    public IBuild Build => this;

    public IDebug Debug => this;

    public ITerminals Terminals => this;

    public IHosting Hosting => this;

    public ISecrets Secrets => _secrets ??= new HostSecrets(_host.Server, _pluginId);

    public ILanguageModels LanguageModels => _languageModels ??= new PluginLanguageModels(_host.LanguageModels, _pluginId);

    private PluginLanguageModels? _languageModels;

    public IAiTools AiTools => _aiTools ??= new PluginAiTools(_host.AiTools, _pluginId);

    private PluginAiTools? _aiTools;

    private HostSecrets? _secrets;
    private readonly List<IDisposable> _providers = [];

    public IDisposable RegisterProvider(HostingProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        var registration = _host.Hosting.Register(_pluginId, provider);
        lock (_providers)
        {
            _providers.Add(registration);
        }

        return registration;
    }

    public event EventHandler? SolutionChanged;

    public event EventHandler<DocumentsChangedEventArgs>? DocumentsChanged;

    public event EventHandler<BuildFinishedEventArgs>? Finished;

    private void OnSolutionChanged(object? sender, EventArgs e) => SolutionChanged?.Invoke(this, e);

    private void OnDocumentsChanged(object? sender, DocumentsChangedEventArgs e) => DocumentsChanged?.Invoke(this, e);

    private void OnBuildFinished(object? sender, BuildFinishedEventArgs e) => Finished?.Invoke(this, e);

    // ------------------------------------------------------------------ tests

    public ITestController CreateController(string id, string label)
    {
        var controller = _host.Tests.Create(_pluginId, id, label);
        lock (_controllers)
        {
            _controllers.Add(controller);
        }

        return controller;
    }

    // ------------------------------------------------------------------ workspace

    public async Task<WorkspaceSolution?> GetSolutionAsync(CancellationToken cancellationToken)
    {
        var result = await _host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedWorkspaceGetSolutionAsync(new EmptyParams(), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        return result.Solution is not { } s
            ? null
            : new WorkspaceSolution(s.Path, s.Trusted, s.Configuration, s.Platform, s.SdkPath, [.. s.Projects.Select(p =>
                new WorkspaceProject(p.Path, p.Name, p.State, p.TargetFrameworks, p.OutputType, p.IsTestProject, p.TestPlatform, p.CompileFiles, p.ProjectReferences))]);
    }

    public async Task<ProjectOutput> GetProjectOutputAsync(string projectPath, string? targetFramework, CancellationToken cancellationToken)
    {
        var o = await _host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedWorkspaceProjectOutputAsync(new ProjectOutputParams(projectPath, targetFramework), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        return new ProjectOutput(o.Path, o.TargetFramework, o.TargetPath, o.RunCommand, o.RunArguments, o.RunWorkingDirectory);
    }

    public async Task<IReadOnlyList<WorkspacePackage>> GetPackagesAsync(string projectPath, CancellationToken cancellationToken)
    {
        var result = await _host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedWorkspacePackagesAsync(new WorkspacePackagesParams(projectPath), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        return [.. result.Packages.Select(p => new WorkspacePackage(p.Id, p.RequestedVersion, p.ResolvedVersion, p.IsTransitive, p.TargetFrameworks))];
    }

    public async Task<IReadOnlyDictionary<string, string>> GetProjectPropertiesAsync(string projectPath, IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        var result = await _host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedWorkspacePropertiesAsync(new WorkspacePropertiesParams(projectPath, [.. names]), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        return result.Values;
    }

    public async Task<IReadOnlyList<DocumentTestCandidates>> FindTestCandidatesAsync(IReadOnlyList<string> documentUris, CancellationToken cancellationToken)
    {
        var result = await _host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedWorkspaceTestCandidatesAsync(new DocumentUrisParams([.. documentUris]), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        return [.. result.Documents.Select(d => new DocumentTestCandidates(d.Uri, [.. d.Candidates.Select(c =>
            new TestCandidate(c.Kind, c.Name, c.Type, c.Namespace, HostTestRegistry.ToRange(c.Range), HostTestRegistry.ToRange(c.SelectionRange), c.Parameterized))]))];
    }

    public async Task<TypeOutline?> GetTypeOutlineAsync(string documentUri, int line, int character, CancellationToken cancellationToken)
    {
        var result = await _host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedWorkspaceTypeOutlineAsync(new TypeOutlineParamsDto(documentUri, line, character), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        return result.Outline is not { } o
            ? null
            : new TypeOutline(o.Name, o.Namespace, o.NestedName, o.IsStatic, o.HasParameterlessConstructor,
                [.. o.Methods.Select(m => new MethodOutline(m.Name, m.ReturnType, [.. m.Parameters.Select(p => new ParameterOutline(p.Name, p.Type))], m.IsStatic, m.IsAsync, m.Line))],
                o.SelectedMethod);
    }

    // ------------------------------------------------------------------ build and debug

    public async Task<BuildResult> BuildAsync(IReadOnlyList<string>? projects, CancellationToken cancellationToken)
    {
        var result = await _host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedBuildStartAsync(new BuildStartParams(projects is null ? null : [.. projects]), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        return ProposedHost.ToResult(result);
    }

    public async Task<IDebugSession> LaunchAsync(DebugLaunchOptions options, CancellationToken cancellationToken)
    {
        var session = await _host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedDebugLaunchAsync(new DebugLaunchParams(options.Program, [.. options.Arguments], options.WorkingDirectory, options.Environment is null ? null : new Dictionary<string, string>(options.Environment)), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        return _host.TrackSession(session);
    }

    // ------------------------------------------------------------------ terminals

    public async Task<ITerminal> CreateAsync(TerminalOptions options, CancellationToken cancellationToken)
    {
        var terminal = await _host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedTerminalCreateAsync(new TerminalCreateParams(
                options.Name,
                options.Profile,
                options.WorkingDirectory,
                options.Program,
                [.. options.Arguments],
                options.Environment is null ? null : new Dictionary<string, string>(options.Environment),
                options.Show,
                options.ReportOutput), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        return _host.TrackTerminal(terminal);
    }

    public IDisposable RegisterVisualizer(DebugVisualizerOptions options, Func<IDebugVisualizerContext, CancellationToken, Task<VisualizerView>> visualize)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(visualize);
        var registration = _host.AddVisualizer(_pluginId, options, visualize);
        lock (_visualizers)
        {
            _visualizers.Add(registration);
        }

        return registration;
    }

    public async Task<IDebugSession> AttachAsync(int processId, CancellationToken cancellationToken)
    {
        var session = await _host.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IPluginCallbacks>().ProposedDebugAttachAsync(new DebugAttachParams(processId), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        return _host.TrackSession(session);
    }

    public void Dispose()
    {
        _host.SolutionChanged -= OnSolutionChanged;
        _host.DocumentsChanged -= OnDocumentsChanged;
        _host.BuildFinished -= OnBuildFinished;
        _languageModels?.Dispose();
        _aiTools?.Dispose();
        List<HostTestController> controllers;
        lock (_controllers)
        {
            controllers = [.. _controllers];
            _controllers.Clear();
        }

        foreach (var controller in controllers)
        {
            controller.Dispose();
        }

        List<IDisposable> providers;
        lock (_providers)
        {
            providers = [.. _providers];
            _providers.Clear();
        }

        foreach (var provider in providers)
        {
            provider.Dispose();
        }

        List<IDisposable> visualizers;
        lock (_visualizers)
        {
            visualizers = [.. _visualizers];
            _visualizers.Clear();
        }

        foreach (var visualizer in visualizers)
        {
            visualizer.Dispose();
        }
    }
}
