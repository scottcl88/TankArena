using Godot;

namespace TankArena.Gameplay.Combat;

/// <summary>
/// Owns the prototype tank lifecycle after a one-hit projectile impact.
/// Presentation nodes and collision are kept separate from the hit decision.
/// </summary>
public partial class TankDamageReceiver : Node
{
    // Network replicas present state only; practice keeps its existing automatic lifecycle.
    public bool IsAuthoritative { get; set; } = true;
    public System.Func<bool> RespawnPlacement { get; set; }
    public float RespawnTimeRemaining => Mathf.Max(0, _respawnTimeRemaining);

    public void ApplyReplicaState(bool destroyed, bool protectedSpawn, float remaining, bool local)
    {
        bool newlyDestroyed = destroyed && !IsDestroyed;
        IsDestroyed = destroyed;
        IsSpawnProtected = protectedSpawn;
        SpawnProtectionTimeRemaining = protectedSpawn ? remaining : 0;
        _respawnTimeRemaining = destroyed ? remaining : 0;
        _visuals.Visible = !destroyed;
        _spawnProtectionVisual.Visible = protectedSpawn;
        if (newlyDestroyed) _flashTimeRemaining = Tuning.DestructionFlashSeconds;
        _destructionFlash.Visible = destroyed && _flashTimeRemaining > 0;
        _collision.SetDeferred(CollisionShape3D.PropertyName.Disabled, destroyed || !local);
    }

    [Signal]
    public delegate void DestroyedEventHandler();

    [Signal]
    public delegate void RespawnedEventHandler();

    [Signal]
    public delegate void SpawnProtectionEndedEventHandler();

    [Export]
    public TankLifecycleTuning Tuning { get; set; } = null!;

    [Export]
    public NodePath VisualsPath { get; set; } = new("../Visuals");

    [Export]
    public NodePath CollisionPath { get; set; } = new("../Collision");

    [Export]
    public NodePath DestructionFlashPath { get; set; } = new("../DestructionFlash");

    [Export]
    public NodePath SpawnProtectionVisualPath { get; set; } = new("../SpawnProtectionVisual");

    public bool IsDestroyed { get; private set; }

    public bool IsSpawnProtected { get; private set; }

    public float SpawnProtectionTimeRemaining { get; private set; }

    private Node3D _visuals = null!;
    private CollisionShape3D _collision = null!;
    private MeshInstance3D _destructionFlash = null!;
    private MeshInstance3D _spawnProtectionVisual = null!;
    private float _respawnTimeRemaining;
    private float _flashTimeRemaining;
    private bool _isConfigured;

    public override void _Ready()
    {
        _visuals = GetNodeOrNull<Node3D>(VisualsPath);
        _collision = GetNodeOrNull<CollisionShape3D>(CollisionPath);
        _destructionFlash = GetNodeOrNull<MeshInstance3D>(DestructionFlashPath);
        _spawnProtectionVisual =
            GetNodeOrNull<MeshInstance3D>(SpawnProtectionVisualPath);

        if (Tuning is null
            || _visuals is null
            || _collision is null
            || _destructionFlash is null
            || _spawnProtectionVisual is null)
        {
            GD.PushError(
                $"{Name} requires TankLifecycleTuning and valid visuals, collision, " +
                "destruction flash, and spawn protection visual paths.");
            SetPhysicsProcess(false);
            return;
        }

        _isConfigured = true;
        _destructionFlash.Visible = false;
        _spawnProtectionVisual.Visible = false;
        BeginSpawnProtection();
    }

    public bool TryDestroy()
    {
        if (!IsAuthoritative || !TankLifecycleRules.CanReceiveProjectileHit(
                _isConfigured,
                IsDestroyed,
                IsSpawnProtected))
        {
            return false;
        }

        IsDestroyed = true;
        IsSpawnProtected = false;
        SpawnProtectionTimeRemaining = 0.0f;
        _respawnTimeRemaining = Mathf.Max(0.0f, Tuning.RespawnDelaySeconds);
        _flashTimeRemaining = Mathf.Max(0.0f, Tuning.DestructionFlashSeconds);

        _visuals.Visible = false;
        _spawnProtectionVisual.Visible = false;
        _destructionFlash.Visible = _flashTimeRemaining > 0.0f;
        _collision.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);

        EmitSignal(SignalName.Destroyed);
        SetPhysicsProcess(true);
        return true;
    }

    public void CancelSpawnProtection()
    {
        if (IsSpawnProtected && !IsDestroyed)
        {
            EndSpawnProtection();
        }
    }

    public void RestartRound()
    {
        if (!IsAuthoritative || !_isConfigured) return;
        IsDestroyed = false;
        _respawnTimeRemaining = 0;
        _flashTimeRemaining = 0;
        _visuals.Visible = true;
        _destructionFlash.Visible = false;
        _collision.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
        BeginSpawnProtection();
        EmitSignal(SignalName.Respawned);
    }

    public override void _PhysicsProcess(double delta)
    {
        float deltaSeconds = (float)delta;
        if (!IsAuthoritative)
        {
            _flashTimeRemaining = Mathf.Max(0, _flashTimeRemaining - deltaSeconds);
            _destructionFlash.Visible = IsDestroyed && _flashTimeRemaining > 0;
            return;
        }

        if (IsDestroyed)
        {
            ProcessDestroyedState(deltaSeconds);
            return;
        }

        if (!IsSpawnProtected)
        {
            SetPhysicsProcess(false);
            return;
        }

        SpawnProtectionTimeRemaining = Mathf.Max(
            0.0f,
            SpawnProtectionTimeRemaining - deltaSeconds);
        if (SpawnProtectionTimeRemaining <= 0.0f)
        {
            EndSpawnProtection();
        }
    }

    private void ProcessDestroyedState(float deltaSeconds)
    {
        if (_flashTimeRemaining > 0.0f)
        {
            _flashTimeRemaining -= deltaSeconds;
            if (_flashTimeRemaining <= 0.0f)
            {
                _destructionFlash.Visible = false;
            }
        }

        _respawnTimeRemaining -= deltaSeconds;
        if (_respawnTimeRemaining <= 0.0f)
        {
            if (RespawnPlacement is null || RespawnPlacement()) Respawn();
        }
    }

    private void Respawn()
    {
        IsDestroyed = false;
        _respawnTimeRemaining = 0.0f;
        _flashTimeRemaining = 0.0f;

        _visuals.Visible = true;
        _destructionFlash.Visible = false;
        _collision.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);

        BeginSpawnProtection();
        EmitSignal(SignalName.Respawned);
    }

    private void BeginSpawnProtection()
    {
        SpawnProtectionTimeRemaining = Mathf.Max(
            0.0f,
            Tuning.SpawnProtectionSeconds);
        IsSpawnProtected = SpawnProtectionTimeRemaining > 0.0f;
        _spawnProtectionVisual.Visible = IsSpawnProtected;
        SetPhysicsProcess(IsSpawnProtected);
    }

    private void EndSpawnProtection()
    {
        IsSpawnProtected = false;
        SpawnProtectionTimeRemaining = 0.0f;
        _spawnProtectionVisual.Visible = false;
        EmitSignal(SignalName.SpawnProtectionEnded);
        SetPhysicsProcess(false);
    }
}
