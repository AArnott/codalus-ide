using System.Buffers;
using System.Text;
using System.Text.Json;
using Nerdbank.MessagePack;

namespace Codalus.Rpc;

/// <summary>Preserves JSON numbers without hiding maps and strings from remote path mapping.</summary>
internal sealed class JsonElementMessagePackConverter : MessagePackConverter<JsonElement>
{
    // MessagePack has no arbitrary-precision JSON number. Protocol 2 reserves this extension for its UTF-8 text.
    private const sbyte NumberExtension = 42;

    // The analyzer cannot follow the recursive helper, which reads exactly one value.
#pragma warning disable NBMsgPack031
    public override JsonElement Read(ref MessagePackReader reader, SerializationContext context)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            ReadValue(ref reader, json, context);
        }

        using var document = JsonDocument.Parse(buffer.WrittenMemory);
        return document.RootElement.Clone();
    }
#pragma warning restore NBMsgPack031

    public override void Write(ref MessagePackWriter writer, in JsonElement value, SerializationContext context)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                context.DepthStep();
                var count = 0;
                foreach (var property in value.EnumerateObject())
                    count++;
                writer.WriteMapHeader(count);
                foreach (var property in value.EnumerateObject())
                {
                    writer.Write(property.Name);
                    Write(ref writer, property.Value, context);
                }
                break;
            case JsonValueKind.Array:
                context.DepthStep();
                writer.WriteArrayHeader(value.GetArrayLength());
                foreach (var element in value.EnumerateArray())
                    Write(ref writer, element, context);
                break;
            case JsonValueKind.String:
                writer.Write(value.GetString());
                break;
            case JsonValueKind.Number:
                if (value.TryGetUInt64(out var unsigned) && (unsigned != 0 || value.GetRawText() != "-0"))
                    writer.Write(unsigned);
                else if (value.TryGetInt64(out var signed) && (signed != 0 || value.GetRawText() != "-0"))
                    writer.Write(signed);
                else
                    writer.Write(new Extension(NumberExtension, Encoding.UTF8.GetBytes(value.GetRawText()).AsMemory()));
                break;
            case JsonValueKind.True:
            case JsonValueKind.False:
                writer.Write(value.GetBoolean());
                break;
            case JsonValueKind.Null:
                writer.WriteNil();
                break;
            default:
                throw new NotSupportedException($"Unsupported JSON value kind: {value.ValueKind}.");
        }
    }

    private static void ReadValue(ref MessagePackReader reader, Utf8JsonWriter json, SerializationContext context)
    {
        switch (reader.NextMessagePackType)
        {
            case MessagePackType.Map:
                context.DepthStep();
                var properties = reader.ReadMapHeader();
                json.WriteStartObject();
                for (var i = 0; i < properties; i++)
                {
                    json.WritePropertyName(reader.ReadString() ?? throw new InvalidDataException("JSON map keys must be strings."));
                    ReadValue(ref reader, json, context);
                }
                json.WriteEndObject();
                break;
            case MessagePackType.Array:
                context.DepthStep();
                var elements = reader.ReadArrayHeader();
                json.WriteStartArray();
                for (var i = 0; i < elements; i++)
                    ReadValue(ref reader, json, context);
                json.WriteEndArray();
                break;
            case MessagePackType.String:
                json.WriteStringValue(reader.ReadString());
                break;
            case MessagePackType.Integer:
                if (reader.NextCode >= MessagePackCode.MinNegativeFixInt ||
                    reader.NextCode is MessagePackCode.Int8 or MessagePackCode.Int16 or MessagePackCode.Int32 or MessagePackCode.Int64)
                    json.WriteNumberValue(reader.ReadInt64());
                else
                    json.WriteNumberValue(reader.ReadUInt64());
                break;
            case MessagePackType.Float:
                json.WriteNumberValue(reader.ReadDouble());
                break;
            case MessagePackType.Boolean:
                json.WriteBooleanValue(reader.ReadBoolean());
                break;
            case MessagePackType.Nil:
                reader.ReadNil();
                json.WriteNullValue();
                break;
            case MessagePackType.Extension:
                var extension = reader.ReadExtension();
                if (extension.TypeCode != NumberExtension)
                    throw new InvalidDataException($"Unexpected JSON extension type: {extension.TypeCode}.");
                using (var number = JsonDocument.Parse(extension.Data))
                {
                    if (number.RootElement.ValueKind != JsonValueKind.Number)
                        throw new InvalidDataException("The JSON number extension must contain one JSON number.");
                    json.WriteRawValue(number.RootElement.GetRawText());
                }
                break;
            default:
                throw new InvalidDataException($"Unsupported JSON MessagePack token: {reader.NextMessagePackType}.");
        }
    }
}
