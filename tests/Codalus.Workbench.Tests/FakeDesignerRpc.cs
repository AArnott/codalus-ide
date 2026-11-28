using Codalus.Workbench.WinForms;
using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Workbench.Tests;

/// <summary>The generated subset used by the in-process designer test host.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IFakeDesignerRpc
{
    Task<DesignerStatus> ReadyAsync(CancellationToken cancellationToken = default);

    Task<DesignerStatus> StatusAsync(CancellationToken cancellationToken = default);

    Task<DesignerRenderResult> LoadAsync(DesignerLoadParams load, CancellationToken cancellationToken = default);

    Task ShutdownAsync(CancellationToken cancellationToken = default);
}
