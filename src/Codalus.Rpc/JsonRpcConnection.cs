using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipelines;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Nerdbank.JsonRpc;
using Nerdbank.MessagePack;
using Nerdbank.Streams;
using PolyType;

namespace Codalus.Rpc;

/// <summary>
/// A supervised Nerdbank.JsonRpc connection. Codalus hosts use MessagePack; external protocols retain JSON.
/// Proxy calls are submitted in order on a worker so constructing and encoding a document never blocks the UI.
/// </summary>
[GenerateShapeFor<JsonElement>]
public sealed partial class JsonRpcConnection : IAsyncDisposable
{
    public const int MethodNotFound = -32601;
    public const int InvalidParams = -32602;
    public const int InternalError = -32603;
    public const int RequestCancelled = -32800;

    private readonly Stream _reader;
    private readonly Stream _writer;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Channel<Submission> _submissions = Channel.CreateUnbounded<Submission>(
        new UnboundedChannelOptions { SingleReader = true, AllowSynchronousContinuations = false });
    private readonly RpcDispatchContext _dispatch;
    private readonly object _gate = new();
    private readonly Dictionary<Type, object> _proxies = [];
    private readonly ConcurrentDictionary<long, (string What, long Started)> _pending = new();
    private readonly ConcurrentDictionary<long, byte> _reported = new();
    private readonly ConcurrentDictionary<long, Submission> _items = new();
    private readonly ConcurrentDictionary<(string Method, string? RequestId), ConcurrentQueue<Submission>> _writes = new();
    private readonly ConcurrentDictionary<long, (Incoming Method, long Started)> _inProgress = new();
    private static readonly AsyncLocal<JsonRpcConnection?> s_notification = new();
    private static readonly AsyncLocal<Submission?> s_submission = new();
    private static readonly AsyncLocal<Incoming?> s_incoming = new();
    private static readonly MessagePackSerializer s_messagePackSerializer = CreateMessagePackSerializer();
    private static readonly JsonRpcProxyOptions s_proxyOptions = new() { MethodNameTransform = TransformMethodName };
    private static readonly JsonRpcTargetOptions s_targetOptions = new() { MethodNameTransform = TransformMethodName };
    private JsonRpc? _rpc;
    private readonly Task _writerLoop;
    private Task _completion = Task.CompletedTask;
    private Task _notifications = Task.CompletedTask;
    private Task<JsonRpcConnectionLostException>? _loss;
    private Timer? _watchdog;
    private long _nextSubmission;
    private int _received;
    private bool _started;
    private bool _disposed;
    private Submission? _coalescible;

    public JsonRpcConnection(Stream reader, Stream writer, JsonRpcFraming framing = JsonRpcFraming.MessagePack)
    {
        _reader = reader;
        _writer = writer;
        Framing = framing;
        _dispatch = new RpcDispatchContext(this);
        _writerLoop = Task.Run(PumpAsync);
    }


    private static MessagePackSerializer CreateMessagePackSerializer()
    {
        var serializer = JsonRpcMessagePackChannel.DefaultSerializer.WithSystemTextJsonConverters();
        return serializer with
        {
            Converters = [..serializer.Converters.Where(converter => converter is not MessagePackConverter<JsonElement>),
                new JsonElementMessagePackConverter()],
        };
    }

    public static TimeSpan SlowRequest { get; set; } = TimeSpan.FromSeconds(10);

    public static TimeSpan SlowNotification { get; set; } = TimeSpan.FromSeconds(2);

    public JsonRpcFraming Framing { get; }

    public JsonRpcCancelNotification? CancelNotification { get; set; } = JsonRpcCancelNotification.Lsp;

    public event EventHandler<Exception?>? Disconnected;

    public event EventHandler<Exception>? HandlerFailed;

    public event EventHandler<string>? Slow;

    public Task Completion => _completion;

    public bool HasReceived => Volatile.Read(ref _received) != 0;

    internal bool IsWatching => Volatile.Read(ref _watchdog) is not null;

    public Func<Exception?, Task<JsonRpcConnectionLostException?>>? ExplainLoss { get; set; }

    public Func<string, JsonElement, JsonElement>? IncomingResultNormalizer { get; set; }

    public Func<string, JsonElement, JsonElement>? IncomingParametersNormalizer { get; set; }

    /// <summary>Attach once per connection; a restarted process needs a new proxy.</summary>
    public T Attach<T>()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_proxies.TryGetValue(typeof(T), out var proxy))
            {
                _proxies.Add(typeof(T), proxy = Rpc.Attach<T>(s_proxyOptions)!);
            }

            return (T)proxy;
        }
    }

    public T Attach<T>(JsonRpcProxyOptions options) => Rpc.Attach<T>(options);

#if NET9_0_OR_GREATER
    public void AddRpcTarget<T>(T target) where T : IShapeable<T> =>
        Rpc.AddRpcTarget(target, T.GetTypeShape(), s_targetOptions);
#endif

    public void AddRpcTarget<T>(T target, ITypeShape<T> shape, JsonRpcTargetOptions? options = null) =>
        Rpc.AddRpcTarget(target, shape, options ?? s_targetOptions);

    private static string TransformMethodName(string name) =>
        name == "ExitNotification" ? "exit" : CommonMethodNameTransforms.Default(name);

    private JsonRpcSerializer Serializer => ((IJsonRpcClient)Rpc).Serializer;

    private static ITypeShape<T> Shape<T>() => GeneratedTypeShapeProvider.GetTypeShape<T>()!;

    private JsonRpc Rpc
    {
        get
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_rpc is not null)
                {
                    return _rpc;
                }

                Stream reader = _reader;
                Stream writer = _writer;
                if (Framing != JsonRpcFraming.MessagePack)
                {
                    var bridge = new ExternalRpcStream(_reader, _writer, Framing, CancelNotification,
                        error => HandlerFailed?.Invoke(this, error),
                        (method, value) => IncomingResultNormalizer?.Invoke(method, value) ?? value,
                        (method, value) => IncomingParametersNormalizer?.Invoke(method, value) ?? value);
                    reader = writer = bridge;
                }

                var pipe = new DuplexPipe(
                    PipeReader.Create(reader, new StreamPipeReaderOptions(leaveOpen: true)),
                    PipeWriter.Create(writer, new StreamPipeWriterOptions(leaveOpen: true)));
                JsonRpcPipeChannel channel = Framing == JsonRpcFraming.MessagePack
                    ? new JsonRpcMessagePackChannel(pipe, s_messagePackSerializer)
                    : new JsonRpcJsonChannel(pipe, Nerdbank.Json.OptionalConverters.WithSystemTextJsonConverters(new Nerdbank.Json.JsonSerializer
                    {
                        PropertyNamingPolicy = Nerdbank.Json.JsonNamingPolicy.CamelCase,
                        DeserializeDefaultValues = Nerdbank.Json.DeserializeDefaultValuesPolicy.AllowMissingValuesForRequiredProperties,
                        SerializeDefaultValues = Nerdbank.Json.SerializeDefaultValuesPolicy.ValueTypes,
                    }), JsonRpcJsonFraming.ContentLength);
                // Document sync and remote file contents can exceed the library's default 8 MiB.
                _rpc = new JsonRpc(channel, new JsonRpcOptions { MaximumMessageSize = 256 * 1024 * 1024 })
                {
                    SynchronizationContext = _dispatch,
                    Logger = new RpcLogger(this),
                };
                channel.Start();
                return _rpc;
            }
        }
    }

    public void Start()
    {
        lock (_gate)
        {
            if (_started)
            {
                throw new InvalidOperationException("The connection is already started.");
            }

            var rpc = Rpc;
            _started = true;
            _watchdog = new Timer(_ => ReportSlow(SlowRequest), null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));
            rpc.Start();
            _completion = ObserveCompletionAsync(rpc);
        }
    }

    /// <summary>Queue a generated proxy request without awaiting its response on the submission worker.</summary>
    public Task<T> SendAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(() =>
        {
            _ = CompleteAsync(operation(), result, cancellationToken);
        }, ex =>
        {
            if (ex is OperationCanceledException cancelled)
            {
                result.TrySetCanceled(cancelled.CancellationToken);
            }
            else
            {
                result.TrySetException(ex);
            }
        }, "RPC request", result.Task, cancellationToken);
        return result.Task;
    }

    public Task SendAsync(Func<Task> operation, CancellationToken cancellationToken = default) =>
        SendAsync(async () =>
        {
            await operation().ConfigureAwait(false);
            return true;
        }, cancellationToken);

    /// <summary>A notification has no remote response; completion means its frame was flushed.</summary>
    public Task SendAsync(Action notification, CancellationToken cancellationToken = default)
        => SendAsync(notification, null, cancellationToken);

    /// <summary>Replace only a still-queued notification immediately preceding this one; never cross a request.</summary>
    public Task SendAsync(Action notification, string? replaces, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }
        var result = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(() =>
        {
            notification();
            if (s_submission.Value is not { HasMessage: true })
            {
                result.TrySetResult();
            }
        }, ex => result.TrySetException(ex), "RPC notification", result.Task, CancellationToken.None, replaces, () => result.TrySetResult());
        return result.Task.WaitAsync(cancellationToken);
    }

    private async Task CompleteAsync<T>(Task<T> operation, TaskCompletionSource<T> result, CancellationToken cancellationToken)
    {
        try
        {
            var value = await operation.ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            result.TrySetResult(value);
        }
        catch (OperationCanceledException ex)
        {
            result.TrySetCanceled(ex.CancellationToken);
        }
        catch (Exception ex)
        {
            try
            {
                result.TrySetException(await TranslateAsync(ex).ConfigureAwait(false));
            }
            catch (Exception translationFailure)
            {
                HandlerFailed?.Invoke(this, translationFailure);
                result.TrySetException(new AggregateException("Could not decode the RPC failure.", ex, translationFailure));
            }
        }
    }

    private void Enqueue(Action start, Action<Exception> fail, string what, Task completion, CancellationToken token, string? replaces = null, Action? skip = null)
    {
        if (token.IsCancellationRequested)
        {
            fail(new OperationCanceledException(token));
            return;
        }
        lock (_gate)
        {
            if (_disposed)
            {
                fail(new JsonRpcConnectionLostException("The connection was lost.", _rpc?.TerminationException));
                return;
            }
            if (_rpc?.IsDisposed == true)
            {
                _ = FailLostAsync(fail);
                return;
            }

            var id = Interlocked.Increment(ref _nextSubmission);
            _pending[id] = (what, Stopwatch.GetTimestamp());
            var item = new Submission(id, start, fail, skip, token);
            _items[id] = item;
            _ = RetireAsync(item, completion);
            if (replaces is not null && _coalescible is { Started: false } previous && previous.Replaces == replaces)
            {
                previous.Superseded = true;
                previous.Skip?.Invoke();
            }

            item.Replaces = replaces;
            _coalescible = replaces is not null ? item : null;
            if (!_submissions.Writer.TryWrite(item))
            {
                _pending.TryRemove(id, out _);
                _ = FailLostAsync(fail);
            }
        }
    }

    private async Task FailLostAsync(Action<Exception> fail) =>
        fail(await LostAsync(_rpc?.TerminationException).ConfigureAwait(false));

    private async Task RetireAsync(Submission item, Task completion)
    {
        using var registration = item.Token.Register(() =>
        {
            item.Fail(new OperationCanceledException(item.Token));
            item.Written.TrySetCanceled(item.Token);
        });
        await completion.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (item.Token.IsCancellationRequested && item.Method is not null)
        {
            _writes.TryRemove((item.Method, item.RequestId), out _);
        }
        _items.TryRemove(item.Id, out _);
        _pending.TryRemove(item.Id, out _);
        FinishReport(item);
    }

    private void FinishReport(Submission item)
    {
        if (_reported.TryRemove(item.Id, out _))
        {
            Slow?.Invoke(this, $"{item.What} finished.");
        }
    }

    private async Task PumpAsync()
    {
        await foreach (var item in _submissions.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            try
            {
                lock (_gate)
                {
                    item.Started = true;
                }

                if (item.Superseded)
                {
                    item.Skip?.Invoke();
                    continue;
                }

                _lifetime.Token.ThrowIfCancellationRequested();
                item.Token.ThrowIfCancellationRequested();
                s_submission.Value = item;
                item.Start();
                if (item.HasMessage)
                {
                    await item.Written.Task.WaitAsync(_lifetime.Token).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                item.Fail(await TranslateAsync(ex).ConfigureAwait(false));
            }
            finally
            {
                s_submission.Value = null;
            }
        }
    }

    /// <summary>Ordered application notifications, including asynchronous handlers.</summary>
    public void ReceiveNotification(Func<Task> handler)
    {
        lock (_gate)
        {
            var previous = _notifications;
            _notifications = Task.Run(async () =>
            {
                try
                {
                    await previous.WaitAsync(_lifetime.Token).ConfigureAwait(false);
                    s_notification.Value = this;
                    var id = Interlocked.Increment(ref _nextSubmission);
                    _inProgress[id] = (s_incoming.Value ?? new Incoming("notification", null), Stopwatch.GetTimestamp());
                    try
                    {
                        await handler().ConfigureAwait(false);
                    }
                    finally
                    {
                        _inProgress.TryRemove(id, out _);
                        _reported.TryRemove(id, out _);
                    }
                }
                catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
                {
                }
                catch (Exception ex)
                {
                    HandlerFailed?.Invoke(this, ex);
                }
                finally
                {
                    s_notification.Value = null;
                }
            });
        }
    }

    /// <summary>Start a request after the earlier notifications finish, without serializing request completion.</summary>
    public async Task<T> HandleRequestAsync<T>(Func<Task<T>> handler)
    {
        Task preceding;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var id = Interlocked.Increment(ref _nextSubmission);
        lock (_gate)
        {
            preceding = _notifications;
            _notifications = started.Task;
        }

        try
        {
            await preceding.WaitAsync(_lifetime.Token).ConfigureAwait(false);
            var method = s_incoming.Value ?? new Incoming("request", null);
            var began = Stopwatch.GetTimestamp();
            _inProgress[id] = (method, began);
            Task<T> response;
            try
            {
                response = handler();
            }
            finally
            {
                var elapsed = Stopwatch.GetElapsedTime(began);
                if (elapsed > SlowNotification)
                {
                    Slow?.Invoke(this, $"Request {method.Method} ran {elapsed.TotalMilliseconds:0} ms before its first await; the messages after it waited.");
                }
            }

            started.TrySetResult();
            return await response.ConfigureAwait(false);
        }
        catch (JsonRpcHandlerException error) when (error.Details is not null)
        {
            var data = new RpcErrorData(error.Details);
            throw new JsonRpcException(new JsonRpcErrorDetails
            {
                Code = (JsonRpcErrorCode)error.Code,
                Message = error.Message,
                Data = Serializer.Serialize(data, Shape<RpcErrorData>(), CancellationToken.None),
            });
        }
        finally
        {
            started.TrySetResult();
            _inProgress.TryRemove(id, out _);
            _reported.TryRemove(id, out _);
        }
    }

    public Task WhenDispatchedAsync()
    {
        if (!_started || _lifetime.IsCancellationRequested || ReferenceEquals(s_notification.Value, this))
        {
            return Task.CompletedTask;
        }

        var result = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        _dispatch.Post(_ =>
        {
            lock (_gate)
            {
                result.TrySetResult(_notifications);
            }
        }, null);
        return WaitForDispatchAsync(result.Task.Unwrap(), _lifetime.Token);
    }

    private static async Task WaitForDispatchAsync(Task pending, CancellationToken cancellationToken)
    {
        try
        {
            await pending.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Disposal releases barriers; already received notifications are otherwise allowed to finish.
        }
    }

    // Process supervision uses protocol-defined lifecycle method names, not application payloads.
    public Task InvokeAsync(string method, CancellationToken cancellationToken) =>
        SendAsync(() => Rpc.RequestAsync(method, default(JsonRpcValue), cancellationToken).AsTask(), cancellationToken);

    public Task NotifyAsync(string method, CancellationToken cancellationToken) =>
        SendAsync(() => Rpc.NotifyAsync(method, default(JsonRpcValue), cancellationToken).AsTask(), cancellationToken);

    private async Task ObserveCompletionAsync(JsonRpc rpc)
    {
        Exception? failure = null;
        try
        {
            await rpc.Completion.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            failure = ex;
        }
        finally
        {
            await StopWatchdogAsync().ConfigureAwait(false);
            _submissions.Writer.TryComplete();
            if (!_disposed)
            {
                var lost = await LostAsync(failure ?? rpc.TerminationException).ConfigureAwait(false);
                foreach (var item in _items.Values)
                {
                    item.Fail(lost);
                    item.Written.TrySetException(lost);
                }

                Disconnected?.Invoke(this, failure ?? rpc.TerminationException);
            }
        }
    }

    private async Task<Exception> TranslateAsync(Exception error)
    {
        if (error is JsonRpcException remote)
        {
            string? details = null;
            if (Framing != JsonRpcFraming.MessagePack && remote.ErrorDetails.Data is { } jsonData)
            {
                var value = Serializer.Deserialize(jsonData, GeneratedTypeShapeProvider.GetTypeShape<JsonElement>()!, CancellationToken.None);
                details = value.ValueKind switch
                {
                    JsonValueKind.Null or JsonValueKind.Undefined => null,
                    JsonValueKind.String => value.GetString(),
                    _ => value.GetRawText(),
                };
            }
            else if (remote is RemoteInvocationException { RemoteException: { TypeName: not "Unknown exception type" } info })
            {
                details = $"{info.TypeName}: {info.Message}{Environment.NewLine}{info.StackTrace}";
            }
            else if (remote.ErrorDetails.Data is { } data)
            {
                details = Serializer.Deserialize(data, Shape<RpcErrorData>(), CancellationToken.None)?.Details;
            }

            return new JsonRpcRemoteException((int)remote.ErrorDetails.Code, remote.Message)
            {
                Details = details,
                Method = s_submission.Value?.Method,
            };
        }

        if (_disposed || _lifetime.IsCancellationRequested)
        {
            return new JsonRpcConnectionLostException("The connection was lost.", error);
        }

        return _rpc?.IsDisposed == true
            ? await LostAsync(_rpc.TerminationException ?? error).ConfigureAwait(false)
            : error;
    }

    private Task<JsonRpcConnectionLostException> LostAsync(Exception? failure)
    {
        lock (_gate)
        {
            return _loss ??= ExplainAsync(failure);
        }
    }

    private async Task<JsonRpcConnectionLostException> ExplainAsync(Exception? failure)
    {
        try
        {
            if (ExplainLoss is { } explain && !_disposed && await explain(failure).ConfigureAwait(false) is { } explained)
            {
                return explained;
            }
        }
        catch (Exception error)
        {
            HandlerFailed?.Invoke(this, error);
            failure = failure is null ? error : new AggregateException(failure, error);
        }

        return new JsonRpcConnectionLostException("The connection was lost.", failure);
    }

    public string Describe() =>
        $"{_items.Values.Count(i => !i.Written.Task.IsCompleted)} write(s) pending, {_inProgress.Count} request(s) in progress, {_dispatch.Count} message(s) queued; connection: {_rpc?.ConnectionState.ToString() ?? "not started"}; writer: {_writerLoop.Status}, dispatch: {_dispatch.Completion.Status}, notifications: {_notifications.Status}, completion: {_completion.Status}";

    private async ValueTask StopWatchdogAsync()
    {
        if (Interlocked.Exchange(ref _watchdog, null) is { } watchdog)
        {
            await watchdog.DisposeAsync().ConfigureAwait(false);
        }
    }

    internal void ReportSlow(TimeSpan threshold)
    {
        foreach (var (id, (what, started)) in _pending)
        {
            var elapsed = Stopwatch.GetElapsedTime(started);
            if (elapsed > threshold && _items.TryGetValue(id, out var item) && _reported.TryAdd(id, 0))
            {
                Slow?.Invoke(this, $"{(item.HasMessage ? item.What : what)} has {(item.Started ? "been in progress" : "waited")} {elapsed.TotalSeconds:0} s; {_items.Count} write(s) pending.");
            }
        }

        foreach (var (id, (method, began)) in _inProgress)
        {
            var elapsed = Stopwatch.GetElapsedTime(began);
            if (elapsed > threshold && _reported.TryAdd(id, 0))
            {
                Slow?.Invoke(this, $"Request {method.Method} ({method.RequestId}) has been in progress {elapsed.TotalSeconds:0} s; {_inProgress.Count} request(s) in progress, {_dispatch.Count} message(s) wait to be dispatched.");
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _submissions.Writer.TryComplete();
            foreach (var item in _items.Values)
            {
                item.Fail(new JsonRpcConnectionLostException("The connection was lost.", _rpc?.TerminationException));
            }
            _rpc?.Dispose();
        }

        await _lifetime.CancelAsync().ConfigureAwait(false);
        await StopWatchdogAsync().ConfigureAwait(false);
        await _completion.ConfigureAwait(false);
        _dispatch.Dispose();
        await _dispatch.Completion.ConfigureAwait(false);
        // A notification may close its own connection; waiting for its chain would wait for this call.
        if (!ReferenceEquals(s_notification.Value, this))
        {
            await _notifications.ConfigureAwait(false);
        }

        _ = ReleaseLifetimeAsync();
    }

    private async Task ReleaseLifetimeAsync()
    {
        await _writerLoop.ConfigureAwait(false);
        await _notifications.ConfigureAwait(false);
        _lifetime.Dispose();
    }

    private sealed record Submission(long Id, Action Start, Action<Exception> Fail, Action? Skip, CancellationToken Token)
    {
        public string? Replaces { get; set; }

        public bool Started { get; set; }

        public bool Superseded { get; set; }

        public bool HasMessage { get; set; }

        public TaskCompletionSource Written { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public string What { get; set; } = "RPC write";

        public string? Method { get; set; }

        public string? RequestId { get; set; }
    }

    private sealed record Incoming(string Method, string? RequestId);

    private sealed class IncomingScope(Incoming? previous) : IDisposable
    {
        public void Dispose() => s_incoming.Value = previous;
    }

    private sealed class RpcLogger(JsonRpcConnection connection) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            if (state is IReadOnlyDictionary<string, object?> fields && fields.GetValueOrDefault("Role") is "Server" &&
                fields.GetValueOrDefault("Method") is string method)
            {
                var previous = s_incoming.Value;
                s_incoming.Value = new Incoming(method, fields.GetValueOrDefault("RequestId") as string);
                return new IncomingScope(previous);
            }

            return null;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (state is IEnumerable<KeyValuePair<string, object?>> properties)
            {
                var fields = properties.ToDictionary(p => p.Key, p => p.Value);
                var method = fields.GetValueOrDefault("Method") as string;
                if (eventId.Name == "RpcOperationStarted" && fields.GetValueOrDefault("Role") is "Client" &&
                    method is not null && s_submission.Value is { } item)
                {
                    item.HasMessage = true;
                    item.Method = method;
                    item.RequestId = fields.GetValueOrDefault("RequestId") as string;
                    item.What = $"Writing {fields.GetValueOrDefault("MessageKind")?.ToString()?.ToLowerInvariant()} {method}";
                    var key = (method, fields.GetValueOrDefault("RequestId") as string);
                    if (!item.Token.IsCancellationRequested)
                    {
                        connection._writes.GetOrAdd(key, _ => new()).Enqueue(item);
                    }
                }
                else if (eventId.Name == "Message sent" &&
                    method is not null && connection._writes.TryGetValue((method, fields.GetValueOrDefault("RequestId") as string), out var writes) &&
                    writes.TryDequeue(out var written))
                {
                    connection._writes.TryRemove((method, fields.GetValueOrDefault("RequestId") as string), out _);
                    if (fields.GetValueOrDefault("MessageKind") is "Notification")
                    {
                        connection.FinishReport(written);
                        written.Skip?.Invoke();
                    }

                    written.Written.TrySetResult();
                }
            }

            if (eventId.Name == "Message received")
            {
                Interlocked.Increment(ref connection._received);
            }

            if (exception is not null && logLevel >= LogLevel.Error)
            {
                connection.HandlerFailed?.Invoke(connection, exception);
            }
        }
    }

    private sealed class RpcDispatchContext : SynchronizationContext, IDisposable
    {
        private int _pending;

        public int Count => Volatile.Read(ref _pending);

        private readonly Channel<(SendOrPostCallback Callback, object? State)> _queue = Channel.CreateUnbounded<(SendOrPostCallback, object?)>(
            new UnboundedChannelOptions { SingleReader = true, AllowSynchronousContinuations = false });

        public Task Completion { get; }

        public RpcDispatchContext(JsonRpcConnection connection) => Completion = Task.Run(async () =>
        {
            await foreach (var (callback, state) in _queue.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                Interlocked.Decrement(ref _pending);
                try
                {
                    callback(state);
                }
                catch (Exception error)
                {
                    connection.HandlerFailed?.Invoke(connection, error);
                    connection._rpc?.Dispose();
                }
            }
        });

        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref _pending);
            ObjectDisposedException.ThrowIf(!_queue.Writer.TryWrite((d, state)), this);
        }

        public void Dispose() => _queue.Writer.TryComplete();
    }
}
