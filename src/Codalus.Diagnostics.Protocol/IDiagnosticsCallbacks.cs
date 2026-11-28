using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Diagnostics.Protocol;

/// <summary>Typed RPC contract for the DiagnosticsCallbacks endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IDiagnosticsCallbacks
{
    void CountersUpdate(CountersUpdate p);

    void RuntimeEvents(RuntimeEventsUpdate p);

    void SessionEnded(SessionEndedParams p);

}
