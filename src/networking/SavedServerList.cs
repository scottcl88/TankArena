using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TankArena.Networking;

public readonly record struct SavedServerAddress(string Address, int Port);

/// <summary>Local explicit bookmarks only; no discovery, DNS lookup, or connection side effects.</summary>
public sealed class SavedServerList
{
    public const int MaximumEntries = 8;
    public const int MaximumFileBytes = 8192;
    public int FormatVersion { get; set; } = 1;
    public SavedServerAddress[] Servers { get; set; } = Array.Empty<SavedServerAddress>();

    public static bool TryAddress(string address, int port, out SavedServerAddress endpoint)
    {
        endpoint = default;
        if (address is null) return false;
        address = address.Trim();
        if (string.IsNullOrEmpty(address) || address.Length > 253 || !ConnectionProtocol.IsValidPort(port)) return false;
        if (IPAddress.TryParse(address, out var ip))
        {
            if (ip.AddressFamily != AddressFamily.InterNetwork || ip.GetAddressBytes()[0] == 0 || ip.GetAddressBytes()[0] >= 224) return false;
            address = ip.ToString();
        }
        else
        {
            address = address.ToLowerInvariant();
            if (address.EndsWith(".", StringComparison.Ordinal)) address = address[..^1];
            foreach (string label in address.Split('.'))
            {
                if (label.Length == 0 || label.Length > 63 || label[0] == '-' || label[^1] == '-') return false;
                foreach (char character in label)
                    if (!(character is >= 'a' and <= 'z' or >= '0' and <= '9' or '-')) return false;
            }
        }
        endpoint = new(address, port); return true;
    }
    public SavedServerList Add(string address, int port)
    {
        if (!TryAddress(address, port, out var endpoint)) throw new InvalidDataException("Enter an IPv4 address or hostname and a port from 1024 to 65535.");
        if (Servers.Contains(endpoint)) return this;
        if (Servers.Length == MaximumEntries) throw new InvalidDataException("Eight addresses are already saved. Remove one before adding another.");
        return new() { Servers = Servers.Append(endpoint).ToArray() };
    }
    public SavedServerList Remove(int index) => new() { Servers = Servers.Where((_, i) => i != index).ToArray() };
    public static SavedServerList Load(string path)
    {
        if (!File.Exists(path)) return new();
        using var file = File.OpenRead(path);
        if (file.Length > MaximumFileBytes) throw new InvalidDataException("Saved addresses file is too large.");
        var bytes = new byte[(int)file.Length]; file.ReadExactly(bytes);
        if (file.ReadByte() != -1) throw new InvalidDataException("Saved addresses changed while reading.");
        return Parse(bytes);
    }
    public static SavedServerList Parse(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > MaximumFileBytes) throw new InvalidDataException("Saved addresses file is too large.");
        if (bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf) bytes = bytes[3..];
        using var document = JsonDocument.Parse(bytes.ToArray(), new JsonDocumentOptions { MaxDepth = 4 });
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("formatVersion", out var version) || version.ValueKind != JsonValueKind.Number
            || !version.TryGetInt32(out int number) || number != 1)
            throw new InvalidDataException("Unsupported saved-address file.");
        RejectDuplicateKeys(document.RootElement);
        var list = JsonSerializer.Deserialize<SavedServerList>(bytes, Options()) ?? throw new InvalidDataException("Saved addresses cannot be null.");
        list.Validate(); return list;
    }
    private static void RejectDuplicateKeys(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var keys = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!keys.Add(property.Name)) throw new InvalidDataException("Duplicate saved-address field.");
                RejectDuplicateKeys(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var entry in element.EnumerateArray()) RejectDuplicateKeys(entry);
    }
    private void Validate()
    {
        if (FormatVersion != 1 || Servers is null || Servers.Length > MaximumEntries) throw new InvalidDataException("Unsupported saved-address file.");
        var normalized = new SavedServerAddress[Servers.Length];
        for (int i = 0; i < Servers.Length; i++)
            if (!TryAddress(Servers[i].Address, Servers[i].Port, out normalized[i])) throw new InvalidDataException("Invalid saved address.");
        if (normalized.Distinct().Count() != normalized.Length) throw new InvalidDataException("Duplicate saved address.");
        Servers = normalized;
    }
    public void Save(string path)
    {
        Validate();
        string fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        string temporary = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(this, Options());
            using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { file.Write(bytes); file.Flush(true); }
            File.Move(temporary, fullPath, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
    private static JsonSerializerOptions Options() => new()
    { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 4 };
}
