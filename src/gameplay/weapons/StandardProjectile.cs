using Godot;
using TankArena.Gameplay.Combat;
using NumericsVector3 = System.Numerics.Vector3;

namespace TankArena.Gameplay.Weapons;

/// <summary>
/// Moves a finite-lifetime shell. World geometry reflects or passes it through;
/// only tank impacts, expiry, invalid launches, or explicit cleanup finish it.
/// </summary>
public partial class StandardProjectile : CharacterBody3D
{
    private const int MaximumCollisionsPerMove = 16;
    public event System.Action Finished;
    public event System.Action<TankDamageReceiver> TankDestroyed;
    public event System.Action<TankDamageReceiver, Vector3> ProtectedTankHit;
    public event System.Action<Vector3> Ricocheted;

    public TankWeaponTuning Tuning { get; set; } = null!;

    public float RemainingLifetimeSeconds => Mathf.Max(0, _remainingLifetimeSeconds);
    public int RicochetCount => _ricochetCount;

    public Vector3 TravelVelocity => _launched ? _direction * Mathf.Max(0, Tuning.ProjectileSpeed) : Vector3.Zero;

    private Vector3 _direction;
    private float _remainingLifetimeSeconds;
    private int _ricochetCount;
    private bool _launched;
    private bool _finished;

    public void Launch(Transform3D spawnTransform, Vector3 direction, CollisionObject3D shooter)
    {
        if (Tuning is null)
        {
            GD.PushError($"{Name} requires TankWeaponTuning before launch.");
            Finish();
            return;
        }

        Vector3 normalizedDirection = direction.Normalized();
        if (normalizedDirection.IsZeroApprox())
        {
            GD.PushError($"{Name} cannot launch with a zero direction.");
            Finish();
            return;
        }

        GlobalTransform = spawnTransform;
        _direction = normalizedDirection;
        AlignToDirection();
        _remainingLifetimeSeconds = Mathf.Max(0.0f, Tuning.ProjectileLifetimeSeconds);
        _ricochetCount = 0;
        _launched = true;

        // The barrel can protrude through nearby geometry even though the tank
        // body is blocked. Sweep the shell from the chamber to the muzzle first.
        GlobalPosition = new Vector3(shooter.GlobalPosition.X, spawnTransform.Origin.Y, shooter.GlobalPosition.Z);
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = GetNode<CollisionShape3D>("Collision").Shape,
            Transform = GlobalTransform, CollisionMask = CollisionMask,
            Exclude = new Godot.Collections.Array<Rid> { shooter.GetRid(), GetRid() }
        };
        var overlaps = GetWorld3D().DirectSpaceState.IntersectShape(query, 64);
        foreach (var overlap in overlaps)
        {
            if (overlap["collider"].AsGodotObject() is not CollisionObject3D body) continue;
            var receiver = body.GetNodeOrNull<TankDamageReceiver>("DamageReceiver");
            if (receiver != null)
            {
                if (receiver.TryDestroy()) TankDestroyed?.Invoke(receiver);
                else if (receiver.IsSpawnProtected) ProtectedTankHit?.Invoke(receiver, GlobalPosition);
                Finish();
                return;
            }
            // A shell already inside geometry has no meaningful impact normal.
            // Let it leave that body instead of absorbing it or inventing a bounce.
            AddCollisionExceptionWith(body);
        }
        AddCollisionExceptionWith(shooter);
        MoveProjectile(GlobalPosition.DistanceTo(spawnTransform.Origin));
        RemoveCollisionExceptionWith(shooter);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_launched)
        {
            return;
        }

        float deltaSeconds = (float)delta;
        _remainingLifetimeSeconds -= deltaSeconds;

        if (_remainingLifetimeSeconds <= 0.0f)
        {
            Finish();
            return;
        }

        float speed = Mathf.Max(0.0f, Tuning.ProjectileSpeed);
        MoveProjectile(speed * deltaSeconds);
    }

    private void MoveProjectile(float distance)
    {
        Vector3 remainingMotion = _direction * Mathf.Max(0.0f, distance);
        // Bound work in pathological geometry without ending a live shell.
        for (int collisionIndex = 0; collisionIndex < MaximumCollisionsPerMove; collisionIndex++)
        {
            if (remainingMotion.IsZeroApprox())
            {
                return;
            }

            var collision = MoveAndCollide(remainingMotion);
            if (collision is null)
            {
                return;
            }

            if (TryApplyTankHit(collision))
            {
                return;
            }

            float remainingDistance = collision.GetRemainder().Length();
            if (!TryRicochet(collision))
            {
                if (collision.GetCollider() is CollisionObject3D body)
                    AddCollisionExceptionWith(body);
                else return;
            }

            remainingMotion = _direction * remainingDistance;
        }
    }

    private bool TryApplyTankHit(KinematicCollision3D collision)
    {
        if (collision.GetCollider() is not Node collider)
        {
            return false;
        }

        TankDamageReceiver receiver =
            collider.GetNodeOrNull<TankDamageReceiver>("DamageReceiver");

        if (receiver is null)
        {
            return false;
        }

        if (receiver.TryDestroy()) TankDestroyed?.Invoke(receiver);
        else if (receiver.IsSpawnProtected) ProtectedTankHit?.Invoke(receiver, GlobalPosition);
        Finish();
        return true;
    }

    private bool TryRicochet(KinematicCollision3D collision)
    {
        if (collision.GetCollider() is RicochetSurface { ProjectilesPassThrough: true }
            || !ProjectileRicochetMath.CanRicochet(
                _ricochetCount,
                Tuning.MaxRicochets))
        {
            return false;
        }

        Vector3 normal = collision.GetNormal();
        NumericsVector3 reflected = ProjectileRicochetMath.Reflect(
            ToNumerics(_direction),
            ToNumerics(normal));

        if (reflected == NumericsVector3.Zero)
        {
            return false;
        }

        _direction = ToGodot(reflected);
        AlignToDirection();
        _ricochetCount++;
        GlobalPosition += normal * 0.002f;
        Ricocheted?.Invoke(GlobalPosition);
        return true;
    }

    private void Finish()
    {
        if (_finished) return;
        _finished = true;
        _launched = false;
        Visible = false;
        RemoveFromGroup("radar_projectiles");
        Finished?.Invoke();
        QueueFree();
    }

    private void AlignToDirection()
    {
        if (Mathf.Abs(_direction.Dot(Vector3.Up)) >= 0.999f)
        {
            return;
        }

        LookAt(GlobalPosition + _direction, Vector3.Up);
    }

    private static NumericsVector3 ToNumerics(Vector3 value)
    {
        return new NumericsVector3(value.X, value.Y, value.Z);
    }

    private static Vector3 ToGodot(NumericsVector3 value)
    {
        return new Vector3(value.X, value.Y, value.Z);
    }
}
