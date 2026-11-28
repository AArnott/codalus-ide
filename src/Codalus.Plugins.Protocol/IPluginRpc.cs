using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginRpc
{
    Task<HostInitializeResult> InitializeAsync(HostInitializeParams p, CancellationToken cancellationToken = default);

    Task<LoadPluginsResult> LoadPluginsAsync(LoadPluginsParams p, CancellationToken cancellationToken = default);

    Task<ActivatePluginResult> ActivatePluginAsync(ActivatePluginParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> DeactivatePluginAsync(PluginIdParams p, CancellationToken cancellationToken = default);

    Task<ExecuteCommandResult> ExecuteCommandAsync(ExecuteCommandParams p, CancellationToken cancellationToken = default);

    Task<GetTreeChildrenResult> GetTreeChildrenAsync(GetTreeChildrenParams p, CancellationToken cancellationToken = default);

    void SettingsDidChange(SettingsDidChangeParams p);

    Task<EmptyResult> ScmAcceptAsync(ScmRequestParams p, CancellationToken cancellationToken = default);

    Task<ScmOriginalResult> ScmOriginalAsync(ScmRequestParams p, CancellationToken cancellationToken = default);

    Task<AuthSessionsResult> AuthGetSessionsAsync(AuthRequestParams p, CancellationToken cancellationToken = default);

    Task<AuthSessionResult> AuthCreateSessionAsync(AuthRequestParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> AuthRemoveSessionAsync(AuthRequestParams p, CancellationToken cancellationToken = default);

    Task<FsStatResult> FsStatAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    Task<FsReadDirectoryResult> FsReadDirectoryAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    Task<FsReadFileResult> FsReadFileAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> FsWriteFileAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> FsCreateDirectoryAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> FsDeleteAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> FsRenameAsync(FsRequestParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ViewEventAsync(ViewEventParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> CustomEditorOpenAsync(CustomEditorOpenParams p, CancellationToken cancellationToken = default);

    void CustomEditorClose(ViewIdParams p);

    void ProgressCancel(ProgressIdParams p);

    Task ShutdownAsync(CancellationToken cancellationToken = default);

    void ExitNotification();

}
