using System.Collections.Generic;

namespace TankArena.Networking;

/// <summary>Server-owned bounded peer/slot assignments; no client-selected identity or transform.</summary>
public sealed class PlayerSpawnSlots
{
    public Dictionary<int, int> Assignments { get; } = new();
    public int Capacity { get; }

    public PlayerSpawnSlots(int capacity) => Capacity = capacity;

    public bool TryAssign(int peer, IReadOnlyList<int> clearSlots, out int slot)
    {
        slot = -1;
        if (peer <= 1) return false;
        if (Assignments.TryGetValue(peer, out slot)) return true;
        if (Assignments.Count >= Capacity) return false;
        foreach (int candidate in clearSlots)
        {
            if (candidate < 0 || candidate >= Capacity || Assignments.ContainsValue(candidate)) continue;
            slot = candidate;
            Assignments.Add(peer, slot);
            return true;
        }
        slot = -1;
        return false;
    }

    public bool Remove(int peer) => Assignments.Remove(peer);
    public void Clear() => Assignments.Clear();

    public static bool IsValidSnapshot(int[] peers, int[] slots, int capacity)
    {
        if (peers is null || slots is null || peers.Length != slots.Length || peers.Length > capacity) return false;
        var peerSet = new HashSet<int>();
        var slotSet = new HashSet<int>();
        for (int i = 0; i < peers.Length; i++)
            if (peers[i] <= 1 || slots[i] < 0 || slots[i] >= capacity
                || !peerSet.Add(peers[i]) || !slotSet.Add(slots[i])) return false;
        return true;
    }
}
