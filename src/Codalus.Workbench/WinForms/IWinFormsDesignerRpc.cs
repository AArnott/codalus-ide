using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Workbench.WinForms;

/// <summary>The internal Windows Forms designer's typed RPC contract.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IWinFormsDesignerRpc
{
    [MethodShape(Name = WinFormsDesignerMethods.Load)]
    Task<DesignerRenderResult> LoadAsync(DesignerLoadParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Render)]
    Task<DesignerRenderResult> RenderAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Create)]
    Task<DesignerChangeResult> CreateAsync(DesignerCreateParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.SetProperties)]
    Task<DesignerChangeResult> SetPropertiesAsync(DesignerSetPropertiesParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.SetParent)]
    Task<DesignerChangeResult> SetParentAsync(DesignerSetParentParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Delete)]
    Task<DesignerChangeResult> DeleteAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Properties)]
    Task<DesignerPropertiesResult> PropertiesAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Events)]
    Task<DesignerEventsResult> EventsAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Select)]
    Task SelectAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.SetChildIndex)]
    Task<DesignerChangeResult> SetChildIndexAsync(DesignerChildIndexParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Collection)]
    Task<DesignerCollectionResult> CollectionAsync(DesignerCollectionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.SetCollection)]
    Task<DesignerChangeResult> SetCollectionAsync(DesignerSetCollectionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Actions)]
    Task<DesignerActionsResult> ActionsAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.InvokeAction)]
    Task<DesignerChangeResult> InvokeActionAsync(DesignerInvokeActionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Click)]
    Task<DesignerChangeResult> ClickAsync(DesignerClickParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Ready)]
    Task<DesignerStatus> ReadyAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = WinFormsDesignerMethods.Status)]
    Task<DesignerStatus> StatusAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = "shutdown")]
    Task ShutdownAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = "exit")]
    void ExitNotification();
}
