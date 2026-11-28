using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.TextTemplating.Protocol;

/// <summary>Typed RPC contract for the TextTemplatingRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ITextTemplatingRpc
{
    Task<T4InitializeResult> InitializeAsync(T4InitializeParams p, CancellationToken cancellationToken = default);

    Task<T4TransformResult> TransformAsync(T4TransformParams p, CancellationToken cancellationToken = default);

    Task ShutdownAsync(CancellationToken cancellationToken = default);

    void ExitNotification();

}
