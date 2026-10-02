using Godot;

namespace TankArena.Gameplay.Combat;

/// <summary>Ranks authored, ground-level spawn markers after checking current physics clearance.</summary>
public partial class ArenaSpawnSelector : Node
{
    [Export] public float PreferredOpponentDistance { get; set; } = 24;
    [Export] public float CoverBonus { get; set; } = 12;
    [Export] public float RepeatPenalty { get; set; } = 8;
    [Export] public float ProjectileClearance { get; set; } = 8;

    public bool TrySelect(CharacterBody3D tank, Node3D opponent, Transform3D previous, out Transform3D result)
    {
        result = previous;
        float bestScore = float.NegativeInfinity;
        var space = tank.GetWorld3D().DirectSpaceState;
        // Conservative square encloses the tank at every authored spawn heading.
        using var shape = new BoxShape3D { Size = new Vector3(4, 1.3f, 4) };
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape, CollisionMask = 1,
            Exclude = new Godot.Collections.Array<Rid> { tank.GetRid() }
        };
        foreach (Node node in GetTree().GetNodesInGroup("arena_spawn"))
        {
            if (node is not Node3D marker) continue;
            Vector3 position = marker.GlobalPosition;
            query.Transform = new Transform3D(Basis.Identity, position + Vector3.Up * 0.8f);
            if (space.IntersectShape(query, 1).Count > 0) continue;
            using var groundRay = PhysicsRayQueryParameters3D.Create(position + Vector3.Up * 0.2f,
                position - Vector3.Up * 0.4f, 1, query.Exclude);
            if (space.IntersectRay(groundRay).Count == 0) continue;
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
            result = marker.GlobalTransform;
        }
        return !float.IsNegativeInfinity(bestScore);
    }
}
