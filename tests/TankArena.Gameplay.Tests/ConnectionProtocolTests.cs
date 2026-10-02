using System;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class ConnectionProtocolTests
{
    public static void Run()
    {
        byte[] hello = ConnectionProtocol.CreateHello(ConnectionProtocol.Version);
        Check(ConnectionProtocol.IsCompatible(hello, ConnectionProtocol.Version), "Matching protocol rejected");
        Check(!ConnectionProtocol.IsCompatible(hello, ConnectionProtocol.Version + 1), "Wrong protocol accepted");
        Check(!ConnectionProtocol.IsCompatible(Array.Empty<byte>(), ConnectionProtocol.Version), "Empty hello accepted");
        Check(!ConnectionProtocol.IsCompatible(new byte[1000], ConnectionProtocol.Version), "Oversized hello accepted");
        Check(!ConnectionProtocol.IsCompatible(hello.AsSpan(0, 7), ConnectionProtocol.Version), "Truncated hello accepted");
        Check(!ConnectionProtocol.IsCompatible(hello.AsSpan(0, 8), ConnectionProtocol.Version), "Old eight-byte hello accepted");
        for (int id = 0; id < BuiltInMaps.Count; id++)
        {
            var mapHello = ConnectionProtocol.CreateHello(ConnectionProtocol.Version, id);
            Check(mapHello[8] == id && ConnectionProtocol.IsCompatible(mapHello, ConnectionProtocol.Version), "Valid map hello rejected");
            Check(BuiltInMaps.IdFor(BuiltInMaps.NameFor(id).ToLowerInvariant()) == id, "Map names do not round trip");
        }
        hello[8] = 255;
        Check(!ConnectionProtocol.IsCompatible(hello, ConnectionProtocol.Version), "Unknown map ID accepted");
        hello[8] = 0;
        hello[0] = (byte)'X';
        Check(!ConnectionProtocol.IsCompatible(hello, ConnectionProtocol.Version), "Wrong game marker accepted");
        Check(ConnectionProtocol.IsValidPort(1024) && ConnectionProtocol.IsValidPort(65535), "Valid port bounds rejected");
        Check(!ConnectionProtocol.IsValidPort(1023) && !ConnectionProtocol.IsValidPort(65536), "Invalid port accepted");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
