using System.Text.Json;
using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Rpc.Tests;

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IPingRpc
{
    Task<Pong> InvokeAsync(Ping parameters, CancellationToken cancellationToken);
}

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IPingNotifications
{
    void Note(Ping parameters);
}

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IGatedNotifications
{
    void Note(Gated parameters);
}

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IRawTestRpc
{
    Task<JsonElement?> InvokeAsync(JsonElement parameters, CancellationToken cancellationToken);
}

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IJsonValueRpc
{
    Task<JsonElement> EchoAsync(JsonElement value, CancellationToken cancellationToken);
}

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IArgumentKindsRpc
{
    Task<string> EchoAsync(string value, CancellationToken cancellationToken);

    Task<int[]> EchoArrayAsync(int[] values, CancellationToken cancellationToken);

    void ExitNotification();
}

internal sealed class ArgumentKindsTarget : IArgumentKindsRpc
{
    public TaskCompletionSource Exited { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<string> EchoAsync(string value, CancellationToken cancellationToken) => Task.FromResult(value);

    public Task<int[]> EchoArrayAsync(int[] values, CancellationToken cancellationToken) => Task.FromResult(values);

    public void ExitNotification() => Exited.TrySetResult();
}

internal sealed class JsonValueTarget(JsonRpcConnection connection) : IJsonValueRpc
{
    public Task<JsonElement> EchoAsync(JsonElement value, CancellationToken cancellationToken) =>
        connection.HandleRequestAsync(() => Task.FromResult(value));
}

/// <summary>Keep the behavioral test matrix readable while its endpoints use generated proxies and typed targets.</summary>
internal static class RpcTestContracts
{
    private static JsonRpcProxyOptions Proxy(string method) => new() { MethodNameTransform = _ => method };

    private static JsonRpcTargetOptions Target(string method) => new() { MethodNameTransform = _ => method };

    public static void OnRequest(this JsonRpcConnection connection, string method, ITypeShape<Ping> parameters, ITypeShape<Pong> result, Func<Ping, CancellationToken, Task<Pong>> handler) =>
        connection.AddRpcTarget<IPingRpc>(new PingTarget(connection, handler), Shape<IPingRpc>(), Target(method));

    public static Task<Pong> InvokeAsync(this JsonRpcConnection connection, string method, Ping parameters, ITypeShape<Ping> parameterShape, ITypeShape<Pong> resultShape, CancellationToken cancellationToken) =>
        connection.SendAsync(() => connection.Attach<IPingRpc>(Proxy(method)).InvokeAsync(parameters, cancellationToken), cancellationToken);

    public static void OnRequest(this JsonRpcConnection connection, string method, Func<JsonElement, CancellationToken, Task<JsonElement?>> handler) =>
        connection.AddRpcTarget<IRawTestRpc>(new RawTarget(connection, handler), Shape<IRawTestRpc>(), Target(method));

    public static async Task<JsonElement> InvokeRawAsync(this JsonRpcConnection connection, string method, JsonElement parameters, CancellationToken cancellationToken) =>
        await connection.SendAsync(() => connection.Attach<IRawTestRpc>(Proxy(method)).InvokeAsync(parameters, cancellationToken), cancellationToken) ?? default;

    public static void OnNotification(this JsonRpcConnection connection, string method, ITypeShape<Ping> parameters, Func<Ping, Task> handler) =>
        connection.AddRpcTarget<IPingNotifications>(new PingNotifications(connection, handler), Shape<IPingNotifications>(), Target(method));

    public static void OnNotification(this JsonRpcConnection connection, string method, ITypeShape<Ping> parameters, Action<Ping> handler) =>
        connection.OnNotification(method, parameters, p =>
        {
            handler(p);
            return Task.CompletedTask;
        });

    public static void OnNotification(this JsonRpcConnection connection, string method, ITypeShape<Gated> parameters, Action<Gated> handler) =>
        connection.AddRpcTarget<IGatedNotifications>(new GatedNotifications(connection, handler), Shape<IGatedNotifications>(), Target(method));

    public static Task NotifyAsync(this JsonRpcConnection connection, string method, Ping parameters, ITypeShape<Ping> shape, CancellationToken cancellationToken) =>
        connection.SendAsync(() => connection.Attach<IPingNotifications>(Proxy(method)).Note(parameters), cancellationToken);

    public static Task NotifyAsync(this JsonRpcConnection connection, string method, Gated parameters, ITypeShape<Gated> shape, CancellationToken cancellationToken) =>
        connection.SendAsync(() => connection.Attach<IGatedNotifications>(Proxy(method)).Note(parameters), cancellationToken);

    public static Task NotifyAsync(this JsonRpcConnection connection, string method, Func<Ping?> parameters, ITypeShape<Ping> shape, string? replaces, CancellationToken cancellationToken) =>
        connection.SendAsync(() =>
        {
            if (parameters() is { } value)
            {
                connection.Attach<IPingNotifications>(Proxy(method)).Note(value);
            }
        }, replaces, cancellationToken);

    private static ITypeShape<T> Shape<T>() where T : IShapeable<T> => T.GetTypeShape();

    private sealed class PingTarget(JsonRpcConnection connection, Func<Ping, CancellationToken, Task<Pong>> handler) : IPingRpc
    {
        public Task<Pong> InvokeAsync(Ping parameters, CancellationToken cancellationToken) =>
            connection.HandleRequestAsync(() => handler(parameters, cancellationToken));
    }

    private sealed class RawTarget(JsonRpcConnection connection, Func<JsonElement, CancellationToken, Task<JsonElement?>> handler) : IRawTestRpc
    {
        public Task<JsonElement?> InvokeAsync(JsonElement parameters, CancellationToken cancellationToken) =>
            connection.HandleRequestAsync(() => handler(parameters, cancellationToken));
    }

    private sealed class PingNotifications(JsonRpcConnection connection, Func<Ping, Task> handler) : IPingNotifications
    {
        public void Note(Ping parameters) => connection.ReceiveNotification(() => handler(parameters));
    }

    private sealed class GatedNotifications(JsonRpcConnection connection, Action<Gated> handler) : IGatedNotifications
    {
        public void Note(Gated parameters) => connection.ReceiveNotification(() =>
        {
            handler(parameters);
            return Task.CompletedTask;
        });
    }
}
