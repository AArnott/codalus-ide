using System.Text.Json;
using Codalus.LanguageServices.Protocol;
using Codalus.Rpc;
using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.LanguageServices.Client;

/// <summary>Locates the C# language service host.</summary>
public static class HostLaunchInfo
{
    public const string EnvironmentVariable = "CODALUS_LSHOST";

    /// <summary>
    /// Resolution order: <c>CODALUS_LSHOST</c> (an apphost or a .dll), then <c>lshost/</c> next to the shell.
    /// </summary>
    public static ProcessLaunchInfo? Resolve()
    {
        var candidates = new List<string>();
        if (Environment.GetEnvironmentVariable(EnvironmentVariable) is { Length: > 0 } fromEnv)
        {
            candidates.Add(fromEnv);
        }

        var exe = OperatingSystem.IsWindows() ? "codalus-lshost.exe" : "codalus-lshost";
        candidates.Add(Path.Combine(AppContext.BaseDirectory, "lshost", exe));
        candidates.Add(Path.Combine(AppContext.BaseDirectory, "lshost", "codalus-lshost.dll"));
        return candidates.FirstOrDefault(File.Exists) is { } path ? ProcessLaunchInfo.Host(path) : null;
    }
}

/// <summary>An open document as the client knows it.</summary>
public sealed record OpenDocumentState(string Uri, string LanguageId, int Version, string Text);

/// <summary>
/// An open document, opened again after a server restart as a document opened now is (M57 review): <see cref="Snapshot"/>
/// is taken when its <c>didOpen</c> is queued and <see cref="Latest"/> read when it is written, not both read when the
/// replay starts (an edit made meanwhile, skipped because the document wasn't open there yet, was lost). It isn't sent
/// when <see cref="IsOpen"/> says it was closed by then.
/// </summary>
public sealed record ReopenedDocument(string Uri, string LanguageId, Func<(string Text, int Version)> Latest, Func<(Func<string> Text, int Version)>? Snapshot, Func<bool> IsOpen);

/// <summary>
/// A supervised LSP client (ADR 0005), AOT-safe. It speaks standard LSP plus the <c>codalus/</c> extensions that a
/// server announces support for by handling them. When the server restarts, the client re-sends the configuration,
/// the projects (<see cref="ProjectsProvider"/>) and the open documents (<see cref="OpenDocumentsProvider"/>).
/// Notifications and requests are written in call order, so a request always follows the edits made before it.
/// </summary>
public sealed class LanguageHostClient : IAsyncDisposable
{
    private readonly SupervisedProcess _process;
    private readonly string _clientName;
    private JsonElement? _settings;

    public LanguageHostClient(string name, ProcessLaunchInfo launch, string clientName = "codalus", SupervisionPolicy? policy = null, JsonRpcFraming? framing = null)
    {
        _clientName = clientName;
        _process = new SupervisedProcess(name, launch, policy)
        {
            Framing = framing ?? launch.RpcFraming,
            ConfigureConnection = Configure,
            Initialize = InitializeAsync,
        };
        _process.Crashed += (_, e) => Crashed?.Invoke(this, e);
        _process.Restarted += (_, _) => Restarted?.Invoke(this, EventArgs.Empty);
        _process.Log += (_, line) => Log?.Invoke(this, line);
    }

    public ServerCapabilities? Capabilities { get; private set; }

    public SemanticTokensLegend? Legend => Capabilities?.SemanticTokensProvider?.Legend;

    public int? ProcessId => _process.ProcessId;

    public bool IsRunning => _process.IsRunning;

    /// <summary>What the connection waits for (diagnostics of a host that stopped answering).</summary>
    public string Describe()
    {
        try
        {
            return _process.Connection.Describe();
        }
        catch (InvalidOperationException ex)
        {
            return ex.Message;
        }
    }

    /// <summary>The open documents, opened again after a restart.</summary>
    public Func<IReadOnlyList<ReopenedDocument>>? OpenDocumentsProvider { get; set; }

    /// <summary>The current project data, replayed after a restart.</summary>
    public Func<IReadOnlyList<ProjectData>>? ProjectsProvider { get; set; }

    /// <summary>Whether the solution is still loading (M34b), sent with the projects at start and after a restart.</summary>
    public Func<bool?>? LoadingProvider { get; set; }

    public event EventHandler<PublishDiagnosticsParams>? Diagnostics;

    /// <summary>A server with pull diagnostics asked for them again (<c>workspace/diagnostic/refresh</c>).</summary>
    public event EventHandler? DiagnosticsRefreshRequested;

    public event EventHandler<WorkspaceStatusParams>? WorkspaceStatus;

    /// <summary>Server log messages and process output.</summary>
    public event EventHandler<string>? Log;

    public event EventHandler<ProcessCrashedEventArgs>? Crashed;

    /// <summary>Raised after a restart, once projects and documents have been replayed.</summary>
    public event EventHandler? Restarted;

    public Task StartAsync(CancellationToken cancellationToken) => _process.StartAsync(cancellationToken);

    /// <summary>
    /// Sent as <c>initializationOptions</c> instead of the settings (servers contributed by plugins declare their own,
    /// ADR 0016).
    /// </summary>
    public JsonElement? InitializationOptions { get; set; }

    /// <summary>
    /// How long the Codalus C# service may wait for a file's first semantic tokens before it answers from the file's
    /// syntax (<c>resultId: "syntactic"</c>, docs/protocol.md), which this client then asks again after; null: never.
    /// Sent as the experimental client capability <c>codalusSyntacticTokens</c> (milliseconds); other servers ignore it.
    /// </summary>
    public TimeSpan? SyntacticTokensWait { get; init; }

    /// <summary>Answers <c>workspace/configuration</c> for a section (null: no value).</summary>
    public Func<string?, JsonElement?>? ConfigurationProvider { get; set; }

    /// <summary>
    /// Answers <c>workspace/configuration</c> for a section and a document (its <c>scopeUri</c>), before
    /// <see cref="ConfigurationProvider"/>: servers whose settings depend on the file (ESLint's working folder).
    /// </summary>
    public Func<string?, string?, JsonElement?>? ScopedConfigurationProvider { get; set; }

    /// <summary>Applies an edit the server asks for (<c>workspace/applyEdit</c>, after a command); returns whether it was applied.</summary>
    public Func<WorkspaceEdit, Task<bool>>? ApplyEditHandler { get; set; }

    /// <summary>The server's own requests this client answers with null (ESLint's <c>eslint/noLibrary</c>), set before it starts.</summary>
    public IReadOnlyList<string> AcceptedRequests { get; set; } = [];

    /// <summary>
    /// Answers the markup host's <c>codalus/msbuild/property</c> (a project's evaluated property, ADR 0016):
    /// <c>{ project, name }</c> → <c>{ value, origin }</c>, or null when unknown.
    /// </summary>
    public Func<string, string, CancellationToken, Task<(string? Value, string? Origin)?>>? PropertyEvaluator { get; set; }

    /// <summary>The workspace folder sent as <c>rootUri</c> and <c>workspaceFolders</c>.</summary>
    public string? RootUri { get; set; }

    /// <summary>What this client supports, so servers built for any LSP client send results it can use.</summary>
    private const string ClientCapabilities = """
        {
          "workspace": { "configuration": true, "workspaceFolders": true, "symbol": {}, "workspaceEdit": { "documentChanges": true, "resourceOperations": ["create", "rename", "delete"] }, "applyEdit": true, "executeCommand": {} },
          "textDocument": {
            "synchronization": { "didSave": true, "dynamicRegistration": false },
            "completion": { "completionItem": { "snippetSupport": true, "documentationFormat": ["markdown", "plaintext"], "resolveSupport": { "properties": ["documentation", "detail", "textEdit", "additionalTextEdits"] }, "insertReplaceSupport": false }, "contextSupport": true },
            "hover": { "contentFormat": ["markdown", "plaintext"] },
            "signatureHelp": { "signatureInformation": { "documentationFormat": ["markdown", "plaintext"], "parameterInformation": { "labelOffsetSupport": true } }, "contextSupport": true },
            "definition": { "linkSupport": false },
            "implementation": { "linkSupport": false },
            "references": {},
            "documentHighlight": {},
            "foldingRange": { "lineFoldingOnly": false },
            "rename": { "prepareSupport": true },
            "codeAction": { "codeActionLiteralSupport": { "codeActionKind": { "valueSet": ["quickfix", "refactor", "refactor.extract", "refactor.inline", "refactor.rewrite", "source", "source.organizeImports"] } }, "resolveSupport": { "properties": ["edit"] } },
            "formatting": {},
            "rangeFormatting": {},
            "onTypeFormatting": {},
            "publishDiagnostics": { "relatedInformation": false, "tagSupport": { "valueSet": [1, 2] }, "codeDescriptionSupport": true },
            "diagnostic": { "dynamicRegistration": false, "relatedDocumentSupport": false },
            "semanticTokens": {
              "requests": { "full": true, "range": true },
              "tokenTypes": ["namespace", "type", "class", "enum", "interface", "struct", "typeParameter", "parameter", "variable", "property", "enumMember", "event", "function", "method", "macro", "keyword", "modifier", "comment", "string", "number", "regexp", "operator", "decorator"],
              "tokenModifiers": ["declaration", "definition", "readonly", "static", "deprecated", "abstract", "async", "modification", "documentation", "defaultLibrary"],
              "formats": ["relative"]
            }
          },
          "window": { "workDoneProgress": true, "showMessage": {} }
        }
        """;

    /// <summary>Requests any LSP client may get, answered with null.</summary>
    private static readonly string[] s_acceptedRequests =
    [
        "client/registerCapability", "client/unregisterCapability", "window/workDoneProgress/create", "workspace/semanticTokens/refresh",
        "workspace/codeLens/refresh", "workspace/inlayHint/refresh",
    ];

    private void Configure(JsonRpcConnection connection)
    {
        connection.Slow += (_, message) => Log?.Invoke(this, message);
        connection.IncomingResultNormalizer = LspNormalizer.Result;
        connection.IncomingParametersNormalizer = (method, parameters) =>
            method == Methods.PublishDiagnostics ? LspNormalizer.PublishDiagnostics(parameters) : parameters;
        _ = connection.Attach<ILanguageServerRpc>();
        connection.AddRpcTarget<ILanguageClientRpc>(new ClientTarget(this, connection));
        foreach (var accepted in s_acceptedRequests.Concat(AcceptedRequests).Distinct(StringComparer.Ordinal))
        {
            var log = AcceptedRequests.Contains(accepted, StringComparer.Ordinal);
            connection.AddRpcTarget<ILanguageExtensionRpc>(new ExtensionTarget(this, connection, accepted, log),
                Shape<ILanguageExtensionRpc>(), new JsonRpcTargetOptions { MethodNameTransform = _ => accepted });
        }

    }

    private static ITypeShape<T> Shape<T>() where T : IShapeable<T> => T.GetTypeShape();

    private sealed class ExtensionTarget(LanguageHostClient client, JsonRpcConnection connection, string method, bool log) : ILanguageExtensionRpc
    {
        public Task<JsonElement?> InvokeAsync(JsonElement parameters, CancellationToken cancellationToken) =>
            connection.HandleRequestAsync(() =>
            {
                if (log)
                {
                    client.Log?.Invoke(client, $"{method}: {(parameters.ValueKind == JsonValueKind.Undefined ? string.Empty : parameters.GetRawText())}");
                }

                return Task.FromResult<JsonElement?>(null);
            });
    }

    private sealed class ClientTarget(LanguageHostClient client, JsonRpcConnection connection) : ILanguageClientRpc
    {
        public void PublishDiagnostics(PublishDiagnosticsParams parameters) => Receive(() => client.Diagnostics?.Invoke(client, parameters));

        public void WorkspaceStatus(WorkspaceStatusParams parameters) => Receive(() => client.WorkspaceStatus?.Invoke(client, parameters));

        public void LogMessage(LogMessageParams parameters) => Receive(() => client.Log?.Invoke(client, parameters.Message));

        public void ShowMessage(LogMessageParams parameters) => LogMessage(parameters);

        public void Progress(JsonElement parameters)
        {
        }

        public void Telemetry(JsonElement parameters)
        {
        }

        public Task<JsonElement?> ConfigurationAsync(JsonElement parameters, CancellationToken cancellationToken) =>
            connection.HandleRequestAsync(() =>
            {
                var items = parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty("items", out var i) && i.ValueKind == JsonValueKind.Array ? i : default;
                var values = new List<string>();
                foreach (var item in items.ValueKind == JsonValueKind.Array ? items.EnumerateArray() : default)
                {
                    var section = item.ValueKind == JsonValueKind.Object && item.TryGetProperty("section", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
                    var scope = item.ValueKind == JsonValueKind.Object && item.TryGetProperty("scopeUri", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null;
                    values.Add((client.ScopedConfigurationProvider?.Invoke(section, scope) ?? client.ConfigurationProvider?.Invoke(section)) is { } value ? value.GetRawText() : "null");
                }

                using var document = JsonDocument.Parse("[" + string.Join(',', values) + "]");
                return Task.FromResult<JsonElement?>(document.RootElement.Clone());
            });

        public Task<EvaluatedPropertyResult?> EvaluatePropertyAsync(EvaluatePropertyParams parameters, CancellationToken cancellationToken) =>
            connection.HandleRequestAsync(async () =>
                client.PropertyEvaluator is { } evaluate
                && await evaluate(parameters.Project, parameters.Name, cancellationToken).ConfigureAwait(false) is { } result
                    ? new EvaluatedPropertyResult(result.Value, result.Origin)
                    : null);

        public Task<JsonElement?> ApplyEditAsync(JsonElement parameters, CancellationToken cancellationToken) =>
            connection.HandleRequestAsync(async () =>
            {
                var applied = false;
                if (parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty("edit", out var raw) && raw.ValueKind == JsonValueKind.Object
                    && LspNormalizer.WorkspaceEdit(raw).Deserialize(ProtocolJsonContext.Default.WorkspaceEdit) is { } edit && client.ApplyEditHandler is { } apply)
                {
                    applied = await apply(edit).ConfigureAwait(false);
                }

                using var result = JsonDocument.Parse(applied ? """{"applied":true}""" : """{"applied":false}""");
                return (JsonElement?)result.RootElement.Clone();
            });

        public Task<JsonElement?> DiagnosticRefreshAsync(EmptyObject? parameters, CancellationToken cancellationToken) =>
            connection.HandleRequestAsync(() =>
            {
                client.DiagnosticsRefreshRequested?.Invoke(client, EventArgs.Empty);
                return Task.FromResult<JsonElement?>(null);
            });

        public Task<JsonElement?> ShowMessageRequestAsync(JsonElement parameters, CancellationToken cancellationToken) =>
            connection.HandleRequestAsync(() =>
            {
                client.Log?.Invoke(client, parameters.TryGetProperty("message", out var m) ? m.GetString() ?? string.Empty : string.Empty);
                return Task.FromResult<JsonElement?>(null);
            });

        private void Receive(Action action) =>
            connection.ReceiveNotification(() =>
            {
                action();
                return Task.CompletedTask;
            });
    }

    private static string WithSyntacticTokens(string capabilities, TimeSpan wait)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(capabilities)!.AsObject();
        if (node["experimental"] is not System.Text.Json.Nodes.JsonObject experimental)
        {
            node["experimental"] = experimental = [];
        }

        experimental["codalusSyntacticTokens"] = (int)wait.TotalMilliseconds;
        return node.ToJsonString();
    }

    private async Task InitializeAsync(JsonRpcConnection connection, bool isRestart, CancellationToken cancellationToken)
    {
        var server = connection.Attach<ILanguageServerRpc>();
        using var capabilities = JsonDocument.Parse(SyntacticTokensWait is { } wait ? WithSyntacticTokens(ClientCapabilities, wait) : ClientCapabilities);
        var parameters = new InitializeParams(Environment.ProcessId, new ClientInfo(_clientName, null), RootUri, capabilities.RootElement.Clone(), InitializationOptions ?? _settings)
        {
            WorkspaceFolders = RootUri is { } root ? [new WorkspaceFolder(root, Path.GetFileName(root.TrimEnd('/')))] : null,
        };
        var result = await connection.SendAsync(() => server.InitializeAsync(parameters, cancellationToken), cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The language server returned no capabilities.");
        Capabilities = result.Capabilities;
        await connection.SendAsync(() => server.Initialized(new EmptyObject()), cancellationToken).ConfigureAwait(false);
        if (!isRestart)
        {
            return;
        }

        var loading = LoadingProvider?.Invoke();
        if (ProjectsProvider?.Invoke() is { Count: > 0 } projects)
        {
            await connection.SendAsync(() => server.ProjectsUpdate(new ProjectsUpdateParams([.. projects]) { Loading = loading }), cancellationToken).ConfigureAwait(false);
        }
        else if (loading == true)
        {
            await connection.SendAsync(() => server.ProjectsUpdate(new ProjectsUpdateParams([]) { Loading = true }), cancellationToken).ConfigureAwait(false);
        }

        foreach (var document in OpenDocumentsProvider?.Invoke() ?? [])
        {
            await Open(connection, document.Uri, document.LanguageId, document.Latest, cancellationToken, document.Snapshot?.Invoke(), document.IsOpen).ConfigureAwait(false);
        }
    }

    // ------------------------------------------------------------------ notifications

    /// <summary>Server settings (<c>workspace/didChangeConfiguration</c>); also sent as initialization options after a restart.</summary>
    public Task ConfigureAsync(JsonElement settings, CancellationToken cancellationToken)
    {
        _settings = settings;
        return Notify(server => server.DidChangeConfiguration(new DidChangeConfigurationParams(settings)), cancellationToken);
    }

    public Task DidOpenAsync(OpenDocumentState document, CancellationToken cancellationToken) =>
        DidOpenAsync(document.Uri, document.LanguageId, () => (document.Text, document.Version), cancellationToken);

    /// <summary>
    /// Opens a document whose text is made when the <c>didOpen</c> is written, on the connection's writer loop (M57), so
    /// the caller pays nothing for the text or its JSON; the changes queued after it at or below the version it sent are
    /// skipped. It sends <paramref name="queued"/>, the snapshot taken when it was queued, when given: a request queued
    /// behind it then reads that text, not a later edit's. It sends <paramref name="latest"/>'s instead when the loop has
    /// already skipped a newer change of the document because it wasn't open there (queued, from the editor's thread, just
    /// before this was), so no edit is lost.
    /// </summary>
    public Task DidOpenAsync(string uri, string languageId, Func<(string Text, int Version)> latest, CancellationToken cancellationToken, (Func<string> Text, int Version)? queued = null) =>
        _process.IsRunning ? Open(_process.Connection, uri, languageId, latest, cancellationToken, queued) : Task.CompletedTask;

    /// <param name="isOpen">Whether the document is still open when the <c>didOpen</c> is written: nothing is sent when it isn't.</param>
    private static Task Open(JsonRpcConnection connection, string uri, string languageId, Func<(string Text, int Version)> latest, CancellationToken cancellationToken, (Func<string> Text, int Version)? queued = null, Func<bool>? isOpen = null)
    {
        var versions = Versions(connection);
        var server = connection.Attach<ILanguageServerRpc>();
        return NotifyLazy<DidOpenTextDocumentParams>(connection, server.DidOpen, () =>
        {
            if (isOpen?.Invoke() == false)
            {
                return null; // closed since the replay began: its didClose is queued, or already went out
            }

            // TODO(issue): write the snapshot's chunks into the JSON as they are, without making one big string of it.
            var (text, version) = queued is { } snapshot && !versions.SkippedPast(uri, snapshot.Version) ? (snapshot.Text(), snapshot.Version) : latest();
            versions.Opened(uri, version);
            return new DidOpenTextDocumentParams(new TextDocumentItem(uri, languageId, version, text));
        }, null, cancellationToken);
    }

    /// <summary>
    /// Edits for a server that syncs incrementally, sent one by one; skipped when written if the server doesn't have the
    /// document open, or already has this version (its <c>didOpen</c>, read later, carried it).
    /// </summary>
    public Task DidChangeAsync(string uri, int version, TextDocumentContentChangeEvent[] changes, CancellationToken cancellationToken)
    {
        if (!_process.IsRunning)
        {
            return Task.CompletedTask;
        }

        var connection = _process.Connection;
        var versions = Versions(connection);
        return NotifyLazy(
            connection,
            connection.Attach<ILanguageServerRpc>().DidChange,
            () => versions.Advance(uri, version) ? new DidChangeTextDocumentParams(new VersionedTextDocumentIdentifier(uri, version), changes) : null,
            null,
            cancellationToken);
    }

    /// <summary>
    /// The whole text at <paramref name="version"/>, for a server that syncs whole documents (LSP's
    /// <c>TextDocumentSyncKind.Full</c>), made by <paramref name="text"/> when written on the writer loop (M57): it reads
    /// that version's immutable snapshot, never a later one, so a request queued after this change and before the next
    /// still reads this text. A whole text still queued is replaced by this one (LSP allows the versions' gaps), and one at
    /// or below what the server has is skipped.
    /// </summary>
    public Task DidChangeTextAsync(string uri, int version, Func<string> text, CancellationToken cancellationToken)
    {
        if (!_process.IsRunning)
        {
            return Task.CompletedTask;
        }

        var connection = _process.Connection;
        var versions = Versions(connection);
        return NotifyLazy(
            connection,
            connection.Attach<ILanguageServerRpc>().DidChange,
            () =>
            {
                if (!versions.Takes(uri, version))
                {
                    return null; // not open there, or a newer text went first (its didOpen carried it)
                }

                var whole = text(); // before the version moves: a text that can't be made leaves the server's as it was
                versions.Advance(uri, version);
                return new DidChangeTextDocumentParams(new VersionedTextDocumentIdentifier(uri, version), [new TextDocumentContentChangeEvent(null, whole)]);
            },
            "didChange " + uri,
            cancellationToken);
    }

    public Task DidCloseAsync(string uri, CancellationToken cancellationToken)
    {
        if (!_process.IsRunning)
        {
            return Task.CompletedTask;
        }

        var connection = _process.Connection;
        var versions = Versions(connection);
        return NotifyLazy(
            connection,
            connection.Attach<ILanguageServerRpc>().DidClose,
            () =>
            {
                versions.Closed(uri);
                return new DidCloseTextDocumentParams(new TextDocumentIdentifier(uri));
            },
            null,
            cancellationToken);
    }

    private static Task NotifyLazy<T>(JsonRpcConnection connection, Action<T> notification, Func<T?> factory, string? replaces, CancellationToken cancellationToken)
        where T : class =>
        connection.SendAsync(() =>
        {
            if (factory() is { } parameters)
            {
                notification(parameters);
            }
        }, replaces, cancellationToken);

    /// <summary>
    /// The version of each document a connection's server has, as its writer loop sends them (M57): a <c>didOpen</c> sets
    /// it, a change raises it, a <c>didClose</c> removes it. Only the loop reads and writes it, one message at a time.
    /// </summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<JsonRpcConnection, DocumentVersions> s_versions = new();

    private static DocumentVersions Versions(JsonRpcConnection connection) => s_versions.GetValue(connection, static _ => new DocumentVersions());

    /// <summary>What a connection's server has of each document (see <see cref="s_versions"/>).</summary>
    private sealed class DocumentVersions
    {
        private readonly Dictionary<string, int> _sent = new(StringComparer.Ordinal);

        /// <summary>The newest change skipped because the document wasn't open there yet, until its <c>didOpen</c>.</summary>
        private readonly Dictionary<string, int> _skipped = new(StringComparer.Ordinal);

        public void Opened(string uri, int version)
        {
            _sent[uri] = version;
            _skipped.Remove(uri);
        }

        public void Closed(string uri)
        {
            _sent.Remove(uri);
            _skipped.Remove(uri);
        }

        /// <summary>Whether a change at <paramref name="version"/> goes out: the server has the document, at an older version.</summary>
        public bool Takes(string uri, int version)
        {
            if (_sent.TryGetValue(uri, out var at))
            {
                return version > at;
            }

            _skipped[uri] = _skipped.TryGetValue(uri, out var skipped) ? Math.Max(skipped, version) : version;
            return false;
        }

        /// <summary><see cref="Takes"/>, and the server's version moves to <paramref name="version"/> when it does.</summary>
        public bool Advance(string uri, int version)
        {
            if (!Takes(uri, version))
            {
                return false;
            }

            _sent[uri] = version;
            return true;
        }

        /// <summary>Whether a change newer than <paramref name="version"/> was skipped because the document wasn't open.</summary>
        public bool SkippedPast(string uri, int version) => _skipped.TryGetValue(uri, out var skipped) && skipped > version;
    }

    public Task DidSaveAsync(string uri, CancellationToken cancellationToken) =>
        Notify(server => server.DidSave(new DidSaveTextDocumentParams(new TextDocumentIdentifier(uri))), cancellationToken);

    /// <param name="loading">Whether the solution is still loading (M34b); null leaves the server's state alone.</param>
    public Task UpdateProjectsAsync(IReadOnlyList<ProjectData> projects, CancellationToken cancellationToken, bool? loading = null)
    {
        var parameters = new ProjectsUpdateParams([.. projects]) { Loading = loading };
        return Notify(server => server.ProjectsUpdate(parameters), cancellationToken);
    }

    public Task RemoveProjectsAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        var parameters = new ProjectsRemoveParams([.. paths]);
        return Notify(server => server.ProjectsRemove(parameters), cancellationToken);
    }

    private Task Notify(Action<ILanguageServerRpc> notification, CancellationToken cancellationToken)
    {
        if (!_process.IsRunning)
        {
            return Task.CompletedTask;
        }

        var connection = _process.Connection;
        var server = connection.Attach<ILanguageServerRpc>();
        return connection.SendAsync(() => notification(server), cancellationToken);
    }

    // ------------------------------------------------------------------ requests

    public Task<CompletionList> CompletionAsync(string uri, Position position, CompletionContext? context, CancellationToken cancellationToken) =>
        InvokeRequired(Methods.Completion, server => server.CompletionAsync(new CompletionParams(new TextDocumentIdentifier(uri), position, context), cancellationToken), cancellationToken);

    public Task<CompletionItem> ResolveCompletionAsync(CompletionItem item, CancellationToken cancellationToken) =>
        InvokeRequired(Methods.CompletionResolve, server => server.CompletionResolveAsync(item, cancellationToken), cancellationToken);

    public Task<Hover?> HoverAsync(string uri, Position position, CancellationToken cancellationToken) =>
        Invoke(server => server.HoverAsync(At(uri, position), cancellationToken), cancellationToken);

    public Task<SignatureHelp?> SignatureHelpAsync(string uri, Position position, SignatureHelpContext? context, CancellationToken cancellationToken) =>
        Invoke(server => server.SignatureHelpAsync(new SignatureHelpParams(new TextDocumentIdentifier(uri), position, context), cancellationToken), cancellationToken);

    public async Task<Location[]> DefinitionAsync(string uri, Position position, CancellationToken cancellationToken) =>
        await Invoke(server => server.DefinitionAsync(At(uri, position), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<Location[]> ImplementationAsync(string uri, Position position, CancellationToken cancellationToken) =>
        await Invoke(server => server.ImplementationAsync(At(uri, position), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<DocumentHighlight[]> DocumentHighlightsAsync(string uri, Position position, CancellationToken cancellationToken) =>
        await Invoke(server => server.DocumentHighlightAsync(At(uri, position), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<FoldingRange[]> FoldingRangesAsync(string uri, CancellationToken cancellationToken) =>
        await Invoke(server => server.FoldingRangeAsync(new FoldingRangeParams(new TextDocumentIdentifier(uri)), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public Task<SemanticTokens> SemanticTokensAsync(string uri, Protocol.Range? range, CancellationToken cancellationToken) =>
        range is null
            ? InvokeRequired(Methods.SemanticTokensFull, server => server.SemanticTokensFullAsync(new SemanticTokensParams(new TextDocumentIdentifier(uri)), cancellationToken), cancellationToken)
            : InvokeRequired(Methods.SemanticTokensRange, server => server.SemanticTokensRangeAsync(new SemanticTokensRangeParams(new TextDocumentIdentifier(uri), range), cancellationToken), cancellationToken);

    public Task<DocumentOptions?> DocumentOptionsAsync(string uri, CancellationToken cancellationToken) =>
        Invoke(server => server.DocumentOptionsAsync(new DocumentOptionsParams(new TextDocumentIdentifier(uri)), cancellationToken), cancellationToken);

    /// <summary><c>codalus/generatedDocuments</c>: a project's source-generated files.</summary>
    public Task<GeneratedDocumentsResult> GeneratedDocumentsAsync(string project, CancellationToken cancellationToken) =>
        InvokeRequired(Methods.GeneratedDocuments, server => server.GeneratedDocumentsAsync(new GeneratedDocumentsParams(project), cancellationToken), cancellationToken);

    /// <summary><c>codalus/browse</c>: Class View's and the Object Browser's items, a level at a time.</summary>
    public Task<BrowseResult> BrowseAsync(BrowseParams parameters, CancellationToken cancellationToken) =>
        InvokeRequired(Methods.Browse, server => server.BrowseAsync(parameters, cancellationToken), cancellationToken);

    /// <summary><c>codalus/browse/describe</c>: an item's declaration, location and summary (null: not found).</summary>
    public Task<BrowseDescription?> DescribeAsync(string project, string id, CancellationToken cancellationToken) =>
        Invoke(server => server.BrowseDescribeAsync(new BrowseDescribeParams(project, id), cancellationToken), cancellationToken);

    public Task<SourceGeneratedText?> SourceGeneratedTextAsync(string uri, CancellationToken cancellationToken) =>
        Invoke(server => server.SourceGeneratedTextAsync(new SourceGeneratedTextParams(new TextDocumentIdentifier(uri)), cancellationToken), cancellationToken);

    public async Task<Location[]> ReferencesAsync(string uri, Position position, bool includeDeclaration, CancellationToken cancellationToken) =>
        await Invoke(server => server.ReferencesAsync(new ReferenceParams(new TextDocumentIdentifier(uri), position, new ReferenceContext(includeDeclaration)), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public Task<PrepareRenameResult?> PrepareRenameAsync(string uri, Position position, CancellationToken cancellationToken) =>
        Invoke(server => server.PrepareRenameAsync(At(uri, position), cancellationToken), cancellationToken);

    public Task<WorkspaceEdit?> RenameAsync(string uri, Position position, string newName, CancellationToken cancellationToken) =>
        Invoke(server => server.RenameAsync(new RenameParams(new TextDocumentIdentifier(uri), position, newName), cancellationToken), cancellationToken);

    public async Task<CodeAction[]> CodeActionsAsync(string uri, Protocol.Range range, Diagnostic[] diagnostics, CancellationToken cancellationToken) =>
        await Invoke(server => server.CodeActionAsync(new CodeActionParams(new TextDocumentIdentifier(uri), range, new CodeActionContext(diagnostics, null)), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public Task<CodeAction> ResolveCodeActionAsync(CodeAction action, CancellationToken cancellationToken) =>
        InvokeRequired(Methods.CodeActionResolve, server => server.CodeActionResolveAsync(action, cancellationToken), cancellationToken);

    public async Task<TextEdit[]> FormatAsync(string uri, Protocol.Range? range, FormattingOptions options, CancellationToken cancellationToken) =>
        (range is null
            ? await Invoke(server => server.FormattingAsync(new DocumentFormattingParams(new TextDocumentIdentifier(uri), options), cancellationToken), cancellationToken).ConfigureAwait(false)
            : await Invoke(server => server.RangeFormattingAsync(new DocumentRangeFormattingParams(new TextDocumentIdentifier(uri), range, options), cancellationToken), cancellationToken).ConfigureAwait(false))
        ?? [];

    public async Task<TextEdit[]> FormatOnTypeAsync(string uri, Position position, string ch, FormattingOptions options, CancellationToken cancellationToken) =>
        await Invoke(server => server.OnTypeFormattingAsync(new DocumentOnTypeFormattingParams(new TextDocumentIdentifier(uri), position, ch, options), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<SymbolInformation[]> WorkspaceSymbolsAsync(string query, CancellationToken cancellationToken) =>
        await Invoke(server => server.WorkspaceSymbolAsync(new WorkspaceSymbolParams(query), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    /// <summary>Code Search's index: the declarations of the given documents, or of the whole solution (ADR 0078).</summary>
    public async Task<SymbolIndexResult> SymbolIndexAsync(string[]? uris, CancellationToken cancellationToken) =>
        await Invoke(server => server.SymbolIndexAsync(new SymbolIndexParams(uris), cancellationToken), cancellationToken).ConfigureAwait(false) ?? new SymbolIndexResult([]);

    /// <summary>Types of the referenced assemblies matching a query, in <c>codalus-metadata:</c> documents.</summary>
    public async Task<SymbolInformation[]> ExternalSymbolsAsync(string query, int limit, CancellationToken cancellationToken) =>
        await Invoke(server => server.ExternalSymbolsAsync(new ExternalSymbolsParams(query, limit), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public Task<MetadataText?> MetadataTextAsync(string uri, CancellationToken cancellationToken) =>
        Invoke(server => server.MetadataTextAsync(new MetadataTextParams(new TextDocumentIdentifier(uri)), cancellationToken), cancellationToken);

    /// <summary>Test methods and classes in the given documents, from syntax (ADR 0010).</summary>
    public Task<TestCandidatesResult> TestCandidatesAsync(IReadOnlyList<string> uris, CancellationToken cancellationToken)
    {
        var parameters = new TestCandidatesParams([.. uris.Select(u => new TextDocumentIdentifier(u))]);
        return InvokeRequired(Methods.TestCandidates, server => server.TestCandidatesAsync(parameters, cancellationToken), cancellationToken);
    }

    /// <summary>The type around a position and its methods (Create Unit Tests), or null.</summary>
    public Task<TypeOutline?> TypeOutlineAsync(string uri, Position position, CancellationToken cancellationToken) =>
        Invoke(server => server.TypeOutlineAsync(new TypeOutlineParams(new TextDocumentIdentifier(uri), position), cancellationToken), cancellationToken);

    // ------------------------------------------------------------------ M12: structure, hierarchies, inline information

    public async Task<DocumentSymbol[]> DocumentSymbolsAsync(string uri, CancellationToken cancellationToken) =>
        await Invoke(server => server.DocumentSymbolAsync(new DocumentSymbolParams(new TextDocumentIdentifier(uri)), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<CallHierarchyItem[]> PrepareCallHierarchyAsync(string uri, Position position, CancellationToken cancellationToken) =>
        await Invoke(server => server.PrepareCallHierarchyAsync(At(uri, position), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<CallHierarchyIncomingCall[]> IncomingCallsAsync(CallHierarchyItem item, CancellationToken cancellationToken) =>
        await Invoke(server => server.CallHierarchyIncomingCallsAsync(new CallHierarchyCallsParams(item), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<CallHierarchyOutgoingCall[]> OutgoingCallsAsync(CallHierarchyItem item, CancellationToken cancellationToken) =>
        await Invoke(server => server.CallHierarchyOutgoingCallsAsync(new CallHierarchyCallsParams(item), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<TypeHierarchyItem[]> PrepareTypeHierarchyAsync(string uri, Position position, CancellationToken cancellationToken) =>
        await Invoke(server => server.PrepareTypeHierarchyAsync(At(uri, position), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<TypeHierarchyItem[]> SupertypesAsync(TypeHierarchyItem item, CancellationToken cancellationToken) =>
        await Invoke(server => server.TypeHierarchySupertypesAsync(new TypeHierarchyParams(item), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<TypeHierarchyItem[]> SubtypesAsync(TypeHierarchyItem item, CancellationToken cancellationToken) =>
        await Invoke(server => server.TypeHierarchySubtypesAsync(new TypeHierarchyParams(item), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    /// <summary>LSP 3.17's <c>textDocument/inlineValue</c> (M62): the values to draw after the lines of a stopped frame's method.</summary>
    public async Task<InlineValue[]> InlineValuesAsync(string uri, Protocol.Range range, InlineValueContext context, CancellationToken cancellationToken) =>
        await Invoke(server => server.InlineValueAsync(new InlineValueParams(new TextDocumentIdentifier(uri), range, context), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<InlayHint[]> InlayHintsAsync(string uri, Protocol.Range range, CancellationToken cancellationToken) =>
        await Invoke(server => server.InlayHintAsync(new InlayHintParams(new TextDocumentIdentifier(uri), range), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<CodeLens[]> CodeLensesAsync(string uri, CancellationToken cancellationToken) =>
        await Invoke(server => server.CodeLensAsync(new CodeLensParams(new TextDocumentIdentifier(uri)), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public Task<CodeLens> ResolveCodeLensAsync(CodeLens lens, CancellationToken cancellationToken) =>
        InvokeRequired(Methods.CodeLensResolve, server => server.CodeLensResolveAsync(lens, cancellationToken), cancellationToken);

    /// <summary>Find All References with read/write classification (<c>codalus/references</c>, our hosts only).</summary>
    public Task<ReferenceItemsResult?> ReferenceItemsAsync(string uri, Position position, CancellationToken cancellationToken) =>
        Invoke(server => server.ReferenceItemsAsync(At(uri, position), cancellationToken), cancellationToken);

    public async Task<Location[]> GoToBaseAsync(string uri, Position position, CancellationToken cancellationToken) =>
        await Invoke(server => server.GoToBaseAsync(At(uri, position), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<InheritanceMarginItem[]> InheritanceMarginAsync(string uri, Protocol.Range range, CancellationToken cancellationToken) =>
        await Invoke(server => server.InheritanceMarginAsync(new InheritanceMarginParams(new TextDocumentIdentifier(uri), range), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    public async Task<SelectionRange[]> SelectionRangesAsync(string uri, Position[] positions, CancellationToken cancellationToken) =>
        await Invoke(server => server.SelectionRangeAsync(new SelectionRangeParams(new TextDocumentIdentifier(uri), positions), cancellationToken), cancellationToken).ConfigureAwait(false) ?? [];

    /// <summary>The options a refactoring asks for before it runs (our C# host only), or null when it needs none.</summary>
    public Task<CodeActionOptions?> CodeActionOptionsAsync(CodeAction action, CancellationToken cancellationToken) =>
        Invoke(server => server.CodeActionOptionsAsync(new CodeActionOptionsParams(action), cancellationToken), cancellationToken);

    /// <summary>The syntax tree around a position and the semantics of the node there (the Syntax Visualizer).</summary>
    public Task<SyntaxTreeResult?> SyntaxTreeAsync(string uri, Position position, CancellationToken cancellationToken) =>
        Invoke(server => server.SyntaxTreeAsync(new SyntaxTreeParams(new TextDocumentIdentifier(uri), position), cancellationToken), cancellationToken);

    /// <summary>Code Metrics for the project of a document (by URI), or for every project (null).</summary>
    /// <summary>The ASP.NET Core endpoints of the solution, or of one project (M15a).</summary>
    public async Task<AspNetEndpointsResult?> AspNetEndpointsAsync(string? projectPath, CancellationToken cancellationToken) =>
        await Invoke(server => server.AspNetEndpointsAsync(new AspNetEndpointsParams(projectPath), cancellationToken), cancellationToken).ConfigureAwait(false);

    /// <summary><c>codalus/sql/context</c>: a SQL document's dialect and schema for the SQL language server (ADR 0038).</summary>
    public Task SqlContextAsync(SqlContextParams context, CancellationToken cancellationToken) =>
        Notify(server => server.SqlContext(context), cancellationToken);

    /// <summary><c>codalus/ef/contexts</c>: the DbContext types of every project, or of one (ADR 0036).</summary>
    public async Task<EfDiscoveredContextsResult?> EfContextsAsync(string? projectPath, CancellationToken cancellationToken) =>
        await Invoke(server => server.EfContextsAsync(new EfContextsParams(projectPath), cancellationToken), cancellationToken).ConfigureAwait(false);

    /// <summary>An <c>.axaml</c> file's logical tree, for the previewer's selection (M19a).</summary>
    public async Task<XamlLogicalTreeResult?> XamlLogicalTreeAsync(string uri, CancellationToken cancellationToken) =>
        await Invoke(server => server.XamlLogicalTreeAsync(new XamlLogicalTreeParams(new TextDocumentIdentifier(uri)), cancellationToken), cancellationToken).ConfigureAwait(false);

    /// <summary><c>codalus/winforms/read</c>: a form's designer model from its code or designer file, or why it opens as code (M41a, ADR 0073).</summary>
    public Task<WinFormsReadResult?> WinFormsReadAsync(string uri, CancellationToken cancellationToken) =>
        WinFormsReadAsync(new WinFormsReadParams(new TextDocumentIdentifier(uri)), cancellationToken);

    /// <summary><c>codalus/winforms/read</c> with the form's unsaved <c>.resx</c> files (M41b).</summary>
    public async Task<WinFormsReadResult?> WinFormsReadAsync(WinFormsReadParams parameters, CancellationToken cancellationToken) =>
        await Invoke(server => server.WinFormsReadAsync(parameters, cancellationToken), cancellationToken).ConfigureAwait(false);

    /// <summary><c>codalus/winforms/edit</c>: the designer's changes as minimal text edits (M41a, ADR 0073).</summary>
    public async Task<WinFormsEditResult?> WinFormsEditAsync(WinFormsEditParams parameters, CancellationToken cancellationToken) =>
        await Invoke(server => server.WinFormsEditAsync(parameters, cancellationToken), cancellationToken).ConfigureAwait(false);

    /// <summary><c>codalus/winforms/toolbox</c>: a project's own components and controls, and its packages', for the Toolbox (M41a, #454, ADR 0073).</summary>
    public Task<WinFormsToolboxResult?> WinFormsToolboxAsync(string project, CancellationToken cancellationToken) =>
        WinFormsToolboxAsync(project, [], cancellationToken);

    /// <summary><c>codalus/winforms/toolbox</c> with the assemblies chosen in Choose Toolbox Items (#460) the project doesn't reference.</summary>
    public async Task<WinFormsToolboxResult?> WinFormsToolboxAsync(string project, IReadOnlyList<string> assemblies, CancellationToken cancellationToken)
    {
        var parameters = new WinFormsToolboxParams(project) { Assemblies = [.. assemblies] };
        return await Invoke(server => server.WinFormsToolboxAsync(parameters, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// <c>codalus/hotReload/start</c> (M55): a Hot Reload session for a debugged program built from
    /// <paramref name="projects"/>; false when the host has none of them.
    /// </summary>
    public Task<bool> HotReloadStartAsync(string session, string[] projects, string[] capabilities, CancellationToken cancellationToken) =>
        Invoke(server => server.HotReloadStartAsync(new HotReloadStartParams(session, projects, capabilities), cancellationToken), cancellationToken);

    /// <summary><c>codalus/debug/compileExpression</c> (M58): a debugger expression compiled where a frame is stopped.</summary>
    public Task<CompileExpressionResult> CompileExpressionAsync(CompileExpressionParams parameters, CancellationToken cancellationToken) =>
        InvokeRequired(Methods.CompileExpression, server => server.CompileExpressionAsync(parameters, cancellationToken), cancellationToken);

    /// <summary><c>codalus/hotReload/update</c>: the edits since the session's start or last commit, as deltas or rude edits.</summary>
    public Task<HotReloadUpdateResult> HotReloadUpdateAsync(string session, CancellationToken cancellationToken, HotReloadActiveStatement[]? activeStatements = null) =>
        InvokeRequired(Methods.HotReloadUpdate, server => server.HotReloadUpdateAsync(new HotReloadSessionParams(session, activeStatements), cancellationToken), cancellationToken);

    /// <summary><c>codalus/hotReload/commit</c>: the debugger applied the last update.</summary>
    public Task<bool> HotReloadCommitAsync(string session, CancellationToken cancellationToken) =>
        Invoke(server => server.HotReloadCommitAsync(new HotReloadSessionParams(session), cancellationToken), cancellationToken);

    /// <summary><c>codalus/hotReload/discard</c>: the last update wasn't applied.</summary>
    public Task<bool> HotReloadDiscardAsync(string session, CancellationToken cancellationToken) =>
        Invoke(server => server.HotReloadDiscardAsync(new HotReloadSessionParams(session), cancellationToken), cancellationToken);

    /// <summary><c>codalus/hotReload/end</c>: the debugged program ended.</summary>
    public Task<bool> HotReloadEndAsync(string session, CancellationToken cancellationToken) =>
        Invoke(server => server.HotReloadEndAsync(new HotReloadSessionParams(session), cancellationToken), cancellationToken);

    public Task<CodeMetricsResult?> CodeMetricsAsync(string? uri, CancellationToken cancellationToken) =>
        Invoke(server => server.CodeMetricsAsync(new CodeMetricsParams(uri is null ? null : new TextDocumentIdentifier(uri)), cancellationToken), cancellationToken);

    /// <summary>Code Cleanup of a document (our C# host only): the edit, or null.</summary>
    /// <summary><c>codalus/pasteImports</c>: the usings pasted code needs (null: none, or not a C#/VB document).</summary>
    public Task<WorkspaceEdit?> PasteImportsAsync(string uri, Protocol.Range range, string[]? namespaces, CancellationToken cancellationToken) =>
        Invoke(server => server.PasteImportsAsync(new PasteImportsParams(new TextDocumentIdentifier(uri), range, namespaces), cancellationToken), cancellationToken);

    public Task<WorkspaceEdit?> CodeCleanupAsync(string uri, string[]? fixes, CancellationToken cancellationToken) =>
        Invoke(server => server.CodeCleanupAsync(new CodeCleanupParams(new TextDocumentIdentifier(uri), fixes, null, null), cancellationToken), cancellationToken);

    /// <summary>The documentation comment template after typing <c>///</c> (our C# host only), or null.</summary>
    public Task<DocCommentTemplate?> DocCommentTemplateAsync(string uri, Position position, CancellationToken cancellationToken) =>
        Invoke(server => server.DocCommentTemplateAsync(At(uri, position), cancellationToken), cancellationToken);

    public Task<SymbolDetails?> SymbolDetailsAsync(string uri, Position position, CancellationToken cancellationToken) =>
        Invoke(server => server.SymbolInfoAsync(At(uri, position), cancellationToken), cancellationToken);

    private static TextDocumentPositionParams At(string uri, Position position) => new(new TextDocumentIdentifier(uri), position);

    private async Task<TResult> Invoke<TResult>(Func<ILanguageServerRpc, Task<TResult>> operation, CancellationToken cancellationToken)
    {
        var connection = _process.Connection;
        var server = connection.Attach<ILanguageServerRpc>();
        try
        {
            return await connection.SendAsync(() => operation(server), cancellationToken).ConfigureAwait(false);
        }
        catch (Nerdbank.Json.JsonSerializationException ex)
        {
            throw new JsonException("The language server returned a result that Codalus IDE couldn't read.", ex);
        }
    }

    private async Task<TResult> InvokeRequired<TResult>(string method, Func<ILanguageServerRpc, Task<TResult>> operation, CancellationToken cancellationToken)
        where TResult : class =>
        await Invoke(operation, cancellationToken).ConfigureAwait(false)
        ?? throw new JsonException($"The language server returned no result for {method}.");

    /// <summary>Runs a server's command (<c>workspace/executeCommand</c>, a code action's); its edits come back through <see cref="ApplyEditHandler"/>.</summary>
    public async Task ExecuteCommandAsync(Command command, CancellationToken cancellationToken)
    {
        var connection = _process.Connection;
        var commands = connection.Attach<ILanguageServerCommandsRpc>();
        await connection.SendAsync(() => commands.ExecuteCommandAsync(new ExecuteCommandParams(command.CommandId, command.Arguments), cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// A document's diagnostics from a server with pull diagnostics (<c>textDocument/diagnostic</c>, LSP 3.17); null when
    /// the server reports them unchanged.
    /// </summary>
    public async Task<Diagnostic[]?> PullDiagnosticsAsync(string uri, CancellationToken cancellationToken)
    {
        var json = ProtocolJsonContext.Default;
        var connection = _process.Connection;
        var commands = connection.Attach<ILanguageServerCommandsRpc>();
        var report = await connection.SendAsync(() => commands.PullDiagnosticsAsync(new FoldingRangeParams(new TextDocumentIdentifier(uri)), cancellationToken), cancellationToken).ConfigureAwait(false) ?? default;
        if (report.ValueKind != JsonValueKind.Object || !report.TryGetProperty("kind", out var kind) || kind.GetString() != "full"
            || !report.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        // The items are publishDiagnostics' diagnostics: normalized the same way.
        using var wrapped = JsonDocument.Parse($$"""{"uri":{{JsonSerializer.Serialize(uri, json.String)}},"diagnostics":{{items.GetRawText()}}}""");
        return LspNormalizer.PublishDiagnostics(wrapped.RootElement).Deserialize(json.PublishDiagnosticsParams)?.Diagnostics;
    }

    public ValueTask DisposeAsync() => _process.DisposeAsync();
}
