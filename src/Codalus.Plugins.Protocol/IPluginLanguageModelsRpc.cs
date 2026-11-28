using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginLanguageModelsRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginLanguageModelsRpc
{
    Task<LanguageModelsResult> LanguageModelModelsAsync(LanguageModelProviderIdParams p, CancellationToken cancellationToken = default);

    Task<LanguageModelStatusDto> LanguageModelStatusAsync(LanguageModelProviderIdParams p, CancellationToken cancellationToken = default);

    Task<LanguageModelStatusDto> LanguageModelConfigureAsync(LanguageModelProviderIdParams p, CancellationToken cancellationToken = default);

    Task<ChatResultDto> LanguageModelChatAsync(ChatParams p, CancellationToken cancellationToken = default);

}
