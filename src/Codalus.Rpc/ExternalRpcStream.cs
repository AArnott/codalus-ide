using System.Buffers;
using System.Collections.Concurrent;
using System.Text.Json;

namespace Codalus.Rpc;

/// <summary>
/// Adapts the generated proxies' single DTO argument to LSP/ACP's object parameters.
/// Nerdbank.JsonRpc owns request ids, dispatch, cancellation, errors and serialization.
/// </summary>
internal sealed class ExternalRpcStream : Stream
{
    private readonly Stream _output;
    private readonly JsonRpcFraming _framing;
    private readonly JsonRpcCancelNotification? _cancel;
    private readonly Action<Exception> _invalidMessage;
    private readonly Func<string, JsonElement, JsonElement> _normalizeResult;
    private readonly Func<string, JsonElement, JsonElement> _normalizeParameters;
    private readonly ConcurrentDictionary<string, string> _requests = new(StringComparer.Ordinal);
    private readonly FramedMessageReader? _framedInput;
    private readonly LineMessageReader? _lineInput;
    private byte[] _outgoing = new byte[64 * 1024];
    private int _outgoingLength;
    private ReadOnlyMemory<byte> _received;
    private int _position;

    public ExternalRpcStream(Stream input, Stream output, JsonRpcFraming framing, JsonRpcCancelNotification? cancel,
        Action<Exception> invalidMessage, Func<string, JsonElement, JsonElement> normalizeResult,
        Func<string, JsonElement, JsonElement> normalizeParameters)
    {
        _output = output;
        _framing = framing;
        _cancel = cancel;
        _invalidMessage = invalidMessage;
        _normalizeResult = normalizeResult;
        _normalizeParameters = normalizeParameters;
        if (framing == JsonRpcFraming.ContentLength)
        {
            _framedInput = new FramedMessageReader(input);
        }
        else
        {
            _lineInput = new LineMessageReader(input);
        }
    }

    public override bool CanRead => true;

    public override bool CanWrite => true;

    public override bool CanSeek => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (buffer.IsEmpty)
        {
            return 0;
        }

        if (_position == _received.Length)
        {
            ReadOnlyMemory<byte>? frame;
            do
            {
                var message = _framedInput is not null
                    ? await _framedInput.ReadMessageAsync(cancellationToken).ConfigureAwait(false)
                    : await _lineInput!.ReadMessageAsync(cancellationToken).ConfigureAwait(false);
                if (message is null)
                {
                    return 0;
                }

                frame = Transform(message, incoming: true);
            }
            while (frame is null);

            _received = frame.Value;
            _position = 0;
        }

        var length = Math.Min(buffer.Length, _received.Length - _position);
        _received.Slice(_position, length).CopyTo(buffer);
        _position += length;
        return length;
    }

    public override int Read(byte[] buffer, int offset, int count) =>
        throw new NotSupportedException("Use asynchronous reads.");

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var length = checked(_outgoingLength + buffer.Length);
        if (length > 256 * 1024 * 1024)
        {
            throw new InvalidDataException("The JSON-RPC frame exceeds the size limit.");
        }

        if (length > _outgoing.Length)
        {
            Array.Resize(ref _outgoing, Math.Max(length, _outgoing.Length * 2));
        }

        buffer.CopyTo(_outgoing.AsMemory(_outgoingLength));
        _outgoingLength = length;
        while (_outgoing.AsSpan(0, _outgoingLength).IndexOf("\r\n\r\n"u8) is var headerEnd && headerEnd >= 0)
        {
            var contentLength = FramedMessageReader.ParseContentLength(_outgoing.AsSpan(0, headerEnd));
            if (contentLength < 0 || contentLength > 256 * 1024 * 1024 - headerEnd - 4)
            {
                throw new InvalidDataException("The JSON-RPC frame exceeds the size limit.");
            }

            var frameLength = headerEnd + 4 + contentLength;
            if (_outgoingLength < frameLength)
            {
                return;
            }

            var frame = Transform(_outgoing.AsMemory(headerEnd + 4, contentLength), incoming: false);
            if (frame is not null)
            {
                await _output.WriteAsync(frame.Value, cancellationToken).ConfigureAwait(false);
                await _output.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            _outgoingLength -= frameLength;
            _outgoing.AsSpan(frameLength, _outgoingLength).CopyTo(_outgoing);
            if (_outgoingLength == 0 && _outgoing.Length > 64 * 1024)
            {
                _outgoing = new byte[64 * 1024];
            }
        }
    }

    public override void Write(byte[] buffer, int offset, int count) =>
        throw new NotSupportedException("Use asynchronous writes.");

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override void Flush() { }

    public override Task FlushAsync(CancellationToken cancellationToken) =>
        _output.FlushAsync(cancellationToken);

    private ReadOnlyMemory<byte>? Transform(ReadOnlyMemory<byte> message, bool incoming)
    {
        using var document = JsonDocument.Parse(message);
        var root = document.RootElement;
        if (incoming && root.TryGetProperty("method", out var invalidMethod) && invalidMethod.ValueKind != JsonValueKind.String)
        {
            _invalidMessage(new JsonException("The JSON-RPC method must be a string."));
            return null;
        }

        var method = root.TryGetProperty("method", out var m) ? m.GetString() : null;
        string? responseMethod = null;
        if (root.TryGetProperty("id", out var id))
        {
            var key = id.GetRawText();
            if (!incoming && method is not null)
            {
                _requests[key] = method;
            }
            else if (incoming && method is null)
            {
                _requests.TryRemove(key, out responseMethod);
            }
        }

        var cancellation = method == (incoming ? _cancel?.Method : "$/cancelRequest");
        if (cancellation && !incoming && _cancel is null)
        {
            return null;
        }

        var buffer = new ArrayBufferWriter<byte>();
        var contentLength = incoming || _framing == JsonRpcFraming.ContentLength;
        if (contentLength)
        {
            buffer.GetSpan(FramedMessageWriter.HeaderRoom);
            buffer.Advance(FramedMessageWriter.HeaderRoom);
        }

        using var writer = new Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        foreach (var property in root.EnumerateObject())
        {
            writer.WritePropertyName(property.Name);
            if (property.Name == "method" && cancellation)
            {
                writer.WriteStringValue(incoming ? "$/cancelRequest" : _cancel!.Method);
            }
            else if (property.Name == "params" && cancellation)
            {
                writer.WriteStartObject();
                foreach (var parameter in property.Value.EnumerateObject())
                {
                    writer.WritePropertyName(parameter.Name == (incoming ? _cancel!.IdProperty : "id")
                        ? incoming ? "id" : _cancel!.IdProperty
                        : parameter.Name);
                    writer.WriteRawValue(parameter.Value.GetRawText(), skipInputValidation: true);
                }

                writer.WriteEndObject();
            }
            else if (property.Name == "params" && method is not null && !cancellation)
            {
                if (incoming && property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Null)
                {
                    writer.WriteStartArray();
                    writer.WriteRawValue(_normalizeParameters(method, property.Value).GetRawText(), skipInputValidation: true);
                    writer.WriteEndArray();
                }
                else if (!incoming && property.Value.ValueKind == JsonValueKind.Array && property.Value.GetArrayLength() == 1
                         && property.Value[0].ValueKind is JsonValueKind.Object or JsonValueKind.Null)
                {
                    writer.WriteRawValue(property.Value[0].GetRawText(), skipInputValidation: true);
                }
                else
                {
                    writer.WriteRawValue(property.Value.GetRawText(), skipInputValidation: true);
                }
            }
            else if (incoming && property.Name == "result" && responseMethod is not null)
            {
                writer.WriteRawValue(_normalizeResult(responseMethod, property.Value).GetRawText(), skipInputValidation: true);
            }
            else
            {
                writer.WriteRawValue(property.Value.GetRawText(), skipInputValidation: true);
            }
        }

        writer.WriteEndObject();
        writer.Flush();
        if (contentLength)
        {
            return FramedMessageWriter.Frame(buffer);
        }

        buffer.GetSpan(1)[0] = (byte)'\n';
        buffer.Advance(1);
        return buffer.WrittenMemory;
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();
}
