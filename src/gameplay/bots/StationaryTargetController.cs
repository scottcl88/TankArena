using System;
using Godot;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Input;
using TankArena.Gameplay.Weapons;

namespace TankArena.Gameplay.Bots;

/// <summary>A fixed practice target that fires occasional standard shells along its placed heading.</summary>
public partial class StationaryTargetController : Node, ITankIntentSource
{
    [Export] public float MinimumShotIntervalSeconds { get; set; } = 4f;
    [Export] public float MaximumShotIntervalSeconds { get; set; } = 6f;
    [Export] public int RandomSeed { get; set; } = 117;

    public TankInputIntent CurrentIntent => TankInputIntent.None;
    public int TotalShotsFired { get; private set; }
    public float NextShotSeconds => _nextShotSeconds;

    private StaticBody3D _tank = null!;
    private TankDamageReceiver _damage = null!;
    private TankWeapon _weapon = null!;
    private Random _random = null!;
    private float _nextShotSeconds;

    public override void _Ready()
    {
        _tank = GetParentOrNull<StaticBody3D>();
        _damage = GetNodeOrNull<TankDamageReceiver>("../DamageReceiver");
        _weapon = GetNodeOrNull<TankWeapon>("../Weapon");
        if (_tank is null || _damage is null || _weapon is null
            || MinimumShotIntervalSeconds <= 0
            || MaximumShotIntervalSeconds < MinimumShotIntervalSeconds)
        {
            GD.PushError("Stationary target requires a body, weapon, damage receiver, and valid timing.");
            SetPhysicsProcess(false);
            return;
        }

        _random = new Random(unchecked(RandomSeed + StableNameHash(_tank.Name.ToString())));
        ScheduleNextShot();
        _nextShotSeconds *= 0.6f;
        _damage.Respawned += OnRespawned;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_damage.IsDestroyed || _damage.IsSpawnProtected) return;

        _nextShotSeconds -= (float)delta;
        if (_nextShotSeconds > 0) return;
        ScheduleNextShot();
        if (_weapon.TryFire()) TotalShotsFired++;
    }

    private void ScheduleNextShot()
    {
        _nextShotSeconds = Mathf.Lerp(MinimumShotIntervalSeconds, MaximumShotIntervalSeconds,
            (float)_random.NextDouble());
    }

    private void OnRespawned()
    {
        ScheduleNextShot();
        _nextShotSeconds = Mathf.Max(_nextShotSeconds * 0.6f, 1f);
    }

    public override void _ExitTree()
    {
        if (_damage is not null) _damage.Respawned -= OnRespawned;
    }

    private static int StableNameHash(string name)
    {
        int hash = 17;
        foreach (char c in name) hash = unchecked(hash * 31 + c);
        return hash;
    }
}
