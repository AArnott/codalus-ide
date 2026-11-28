using System.Collections.Concurrent;
using System.Text.Json;
using Codalus.Data.Protocol;
using Codalus.LanguageServices.Protocol;
using Codalus.Markup.Host;
using Codalus.Rpc;

namespace Codalus.Data.Host.Sql;

/// <summary>
/// The SQL language server (ADR 0038), <c>codalus-datahost --lsp</c>: completion and hover from the schema the shell
/// sends (<c>codalus/sql/context</c>), T-SQL diagnostics and formatting through ScriptDom.
/// </summary>
internal sealed class SqlLanguageServer : IMarkupLanguageServerRpc, ISqlLanguageServerRpc
{
    private static readonly TimeSpan s_debounce = TimeSpan.FromMilliseconds(300);

    private readonly JsonRpcConnection _connection;
    private readonly TextDocuments _documents = new();
    private readonly ConcurrentDictionary<string, SqlContextParams> _contexts = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _pending = new(StringComparer.Ordinal);
    private readonly TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public SqlLanguageServer(JsonRpcConnection connection) => _connection = connection;

    public Task ExitRequested => _exit.Task;

    public void Register()
    {
        _connection.AddRpcTarget<IMarkupLanguageServerRpc>(this);
        _connection.AddRpcTarget<ISqlLanguageServerRpc>(this);
    }

    Task<InitializeResult> ILanguageServerLifecycleRpc.InitializeAsync(InitializeParams parameters, CancellationToken cancellationToken) =>
        Task.FromResult(new InitializeResult(
            new ServerCapabilities
            {
                TextDocumentSync = TextDocumentSyncKind.Incremental,
                CompletionProvider = new CompletionOptions(["."], null, false),
                HoverProvider = true,
                DocumentFormattingProvider = true,
            },
            new ServerInfo("codalus-datahost (SQL)", typeof(SqlLanguageServer).Assembly.GetName().Version?.ToString(3))));

    void ILanguageServerLifecycleRpc.Initialized(EmptyObject parameters)
    {
    }

    Task<JsonElement?> ILanguageServerLifecycleRpc.ShutdownAsync(CancellationToken cancellationToken) => Task.FromResult<JsonElement?>(null);

    void ILanguageServerLifecycleRpc.ExitNotification() => _exit.TrySetResult();

    void ILanguageServerLifecycleRpc.DidChangeConfiguration(DidChangeConfigurationParams parameters)
    {
    }

    void ILanguageServerLifecycleRpc.DidOpen(DidOpenTextDocumentParams parameters) =>
        Schedule(_documents.Open(parameters.TextDocument), TimeSpan.Zero);

    void ILanguageServerLifecycleRpc.DidChange(DidChangeTextDocumentParams parameters)
    {
        if (_documents.Change(parameters.TextDocument.Uri, parameters.TextDocument.Version, parameters.ContentChanges) is { } document)
        {
            Schedule(document, s_debounce);
        }
    }

    void ILanguageServerLifecycleRpc.DidClose(DidCloseTextDocumentParams parameters)
    {
        _documents.Close(parameters.TextDocument.Uri);
        _contexts.TryRemove(parameters.TextDocument.Uri, out _);
        _ = Publish(parameters.TextDocument.Uri, null, []);
    }

    void ILanguageServerLifecycleRpc.DidSave(DidSaveTextDocumentParams parameters)
    {
    }

    void ISqlLanguageServerRpc.SqlContext(SqlContextParams parameters)
    {
        _contexts[parameters.Uri] = parameters;
        if (_documents.Get(parameters.Uri) is { } document)
        {
            Schedule(document, TimeSpan.Zero);
        }
    }

    Task<CompletionList> IMarkupLanguageServerRpc.CompletionAsync(CompletionParams parameters, CancellationToken cancellationToken) =>
        Task.FromResult(_documents.Get(parameters.TextDocument.Uri) is { } document
            ? SqlCompletion.Complete(document.Text, document.OffsetAt(parameters.Position), _contexts.GetValueOrDefault(document.Uri))
            : new CompletionList(false, []));

    Task<Hover?> IMarkupLanguageServerRpc.HoverAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken) =>
        Task.FromResult(_documents.Get(parameters.TextDocument.Uri) is { } document
            ? SqlCompletion.Hover(document.Text, document.OffsetAt(parameters.Position), _contexts.GetValueOrDefault(document.Uri))
            : null);

    Task<TextEdit[]> ISqlLanguageServerRpc.FormattingAsync(DocumentFormattingParams parameters, CancellationToken cancellationToken)
    {
        if (_documents.Get(parameters.TextDocument.Uri) is not { } document || Dialect(document.Uri) != "sqlserver"
            || TSql.Format(document.Text, parameters.Options.TabSize) is not { } formatted || formatted == document.Text)
        {
            return Task.FromResult<TextEdit[]>([]);
        }

        return Task.FromResult<TextEdit[]>([new TextEdit(document.RangeOf(0, document.Text.Length), formatted)]);
    }

    /// <summary>The document's dialect: its connection's, else T-SQL (a <c>.sqlproj</c>'s scripts and plain .sql files).</summary>
    private string Dialect(string uri) => _contexts.TryGetValue(uri, out var context) ? context.Dialect : "sqlserver";

    private void Schedule(TextDocument document, TimeSpan delay)
    {
        var cancellation = new CancellationTokenSource();
        if (_pending.TryGetValue(document.Uri, out var previous))
        {
            previous.Cancel();
        }

        _pending[document.Uri] = cancellation;
        _ = Task.Run(async () =>
        {
            try
            {
                if (delay > TimeSpan.Zero)
                {
                    await Task.Delay(delay, cancellation.Token).ConfigureAwait(false);
                }

                var version = document.Version;
                var diagnostics = Dialect(document.Uri) == "sqlserver" ? TSql.Diagnostics(document.Text) : [];
                if (!cancellation.IsCancellationRequested)
                {
                    await Publish(document.Uri, version, diagnostics).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                _ = _connection.SendAsync(() => _connection.Attach<ILanguageClientRpc>().LogMessage(
                    new LogMessageParams(MessageType.Log, $"{document.Uri}: {e.Message}")), CancellationToken.None);
            }
        }, CancellationToken.None);
    }

    private Task Publish(string uri, int? version, Diagnostic[] diagnostics) =>
        _connection.SendAsync(() => _connection.Attach<ILanguageClientRpc>().PublishDiagnostics(
            new PublishDiagnosticsParams(uri, version, diagnostics)), CancellationToken.None);
}
