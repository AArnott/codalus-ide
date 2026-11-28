using Codalus.Workbench.WinForms;
using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Workbench.Tests;

/// <summary>The generated subset used by the in-process designer test host.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IFakeDesignerRpc
{
    [MethodShape(Name = WinFormsDesignerMethods.Ready)]
    Task<DesignerStatus> ReadyAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Status)]
    Task<DesignerStatus> StatusAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Load)]
    Task<DesignerRenderResult> LoadAsync(DesignerLoadParams load, CancellationToken cancellationToken = default);

    [MethodShape(Name = "shutdown")]
    Task ShutdownAsync(CancellationToken cancellationToken = default);
}
