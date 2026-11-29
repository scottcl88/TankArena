using Godot;
using System.Collections.Generic;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Input;

namespace TankArena.Gameplay.Weapons;

/// <summary>
/// Converts fire intent into standard projectile creation under explicit
/// cooldown and active-projectile rules.
/// </summary>
public partial class TankWeapon : Node
{
    public event System.Action<StandardProjectile> ProjectileCreated;
    public Node ProjectileParent { get; set; }
    [Export]
    public TankWeaponTuning Tuning { get; set; } = null!;

    [Export]
    public PackedScene ProjectileScene { get; set; } = null!;

    [Export]
    public NodePath MuzzlePath { get; set; } = new("../Muzzle");

    [Export]
    public NodePath IntentSourcePath { get; set; } = new("../InputReader");

    [Export]
    public NodePath DamageReceiverPath { get; set; } = new("../DamageReceiver");

    private readonly Dictionary<int, StandardProjectile> _shots = new();
    public int ActiveProjectileCount => _shots.Count;
    public int AvailableShotCount => System.Math.Max(0, Tuning.MaxActiveProjectiles - ActiveProjectileCount);
    public float CooldownRemainingSeconds => _cooldownRemainingSeconds;
    public float CooldownProgress => Tuning.FireCooldownSeconds <= 0 ? 1
        : Mathf.Clamp(1 - _cooldownRemainingSeconds / Tuning.FireCooldownSeconds, 0, 1);
    public bool IsSlotAvailable(int slot) => !_shots.ContainsKey(slot);
    public float SlotRecoveryProgress(int slot) => !_shots.TryGetValue(slot, out var shot) ? 1
        : Mathf.Clamp(1 - shot.RemainingLifetimeSeconds / Mathf.Max(0.001f, Tuning.ProjectileLifetimeSeconds), 0, 1);
    public float NextSlotMaximumWaitSeconds
    {
        get
        {
            if (AvailableShotCount > 0) return 0;
            float remaining = Tuning.ProjectileLifetimeSeconds;
            foreach (var shot in _shots.Values) remaining = Mathf.Min(remaining, shot.RemainingLifetimeSeconds);
            return remaining;
        }
    }

    public bool IsFiringEnabled { get; private set; } = true;

    private ITankIntentSource _intentSource = null!;
    private Node3D _muzzle = null!;
    private TankDamageReceiver _damageReceiver = null!;
    private float _cooldownRemainingSeconds;

    public override void _Ready()
    {
        Node intentSourceNode = GetNodeOrNull<Node>(IntentSourcePath);
        _intentSource = intentSourceNode as ITankIntentSource;
        _muzzle = GetNodeOrNull<Node3D>(MuzzlePath);
        _damageReceiver = GetNodeOrNull<TankDamageReceiver>(DamageReceiverPath);

        if (_intentSource is null
            || _muzzle is null
            || _damageReceiver is null
            || Tuning is null
            || ProjectileScene is null)
        {
            GD.PushError(
                $"{Name} requires an ITankIntentSource, valid MuzzlePath and " +
                "DamageReceiverPath values, TankWeaponTuning, and a projectile scene.");
            IsFiringEnabled = false;
            SetPhysicsProcess(false);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        _cooldownRemainingSeconds = TankWeaponRules.StepCooldown(
            _cooldownRemainingSeconds,
            (float)delta);

        if (_intentSource.CurrentIntent.FireRequested)
        {
            TryFire();
        }
    }

    public bool TryFire()
    {
        if (!IsFiringEnabled
            || _damageReceiver.IsDestroyed
            || !TankWeaponRules.CanFire(
                _cooldownRemainingSeconds,
                ActiveProjectileCount,
                Tuning.MaxActiveProjectiles))
        {
            return false;
        }

        Node instance = ProjectileScene.Instantiate();
        if (instance is not StandardProjectile projectile)
        {
            GD.PushError($"{Name} projectile scene root must use StandardProjectile.");
            instance.QueueFree();
            return false;
        }

        _damageReceiver.CancelSpawnProtection();
        projectile.Tuning = Tuning;
        int slot = 0;
        while (_shots.ContainsKey(slot)) slot++;
        int capturedSlot = slot;
        projectile.Finished += () => ReleaseShot(capturedSlot, projectile);
        // Handles external cleanup too. A late exit must not clear a reused slot.
        projectile.TreeExited += () => ReleaseShot(capturedSlot, projectile);
        _shots.Add(slot, projectile);
        _cooldownRemainingSeconds = Mathf.Max(0.0f, Tuning.FireCooldownSeconds);

        // An embedded server must keep physical shells in its own viewport/world.
        Node projectileParent = ProjectileParent ?? GetTree().CurrentScene ?? GetTree().Root;
        projectileParent.AddChild(projectile);
        ProjectileCreated?.Invoke(projectile);
        projectile.Launch(
            _muzzle.GlobalTransform,
            -_muzzle.GlobalTransform.Basis.Z,
            GetParent<CollisionObject3D>());
        return true;
    }

    private void ReleaseShot(int slot, StandardProjectile projectile)
    {
        if (_shots.TryGetValue(slot, out var current) && ReferenceEquals(current, projectile))
            _shots.Remove(slot);
    }

    public void SetFiringEnabled(bool enabled)
    {
        IsFiringEnabled = enabled;
        _cooldownRemainingSeconds = 0.0f;
        SetPhysicsProcess(enabled);
    }

}
