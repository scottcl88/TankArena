using Godot;
using TankArena.Gameplay.Movement;

namespace TankArena.Gameplay.Combat;

/// <summary>Ranks authored, ground-level spawn markers after checking current physics clearance.</summary>
public partial class ArenaSpawnSelector : Node
{
    private const float SpawnFootprint = 4;
    private const float FloorProbeDistance = 0.12f;

    [Export] public float PreferredOpponentDistance { get; set; } = 24;
    [Export] public float CoverBonus { get; set; } = 12;
    [Export] public float RepeatPenalty { get; set; } = 8;
    [Export] public float ProjectileClearance { get; set; } = 8;

    public bool IsClear(TankMotor tank, Node3D opponent, Transform3D pose)
    {
        var collider = tank.GetNode<CollisionShape3D>(tank.CollisionShapePath);
        using var shape = CreateClearanceShape(collider);
        using var query = CreateClearanceQuery(tank, shape);
        return IsClear(tank, opponent, pose, collider, tank.GetWorld3D().DirectSpaceState, query);
    }

    public bool TrySelect(TankMotor tank, Node3D opponent, Transform3D previous, out Transform3D result)
    {
        result = previous;
        float bestScore = float.NegativeInfinity;
        var space = tank.GetWorld3D().DirectSpaceState;
        var collider = tank.GetNode<CollisionShape3D>(tank.CollisionShapePath);
        using var shape = CreateClearanceShape(collider);
        using var query = CreateClearanceQuery(tank, shape);
        foreach (Node node in GetTree().GetNodesInGroup("arena_spawn"))
        {
            if (node is not Node3D marker) continue;
            Transform3D pose = marker.GlobalTransform;
            if (!IsClear(tank, opponent, pose, collider, space, query)) continue;
            Vector3 position = pose.Origin;
            using var sightRay = PhysicsRayQueryParameters3D.Create(position + Vector3.Up,
                opponent.GlobalPosition + Vector3.Up, 1, query.Exclude);
            var hit = space.IntersectRay(sightRay);
            bool covered = hit.Count > 0 && hit["collider"].AsGodotObject() is StaticBody3D;
            float shotDistance = float.PositiveInfinity;
            foreach (Node shot in GetTree().GetNodesInGroup("radar_projectiles"))
                if (shot is Node3D projectile)
                    shotDistance = Mathf.Min(shotDistance, position.DistanceTo(projectile.GlobalPosition));
            float distance = new Vector2(position.X - opponent.GlobalPosition.X, position.Z - opponent.GlobalPosition.Z).Length();
            float score = SpawnSelectionRules.Score(distance, covered,
                position.DistanceTo(previous.Origin) < 1, shotDistance,
                PreferredOpponentDistance, CoverBonus, RepeatPenalty, ProjectileClearance);
            if (score <= bestScore) continue;
            bestScore = score;
            result = pose;
        }
        return !float.IsNegativeInfinity(bestScore);
    }

    private static BoxShape3D CreateClearanceShape(CollisionShape3D collider) =>
        new() { Size = new Vector3(SpawnFootprint, ((BoxShape3D)collider.Shape).Size.Y, SpawnFootprint) };

    private static PhysicsShapeQueryParameters3D CreateClearanceQuery(TankMotor tank, BoxShape3D shape) =>
        new()
        {
            Shape = shape,
            CollisionMask = tank.CollisionMask,
            Exclude = new Godot.Collections.Array<Rid> { tank.GetRid() }
        };

    private static bool IsClear(TankMotor tank, Node3D opponent, Transform3D pose, CollisionShape3D collider,
        PhysicsDirectSpaceState3D space, PhysicsShapeQueryParameters3D query)
    {
        Vector3 position = pose.Origin;
        Vector3 separation = position - opponent.GlobalPosition;
        // A newly respawned opponent may still be waiting for its deferred collision enable.
        if (opponent.GetNodeOrNull<TankDamageReceiver>("DamageReceiver") is { IsDestroyed: false }
            && Mathf.Abs(separation.Y) < ((BoxShape3D)collider.Shape).Size.Y
            && new Vector2(separation.X, separation.Z).LengthSquared() < SpawnFootprint * SpawnFootprint)
            return false;

        query.Transform = new Transform3D(Basis.Identity, pose * collider.Position);
        if (space.IntersectShape(query, 1).Count > 0) return false;

        using var groundRay = PhysicsRayQueryParameters3D.Create(position + Vector3.Up * FloorProbeDistance,
            position - Vector3.Up * FloorProbeDistance, query.CollisionMask, query.Exclude);
        var ground = space.IntersectRay(groundRay);
        return ground.Count > 0 && ground["collider"].AsGodotObject() is StaticBody3D
            && ground["normal"].AsVector3().Y >= Mathf.Cos(tank.FloorMaxAngle);
    }
}
