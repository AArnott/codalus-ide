using System.Globalization;
using System.Buffers;
using System.Buffers.Binary;
using System.Text;
using System.Threading.Channels;
using Codalus.Rpc;
using Nerdbank.MessagePack;

namespace Codalus.Workbench.Remote;

/// <summary>
/// A framed JSON or MessagePack stream whose paths are rewritten on the way: messages
/// read from <paramref name="inner"/> get local paths, messages written get remote ones (<see cref="RemotePathMap"/>).
/// The hosts on the remote machine see their own paths; the shell sees its own.
/// </summary>
public sealed class MappedRpcStream : Stream
{
    private readonly Stream _inner;
    private readonly RemotePathMap _map;
    private readonly JsonRpcFraming _framing;
    private readonly Channel<byte[]> _incoming = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
    private readonly MemoryStream _outgoing = new();
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly CancellationTokenSource _shutdown = new();
    private byte[]? _current;
    private int _offset;

    public MappedRpcStream(Stream inner, RemotePathMap map, JsonRpcFraming framing = JsonRpcFraming.ContentLength)
    {
        _inner = inner;
        _map = map;
        _framing = framing;
        if (inner.CanRead)
        {
            _ = Task.Run(PumpAsync);
        }
        else
        {
            _incoming.Writer.TryComplete();
        }
    }

    private async Task PumpAsync()
    {
        var reader = new FramedMessageReader(_inner);
        try
        {
            while (await ReadMessageAsync(reader, _shutdown.Token).ConfigureAwait(false) is { } message)
            {
                var body = MapMessage(message, incoming: true);
                await _incoming.Writer.WriteAsync([.. Header(body.Length), .. body], _shutdown.Token).ConfigureAwait(false);
            }

            _incoming.Writer.TryComplete();
        }
        catch (Exception ex)
        {
            _incoming.Writer.TryComplete(ex);
        }
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (_current is null)
        {
            try
            {
                if (!await _incoming.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false) || !_incoming.Reader.TryRead(out _current))
                {
                    return 0;
                }
            }
            catch (ChannelClosedException ex) when (ex.InnerException is null)
            {
                return 0;
            }

            _offset = 0;
        }

        var count = Math.Min(buffer.Length, _current.Length - _offset);
        _current.AsMemory(_offset, count).CopyTo(buffer);
        _offset += count;
        if (_offset == _current.Length)
        {
            _current = null;
        }

        return count;
    }

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _outgoing.Write(buffer.Span);
            while (TakeMessage() is { } body)
            {
                var mapped = MapMessage(body, incoming: false);

                // The header and the body in one write, from a rented buffer: two writes each crossed the link apart.
                var header = Header(mapped.Length);
                var frame = System.Buffers.ArrayPool<byte>.Shared.Rent(header.Length + mapped.Length);
                try
                {
                    header.CopyTo(frame, 0);
                    mapped.CopyTo(frame, header.Length);
                    await _inner.WriteAsync(frame.AsMemory(0, header.Length + mapped.Length), cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    System.Buffers.ArrayPool<byte>.Shared.Return(frame);
                }

                await _inner.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>The next complete message's body from what was written, or null.</summary>
    private byte[]? TakeMessage()
    {
        var data = _outgoing.GetBuffer().AsSpan(0, (int)_outgoing.Length);
        if (_framing == JsonRpcFraming.MessagePack)
        {
            if (data.Length < 4)
            {
                return null;
            }

            var size = BinaryPrimitives.ReadInt32BigEndian(data);
            ValidateSize(size);
            if (data.Length - 4 < size)
            {
                return null;
            }

            var payload = data.Slice(4, size).ToArray();
            var remaining = data[(4 + size)..].ToArray();
            _outgoing.SetLength(0);
            _outgoing.Write(remaining);
            return payload;
        }

        var headerEnd = data.IndexOf("\r\n\r\n"u8);
        if (headerEnd < 0)
        {
            return null;
        }

        var length = -1;
        foreach (var line in Encoding.ASCII.GetString(data[..headerEnd]).Split("\r\n"))
        {
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon > 0 && line[..colon].Trim().Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
            {
                length = int.Parse(line.AsSpan(colon + 1).Trim(), CultureInfo.InvariantCulture);
            }
        }

        if (length < 0)
        {
            throw new InvalidDataException("A message has no Content-Length.");
        }

        var start = headerEnd + 4;
        if (data.Length - start < length)
        {
            return null;
        }

        var body = data.Slice(start, length).ToArray();
        var rest = data[(start + length)..].ToArray();
        _outgoing.SetLength(0);
        _outgoing.Write(rest);
        return body;
    }

    private byte[] Header(int length)
    {
        if (_framing != JsonRpcFraming.MessagePack)
        {
            return FramedMessageWriter.Header(length);
        }

        var header = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(header, length);
        return header;
    }

    private async Task<byte[]?> ReadMessageAsync(FramedMessageReader jsonReader, CancellationToken cancellationToken)
    {
        if (_framing != JsonRpcFraming.MessagePack)
        {
            return await jsonReader.ReadMessageAsync(cancellationToken).ConfigureAwait(false);
        }

        var header = new byte[4];
        var count = await _inner.ReadAsync(header, cancellationToken).ConfigureAwait(false);
        if (count == 0)
        {
            return null;
        }

        await _inner.ReadExactlyAsync(header.AsMemory(count), cancellationToken).ConfigureAwait(false);
        var length = BinaryPrimitives.ReadInt32BigEndian(header);
        ValidateSize(length);
        var body = new byte[length];
        await _inner.ReadExactlyAsync(body, cancellationToken).ConfigureAwait(false);
        return body;
    }

    private static void ValidateSize(int length)
    {
        if (length <= 0 || length > 256 * 1024 * 1024)
        {
            throw new InvalidDataException("Invalid MessagePack frame length.");
        }
    }

    private byte[] MapMessage(byte[] body, bool incoming)
    {
        if (_framing != JsonRpcFraming.MessagePack)
        {
            return incoming ? _map.MessageToLocal(body) : _map.MessageToRemote(body);
        }

        var source = new ReadOnlySequence<byte>(body);
        var reader = new MessagePackReader(source);
        var output = new ArrayBufferWriter<byte>(body.Length);
        var writer = new MessagePackWriter(output);
        Rewrite(ref reader, ref writer, source, incoming ? _map.StringToLocal : _map.StringToRemote, 0);
        if (!reader.End)
        {
            throw new InvalidDataException("Trailing data in a MessagePack frame.");
        }

        writer.Flush();
        return output.WrittenSpan.ToArray();
    }

    private static void Rewrite(ref MessagePackReader reader, ref MessagePackWriter writer, ReadOnlySequence<byte> source, Func<string, string?> map, int depth)
    {
        if (depth > 128)
        {
            throw new InvalidDataException("MessagePack nesting exceeds the path mapper's limit.");
        }

        switch (reader.NextMessagePackType)
        {
            case MessagePackType.Array:
                var items = reader.ReadArrayHeader();
                writer.WriteArrayHeader(items);
                for (var i = 0; i < items; i++)
                {
                    Rewrite(ref reader, ref writer, source, map, depth + 1);
                }

                break;
            case MessagePackType.Map:
                var entries = reader.ReadMapHeader();
                writer.WriteMapHeader(entries);
                for (var i = 0; i < entries; i++)
                {
                    writer.WriteRaw(reader.ReadRaw(new SerializationContext()));
                    Rewrite(ref reader, ref writer, source, map, depth + 1);
                }

                break;
            case MessagePackType.String:
                var start = reader.Position;
                var bytes = reader.ReadStringSequence()!.Value;
                if (bytes.Length > RemotePathMap.RawStringLength)
                {
                    writer.WriteRaw(source.Slice(start, reader.Position));
                }
                else
                {
                    var text = Encoding.UTF8.GetString(bytes.ToArray());
                    writer.Write(map(text) ?? text);
                }

                break;
            default:
                writer.WriteRaw(reader.ReadRaw(new SerializationContext()));
                break;
        }
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override void Write(byte[] buffer, int offset, int count) => WriteAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override bool CanRead => _inner.CanRead;

    public override bool CanSeek => false;

    public override bool CanWrite => _inner.CanWrite;

    public override long Length => throw new NotSupportedException();

    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override void Flush()
    {
    }

    public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_shutdown.IsCancellationRequested)
        {
            _shutdown.Cancel();
            _inner.Dispose();
            _writeLock.Dispose();
            _outgoing.Dispose();
            _shutdown.Dispose();
        }

        base.Dispose(disposing);
    }
}
