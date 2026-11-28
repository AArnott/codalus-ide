using System.Collections.Concurrent;
using System.Text.Json;
using Codalus.Diagnostics.Host.Cpu;
using Codalus.Diagnostics.Host.Memory;
using Codalus.Diagnostics.Host.Sessions;
using Codalus.Diagnostics.Host.Trace;
using Codalus.Diagnostics.Protocol;
using Codalus.Rpc;

namespace Codalus.Diagnostics.Host;

/// <summary>
/// The diagnostics host's request handlers (ADR 0044, docs/diagnostics-protocol.md): live counter sessions, CPU trace
/// recordings, and opened traces with their views. Work runs on the thread pool, never on the RPC loop; long requests
/// (opening a large trace) are cancellable.
/// </summary>
internal sealed class DiagnosticsServer : IAsyncDisposable, IDiagnosticsRpc
{
    private readonly JsonRpcConnection _connection;
    private readonly TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ConcurrentDictionary<string, CounterSession> _counters = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, TraceRecording> _recordings = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, OpenedTrace> _traces = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, HeapGraph> _snapshots = new(StringComparer.Ordinal);
    private int _shellProcess = -1;

    public DiagnosticsServer(JsonRpcConnection connection) => _connection = connection;

    public Task ExitRequested => _exit.Task;


    public void Register()
    {
        _connection.AddRpcTarget<IDiagnosticsRpc>(this);
    }

    /// <summary>Runs a handler on the thread pool and maps argument errors to <see cref="DiagnosticsErrorCodes.TraceError"/>.</summary>
    private static async Task<T> Guard<T>(Func<Task<T>> action)
    {
        try
        {
            return await Task.Run(action).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or FormatException or NotSupportedException)
        {
            throw new JsonRpcHandlerException(DiagnosticsErrorCodes.TraceError, ex.Message);
        }
    }

    private Task<T> View<T>(string trace, CpuFilter filter, Func<CpuViews, T> view) => Guard(() => Task.FromResult(view(Trace(trace).Data.ViewsOf(filter.Profile))));

    private Task<T> Data<T>(string trace, Func<TraceData, T> view) => Guard(() => Task.FromResult(view(Trace(trace).Data)));

    private HeapGraph Snapshot(string id) =>
        _snapshots.TryGetValue(id, out var snapshot) ? snapshot : throw new JsonRpcHandlerException(DiagnosticsErrorCodes.UnknownTrace, "The snapshot isn't open. Open it again.");

    private async Task<HeapSummary> OpenSnapshotAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            throw new JsonRpcHandlerException(DiagnosticsErrorCodes.TraceError, $"{path} doesn't exist.");
        }

        HeapGraph graph;
        try
        {
            graph = await Task.Run(() => HeapGraph.Read(path, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not JsonRpcHandlerException)
        {
            throw new JsonRpcHandlerException(DiagnosticsErrorCodes.TraceError, $"{Path.GetFileName(path)} could not be read: {ex.Message}");
        }

        if (graph.ObjectCount == 0)
        {
            throw new JsonRpcHandlerException(DiagnosticsErrorCodes.TraceError, $"{Path.GetFileName(path)} has no heap snapshot.");
        }

        var id = Guid.NewGuid().ToString("N");
        _snapshots[id] = graph;
        return new HeapSummary(id, path, graph.ObjectCount, graph.Bytes, graph.TypeCount, graph.RootCount) { Integrity = graph.Integrity };
    }

    private OpenedTrace Trace(string id) =>
        _traces.TryGetValue(id, out var trace) ? trace : throw new JsonRpcHandlerException(DiagnosticsErrorCodes.UnknownTrace, "The trace isn't open. Open it again.");

    // ------------------------------------------------------------------ counters

    private async Task<SessionStartResult> StartCountersAsync(CountersStartParams parameters, CancellationToken cancellationToken)
    {
        await StopCountersAsync(parameters.Session, cancellationToken).ConfigureAwait(false);
        var session = new CounterSession(
            parameters,
            update => _connection.SendAsync(() => _connection.Attach<IDiagnosticsCallbacks>().CountersUpdate(update), CancellationToken.None),
            events => _connection.SendAsync(() => _connection.Attach<IDiagnosticsCallbacks>().RuntimeEvents(events), CancellationToken.None),
            async error =>
            {
                _counters.TryRemove(new KeyValuePair<string, CounterSession>(parameters.Session, null!));
                await NotifyEndedAsync(parameters.Session, error).ConfigureAwait(false);
            });
        var name = await session.StartAsync(cancellationToken).ConfigureAwait(false);
        _counters[parameters.Session] = session;
        return new SessionStartResult(name);
    }

    private async Task<DiagnosticsEmpty> StopCountersAsync(string id, CancellationToken cancellationToken)
    {
        if (_counters.TryRemove(id, out var session))
        {
            try
            {
                await session.StopAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                // A process held by a debugger answers later; the session is forgotten either way.
            }

            await session.DisposeAsync().ConfigureAwait(false);
        }

        return new DiagnosticsEmpty();
    }

    private async Task NotifyEndedAsync(string session, string? error)
    {
        try
        {
            await _connection.SendAsync(() => _connection.Attach<IDiagnosticsCallbacks>().SessionEnded(new SessionEndedParams(session, error)), CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or JsonRpcConnectionLostException)
        {
        }
    }

    // ------------------------------------------------------------------ traces

    private async Task<SessionStartResult> StartTraceAsync(TraceStartParams parameters, CancellationToken cancellationToken)
    {
        var recording = new TraceRecording(parameters);
        var name = await recording.StartAsync(cancellationToken).ConfigureAwait(false);
        _recordings[parameters.Session] = recording;
        _ = recording.Completion.ContinueWith(
            _ =>
            {
                // The process exited before Stop: say so (Stop still returns the file).
                if (_recordings.ContainsKey(parameters.Session))
                {
                    _ = NotifyEndedAsync(parameters.Session, null);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.None,
            TaskScheduler.Default);
        return new SessionStartResult(name);
    }

    private async Task<TraceStopResult> StopTraceAsync(string id, CancellationToken cancellationToken)
    {
        if (!_recordings.TryRemove(id, out var recording))
        {
            throw new JsonRpcHandlerException(DiagnosticsErrorCodes.UnknownSession, "No trace is being recorded in that session.");
        }

        try
        {
            return await recording.StopAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            await recording.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task<TraceSummary> OpenTraceAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            throw new JsonRpcHandlerException(DiagnosticsErrorCodes.TraceError, $"{path} doesn't exist.");
        }

        OpenedTrace trace;
        try
        {
            trace = await Task.Run(() => OpenedTrace.Open(path, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not JsonRpcHandlerException)
        {
            throw new JsonRpcHandlerException(DiagnosticsErrorCodes.TraceError, $"{Path.GetFileName(path)} could not be read: {ex.Message}");
        }

        var id = Guid.NewGuid().ToString("N");
        _traces[id] = trace;
        var data = trace.Data;
        var profile = data.Profile(ProfileKinds.Cpu);
        var managed = profile.Samples.Count(s => !s.External);
        return new TraceSummary(
            id,
            path,
            profile.ProcessName,
            profile.ProcessId,
            profile.Duration,
            managed,
            profile.Samples.Count - managed,
            profile.FunctionCount,
            data.ViewsOf(ProfileKinds.Cpu).Threads(),
            data.ProfileSummaries(),
            data.EventCount,
            data.Tasks.Count,
            data.Requests.Count,
            data.Commands.Count,
            data.Spans.Count,
            data.Pool.Count,
            data.Io is not null);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var session in _counters.Values)
        {
            await session.DisposeAsync().ConfigureAwait(false);
        }

        foreach (var recording in _recordings.Values)
        {
            await recording.DisposeAsync().ConfigureAwait(false);
        }

        foreach (var trace in _traces.Values)
        {
            trace.Dispose();
        }

        _counters.Clear();
        _recordings.Clear();
        _traces.Clear();
        _snapshots.Clear();
    }

    Task<DiagnosticsInitializeResult> IDiagnosticsRpc.InitializeAsync(DiagnosticsInitializeParams p, CancellationToken cancellationToken)
    {
        if (p.ProtocolVersion != DiagnosticsMethods.ProtocolVersion)
        {
            throw new JsonRpcHandlerException(JsonRpcConnection.InvalidParams, $"Unsupported diagnostics protocol {p.ProtocolVersion}; expected {DiagnosticsMethods.ProtocolVersion}.");
        }

        _shellProcess = p.ProcessId;
        return Task.FromResult(new DiagnosticsInitializeResult(
            "codalus-diaghost",
            typeof(DiagnosticsServer).Assembly.GetName().Version?.ToString(3) ?? "0.0.0",
            DiagnosticsMethods.ProtocolVersion));
    }

    Task<ProcessesResult> IDiagnosticsRpc.ProcessesAsync(DiagnosticsEmpty p, CancellationToken cancellationToken) => Task.Run(() => new ProcessesResult(DiagnosticsPort.Processes(_shellProcess)));

    Task<DiagnosticsEmpty> IDiagnosticsRpc.ResumeAsync(ProcessIdParams p, CancellationToken cancellationToken) => Guard(async () =>
        {
            await DiagnosticsPort.ResumeAsync(p.ProcessId, cancellationToken).ConfigureAwait(false);
            return new DiagnosticsEmpty();
        });

    Task<SessionStartResult> IDiagnosticsRpc.CountersStartAsync(CountersStartParams p, CancellationToken cancellationToken) => Guard(() => StartCountersAsync(p, cancellationToken));

    Task<DiagnosticsEmpty> IDiagnosticsRpc.CountersStopAsync(SessionParams p, CancellationToken cancellationToken) => Guard(() => StopCountersAsync(p.Session, cancellationToken));

    Task<SessionStartResult> IDiagnosticsRpc.TraceStartAsync(TraceStartParams p, CancellationToken cancellationToken) => Guard(() => StartTraceAsync(p, cancellationToken));

    Task<TraceStopResult> IDiagnosticsRpc.TraceStopAsync(SessionParams p, CancellationToken cancellationToken) => Guard(() => StopTraceAsync(p.Session, cancellationToken));

    Task<TraceSummary> IDiagnosticsRpc.TraceOpenAsync(TraceOpenParams p, CancellationToken cancellationToken) => Guard(() => OpenTraceAsync(p.Path, cancellationToken));

    Task<DiagnosticsEmpty> IDiagnosticsRpc.TraceCloseAsync(TraceIdParams p, CancellationToken cancellationToken) => Guard(() =>
        {
            if (_traces.TryRemove(p.Trace, out var trace))
            {
                trace.Dispose();
            }

            return Task.FromResult(new DiagnosticsEmpty());
        });

    Task<CpuTreeResult> IDiagnosticsRpc.CpuTreeAsync(CpuTreeParams p, CancellationToken cancellationToken) => View(p.Trace, p.Filter, v => v.TopDown(p.Filter, p.Node, p.Offset, p.Count));

    Task<CpuTreeResult> IDiagnosticsRpc.CpuCallersAsync(CpuCallersParams p, CancellationToken cancellationToken) => View(p.Trace, p.Filter, v => v.BottomUp(p.Filter, p.Path, p.Offset, p.Count));

    Task<CpuFunctionsResult> IDiagnosticsRpc.CpuFunctionsAsync(CpuFunctionsParams p, CancellationToken cancellationToken) => View(p.Trace, p.Filter, v => v.Functions(p.Filter, p.Search, p.Offset, p.Count));

    Task<CpuCallerCalleeResult> IDiagnosticsRpc.CpuCallerCalleeAsync(CpuCallerCalleeParams p, CancellationToken cancellationToken) => View(p.Trace, p.Filter, v => v.CallerCallee(p.Filter, p.Function));

    Task<CpuFlameResult> IDiagnosticsRpc.CpuFlameAsync(CpuFlameParams p, CancellationToken cancellationToken) => View(p.Trace, p.Filter, v => v.Flame(p.Filter, p.Root, p.MinFraction, p.MaxFrames));

    Task<CpuTimelineResult> IDiagnosticsRpc.CpuTimelineAsync(CpuTimelineParams p, CancellationToken cancellationToken) => View(p.Trace, p.Filter, v => v.Timeline(p.Filter, p.Buckets));

    Task<CpuCompareResult> IDiagnosticsRpc.CpuCompareAsync(CpuCompareParams p, CancellationToken cancellationToken) => Guard(() => Task.FromResult(CpuViews.Compare(Trace(p.Baseline).Data.ViewsOf(p.Filter.Profile), Trace(p.Trace).Data.ViewsOf(p.Filter.Profile), p.Filter, p.Count)));

    Task<AsyncTasksResult> IDiagnosticsRpc.AsyncTasksAsync(AsyncTasksParams p, CancellationToken cancellationToken) => Data(p.Trace, d => d.AsyncTasks(p.Filter, p.Search, p.Offset, p.Count));

    Task<ThreadsResult> IDiagnosticsRpc.ThreadsAsync(ThreadsParams p, CancellationToken cancellationToken) => Data(p.Trace, d => d.Threads(p.Buckets));

    Task<ExceptionsResult> IDiagnosticsRpc.ExceptionsAsync(ExceptionsParams p, CancellationToken cancellationToken) => Guard(async () =>
        {
            var trace = Trace(p.Trace);
            await trace.WaitForLinesAsync(TimeSpan.FromSeconds(30), cancellationToken).ConfigureAwait(false);
            return trace.Data.ExceptionGroups(p.Filter);
        });

    Task<ActivitiesResult> IDiagnosticsRpc.ActivitiesAsync(ActivitiesParams p, CancellationToken cancellationToken) => Data(p.Trace, d => d.Activities(p.Kind, p.Filter, p.ByTime, p.Offset, p.Count));

    Task<FileIoResult> IDiagnosticsRpc.FileIoAsync(TraceIdParams p, CancellationToken cancellationToken) => Data(p.Trace, d => d.FileIo());

    Task<EventStatsResult> IDiagnosticsRpc.EventStatsAsync(TraceIdParams p, CancellationToken cancellationToken) => Data(p.Trace, d => d.EventStats());

    Task<EventsResult> IDiagnosticsRpc.EventsAsync(EventsParams p, CancellationToken cancellationToken) => Data(p.Trace, d => d.Events(p.Filter, p.Offset, p.Count, cancellationToken));

    Task<ExportResult> IDiagnosticsRpc.ExportAsync(ExportParams p, CancellationToken cancellationToken) => Data(p.Trace, d => new ExportResult(p.OutputPath, TraceExport.Write(d, p.Filter, p.Format, p.OutputPath)));

    Task<HeapSnapshotResult> IDiagnosticsRpc.HeapSnapshotAsync(HeapSnapshotParams p, CancellationToken cancellationToken) => Guard(() => HeapSnapshotRecorder.RecordAsync(p, cancellationToken));

    Task<HeapSummary> IDiagnosticsRpc.HeapOpenAsync(HeapOpenParams p, CancellationToken cancellationToken) => Guard(() => OpenSnapshotAsync(p.Path, cancellationToken));

    Task<DiagnosticsEmpty> IDiagnosticsRpc.HeapCloseAsync(HeapIdParams p, CancellationToken cancellationToken)
    {
        _snapshots.TryRemove(p.Snapshot, out _);
        return Task.FromResult(new DiagnosticsEmpty());
    }

    Task<HeapTypesResult> IDiagnosticsRpc.HeapTypesAsync(HeapTypesParams p, CancellationToken cancellationToken) => Guard(() => Task.FromResult(Snapshot(p.Snapshot).Types(p.Baseline is { } baseline ? Snapshot(baseline) : null, p.Search, p.Offset, p.Count)));

    Task<HeapRootsResult> IDiagnosticsRpc.HeapRootsAsync(HeapRootsParams p, CancellationToken cancellationToken) => Guard(() => Task.FromResult(Snapshot(p.Snapshot).Referrers(p.Path, p.Offset, p.Count)));

    Task<CpuFilesResult> IDiagnosticsRpc.CpuFilesAsync(CpuFilesParams p, CancellationToken cancellationToken) => Guard(async () =>
        {
            var trace = Trace(p.Trace);
            await trace.WaitForLinesAsync(TimeSpan.FromSeconds(30), cancellationToken).ConfigureAwait(false);
            return trace.Data.ViewsOf(p.Filter.Profile).Files(p.Filter);
        });

    Task<CpuLinesResult> IDiagnosticsRpc.CpuLinesAsync(CpuLinesParams p, CancellationToken cancellationToken) => Guard(async () =>
        {
            var trace = Trace(p.Trace);
            await trace.WaitForLinesAsync(TimeSpan.FromSeconds(30), cancellationToken).ConfigureAwait(false);
            return trace.Data.ViewsOf(p.Filter.Profile).Lines(p.Filter, p.File);
        });

    Task IDiagnosticsRpc.ShutdownAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    void IDiagnosticsRpc.ExitNotification() => _exit.TrySetResult();
}

/// <summary>An opened trace: its profile and views, and the source lines being resolved in the background.</summary>
internal sealed class OpenedTrace : IDisposable
{
    private readonly NettraceReader _reader;
    private readonly CancellationTokenSource _lifetime = new();

    private OpenedTrace(TraceData data, NettraceReader reader)
    {
        _reader = reader;
        Data = data;
        Lines = Task.Run(() => _reader.ResolveLines(data, _lifetime.Token), _lifetime.Token);
    }

    public TraceData Data { get; }

    public Task Lines { get; }

    public static OpenedTrace Open(string path, CancellationToken cancellationToken)
    {
        var (data, reader) = NettraceReader.ReadAll(path, cancellationToken);
        return new OpenedTrace(data, reader);
    }

    /// <summary>Waits a while for source lines; views answer without them after that (and say they aren't resolved).</summary>
    public async Task WaitForLinesAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        try
        {
            await Lines.WaitAsync(timeout, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            // Lines that couldn't be read: the views answer without them.
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        try
        {
            Lines.Wait(TimeSpan.FromSeconds(5));
        }
        catch (AggregateException)
        {
        }

        _reader.Dispose();
        _lifetime.Dispose();
    }
}
