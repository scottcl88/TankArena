using System;
using System.Buffers.Binary;

namespace TankArena.Networking;

/// <summary>Compatibility marker only; this is not account authentication.</summary>
public static class ConnectionProtocol
{
    public const int Version = 14;
    public const int DefaultPort = 28740;
    public const int MaximumClients = 8;
    public const double TimeoutSeconds = 5.0;
    // Generous envelope for this prototype's 64-unit arenas and ordinary shell speeds.
    public const float MaximumSnapshotMagnitude = 1000;

    public static bool IsValidPort(int port) => port >= 1024 && port <= 65535;

    public static byte[] CreateHello(int version, int mapId = 0)
    {
        if (!BuiltInMaps.IsValidId(mapId)) throw new ArgumentOutOfRangeException(nameof(mapId));
        byte[] data = new byte[9] { (byte)'T', (byte)'A', (byte)'N', (byte)'K', 0, 0, 0, 0, (byte)mapId };
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4), version);
        return data;
    }

    public static bool IsCompatible(ReadOnlySpan<byte> data, int version) =>
        data.Length == 9 && data[0] == 'T' && data[1] == 'A'
        && data[2] == 'N' && data[3] == 'K'
        && BinaryPrimitives.ReadInt32LittleEndian(data.Slice(4, 4)) == version
        && BuiltInMaps.IsValidId(data[8]);
}
