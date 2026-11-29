using System;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class NetworkFireRequestGateTests
{
    public static void Run()
    {
        var gate = new NetworkFireRequestGate();
        for (int i = 1; i <= 4; i++) Check(gate.Accept(i, 10), "Initial click burst rejected.");
        Check(!gate.Accept(5, 10) && gate.LastSequence == 4, "Flood advanced accepted sequence.");
        Check(gate.Accept(5, 10.051), "Fire request did not recover after refill.");
        Check(!gate.Accept(6, 9), "Backwards clock refilled the request budget.");
        Check(!gate.Accept(6, double.NaN) && !gate.Accept(6, double.PositiveInfinity), "Invalid clock accepted.");

        gate = new();
        for (int i = 0; i < 4; i++) Check(!gate.Accept(int.MaxValue, 0), "Malformed sequence accepted.");
        Check(!gate.Accept(1, 0), "Malformed requests did not spend the budget.");
        Check(gate.Accept(1, 0.051), "Invalid attempts poisoned the accepted sequence.");
        Check(!gate.Accept(1, 1), "Replayed sequence accepted.");
        Check(gate.Accept(2, 1.1), "Fresh sequence after replay rejected.");

        gate = new();
        for (int i = 1; i <= 200; i++)
            Check(gate.Accept(i, i * 0.12), "Normal maximum weapon cadence was rate limited.");
        Check(new NetworkFireRequestGate().Accept(1, 0), "New peer inherited another peer's rate state.");

        gate = new();
        int accepted = 0;
        for (int i = 1; i <= 10000; i++) if (gate.Accept(i, 5)) accepted++;
        Check(accepted == 4 && gate.LastSequence == 4, "Large same-time burst exceeded budget.");
    }

    private static void Check(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
}
