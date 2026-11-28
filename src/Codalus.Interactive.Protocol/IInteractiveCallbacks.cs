using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;
using Codalus.LanguageServices.Protocol;

namespace Codalus.Interactive.Protocol;

/// <summary>Typed RPC contract for the InteractiveCallbacks endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IInteractiveCallbacks
{
    [MethodShape(Name = InteractiveMethods.Output)]
    void Output(OutputParams p);

}
