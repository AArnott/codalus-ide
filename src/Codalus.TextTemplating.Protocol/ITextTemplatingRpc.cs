using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.TextTemplating.Protocol;

/// <summary>Typed RPC contract for the TextTemplatingRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ITextTemplatingRpc
{
    [MethodShape(Name = TextTemplatingMethods.Initialize)]
    Task<T4InitializeResult> InitializeAsync(T4InitializeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = TextTemplatingMethods.Transform)]
    Task<T4TransformResult> TransformAsync(T4TransformParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = TextTemplatingMethods.Shutdown)]
    Task ShutdownAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = TextTemplatingMethods.Exit)]
    void ExitNotification();

}
