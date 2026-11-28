using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Workbench.WinForms;

/// <summary>The internal Windows Forms designer's typed RPC contract.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IWinFormsDesignerRpc
{
    Task<DesignerRenderResult> LoadAsync(DesignerLoadParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerRenderResult> RenderAsync(CancellationToken cancellationToken = default);

    Task<DesignerChangeResult> CreateAsync(DesignerCreateParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerChangeResult> SetPropertiesAsync(DesignerSetPropertiesParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerChangeResult> SetParentAsync(DesignerSetParentParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerChangeResult> DeleteAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerPropertiesResult> PropertiesAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerEventsResult> EventsAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken = default);

    Task SelectAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerChangeResult> SetChildIndexAsync(DesignerChildIndexParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerCollectionResult> CollectionAsync(DesignerCollectionParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerChangeResult> SetCollectionAsync(DesignerSetCollectionParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerActionsResult> ActionsAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerChangeResult> InvokeActionAsync(DesignerInvokeActionParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerChangeResult> ClickAsync(DesignerClickParams parameters, CancellationToken cancellationToken = default);

    Task<DesignerStatus> ReadyAsync(CancellationToken cancellationToken = default);

    Task<DesignerStatus> StatusAsync(CancellationToken cancellationToken = default);

    Task ShutdownAsync(CancellationToken cancellationToken = default);

    void ExitNotification();
}
