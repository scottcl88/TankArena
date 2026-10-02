using System;
using System.Collections.Generic;

namespace TankArena.Gameplay.Bots;

/// <summary>Small bounded A* over a clearance grid. No diagonal corner cutting.</summary>
public static class BotPathRules
{
    public static int[] FindPath(bool[] walkable, int width, int height, int start, int goal)
    {
        if (width <= 0 || height <= 0 || (long)width * height != walkable.Length
            || start < 0 || goal < 0 || start >= walkable.Length || goal >= walkable.Length
            || !walkable[start] || !walkable[goal]) return Array.Empty<int>();
        var frontier = new PriorityQueue<int, float>();
        var costs = new float[walkable.Length];
        var parents = new int[walkable.Length];
        var closed = new bool[walkable.Length];
        Array.Fill(costs, float.PositiveInfinity);
        Array.Fill(parents, -1);
        costs[start] = 0;
        frontier.Enqueue(start, 0);
        while (frontier.TryDequeue(out int current, out _))
        {
            if (closed[current]) continue;
            if (current == goal)
            {
                var path = new List<int>();
                for (int node = goal; node >= 0; node = parents[node]) path.Add(node);
                path.Reverse();
                return path.ToArray();
            }
            closed[current] = true;
            int x = current % width, z = current / width;
            for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dz == 0) continue;
                int nx = x + dx, nz = z + dz;
                if (nx < 0 || nz < 0 || nx >= width || nz >= height) continue;
                int next = nz * width + nx;
                if (!walkable[next] || closed[next]) continue;
                bool diagonal = dx != 0 && dz != 0;
                if (diagonal && (!walkable[z * width + nx] || !walkable[nz * width + x])) continue;
                float cost = costs[current] + (diagonal ? 1.41421356f : 1);
                if (cost >= costs[next]) continue;
                costs[next] = cost;
                parents[next] = current;
                float gx = nx - goal % width, gz = nz - goal / width;
                frontier.Enqueue(next, cost + MathF.Sqrt(gx * gx + gz * gz));
            }
        }
        return Array.Empty<int>();
    }
}
