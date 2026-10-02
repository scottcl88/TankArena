using System;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class FfaMatchRulesTests
{
    public static void Run()
    {
        var standings = new[] { new FfaStanding(10, 3), new FfaStanding(20, 2) };
        Check(FfaMatchRules.Winner(standings) == 10, "Unique leader should win");
        Check(FfaMatchRules.HasReachedTarget(standings, 3), "Target score should finish round");
        Check(!FfaMatchRules.HasReachedTarget(standings, 4), "Score below target should continue");
        Check(FfaMatchRules.Winner(new[] { new FfaStanding(10, 3), new FfaStanding(20, 3) }) == 0,
            "Equal top scores should draw");
        Check(FfaMatchRules.Winner(new[] { new FfaStanding(10, 0) }) == 0,
            "Zero-kill round should draw");
        Check(FfaMatchRules.Winner(Array.Empty<FfaStanding>()) == 0, "Empty round should draw");
        Check(FfaMatchRules.StepClock(1, 5) == 0 && FfaMatchRules.StepClock(4, -1) == 4,
            "Clock should clamp to zero and ignore negative delta");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
