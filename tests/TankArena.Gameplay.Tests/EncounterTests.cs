using System;
using System.Numerics;
using TankArena.Gameplay.Bots;
using TankArena.Gameplay.Combat;

namespace TankArena.Gameplay.Tests;

internal static class EncounterTests
{
    public static void Run()
    {
        var awareness = new BotAwarenessRules();
        var first = new Vector3(2, 0, 4);
        Check(awareness.Step(true, first, 0.1, 0.9, 0.45, 1.8), "Initial sighting sampled");
        Check(!awareness.CanEngage, "No instant engagement");
        Check(!awareness.Step(true, new Vector3(9, 0, 4), 0.1, 0.9, 0.45, 1.8), "Aim waits for sampling interval");
        Check(awareness.LastSeenPosition == first, "No perfect frame-by-frame tracking");
        for (int i = 0; i < 8; i++) awareness.Step(true, first, 0.1, 0.9, 0.45, 1.8);
        Check(awareness.CanEngage, "Reaction delay eventually permits fire");
        awareness.Step(false, new Vector3(99, 0, 99), 0.1, 0.9, 0.45, 1.8);
        Check(!awareness.CanEngage && awareness.HasMemory, "Cover immediately suppresses firing");
        Check(awareness.LastSeenPosition == first, "Hidden target cannot update memory");
        awareness.Step(false, Vector3.Zero, 1.8, 0.9, 0.45, 1.8);
        Check(!awareness.HasMemory, "Search has bounded memory");
        awareness.Step(true, first, 0.1, 0.9, 0.45, 1.8);
        Check(!awareness.CanEngage, "Reacquiring requires a new reaction delay");
        awareness.Reset();
        Check(!awareness.HasMemory && !awareness.CanEngage && awareness.VisibleSeconds == 0, "Lifecycle clears awareness");

        float Score(float distance, bool cover = false, bool repeat = false, float shot = 100)
            => SpawnSelectionRules.Score(distance, cover, repeat, shot, 24, 12, 8, 8);
        Check(Score(25) > Score(23, true), "Safe separation beats nearby cover");
        Check(Score(30, true) > Score(30), "Cover preferred at equal distance");
        Check(Score(30) > Score(30, repeat: true), "Avoid repeated spawn when equally safe");
        Check(Score(25) > Score(50, shot: 3), "Nearby shells penalize spawn");
        Check(float.IsNegativeInfinity(Score(float.NaN)), "Invalid spawn distances rejected");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
