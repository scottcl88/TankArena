using Godot;
using TankArena.Gameplay.Input;
using TankArena.Gameplay.Movement;
using TankArena.Gameplay.Weapons;

namespace TankArena.Gameplay.Combat;

/// <summary>
/// Coordinates local player control with the reusable tank damage lifecycle.
/// The damage receiver owns destruction timing; this component owns pausing
/// player actions and returning the tank body to its configured spawn point.
/// </summary>
public partial class PlayerTankLifecycle : Node
{
    [Export]
    public NodePath TankPath { get; set; } = new("..");

    [Export]
    public NodePath DamageReceiverPath { get; set; } = new("../DamageReceiver");

    [Export]
    public NodePath InputReaderPath { get; set; } = new("../InputReader");

    [Export]
    public NodePath WeaponPath { get; set; } = new("../Weapon");

    [Export]
    public NodePath SpawnPointPath { get; set; } = new("../../Arena/PlayerSpawn");

    private TankMotor _tank = null!;
    private TankDamageReceiver _damageReceiver = null!;
    private TankInputReader _inputReader = null!;
    private TankWeapon _weapon = null!;
    private Node3D _spawnPoint = null!;
    private Transform3D _safeSpawnTransform;
    private bool _isConfigured;

    public override void _Ready()
    {
        _tank = GetNodeOrNull<TankMotor>(TankPath);
        _damageReceiver = GetNodeOrNull<TankDamageReceiver>(DamageReceiverPath);
        _inputReader = GetNodeOrNull<TankInputReader>(InputReaderPath);
        _weapon = GetNodeOrNull<TankWeapon>(WeaponPath);
        _spawnPoint = GetNodeOrNull<Node3D>(SpawnPointPath);

        if (_tank is null
            || _damageReceiver is null
            || _inputReader is null
            || _weapon is null
            || _spawnPoint is null)
        {
            GD.PushError(
                $"{Name} requires valid tank, damage receiver, input reader, " +
                "weapon, and spawn point paths.");
            return;
        }

        _damageReceiver.Destroyed += OnDestroyed;
        _damageReceiver.Respawned += OnRespawned;
        _safeSpawnTransform = _spawnPoint.GlobalTransform;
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
        _inputReader.SetReadingEnabled(false);
        _weapon.SetFiringEnabled(false);
        _tank.SetMovementEnabled(false);
    }

    private void OnRespawned()
    {
        var selector = GetNodeOrNull<ArenaSpawnSelector>("../../Arena/SpawnSelector");
        var opponent = GetNodeOrNull<Node3D>("../../PracticeBot");
        if (selector is not null && opponent is not null
            && selector.TrySelect(_tank, opponent, _safeSpawnTransform, out Transform3D selected))
            _safeSpawnTransform = selected;
        _tank.GlobalTransform = _safeSpawnTransform;
        Callable.From(CompleteRespawn).CallDeferred();
    }

    private void CompleteRespawn()
    {
        ResetTankToSafeSpawn();
        _inputReader.SetReadingEnabled(true);
        _weapon.SetFiringEnabled(true);
    }

    private void ResetTankToSafeSpawn()
    {
        _tank.SetMovementEnabled(false);
        _tank.GlobalTransform = _safeSpawnTransform;
        _tank.SetMovementEnabled(true);
    }
}
