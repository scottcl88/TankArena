using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TankArena.Networking;

/// <summary>Small display-name rules; a name is never an account identity.</summary>
public static class PlayerNameRules
{
    public const int MaximumLength = 16;
    public const int MaximumRequestLength = 32;
    public const string DefaultName = "Pilot";

    public static string Normalize(string requested)
    {
        if (requested is null || requested.Length > MaximumRequestLength || string.IsNullOrWhiteSpace(requested))
            return DefaultName;
        var name = new StringBuilder(MaximumLength);
        bool pendingSpace = false;
        foreach (char character in requested.Trim())
        {
            if (char.IsWhiteSpace(character)) { pendingSpace = name.Length > 0; continue; }
            if (!IsAllowed(character)) continue;
            if (pendingSpace && name.Length < MaximumLength) name.Append(' ');
            pendingSpace = false;
            if (name.Length >= MaximumLength) break;
            name.Append(character);
        }
        string result = name.ToString().Trim();
        return result.Length == 0 ? DefaultName : result;
    }

    public static string MakeUnique(string normalized, IEnumerable<string> activeNames)
    {
        var used = new HashSet<string>(activeNames, StringComparer.OrdinalIgnoreCase);
        if (!used.Contains(normalized)) return normalized;
        for (int index = 2; index <= 99; index++)
        {
            string suffix = $" {index}";
            string candidate = normalized[..Math.Min(normalized.Length, MaximumLength - suffix.Length)].TrimEnd() + suffix;
            if (!used.Contains(candidate)) return candidate;
        }
        return DefaultName;
    }

    public static bool IsSafeDisplayName(string name) =>
        !string.IsNullOrEmpty(name) && name.Length <= MaximumLength
        && name[0] != ' ' && name[^1] != ' '
        && name.All(c => IsAllowed(c) || c == ' ');

    private static bool IsAllowed(char value) =>
        value is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '-';
}
