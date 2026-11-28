using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Rpc;

/// <summary>The notification that cancels a request, and the parameter holding its id.</summary>
public sealed record JsonRpcCancelNotification(string Method, string IdProperty)
{
    public static JsonRpcCancelNotification Lsp { get; } = new("$/cancelRequest", "id");

    public static JsonRpcCancelNotification Acp { get; } = new("$/cancel_request", "requestId");
}

/// <summary>The peer answered a request with an application error.</summary>
public sealed class JsonRpcRemoteException(int code, string message) : Exception(message)
{
    public int Code { get; } = code;

    public string? Details { get; init; }

    public string? Method { get; init; }

    public override string ToString() => Details is null ? base.ToString() : base.ToString() + Environment.NewLine + "--- Remote exception ---" + Environment.NewLine + Details;
}

/// <summary>Answer an incoming request with a protocol-defined error code.</summary>
public sealed class JsonRpcHandlerException(int code, string message)
    : JsonRpcException(new JsonRpcErrorDetails { Code = (JsonRpcErrorCode)code, Message = message })
{
    public int Code { get; } = code;

    public string? Details { get; init; }
}

/// <summary>The supervised peer went away; subclasses preserve its exit and runtime diagnostics.</summary>
public class JsonRpcConnectionLostException(string message, Exception? inner) : Exception(message, inner);

[GenerateShape]
internal sealed partial record RpcErrorData(string? Details);
