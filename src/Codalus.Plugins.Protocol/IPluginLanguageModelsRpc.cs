using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginLanguageModelsRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginLanguageModelsRpc
{
    [MethodShape(Name = LanguageModelMethods.Models)]
    Task<LanguageModelsResult> LanguageModelModelsAsync(LanguageModelProviderIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = LanguageModelMethods.Status)]
    Task<LanguageModelStatusDto> LanguageModelStatusAsync(LanguageModelProviderIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = LanguageModelMethods.Configure)]
    Task<LanguageModelStatusDto> LanguageModelConfigureAsync(LanguageModelProviderIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = LanguageModelMethods.Chat)]
    Task<ChatResultDto> LanguageModelChatAsync(ChatParams p, CancellationToken cancellationToken = default);

}
