using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TankArena.Preferences;

/// <summary>Bounded user preferences; no gameplay rules or server settings.</summary>
public sealed record PlayerPreferences
{
    public const int MaximumFileBytes = 4096;
    public const int MinimumSensitivityPercent = 25;
    public const int MaximumSensitivityPercent = 200;
    public int FormatVersion { get; init; } = 1;
    public bool Fullscreen { get; init; }
    public int MasterVolumePercent { get; init; } = 100;
    public int MouseSensitivityPercent { get; init; } = 100;
    public bool FirstRunTipDismissed { get; init; }

    public void Validate()
    {
        if (FormatVersion != 1 || MasterVolumePercent is < 0 or > 100
            || MouseSensitivityPercent is < MinimumSensitivityPercent or > MaximumSensitivityPercent)
            throw new InvalidDataException("Unsupported player preferences or values outside their limits.");
    }

    public static PlayerPreferences Parse(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > MaximumFileBytes) throw new InvalidDataException("Player preferences file is too large.");
        if (bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf) bytes = bytes[3..];
        using var document = JsonDocument.Parse(bytes.ToArray(), new JsonDocumentOptions { MaxDepth = 4 });
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("formatVersion", out var version)
            || version.ValueKind != JsonValueKind.Number
            || !version.TryGetInt32(out int number) || number != 1)
            throw new InvalidDataException("Unsupported player preferences file.");
        var keys = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        foreach (var property in root.EnumerateObject())
            if (!keys.Add(property.Name)) throw new InvalidDataException("Duplicate player preferences field.");
        var preferences = JsonSerializer.Deserialize<PlayerPreferences>(bytes, Options())
            ?? throw new InvalidDataException("Player preferences cannot be null.");
        preferences.Validate();
        return preferences;
    }

    public static PlayerPreferences Load(string path)
    {
        if (!File.Exists(path)) return new();
        using var file = File.OpenRead(path);
        if (file.Length > MaximumFileBytes) throw new InvalidDataException("Player preferences file is too large.");
        var bytes = new byte[(int)file.Length];
        file.ReadExactly(bytes);
        if (file.ReadByte() != -1) throw new InvalidDataException("Player preferences changed while reading.");
        return Parse(bytes);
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
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 4,
        WriteIndented = true
    };
}
