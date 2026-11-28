using Nerdbank.JsonRpc;
using PolyType;
using Codalus.LanguageServices.Protocol;

namespace Codalus.Interactive.Protocol;

/// <summary>Typed RPC contract for the InteractiveRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IInteractiveRpc
{
    Task<ResetResult> ResetAsync(ResetParams p, CancellationToken cancellationToken = default);

    Task<ExecuteResult> ExecuteAsync(ExecuteParams p, CancellationToken cancellationToken = default);

    Task<IsCompleteResult> IsCompleteAsync(CodeParams p, CancellationToken cancellationToken = default);

    Task<ReplCompletionResult> CompletionAsync(CodePositionParams p, CancellationToken cancellationToken = default);

    Task<SignatureHelp?> SignatureHelpAsync(CodePositionParams p, CancellationToken cancellationToken = default);

    Task<TokensResult> TokensAsync(CodeParams p, CancellationToken cancellationToken = default);

    Task ShutdownAsync(CancellationToken cancellationToken = default);

    void ExitNotification();

}
