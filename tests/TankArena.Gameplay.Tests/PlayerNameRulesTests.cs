using System;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class PlayerNameRulesTests
{
    public static void Run()
    {
        Check(PlayerNameRules.Normalize("  Ace   Pilot  ") == "Ace Pilot", "Whitespace should collapse");
        Check(PlayerNameRules.Normalize("A\nB\tC") == "A B C", "Controls should become spaces");
        Check(PlayerNameRules.Normalize("<Ace>!") == "Ace", "Markup punctuation should be removed");
        Check(PlayerNameRules.Normalize(new string('A', 40)) == "Pilot", "Oversized requests should fall back");
        Check(PlayerNameRules.Normalize("   ") == "Pilot", "Blank names should fall back");
        Check(PlayerNameRules.Normalize(null!) == "Pilot", "Null name should fall back");
        Check(PlayerNameRules.Normalize(new string(' ', 100000)) == "Pilot", "Oversized whitespace should fall back");
        Check(PlayerNameRules.Normalize("1234567890123456789") == "1234567890123456", "Names should be bounded");
        Check(PlayerNameRules.MakeUnique("Pilot", new[] { "Pilot", "pilot 2" }) == "Pilot 3", "Duplicate names need a suffix");
        Check(PlayerNameRules.MakeUnique("1234567890123456", new[] { "1234567890123456" }) == "12345678901234 2",
            "Duplicate suffix should respect the length bound");
        Check(PlayerNameRules.IsSafeDisplayName("Ace-2") && !PlayerNameRules.IsSafeDisplayName("Ace\n2"),
            "Replicated names should be safe to display");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
