using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Diagnostics.Protocol;

/// <summary>Typed RPC contract for the DiagnosticsCallbacks endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IDiagnosticsCallbacks
{
    [MethodShape(Name = DiagnosticsMethods.CountersUpdate)]
    void CountersUpdate(CountersUpdate p);

    [MethodShape(Name = DiagnosticsMethods.RuntimeEvents)]
    void RuntimeEvents(RuntimeEventsUpdate p);

    [MethodShape(Name = DiagnosticsMethods.SessionEnded)]
    void SessionEnded(SessionEndedParams p);

}
