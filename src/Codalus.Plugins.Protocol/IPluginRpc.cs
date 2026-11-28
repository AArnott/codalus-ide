using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginRpc
{
    [MethodShape(Name = PluginMethods.Initialize)]
    Task<HostInitializeResult> InitializeAsync(HostInitializeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.LoadPlugins)]
    Task<LoadPluginsResult> LoadPluginsAsync(LoadPluginsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.ActivatePlugin)]
    Task<ActivatePluginResult> ActivatePluginAsync(ActivatePluginParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.DeactivatePlugin)]
    Task<EmptyResult> DeactivatePluginAsync(PluginIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.ExecuteCommand)]
    Task<ExecuteCommandResult> ExecuteCommandAsync(ExecuteCommandParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.GetTreeChildren)]
    Task<GetTreeChildrenResult> GetTreeChildrenAsync(GetTreeChildrenParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.SettingsDidChange)]
    void SettingsDidChange(SettingsDidChangeParams p);

    [MethodShape(Name = PluginMethods.ScmAccept)]
    Task<EmptyResult> ScmAcceptAsync(ScmRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.ScmOriginal)]
    Task<ScmOriginalResult> ScmOriginalAsync(ScmRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.AuthGetSessions)]
    Task<AuthSessionsResult> AuthGetSessionsAsync(AuthRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.AuthCreateSession)]
    Task<AuthSessionResult> AuthCreateSessionAsync(AuthRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.AuthRemoveSession)]
    Task<EmptyResult> AuthRemoveSessionAsync(AuthRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.FsStat)]
    Task<FsStatResult> FsStatAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.FsReadDirectory)]
    Task<FsReadDirectoryResult> FsReadDirectoryAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.FsReadFile)]
    Task<FsReadFileResult> FsReadFileAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.FsWriteFile)]
    Task<EmptyResult> FsWriteFileAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.FsCreateDirectory)]
    Task<EmptyResult> FsCreateDirectoryAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.FsDelete)]
    Task<EmptyResult> FsDeleteAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.FsRename)]
    Task<EmptyResult> FsRenameAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.ViewEvent)]
    Task<EmptyResult> ViewEventAsync(ViewEventParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.CustomEditorOpen)]
    Task<EmptyResult> CustomEditorOpenAsync(CustomEditorOpenParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.CustomEditorClose)]
    void CustomEditorClose(ViewIdParams p);

    [MethodShape(Name = PluginMethods.ProgressCancel)]
    void ProgressCancel(ProgressIdParams p);

    [MethodShape(Name = PluginMethods.Shutdown)]
    Task ShutdownAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.Exit)]
    void ExitNotification();

}
