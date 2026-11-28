using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Diagnostics.Protocol;

/// <summary>Typed RPC contract for the DiagnosticsRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IDiagnosticsRpc
{
    Task<DiagnosticsInitializeResult> InitializeAsync(DiagnosticsInitializeParams p, CancellationToken cancellationToken = default);

    Task<ProcessesResult> ProcessesAsync(DiagnosticsEmpty p, CancellationToken cancellationToken = default);

    Task<DiagnosticsEmpty> ResumeAsync(ProcessIdParams p, CancellationToken cancellationToken = default);

    Task<SessionStartResult> CountersStartAsync(CountersStartParams p, CancellationToken cancellationToken = default);

    Task<DiagnosticsEmpty> CountersStopAsync(SessionParams p, CancellationToken cancellationToken = default);

    Task<SessionStartResult> TraceStartAsync(TraceStartParams p, CancellationToken cancellationToken = default);

    Task<TraceStopResult> TraceStopAsync(SessionParams p, CancellationToken cancellationToken = default);

    Task<TraceSummary> TraceOpenAsync(TraceOpenParams p, CancellationToken cancellationToken = default);

    Task<DiagnosticsEmpty> TraceCloseAsync(TraceIdParams p, CancellationToken cancellationToken = default);

    Task<CpuTreeResult> CpuTreeAsync(CpuTreeParams p, CancellationToken cancellationToken = default);

    Task<CpuTreeResult> CpuCallersAsync(CpuCallersParams p, CancellationToken cancellationToken = default);

    Task<CpuFunctionsResult> CpuFunctionsAsync(CpuFunctionsParams p, CancellationToken cancellationToken = default);

    Task<CpuCallerCalleeResult> CpuCallerCalleeAsync(CpuCallerCalleeParams p, CancellationToken cancellationToken = default);

    Task<CpuFlameResult> CpuFlameAsync(CpuFlameParams p, CancellationToken cancellationToken = default);

    Task<CpuTimelineResult> CpuTimelineAsync(CpuTimelineParams p, CancellationToken cancellationToken = default);

    Task<CpuCompareResult> CpuCompareAsync(CpuCompareParams p, CancellationToken cancellationToken = default);

    Task<AsyncTasksResult> AsyncTasksAsync(AsyncTasksParams p, CancellationToken cancellationToken = default);

    Task<ThreadsResult> ThreadsAsync(ThreadsParams p, CancellationToken cancellationToken = default);

    Task<ExceptionsResult> ExceptionsAsync(ExceptionsParams p, CancellationToken cancellationToken = default);

    Task<ActivitiesResult> ActivitiesAsync(ActivitiesParams p, CancellationToken cancellationToken = default);

    Task<FileIoResult> FileIoAsync(TraceIdParams p, CancellationToken cancellationToken = default);

    Task<EventStatsResult> EventStatsAsync(TraceIdParams p, CancellationToken cancellationToken = default);

    Task<EventsResult> EventsAsync(EventsParams p, CancellationToken cancellationToken = default);

    Task<ExportResult> ExportAsync(ExportParams p, CancellationToken cancellationToken = default);

    Task<HeapSnapshotResult> HeapSnapshotAsync(HeapSnapshotParams p, CancellationToken cancellationToken = default);

    Task<HeapSummary> HeapOpenAsync(HeapOpenParams p, CancellationToken cancellationToken = default);

    Task<DiagnosticsEmpty> HeapCloseAsync(HeapIdParams p, CancellationToken cancellationToken = default);

    Task<HeapTypesResult> HeapTypesAsync(HeapTypesParams p, CancellationToken cancellationToken = default);

    Task<HeapRootsResult> HeapRootsAsync(HeapRootsParams p, CancellationToken cancellationToken = default);

    Task<CpuFilesResult> CpuFilesAsync(CpuFilesParams p, CancellationToken cancellationToken = default);

    Task<CpuLinesResult> CpuLinesAsync(CpuLinesParams p, CancellationToken cancellationToken = default);

    Task ShutdownAsync(CancellationToken cancellationToken = default);

    void ExitNotification();

}
