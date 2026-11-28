using System.Text.Json.Serialization.Metadata;
using Codalus.Diagnostics.Protocol;
using Codalus.Rpc;

namespace Codalus.Workbench.Diagnostics;

/// <summary>
/// A CPU trace opened in the diagnostics host (ADR 0044, 0045): its summary, and its views asked for a page or a level
/// at a time. When the host has restarted since (or forgot the trace), the trace is opened again and the request retried.
/// </summary>
public sealed class CpuTrace : IAsyncDisposable
{
    private readonly DiagnosticsService _service;
    private readonly SemaphoreSlim _opening = new(1, 1);
    private string? _id;
    private int _generation = -1;

    internal CpuTrace(DiagnosticsService service, string path)
    {
        _service = service;
        Path = path;
    }

    public string Path { get; }

    public TraceSummary Summary { get; private set; } = null!;


    internal async Task OpenAsync(CancellationToken cancellationToken)
    {
        await _opening.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var generation = _service.Generation;
            Summary = await _service.InvokeAsync((rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().TraceOpenAsync(new TraceOpenParams(Path), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
            _id = Summary.Trace;
            _generation = Math.Max(generation, _service.Generation);
        }
        finally
        {
            _opening.Release();
        }
    }

    private async Task<TResult> RequestAsync<TResult>(Func<string, Codalus.Rpc.JsonRpcConnection, CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken)
    {
        if (_id is null || _generation != _service.Generation)
        {
            await OpenAsync(cancellationToken).ConfigureAwait(false);
        }

        try
        {
            return await _service.InvokeAsync((rpc, ct) => operation(_id!, rpc, ct), cancellationToken).ConfigureAwait(false);
        }
        catch (JsonRpcRemoteException ex) when (ex.Code == DiagnosticsErrorCodes.UnknownTrace)
        {
            await OpenAsync(cancellationToken).ConfigureAwait(false);
            return await _service.InvokeAsync((rpc, ct) => operation(_id!, rpc, ct), cancellationToken).ConfigureAwait(false);
        }
    }

    public Task<CpuTreeResult> TopDownAsync(CpuFilter filter, int node, int offset, int count, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().CpuTreeAsync(new CpuTreeParams(id, filter, node, offset, count), rpcCancellationToken), cancellationToken);

    public Task<CpuTreeResult> BottomUpAsync(CpuFilter filter, IReadOnlyList<int> path, int offset, int count, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().CpuCallersAsync(new CpuCallersParams(id, filter, path, offset, count), rpcCancellationToken), cancellationToken);

    public Task<CpuFunctionsResult> FunctionsAsync(CpuFilter filter, string? search, int offset, int count, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().CpuFunctionsAsync(new CpuFunctionsParams(id, filter, search, offset, count), rpcCancellationToken), cancellationToken);

    public Task<CpuCallerCalleeResult> CallerCalleeAsync(CpuFilter filter, int function, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().CpuCallerCalleeAsync(new CpuCallerCalleeParams(id, filter, function), rpcCancellationToken), cancellationToken);

    public Task<CpuFlameResult> FlameAsync(CpuFilter filter, int root, double minFraction, int maxFrames, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().CpuFlameAsync(new CpuFlameParams(id, filter, root, minFraction, maxFrames), rpcCancellationToken), cancellationToken);

    public Task<CpuTimelineResult> TimelineAsync(CpuFilter filter, int buckets, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().CpuTimelineAsync(new CpuTimelineParams(id, filter, buckets), rpcCancellationToken), cancellationToken);

    public Task<CpuFilesResult> FilesAsync(CpuFilter filter, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().CpuFilesAsync(new CpuFilesParams(id, filter), rpcCancellationToken), cancellationToken);

    public Task<CpuLinesResult> LinesAsync(CpuFilter filter, string file, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().CpuLinesAsync(new CpuLinesParams(id, filter, file), rpcCancellationToken), cancellationToken);

    /// <summary>The trace's functions against a baseline trace's (both open; comparing sessions).</summary>
    public async Task<CpuCompareResult> CompareAsync(CpuTrace baseline, CpuFilter filter, int count, CancellationToken cancellationToken)
    {
        if (baseline._id is null || baseline._generation != _service.Generation)
        {
            await baseline.OpenAsync(cancellationToken).ConfigureAwait(false);
        }

        return await RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().CpuCompareAsync(new CpuCompareParams(baseline._id!, id, filter, count), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
    }

    public Task<AsyncTasksResult> AsyncTasksAsync(CpuFilter filter, string? search, int offset, int count, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().AsyncTasksAsync(new AsyncTasksParams(id, filter, search, offset, count), rpcCancellationToken), cancellationToken);

    public Task<ThreadsResult> ThreadsAsync(int buckets, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().ThreadsAsync(new ThreadsParams(id, buckets), rpcCancellationToken), cancellationToken);

    public Task<ExceptionsResult> ExceptionsAsync(CpuFilter filter, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().ExceptionsAsync(new ExceptionsParams(id, filter), rpcCancellationToken), cancellationToken);

    public Task<ActivitiesResult> ActivitiesAsync(string kind, CpuFilter filter, bool byTime, int offset, int count, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().ActivitiesAsync(new ActivitiesParams(id, kind, filter, byTime, offset, count), rpcCancellationToken), cancellationToken);

    public Task<FileIoResult> FileIoAsync(CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().FileIoAsync(new TraceIdParams(id), rpcCancellationToken), cancellationToken);

    public Task<EventStatsResult> EventStatsAsync(CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().EventStatsAsync(new TraceIdParams(id), rpcCancellationToken), cancellationToken);

    public Task<EventsResult> EventsAsync(EventFilter filter, int offset, int count, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().EventsAsync(new EventsParams(id, filter, offset, count), rpcCancellationToken), cancellationToken);

    /// <summary>Writes the filter's profile as Speedscope or Chromium trace JSON (<see cref="ExportFormats"/>).</summary>
    public Task<ExportResult> ExportAsync(CpuFilter filter, string format, string outputPath, CancellationToken cancellationToken) =>
        RequestAsync((id, rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().ExportAsync(new ExportParams(id, filter, format, outputPath), rpcCancellationToken), cancellationToken);

    public async ValueTask DisposeAsync()
    {
        if (_id is { } id && _generation == _service.Generation)
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await _service.InvokeAsync((rpc, rpcCancellationToken) => rpc.Attach<IDiagnosticsRpc>().TraceCloseAsync(new TraceIdParams(id), rpcCancellationToken), timeout.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is JsonRpcRemoteException or JsonRpcConnectionLostException or OperationCanceledException or ObjectDisposedException or InvalidOperationException)
            {
            }
        }

        _id = null;
        _opening.Dispose();
    }
}
