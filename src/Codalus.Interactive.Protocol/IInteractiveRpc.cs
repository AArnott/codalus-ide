using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;
using Codalus.LanguageServices.Protocol;

namespace Codalus.Interactive.Protocol;

/// <summary>Typed RPC contract for the InteractiveRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IInteractiveRpc
{
    [MethodShape(Name = InteractiveMethods.Reset)]
    Task<ResetResult> ResetAsync(ResetParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = InteractiveMethods.Execute)]
    Task<ExecuteResult> ExecuteAsync(ExecuteParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = InteractiveMethods.IsComplete)]
    Task<IsCompleteResult> IsCompleteAsync(CodeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = InteractiveMethods.Completion)]
    Task<ReplCompletionResult> CompletionAsync(CodePositionParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = InteractiveMethods.SignatureHelp)]
    Task<SignatureHelp?> SignatureHelpAsync(CodePositionParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = InteractiveMethods.Tokens)]
    Task<TokensResult> TokensAsync(CodeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = InteractiveMethods.Shutdown)]
    Task ShutdownAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = InteractiveMethods.Exit)]
    void ExitNotification();

}
