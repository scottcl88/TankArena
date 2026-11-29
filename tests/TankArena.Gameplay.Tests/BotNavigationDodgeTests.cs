using System;
using System.Linq;
using System.Numerics;
using TankArena.Gameplay.Bots;

namespace TankArena.Gameplay.Tests;

internal static class BotNavigationDodgeTests
{
    public static void Run()
    {
        var grid = Enumerable.Repeat(true, 49).ToArray();
        for (int z = 0; z < 6; z++) grid[z * 7 + 3] = false;
        int[] route = BotPathRules.FindPath(grid, 7, 7, 7, 13);
        Check(route.Length > 0 && route[0] == 7 && route[^1] == 13, "Route must reach goal around wall");
        Check(route.Any(i => i / 7 == 6), "Route must use the only wall opening");
        for (int i = 1; i < route.Length; i++)
        {
            int a = route[i - 1], b = route[i];
            Check(grid[b], "Path entered blocked cell");
            Check(Math.Abs(a % 7 - b % 7) <= 1 && Math.Abs(a / 7 - b / 7) <= 1, "Nonadjacent path edge");
            if (a % 7 != b % 7 && a / 7 != b / 7)
                Check(grid[a / 7 * 7 + b % 7] && grid[b / 7 * 7 + a % 7], "Diagonal cut a corner");
        }
        grid[45] = false;
        Check(BotPathRules.FindPath(grid, 7, 7, 7, 13).Length == 0, "Disconnected goal should fail cleanly");
        Check(BotPathRules.FindPath(new[] { true, false, false, true }, 2, 2, 0, 3).Length == 0, "Touching corners are not a passage");
        Check(BotPathRules.FindPath(new[] { true }, 1, 1, 0, 0).Length == 1, "Already at goal");
        Check(BotPathRules.FindPath(grid, 7, 7, -1, 13).Length == 0, "Invalid start");

        float Threat(Vector3 p, Vector3 v) => BotThreatRules.TimeToImpact(p, v, 2, 0.85f, 0.8f);
        Check(Math.Abs(Threat(new(0, 0.35f, -20), new(0, 0, 30)) - 0.6f) < 0.0001f, "Incoming shell timing");
        Check(float.IsPositiveInfinity(Threat(new(0, 0, -20), new(0, 0, -30))), "Ignore receding shell");
        Check(float.IsPositiveInfinity(Threat(new(5, 0, -20), new(0, 0, 30))), "Ignore safe miss");
        Check(float.IsPositiveInfinity(Threat(new(0, 3, -20), new(0, 0, 30))), "Ignore shell overhead");
        Check(float.IsPositiveInfinity(Threat(new(0, 0, -40), new(0, 0, 30))), "Ignore distant future threat");
        Check(float.IsPositiveInfinity(Threat(new(float.NaN, 0, 0), Vector3.Zero)), "Reject invalid threat");

        var dodge = new BotDodgeRules();
        bool Step(ulong id, bool safe = true, bool grounded = true, bool noticed = true, float time = 0.4f)
            => dodge.Step(id, time, grounded, safe, 0.1, 0.18, 1.25, 0.45f, noticed);
        Check(!Step(1) && !Step(1), "Dodge must not react instantly");
        Check(Step(1), "Observed threat should trigger jump after reaction");
        Check(!Step(1), "Single threat must not retrigger");
        Check(!Step(2) && !Step(2) && !Step(2), "Cooldown prevents consecutive perfect dodges");
        dodge.Reset();
        Check(!Step(3, noticed: false) && !Step(3) && !Step(3), "Missed observation stays missed");
        dodge.Reset();
        Step(4); Step(4);
        Check(!Step(4, safe: false), "Unsafe landing suppresses jump");
        Check(!Step(4, grounded: false), "Cannot double jump");
        Check(!Step(4, time: 0.7f), "Do not jump too early");
        Check(Step(4), "Grounded safe imminent threat permits jump");
        dodge.Reset();
        Check(dodge.ObservedThreat == 0 && dodge.CooldownRemaining == 0, "Lifecycle clears dodge state");
        Step(5); Step(0);
        Check(!Step(5), "Lost threat must be reacquired");
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
}
