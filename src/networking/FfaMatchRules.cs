using System;
using System.Collections.Generic;

namespace TankArena.Networking;

public readonly record struct FfaStanding(int PeerId, int Kills);

/// <summary>Small deterministic rules shared by the server match and console tests.</summary>
public static class FfaMatchRules
{
    public static bool HasReachedTarget(IEnumerable<FfaStanding> standings, int target)
    {
        if (target <= 0) return false;
        foreach (var standing in standings)
            if (standing.Kills >= target) return true;
        return false;
    }

    // A tied lead is a draw; zero means there is no unique winner.
    public static int Winner(IEnumerable<FfaStanding> standings)
    {
        int leader = 0, best = 0;
        bool tied = false;
        foreach (var standing in standings)
        {
            if (standing.Kills > best) { best = standing.Kills; leader = standing.PeerId; tied = false; }
            else if (standing.Kills == best && best > 0) tied = true;
        }
        return tied ? 0 : leader;
    }

    public static float StepClock(float remaining, float delta) =>
        MathF.Max(0, remaining - MathF.Max(0, delta));
}
