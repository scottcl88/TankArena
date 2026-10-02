using System;
using System.Collections.Generic;
using Godot;

namespace TankArena.Gameplay.Bots;

/// <summary>Ground routes sampled from this arena's colliders, shared by practice bots.</summary>
public partial class ArenaNavigation : Node3D
{
    [Export] public Vector2 GridMinimum { get; set; } = new(-28.5f, -28.5f);
    [Export] public int GridWidth { get; set; } = 39;
    [Export] public int GridHeight { get; set; } = 39;
    [Export] public float CellSize { get; set; } = 1.5f;
    [Export] public float TankClearanceRadius { get; set; } = 2.0f;
    [Export] public float EndpointSearchRadius { get; set; } = 4.5f;
    [Export] public float GroundHeight { get; set; }
    public int WalkableCellCount { get; private set; }
    private bool[] _walkable = Array.Empty<bool>();
    private readonly Godot.Collections.Array<Rid> _movingTanks = new();

    public Vector3[] FindRoute(Vector3 from, Vector3 destination)
    {
        EnsureBuilt();
        int start = NearestCell(from, true), goal = NearestCell(destination, false);
        int[] cells = BotPathRules.FindPath(_walkable, GridWidth, GridHeight, start, goal);
        if (cells.Length == 0) return Array.Empty<Vector3>();
        var route = new List<Vector3>();
        Vector3 anchor = from;
        int cursor = 0;
        while (cursor < cells.Length)
        {
            int furthest = cursor;
            for (int i = cells.Length - 1; i > cursor; i--)
                if (CanTravel(anchor, CellPosition(cells[i]))) { furthest = i; break; }
            Vector3 waypoint = CellPosition(cells[furthest]);
            if (!CanTravel(anchor, waypoint)) return Array.Empty<Vector3>();
            route.Add(waypoint);
            anchor = waypoint;
            cursor = furthest + 1;
        }
        return route.ToArray();
    }

    public bool CanTravel(Vector3 from, Vector3 to)
    {
        using var shape = new CylinderShape3D { Radius = TankClearanceRadius, Height = 1.3f };
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape, CollisionMask = 1, Exclude = _movingTanks,
            Transform = new Transform3D(Basis.Identity, new Vector3(from.X, GroundHeight + 0.8f, from.Z)),
            Motion = new Vector3(to.X - from.X, 0, to.Z - from.Z)
        };
        var space = GetWorld3D().DirectSpaceState;
        if (space.IntersectShape(query, 1).Count > 0) return false;
        float[] fractions = space.CastMotion(query);
        return fractions.Length > 0 && fractions[0] >= 0.999f;
    }

    public bool CanDodgeJump(Vector3 position, Vector3 velocity, float jumpVelocity, float gravity)
    {
        EnsureBuilt();
        if (gravity <= 0 || jumpVelocity <= 0 || Math.Abs(position.Y - GroundHeight) > 0.3f) return false;
        float flightSeconds = 2 * jumpVelocity / gravity;
        Vector3 landing = position + new Vector3(velocity.X, 0, velocity.Z) * flightSeconds;
        if (!CanTravel(position, landing) || !HasGround(landing)) return false;
        // Sweep the entire jump envelope, including the start. CastMotion alone
        // ignores shapes already overlapping the query and can miss a low ceiling.
        float envelopeHeight = 1.35f + jumpVelocity * jumpVelocity / (2 * gravity) + 0.1f;
        using var shape = new CylinderShape3D { Radius = TankClearanceRadius, Height = envelopeHeight };
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape, CollisionMask = 1, Exclude = _movingTanks,
            Transform = new Transform3D(Basis.Identity, position + Vector3.Up * (envelopeHeight / 2 + 0.05f)),
            Motion = new Vector3(landing.X - position.X, 0, landing.Z - position.Z)
        };
        var space = GetWorld3D().DirectSpaceState;
        if (space.IntersectShape(query, 1).Count > 0) return false;
        var fractions = space.CastMotion(query);
        return fractions.Length > 0 && fractions[0] >= 0.999f;
    }

    private void EnsureBuilt()
    {
        if (_walkable.Length > 0) return;
        if (GridWidth <= 0 || GridHeight <= 0 || GridWidth > 128 || GridHeight > 128
            || CellSize <= 0 || TankClearanceRadius <= 0)
            throw new InvalidOperationException("Invalid bounded arena navigation grid.");
        foreach (string group in new[] { "radar_self", "radar_targets" })
            foreach (Node node in GetTree().GetNodesInGroup(group))
                if (node is CharacterBody3D tank) _movingTanks.Add(tank.GetRid());
        _walkable = new bool[GridWidth * GridHeight];
        // Extra half-cell diagonal clearance makes adjacent grid edges conservative.
        // A tall column treats decks/ramps as obstacles; elevation routes are out of scope.
        using var shape = new CylinderShape3D { Radius = TankClearanceRadius + CellSize * 0.707107f, Height = 4 };
        using var query = new PhysicsShapeQueryParameters3D { Shape = shape, CollisionMask = 1, Exclude = _movingTanks };
        var space = GetWorld3D().DirectSpaceState;
        for (int i = 0; i < _walkable.Length; i++)
        {
            Vector3 position = CellPosition(i);
            query.Transform = new Transform3D(Basis.Identity, position + Vector3.Up * 2);
            _walkable[i] = space.IntersectShape(query, 1).Count == 0 && HasGround(position);
            if (_walkable[i]) WalkableCellCount++;
        }
    }

    private bool HasGround(Vector3 position)
    {
        using var ray = PhysicsRayQueryParameters3D.Create(
            new Vector3(position.X, GroundHeight + 0.25f, position.Z),
            new Vector3(position.X, GroundHeight - 0.25f, position.Z), 1, _movingTanks);
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count > 0;
    }

    private int NearestCell(Vector3 position, bool requireConnection)
    {
        int best = -1;
        float distance = EndpointSearchRadius * EndpointSearchRadius;
        for (int i = 0; i < _walkable.Length; i++)
        {
            if (!_walkable[i]) continue;
            Vector3 point = CellPosition(i);
            float candidate = new Vector2(point.X - position.X, point.Z - position.Z).LengthSquared();
            if (candidate > distance || (requireConnection && !CanTravel(position, point))) continue;
            distance = candidate;
            best = i;
        }
        return best;
    }

    private Vector3 CellPosition(int index) => new(GridMinimum.X + index % GridWidth * CellSize,
        GroundHeight + 0.05f, GridMinimum.Y + index / GridWidth * CellSize);
}
