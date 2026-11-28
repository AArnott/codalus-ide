using System.Runtime.InteropServices;
using System.Text.Json;
using Codalus.Interactive.Protocol;
using Codalus.LanguageServices.Protocol;
using Codalus.Rpc;

namespace Codalus.Interactive.Host;

/// <summary>
/// The REPL host's request handlers (docs/interactive-protocol.md). Submissions run one at a time; editor requests
/// (completion, tokens) run alongside them on the last completed state.
/// </summary>
internal sealed class ReplServer : IAsyncDisposable, IInteractiveRpc
{
    private readonly JsonRpcConnection _connection;
    private readonly TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly SemaphoreSlim _executing = new(1, 1);
    private readonly SemaphoreSlim _send = new(1, 1);
    private ReplSession? _session;
    private int _submission;

    public ReplServer(JsonRpcConnection connection)
    {
        _connection = connection;
        Out = new ReplOutput(connection, _send, () => Volatile.Read(ref _submission), isError: false);
        Error = new ReplOutput(connection, _send, () => Volatile.Read(ref _submission), isError: true);
    }

    public ReplOutput Out { get; }

    public ReplOutput Error { get; }

    public Task ExitRequested => _exit.Task;

    public void Register()
    {
        _connection.AddRpcTarget<IInteractiveRpc>(this);
    }

    private async Task<ResetResult> ResetAsync(ResetParams parameters, CancellationToken cancellationToken)
    {
        if (parameters.ProtocolVersion != InteractiveMethods.ProtocolVersion)
        {
            throw new JsonRpcHandlerException(JsonRpcConnection.InvalidParams, $"Unsupported interactive protocol {parameters.ProtocolVersion}; expected {InteractiveMethods.ProtocolVersion}.");
        }

        await _executing.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Volatile.Write(ref _submission, 0);
            var (session, errors) = await ReplSession.CreateAsync(parameters, Message, cancellationToken).ConfigureAwait(false);
            _session = session;
            await FlushAsync().ConfigureAwait(false);
            return new ResetResult(RuntimeInformation.FrameworkDescription, errors);
        }
        finally
        {
            _executing.Release();
        }
    }

    private async Task<ExecuteResult> ExecuteAsync(ExecuteParams parameters, CancellationToken cancellationToken)
    {
        await _executing.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _session ??= (await ReplSession.CreateAsync(new ResetParams(Environment.CurrentDirectory, [], [], []), Message, cancellationToken).ConfigureAwait(false)).Session;
            Volatile.Write(ref _submission, parameters.Submission);

            // Scripts run on a thread-pool thread so a synchronous one doesn't hold the connection's dispatcher.
            ExecuteResult result;
            try
            {
                result = await Task.Run(() => _session.ExecuteAsync(parameters.Code, cancellationToken), cancellationToken).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OperationCanceledException and not OutOfMemoryException)
            {
                // A failure of the host itself (not of the script, which RunAsync catches): report it, keep the state.
                result = new ExecuteResult(false, null, e.ToString(), [], 0);
            }

            await FlushAsync().ConfigureAwait(false);
            return result;
        }
        finally
        {
            _executing.Release();
        }
    }

    private async Task<ReplSession> SessionAsync(CancellationToken cancellationToken)
    {
        if (_session is { } session)
        {
            return session;
        }

        await _executing.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return _session ??= (await ReplSession.CreateAsync(new ResetParams(Environment.CurrentDirectory, [], [], []), Message, cancellationToken).ConfigureAwait(false)).Session;
        }
        finally
        {
            _executing.Release();
        }
    }

    private void Message(string text) => Out.WriteLine(text);

    private async Task FlushAsync()
    {
        await Out.FlushAsync().ConfigureAwait(false);
        await Error.FlushAsync().ConfigureAwait(false);
    }

    public ValueTask DisposeAsync()
    {
        Out.Dispose();
        Error.Dispose();
        _executing.Dispose();
        _send.Dispose();
        return ValueTask.CompletedTask;
    }

    Task<ResetResult> IInteractiveRpc.ResetAsync(ResetParams p, CancellationToken cancellationToken) => ResetAsync(p, cancellationToken);

    Task<ExecuteResult> IInteractiveRpc.ExecuteAsync(ExecuteParams p, CancellationToken cancellationToken) => ExecuteAsync(p, cancellationToken);

    Task<IsCompleteResult> IInteractiveRpc.IsCompleteAsync(CodeParams p, CancellationToken cancellationToken) => Task.FromResult(new IsCompleteResult(ReplLanguage.IsComplete(p.Code)));

    async Task<ReplCompletionResult> IInteractiveRpc.CompletionAsync(CodePositionParams p, CancellationToken cancellationToken) => ReplLanguage.Completion(await SessionAsync(cancellationToken).ConfigureAwait(false), p.Code, p.Position, cancellationToken);

    async Task<SignatureHelp?> IInteractiveRpc.SignatureHelpAsync(CodePositionParams p, CancellationToken cancellationToken) => ReplLanguage.SignatureHelp(await SessionAsync(cancellationToken).ConfigureAwait(false), p.Code, p.Position, cancellationToken);

    async Task<TokensResult> IInteractiveRpc.TokensAsync(CodeParams p, CancellationToken cancellationToken) => new TokensResult(ReplLanguage.Tokens(await SessionAsync(cancellationToken).ConfigureAwait(false), p.Code, cancellationToken));

    Task IInteractiveRpc.ShutdownAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    void IInteractiveRpc.ExitNotification() => _exit.TrySetResult();
}
