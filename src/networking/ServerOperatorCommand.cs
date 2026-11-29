using System;
using System.Globalization;

namespace TankArena.Networking;

/// <summary>Small local-terminal grammar. No shell evaluation or network command format.</summary>
public readonly record struct ServerOperatorCommand(string Verb, int PeerId)
{
    public const int MaximumLineCharacters = 128;
    public static bool TryParse(string line, out ServerOperatorCommand command)
    {
        command = default;
        if (line is null || line.Length > MaximumLineCharacters) return false;
        foreach (char character in line)
            if (char.IsControl(character) && character != '\t') return false;
        string[] words = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 1 && (words[0] == "help" || words[0] == "status"))
        { command = new(words[0], 0); return true; }
        if (words.Length == 2 && words[0] == "kick"
            && int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out int peer) && peer > 1)
        { command = new("kick", peer); return true; }
        return false;
    }
}
