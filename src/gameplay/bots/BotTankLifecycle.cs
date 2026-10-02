using Godot;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Movement;
using TankArena.Gameplay.Weapons;

namespace TankArena.Gameplay.Bots;

/// <summary>
/// Pauses the practice bot while its shared damage receiver is in the
/// destroyed state. The receiver remains the source of respawn timing.
/// </summary>
public partial class BotTankLifecycle : Node
{
    [Export]
    public NodePath TankPath { get; set; } = new("..");

    [Export]
    public NodePath DamageReceiverPath { get; set; } = new("../DamageReceiver");

    [Export]
    public NodePath WeaponPath { get; set; } = new("../Weapon");

    private TankMotor _tank = null!;
    private TankDamageReceiver _damageReceiver = null!;
    private TankWeapon _weapon = null!;
    private BotController _controller = null!;
    private Transform3D _safeSpawnTransform;
    private bool _isConfigured;

    public override void _Ready()
    {
        _tank = GetNodeOrNull<TankMotor>(TankPath);
        _damageReceiver = GetNodeOrNull<TankDamageReceiver>(DamageReceiverPath);
        _weapon = GetNodeOrNull<TankWeapon>(WeaponPath);
        _controller = _tank?.GetNodeOrNull<BotController>("BotController");

        if (_tank is null || _damageReceiver is null || _weapon is null || _controller is null)
        {
            GD.PushError(
                $"{Name} requires valid tank, damage receiver, weapon, and bot controller paths.");
            return;
        }

        _damageReceiver.Destroyed += OnDestroyed;
        _damageReceiver.Respawned += OnRespawned;
        _safeSpawnTransform = _tank.GlobalTransform;
        _weapon.SetFiringEnabled(true);
        _isConfigured = true;
    }

    public override void _ExitTree()
    {
        if (!_isConfigured)
        {
            return;
        }

        _damageReceiver.Destroyed -= OnDestroyed;
        _damageReceiver.Respawned -= OnRespawned;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_isConfigured || _damageReceiver.IsDestroyed)
        {
            return;
        }

        Vector3 offset = _tank.GlobalPosition - _safeSpawnTransform.Origin;
        float planarDistance = new Vector2(offset.X, offset.Z).Length();
        if (TankLifecycleRules.IsOutsideRecoveryBounds(
                _tank.GlobalPosition.Y,
                planarDistance,
                _damageReceiver.Tuning.OutOfBoundsMinimumWorldY,
                _damageReceiver.Tuning.OutOfBoundsMaximumSpawnDistance))
        {
            ResetTankToSafeSpawn();
        }
    }

    private void OnDestroyed()
    {
        _controller.ResetNavigation();
        _weapon.SetFiringEnabled(false);
        _tank.SetMovementEnabled(false);
    }

    private void OnRespawned()
    {
        var selector = GetNodeOrNull<ArenaSpawnSelector>("../../Arena/SpawnSelector");
        var opponent = GetNodeOrNull<Node3D>("../../PlayerTank");
        if (selector is not null && opponent is not null
            && selector.TrySelect(_tank, opponent, _safeSpawnTransform, out Transform3D selected))
            _safeSpawnTransform = selected;
        _tank.GlobalTransform = _safeSpawnTransform;
        Callable.From(CompleteRespawn).CallDeferred();
    }

    private void CompleteRespawn()
    {
        ResetTankToSafeSpawn();
        _weapon.SetFiringEnabled(true);
    }

    private void ResetTankToSafeSpawn()
    {
        _controller.ResetNavigation();
        _tank.SetMovementEnabled(false);
        _tank.GlobalTransform = _safeSpawnTransform;
        _tank.SetMovementEnabled(true);
    }
}
