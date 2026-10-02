using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TankArena.Networking;

/// <summary>Local operator settings only; never loaded from a client or the network.</summary>
public sealed class ServerSettings
{
    public const int MaximumFileBytes = 8192;
    public int FormatVersion { get; set; }
    public string BindAddress { get; set; } = "127.0.0.1";
    public int Port { get; set; } = ConnectionProtocol.DefaultPort;
    public int RoundSeconds { get; set; } = 180;
    public int ScoreTarget { get; set; } = 5;
    public int IntermissionSeconds { get; set; } = 8;
    public bool EnableBots { get; set; } = true;
    public string Map { get; set; } = "circuit";
    public string[] MapRotation { get; set; } = Array.Empty<string>();

    public static ServerSettings Load(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > MaximumFileBytes) throw new InvalidDataException("Server settings exceed 8192 bytes.");
        var bytes = new byte[(int)file.Length];
        file.ReadExactly(bytes);
        if (file.ReadByte() != -1) throw new InvalidDataException("Server settings changed while reading.");
        return Parse(bytes);
    }

    public static ServerSettings Parse(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > MaximumFileBytes) throw new InvalidDataException("Server settings exceed 8192 bytes.");
        // Windows PowerShell's UTF-8 output commonly includes a byte-order mark.
        if (bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf) bytes = bytes[3..];
        // Reject duplicate keys as well as typos; silently accepting either makes operation ambiguous.
        using var document = JsonDocument.Parse(bytes.ToArray(), new JsonDocumentOptions { MaxDepth = 8 });
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Server settings must be a JSON object.");
        var keys = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateObject())
            if (!keys.Add(property.Name)) throw new InvalidDataException($"Duplicate setting: {property.Name}.");
        var settings = JsonSerializer.Deserialize<ServerSettings>(bytes, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            MaxDepth = 8
        }) ?? throw new InvalidDataException("Server settings cannot be null.");
        settings.Validate();
        return settings;
    }

    private void Validate()
    {
        if (FormatVersion != 1) throw new InvalidDataException("formatVersion must be 1.");
        if (BuiltInMaps.IdFor(Map) < 0) throw new InvalidDataException("map must be circuit, causeway, or switchback.");
        if (MapRotation is null || MapRotation.Length > 8)
            throw new InvalidDataException("mapRotation must be an array of at most eight shipped map names.");
        foreach (string name in MapRotation)
            if (BuiltInMaps.IdFor(name) < 0) throw new InvalidDataException("mapRotation accepts only circuit, causeway, or switchback.");
        if (MapRotation.Length > 0 && MapRotation[0] != Map)
            throw new InvalidDataException("The first mapRotation entry must match map.");
        if (!IPAddress.TryParse(BindAddress, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork
            || ip.ToString() != BindAddress || ip.Equals(IPAddress.Any) || ip.GetAddressBytes()[0] == 0
            || ip.GetAddressBytes()[0] >= 224)
            throw new InvalidDataException("bindAddress must be an explicit IPv4 address, such as 127.0.0.1 or this computer's LAN address; wildcards are not allowed.");
        if (!ConnectionProtocol.IsValidPort(Port)) throw new InvalidDataException("port must be 1024–65535.");
        if (RoundSeconds < 5 || RoundSeconds > 1800) throw new InvalidDataException("roundSeconds must be 5–1800.");
        if (ScoreTarget < 1 || ScoreTarget > 1000) throw new InvalidDataException("scoreTarget must be 1–1000.");
        if (IntermissionSeconds < 2 || IntermissionSeconds > 30) throw new InvalidDataException("intermissionSeconds must be 2–30.");
    }
}
