using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginAiToolsRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginAiToolsRpc
{
    [MethodShape(Name = AiToolMethods.Invoke)]
    Task<AiToolResultDto> AiToolInvokeAsync(AiToolInvokeParams p, CancellationToken cancellationToken = default);

}
