using System.Buffers.Binary;

namespace MellstroynostGame.Network;

/// <summary>Four-byte big-endian length followed by one UTF-8 JSON payload.</summary>
public static class FrameCodec
{
    public static async ValueTask<byte[]> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        byte[] header = new byte[4];
        await stream.ReadExactlyAsync(header, cancellationToken);
        int size = BinaryPrimitives.ReadInt32BigEndian(header);
        if (size <= 0 || size > Protocol.MaxFrameBytes) throw new InvalidDataException("Invalid frame size");
        byte[] payload = new byte[size];
        await stream.ReadExactlyAsync(payload, cancellationToken);
        return payload;
    }
    public static async ValueTask WriteAsync(Stream stream, byte[] payload, CancellationToken cancellationToken = default)
    {
        if (payload.Length == 0 || payload.Length > Protocol.MaxFrameBytes) throw new InvalidDataException("Invalid frame size");
        byte[] header = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(header, payload.Length);
        await stream.WriteAsync(header, cancellationToken);
        await stream.WriteAsync(payload, cancellationToken);
    }
}
