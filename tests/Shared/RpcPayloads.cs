using Nerdbank.JsonRpc;
using Nerdbank.MessagePack;
using PolyType;

namespace Codalus.Tests;

/// <summary>Exercises payload shapes reachable from the real generated RPC contracts.</summary>
internal static class RpcPayloads
{
    public static T RoundTrip<T, TContract>(T value)
        where TContract : IShapeable<TContract>
    {
        var serializer = OptionalConverters.WithSystemTextJsonConverters(JsonRpcMessagePackChannel.DefaultSerializer);
        var shape = TContract.GetTypeShape().Provider.GetTypeShapeOrThrow<T>();
        return serializer.Deserialize(serializer.Serialize(value, shape), shape)!;
    }
}
