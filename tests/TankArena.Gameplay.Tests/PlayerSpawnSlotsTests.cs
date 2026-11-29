using System;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class PlayerSpawnSlotsTests
{
    public static void Run()
    {
        var roster = new PlayerSpawnSlots(2);
        Check(!roster.TryAssign(1, new[] { 0 }, out _), "Server identity must not claim a remote slot");
        Check(!roster.TryAssign(2, Array.Empty<int>(), out _), "No clear slot must not spawn");
        Check(roster.TryAssign(2, new[] { -1, 2, 0 }, out int slot) && slot == 0, "Valid clear slot not assigned");
        Check(roster.TryAssign(2, new[] { 1 }, out slot) && slot == 0 && roster.Assignments.Count == 1, "Duplicate join created another tank");
        Check(roster.TryAssign(3, new[] { 0, 1 }, out slot) && slot == 1, "Occupied slot reused");
        Check(!roster.TryAssign(4, new[] { 0, 1 }, out _), "Capacity exceeded");
        Check(roster.Remove(2) && roster.Assignments.ContainsKey(3), "Leave removed another peer");
        Check(roster.TryAssign(4, new[] { 0, 1 }, out slot) && slot == 0, "Freed slot not reusable");
        Check(PlayerSpawnSlots.IsValidSnapshot(new[] { 3, 4 }, new[] { 1, 0 }, 2), "Valid roster rejected");
        Check(!PlayerSpawnSlots.IsValidSnapshot(null!, Array.Empty<int>(), 2), "Null peers accepted");
        Check(!PlayerSpawnSlots.IsValidSnapshot(Array.Empty<int>(), null!, 2), "Null slots accepted");
        Check(!PlayerSpawnSlots.IsValidSnapshot(new[] { 3, 3 }, new[] { 0, 1 }, 2), "Duplicate peer accepted");
        Check(!PlayerSpawnSlots.IsValidSnapshot(new[] { 3, 4 }, new[] { 0, 0 }, 2), "Overlapping slot accepted");
        Check(!PlayerSpawnSlots.IsValidSnapshot(new[] { 1 }, new[] { 0 }, 2), "Reserved peer accepted");
        Check(!PlayerSpawnSlots.IsValidSnapshot(new[] { 3 }, new[] { 2 }, 2), "Invalid slot accepted");
        Check(!PlayerSpawnSlots.IsValidSnapshot(new[] { 3 }, Array.Empty<int>(), 2), "Malformed arrays accepted");
        Check(!PlayerSpawnSlots.IsValidSnapshot(new[] { 2, 3, 4 }, new[] { 0, 1, 2 }, 2), "Oversized roster accepted");
        roster.Clear();
        Check(roster.Assignments.Count == 0, "Session reset retained players");
    }
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
