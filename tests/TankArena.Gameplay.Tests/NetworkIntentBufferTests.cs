using System;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class NetworkIntentBufferTests
{
    public static void Run()
    {
        var input = new NetworkIntentBuffer();
        Check(input.Consume(0).Throttle == 0, "Uninitialized input moves");
        Check(input.Accept(1, 1, -1, true, 8, 0), "Valid intent rejected");
        Check(input.Accept(2, 0.5f, 1, false, 8, 0), "Second valid intent rejected");
        var tick = input.Consume(0);
        Check(tick.Throttle == 0.5f && tick.Turn == 1 && tick.JumpPressed && tick.LookYawDeltaDegrees == 12, "Commands not bounded/combined");
        tick = input.Consume(0.1);
        Check(tick.Throttle == 0.5f && !tick.JumpPressed && tick.LookYawDeltaDegrees == 0, "One-shot command repeated");
        Check(input.Consume(0.25).Throttle == 0, "Timeout did not neutralize held input");
        Check(!input.Accept(2, 0, 0, false, 0, 0.3), "Duplicate accepted");
        Check(!input.Accept(1, 0, 0, false, 0, 0.3), "Stale accepted");
        Check(!input.Accept(int.MaxValue, 0, 0, false, 0, 0.3), "Future sequence accepted");
        Check(!input.Accept(3, float.NaN, 0, false, 0, 0.3), "NaN accepted");
        Check(!input.Accept(3, 0, float.PositiveInfinity, false, 0, 0.3), "Infinite axis accepted");
        Check(!input.Accept(3, 2, 0, false, 0, 0.3), "Unbounded axis accepted");
        Check(!input.Accept(3, 0, 0, false, -13, 0.3), "Unbounded yaw accepted");
        Check(input.LastSequence == 2 && input.Accept(3, -1, 0, false, -2, 0.4), "Invalid packet poisoned sequence");
        var firing = new NetworkIntentBuffer();
        Check(firing.Accept(1, 0, 0, false, 0, 0, true), "Fire intent rejected");
        Check(firing.Consume(0).FireRequested && !firing.Consume(0.1).FireRequested, "Fire edge repeated");
        Check(!firing.Consume(0.25).FireRequested, "Timed-out input kept firing");
        Check(firing.Accept(2, 1, 0, true, 4, 0.3, true), "New fire rejected");
        firing.ClearControls();
        Check(firing.Consume(0.3) == TankArena.Gameplay.Input.TankInputIntent.None, "Life boundary retained controls");
        Check(!firing.Accept(2, 0, 0, false, 0, 0.4), "Life boundary reset replay protection");
        Check(firing.Accept(3, 0, 0, false, 0, 0.5), "Life boundary refused fresh intent");
        var flood = new NetworkIntentBuffer();
        int accepted = 0;
        for (int i = 1; i <= 100; i++) if (flood.Accept(i, 1, 0, false, 12, 0)) accepted++;
        Check(accepted == 12 && flood.Consume(0).LookYawDeltaDegrees == 12, "Flood bypassed packet/yaw budget");
        Check(flood.Accept(101, 0, 0, false, 0, 1), "Packet budget did not recover");
    }
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
