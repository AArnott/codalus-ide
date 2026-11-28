using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Remote.Protocol;

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IRemoteServer
{
    Task<HelloResult> HelloAsync(HelloParams parameters, CancellationToken cancellationToken);

    Task<SpawnResult> SpawnAsync(SpawnParams parameters, CancellationToken cancellationToken);

    Task<EmptyResult> KillAsync(ChannelParams parameters, CancellationToken cancellationToken);

    Task<SpawnResult> PtyOpenAsync(PtyOpenParams parameters, CancellationToken cancellationToken);

    Task<EmptyResult> PtyResizeAsync(PtyResizeParams parameters, CancellationToken cancellationToken);

    Task<FileStat> StatAsync(PathParams parameters, CancellationToken cancellationToken);

    Task<ReadFileResult> ReadFileAsync(PathParams parameters, CancellationToken cancellationToken);

    Task<EmptyResult> WriteFileAsync(WriteFileParams parameters, CancellationToken cancellationToken);

    Task<ReadDirectoryResult> ReadDirectoryAsync(PathParams parameters, CancellationToken cancellationToken);

    Task<EmptyResult> CreateDirectoryAsync(PathParams parameters, CancellationToken cancellationToken);

    Task<EmptyResult> DeleteAsync(DeleteParams parameters, CancellationToken cancellationToken);

    Task<EmptyResult> RenameAsync(RenameParams parameters, CancellationToken cancellationToken);

    Task<EmptyResult> WatchAsync(WatchParams parameters, CancellationToken cancellationToken);

    Task<EmptyResult> UnwatchAsync(UnwatchParams parameters, CancellationToken cancellationToken);

    Task<PortsResult> ListPortsAsync(EmptyResult parameters, CancellationToken cancellationToken);

    Task<EmptyResult> WatchPortsAsync(WatchPortsParams parameters, CancellationToken cancellationToken);

    Task<EmptyResult> OpenTunnelAsync(TunnelParams parameters, CancellationToken cancellationToken);

    Task ShutdownAsync(CancellationToken cancellationToken);

    void ExitNotification();
}

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IRemoteClient
{
    void Stderr(StderrParams parameters);

    void Exited(ExitedParams parameters);

    void Changed(FileChangesParams parameters);

    void PortsChanged(PortsResult parameters);

}
