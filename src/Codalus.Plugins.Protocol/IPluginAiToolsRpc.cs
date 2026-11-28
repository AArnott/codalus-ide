using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginAiToolsRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginAiToolsRpc
{
    Task<AiToolResultDto> AiToolInvokeAsync(AiToolInvokeParams p, CancellationToken cancellationToken = default);

}
