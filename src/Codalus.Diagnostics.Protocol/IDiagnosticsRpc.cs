using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Diagnostics.Protocol;

/// <summary>Typed RPC contract for the DiagnosticsRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IDiagnosticsRpc
{
    [MethodShape(Name = DiagnosticsMethods.Initialize)]
    Task<DiagnosticsInitializeResult> InitializeAsync(DiagnosticsInitializeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.Processes)]
    Task<ProcessesResult> ProcessesAsync(DiagnosticsEmpty p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.Resume)]
    Task<DiagnosticsEmpty> ResumeAsync(ProcessIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CountersStart)]
    Task<SessionStartResult> CountersStartAsync(CountersStartParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CountersStop)]
    Task<DiagnosticsEmpty> CountersStopAsync(SessionParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.TraceStart)]
    Task<SessionStartResult> TraceStartAsync(TraceStartParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.TraceStop)]
    Task<TraceStopResult> TraceStopAsync(SessionParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.TraceOpen)]
    Task<TraceSummary> TraceOpenAsync(TraceOpenParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.TraceClose)]
    Task<DiagnosticsEmpty> TraceCloseAsync(TraceIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CpuTree)]
    Task<CpuTreeResult> CpuTreeAsync(CpuTreeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CpuCallers)]
    Task<CpuTreeResult> CpuCallersAsync(CpuCallersParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CpuFunctions)]
    Task<CpuFunctionsResult> CpuFunctionsAsync(CpuFunctionsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CpuCallerCallee)]
    Task<CpuCallerCalleeResult> CpuCallerCalleeAsync(CpuCallerCalleeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CpuFlame)]
    Task<CpuFlameResult> CpuFlameAsync(CpuFlameParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CpuTimeline)]
    Task<CpuTimelineResult> CpuTimelineAsync(CpuTimelineParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CpuCompare)]
    Task<CpuCompareResult> CpuCompareAsync(CpuCompareParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.AsyncTasks)]
    Task<AsyncTasksResult> AsyncTasksAsync(AsyncTasksParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.Threads)]
    Task<ThreadsResult> ThreadsAsync(ThreadsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.Exceptions)]
    Task<ExceptionsResult> ExceptionsAsync(ExceptionsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.Activities)]
    Task<ActivitiesResult> ActivitiesAsync(ActivitiesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.FileIo)]
    Task<FileIoResult> FileIoAsync(TraceIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.EventStats)]
    Task<EventStatsResult> EventStatsAsync(TraceIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.Events)]
    Task<EventsResult> EventsAsync(EventsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.Export)]
    Task<ExportResult> ExportAsync(ExportParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.HeapSnapshot)]
    Task<HeapSnapshotResult> HeapSnapshotAsync(HeapSnapshotParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.HeapOpen)]
    Task<HeapSummary> HeapOpenAsync(HeapOpenParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.HeapClose)]
    Task<DiagnosticsEmpty> HeapCloseAsync(HeapIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.HeapTypes)]
    Task<HeapTypesResult> HeapTypesAsync(HeapTypesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.HeapRoots)]
    Task<HeapRootsResult> HeapRootsAsync(HeapRootsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CpuFiles)]
    Task<CpuFilesResult> CpuFilesAsync(CpuFilesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.CpuLines)]
    Task<CpuLinesResult> CpuLinesAsync(CpuLinesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.Shutdown)]
    Task ShutdownAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = DiagnosticsMethods.Exit)]
    void ExitNotification();

}
