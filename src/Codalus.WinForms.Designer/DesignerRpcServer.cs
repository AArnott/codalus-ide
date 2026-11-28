using Codalus.Workbench.WinForms;

namespace Codalus.WinForms.Designer;

/// <summary>Dispatches designer operations onto the host window's UI thread.</summary>
internal sealed class DesignerRpcServer(HostWindow window, DesignerSession session) : IWinFormsDesignerRpc
{
    public Task<DesignerRenderResult> LoadAsync(DesignerLoadParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.Load, () => session.Load(parameters));

    public Task<DesignerRenderResult> RenderAsync(CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.Render, session.Render);

    public Task<DesignerChangeResult> CreateAsync(DesignerCreateParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.Create, () => session.Create(parameters));

    public Task<DesignerChangeResult> SetPropertiesAsync(DesignerSetPropertiesParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.SetProperties, () => session.SetProperties(parameters));

    public Task<DesignerChangeResult> SetParentAsync(DesignerSetParentParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.SetParent, () => session.SetParent(parameters));

    public Task<DesignerChangeResult> DeleteAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.Delete, () => session.Delete(parameters));

    public Task<DesignerPropertiesResult> PropertiesAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.Properties, () => session.Properties(parameters));

    public Task<DesignerEventsResult> EventsAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.Events, () => session.Events(parameters));

    public async Task SelectAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken)
    {
        await window.Run(WinFormsDesignerMethods.Select, () =>
        {
            session.Select(parameters);
            return true;
        }).ConfigureAwait(false);
    }

    public Task<DesignerChangeResult> SetChildIndexAsync(DesignerChildIndexParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.SetChildIndex, () => session.SetChildIndex(parameters));

    public Task<DesignerCollectionResult> CollectionAsync(DesignerCollectionParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.Collection, () => session.Collection(parameters));

    public Task<DesignerChangeResult> SetCollectionAsync(DesignerSetCollectionParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.SetCollection, () => session.SetCollection(parameters));

    public Task<DesignerActionsResult> ActionsAsync(DesignerComponentsParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.Actions, () => session.Actions(parameters));

    public Task<DesignerChangeResult> InvokeActionAsync(DesignerInvokeActionParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.InvokeAction, () => session.InvokeAction(parameters));

    public Task<DesignerChangeResult> ClickAsync(DesignerClickParams parameters, CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.Click, () => session.Click(parameters));

    public Task<DesignerStatus> ReadyAsync(CancellationToken cancellationToken) =>
        window.Run(WinFormsDesignerMethods.Ready, () =>
        {
            var status = new DesignerStatus(window.Describe()) { ProtocolVersion = WinFormsDesignerMethods.ProtocolVersion };
            Console.Error.WriteLine($"[designer] Ready: {status.State}");
            return status;
        });

    public Task<DesignerStatus> StatusAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new DesignerStatus(window.Describe()) { DialogOpen = window.DialogOpen, SinceDialog = window.SinceDialog?.TotalSeconds });

    public Task ShutdownAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public void ExitNotification() => window.BeginInvoke(Application.ExitThread);
}
