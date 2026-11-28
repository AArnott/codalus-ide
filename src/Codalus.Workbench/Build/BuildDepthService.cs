using Codalus.Projects.Protocol;
using Codalus.Workbench.Projects;

namespace Codalus.Workbench.Build;

/// <summary>
/// Build depth on the build host (ADR 0034): the fast up-to-date check on its own, the last build's timings, a project's
/// pre-build and post-build events, and binary logs (opened, browsed a level at a time, searched).
/// </summary>
public sealed class BuildDepthService(SolutionService solutions)
{

    public Task<UpToDateResult> CheckUpToDateAsync(string? project, CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().BuildDepthUpToDateAsync(new UpToDateParams(project), rpcCancellationToken), cancellationToken, TimeSpan.FromMinutes(5));

    public Task<BuildTimingsResult> GetTimingsAsync(CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().BuildDepthTimingsAsync(new EmptyParams(), rpcCancellationToken), cancellationToken);

    public Task<BuildEventsResult> GetBuildEventsAsync(string project, CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().BuildDepthGetBuildEventsAsync(new BuildEventsParams(project), rpcCancellationToken), cancellationToken);

    /// <summary>Writes the events (null keeps one, an empty command removes it) and returns them as the project now has them.</summary>
    public Task<BuildEventsResult> SetBuildEventsAsync(string project, string? preBuild, string? postBuild, string? runPostBuildEvent, CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().BuildDepthSetBuildEventsAsync(new SetBuildEventsParams(project, preBuild, postBuild, runPostBuildEvent), rpcCancellationToken), cancellationToken);

    public Task<BinaryLogInfo> OpenBinaryLogAsync(string path, CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().BuildDepthOpenBinaryLogAsync(new OpenBinaryLogParams(path), rpcCancellationToken), cancellationToken, TimeSpan.FromMinutes(5));

    public async Task<IReadOnlyList<BinaryLogNode>> GetChildrenAsync(string log, int node, CancellationToken cancellationToken) =>
        (await solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().BuildDepthBinaryLogChildrenAsync(new BinaryLogChildrenParams(log, node), rpcCancellationToken), cancellationToken).ConfigureAwait(false)).Children;

    public Task<SearchBinaryLogResult> SearchAsync(string log, string query, CancellationToken cancellationToken, int maxResults = 500) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().BuildDepthSearchBinaryLogAsync(new SearchBinaryLogParams(log, query, maxResults), rpcCancellationToken), cancellationToken);

    public Task CloseBinaryLogAsync(string log, CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().BuildDepthCloseBinaryLogAsync(new CloseBinaryLogParams(log), rpcCancellationToken), cancellationToken);
}
