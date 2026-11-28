using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Remote.Protocol;

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IRemoteServer
{
    [MethodShape(Name = RemoteMethods.Hello)]
    Task<HelloResult> HelloAsync(HelloParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.Spawn)]
    Task<SpawnResult> SpawnAsync(SpawnParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.Kill)]
    Task<EmptyResult> KillAsync(ChannelParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.PtyOpen)]
    Task<SpawnResult> PtyOpenAsync(PtyOpenParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.PtyResize)]
    Task<EmptyResult> PtyResizeAsync(PtyResizeParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.Stat)]
    Task<FileStat> StatAsync(PathParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.ReadFile)]
    Task<ReadFileResult> ReadFileAsync(PathParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.WriteFile)]
    Task<EmptyResult> WriteFileAsync(WriteFileParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.ReadDirectory)]
    Task<ReadDirectoryResult> ReadDirectoryAsync(PathParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.CreateDirectory)]
    Task<EmptyResult> CreateDirectoryAsync(PathParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.Delete)]
    Task<EmptyResult> DeleteAsync(DeleteParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.Rename)]
    Task<EmptyResult> RenameAsync(RenameParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.Watch)]
    Task<EmptyResult> WatchAsync(WatchParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.Unwatch)]
    Task<EmptyResult> UnwatchAsync(UnwatchParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.ListPorts)]
    Task<PortsResult> ListPortsAsync(EmptyResult parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.WatchPorts)]
    Task<EmptyResult> WatchPortsAsync(WatchPortsParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.OpenTunnel)]
    Task<EmptyResult> OpenTunnelAsync(TunnelParams parameters, CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.Shutdown)]
    Task ShutdownAsync(CancellationToken cancellationToken);

    [MethodShape(Name = RemoteMethods.Exit)]
    void ExitHost();
}

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IRemoteClient
{
    [MethodShape(Name = RemoteMethods.Stderr)]
    void Stderr(StderrParams parameters);

    [MethodShape(Name = RemoteMethods.Exited)]
    void Exited(ExitedParams parameters);

    [MethodShape(Name = RemoteMethods.Changed)]
    void Changed(FileChangesParams parameters);

    [MethodShape(Name = RemoteMethods.PortsChanged)]
    void PortsChanged(PortsResult parameters);

}
