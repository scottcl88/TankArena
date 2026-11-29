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
    private ArenaSpawnSelector _selector = null!;
    private Node3D _opponent = null!;
    private Transform3D _safeSpawnTransform;
    private bool _isConfigured;
    private bool _checkInitialSpawn = true;

    public override void _Ready()
    {
        _tank = GetNodeOrNull<TankMotor>(TankPath);
        _damageReceiver = GetNodeOrNull<TankDamageReceiver>(DamageReceiverPath);
        _weapon = GetNodeOrNull<TankWeapon>(WeaponPath);
        _controller = _tank?.GetNodeOrNull<BotController>("BotController");
        _selector = GetNodeOrNull<ArenaSpawnSelector>("../../Arena/SpawnSelector");
        _opponent = GetNodeOrNull<Node3D>("../../PlayerTank");

        if (_tank is null || _damageReceiver is null || _weapon is null || _controller is null
            || _selector is null || _opponent is null)
        {
            GD.PushError(
                $"{Name} requires a tank, damage receiver, weapon, bot controller, spawn selector, and opponent.");
            return;
        }

        _damageReceiver.Destroyed += OnDestroyed;
        _damageReceiver.Respawned += OnRespawned;
        _damageReceiver.RespawnPlacement = TryPlaceRespawn;
        _safeSpawnTransform = _tank.GlobalTransform;
        _weapon.SetFiringEnabled(true);
        ProcessPhysicsPriority = _controller.ProcessPhysicsPriority - 1;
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
        _damageReceiver.RespawnPlacement = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_isConfigured || _damageReceiver.IsDestroyed)
        {
            return;
        }

        if (_checkInitialSpawn)
        {
            _checkInitialSpawn = false;
            if (!_selector.IsClear(_tank, _opponent, _safeSpawnTransform))
            {
                RecoverToClearSpawn();
                return;
            }
        }

        Vector3 offset = _tank.GlobalPosition - _safeSpawnTransform.Origin;
        float planarDistance = new Vector2(offset.X, offset.Z).Length();
        if (TankLifecycleRules.IsOutsideRecoveryBounds(
                _tank.GlobalPosition.Y,
                planarDistance,
                _damageReceiver.Tuning.OutOfBoundsMinimumWorldY,
                _damageReceiver.Tuning.OutOfBoundsMaximumSpawnDistance))
        {
            RecoverToClearSpawn();
        }
    }

    private void OnDestroyed()
    {
        _controller.ResetNavigation();
        _weapon.SetFiringEnabled(false);
        _tank.SetMovementEnabled(false);
    }

    private bool TryPlaceRespawn()
    {
        if (!_selector.TrySelect(_tank, _opponent, _safeSpawnTransform, out Transform3D selected))
            return false;

        _safeSpawnTransform = selected;
        _tank.GlobalTransform = selected;
        return true;
    }

    private void OnRespawned() => Callable.From(CompleteRespawn).CallDeferred();

    private void CompleteRespawn()
    {
        _tank.SetMovementEnabled(true);
        _weapon.SetFiringEnabled(true);
    }

    private void RecoverToClearSpawn()
    {
        _controller.ResetNavigation();
        _tank.SetMovementEnabled(false);
        if (_selector.IsClear(_tank, _opponent, _safeSpawnTransform))
        {
            _tank.GlobalTransform = _safeSpawnTransform;
            _tank.SetMovementEnabled(true);
        }
        else if (TryPlaceRespawn())
        {
            _tank.SetMovementEnabled(true);
        }
        else
        {
            _damageReceiver.CancelSpawnProtection();
            _damageReceiver.TryDestroy();
        }
    }
}
