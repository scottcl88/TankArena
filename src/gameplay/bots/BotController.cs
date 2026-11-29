using Godot;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Input;
using TankArena.Gameplay.Movement;
using TankArena.Gameplay.Weapons;

namespace TankArena.Gameplay.Bots;

/// <summary>
/// Produces intent for the first moving practice opponent. The bot uses
/// the same motor, weapon, projectile, damage, and radar contracts as the
/// player while advanced navigation remains intentionally deferred.
/// </summary>
public partial class BotController : Node, ITankIntentSource
{
    [Export]
    public BotControllerTuning Tuning { get; set; } = null!;

    [Export]
    public NodePath TargetPath { get; set; } = new("../../PlayerTank");

    [Export]
    public NodePath DamageReceiverPath { get; set; } = new("../DamageReceiver");

    [Export]
    public NodePath SightRayPath { get; set; } = new("../SightRay");

    public TankInputIntent CurrentIntent { get; private set; } = TankInputIntent.None;

    public bool IsOperational { get; private set; }

    public float TargetDistance { get; private set; }

    public float HeadingErrorDegrees { get; private set; }

    public bool HasVisibleTarget { get; private set; }

    public bool IsRecovering => _recovery.IsRecovering;
    public double StuckSeconds => _recovery.StuckSeconds;
    public double RecoverySecondsRemaining => _recovery.RecoverySecondsRemaining;

    public string BehaviorState { get; private set; } = "Patrol";
    public double ReactionSecondsRemaining => System.Math.Max(0, Tuning.ReactionSeconds - _awareness.VisibleSeconds);
    private readonly BotAwarenessRules _awareness = new();
    private System.Random _aimRandom = null!;
    private float _aimOffset;
    private Node3D[] _patrolPoints = System.Array.Empty<Node3D>();
    private int _patrolIndex;
    private double _patrolSeconds;

    public int RouteWaypointCount => System.Math.Max(0, _route.Length - _routeIndex);
    public string NavigationState { get; private set; } = "Idle";
    public bool DodgeRequested { get; private set; }
    public float ThreatImpactSeconds { get; private set; } = float.PositiveInfinity;
    public double DodgeCooldownRemaining => _dodge.CooldownRemaining;
    public int DodgeJumpCount { get; private set; }
    private ArenaNavigation _navigation = null!;
    private Vector3[] _route = System.Array.Empty<Vector3>();
    private int _routeIndex;
    private Vector3 _routeGoal;
    private double _routeRefreshRemaining;
    private readonly BotDodgeRules _dodge = new();
    private System.Random _dodgeRandom = null!;

    private readonly BotRecoveryRules _recovery = new();

    private TankMotor _tank = null!;
    private Node3D _target = null!;
    private Node3D _targetCollision = null!;
    private TankDamageReceiver _damageReceiver = null!;
    private TankDamageReceiver _targetDamageReceiver = null!;
    private RayCast3D _sightRay = null!;

    public override void _Ready()
    {
        _navigation = GetNodeOrNull<ArenaNavigation>("../../Arena/Navigation");
        _tank = GetParent() as TankMotor;
        _target = GetNodeOrNull<Node3D>(TargetPath);
        _targetCollision = _target?.GetNodeOrNull<Node3D>("Collision");
        _damageReceiver = GetNodeOrNull<TankDamageReceiver>(DamageReceiverPath);
        _targetDamageReceiver =
            _target?.GetNodeOrNull<TankDamageReceiver>("DamageReceiver");
        _sightRay = GetNodeOrNull<RayCast3D>(SightRayPath);

        if (_navigation is null || _tank is null
            || _target is null
            || _targetCollision is null
            || _damageReceiver is null
            || _targetDamageReceiver is null
            || _sightRay is null
            || Tuning is null)
        {
            GD.PushError(
                $"{Name} requires a parent tank, target tank and collision, " +
                "both damage receivers, sight ray, arena navigation, and BotControllerTuning.");
            CurrentIntent = TankInputIntent.None;
            SetPhysicsProcess(false);
            return;
        }

        _aimRandom = new System.Random(Tuning.AimSeed);
        _dodgeRandom = new System.Random(Tuning.DodgeSeed);
        var points = GetTree().GetNodesInGroup("bot_patrol");
        _patrolPoints = new Node3D[points.Count];
        for (int i = 0; i < points.Count; i++) _patrolPoints[i] = (Node3D)points[i];
        IsOperational = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_damageReceiver.IsDestroyed)
        {
            ResetNavigation();
            return;
        }

        Vector3 forward = -_tank.GlobalTransform.Basis.Z;
        forward.Y = 0;
        Vector3 actualDirection = _target.GlobalPosition - _tank.GlobalPosition;
        actualDirection.Y = 0;
        float actualAngle = actualDirection.IsZeroApprox() ? 0 : Mathf.RadToDeg(
            forward.Normalized().AngleTo(actualDirection.Normalized()));
        bool targetAvailable = !_targetDamageReceiver.IsDestroyed
            && !_targetDamageReceiver.IsSpawnProtected && !_damageReceiver.IsSpawnProtected;
        if (!targetAvailable) _awareness.Reset();
        bool visible = targetAvailable && actualDirection.Length() <= Tuning.SightRange
            && actualAngle <= Tuning.FieldOfViewDegrees * 0.5f && HasLineOfSight();
        // Hidden coordinates are never passed to the awareness state.
        Vector3 observed = visible ? _target.GlobalPosition : Vector3.Zero;
        if (_awareness.Step(visible,
            new System.Numerics.Vector3(observed.X, observed.Y, observed.Z), delta,
            Tuning.ReactionSeconds, Tuning.ObservationIntervalSeconds, Tuning.MemorySeconds))
        {
            _aimOffset = ((float)_aimRandom.NextDouble() * 2 - 1) * Tuning.AimErrorDegrees;
        }

        HasVisibleTarget = visible;
        Vector3 destination;
        if (_awareness.HasMemory)
        {
            var last = _awareness.LastSeenPosition;
            destination = new Vector3(last.X, last.Y, last.Z);
            BehaviorState = visible ? (_awareness.CanEngage ? "Engage" : "Spotting") : "Search";
            _patrolSeconds = 0;
        }
        else
        {
            BehaviorState = "Patrol";
            _patrolSeconds += delta;
            destination = _patrolPoints.Length > 0 ? _patrolPoints[_patrolIndex].GlobalPosition : _tank.GlobalPosition;
            if (_patrolPoints.Length > 0 && (PlanarDistance(destination, _tank.GlobalPosition) < Tuning.PatrolArrivalDistance
                || _patrolSeconds >= Tuning.PatrolLegSeconds))
            {
                _patrolIndex = (_patrolIndex + 1) % _patrolPoints.Length;
                _patrolSeconds = 0;
                destination = _patrolPoints[_patrolIndex].GlobalPosition;
            }
        }

        Vector3 targetDirection = destination - _tank.GlobalPosition;
        targetDirection.Y = 0;
        float targetDistance = targetDirection.Length();
        float headingErrorDegrees = targetDirection.IsZeroApprox() ? 0 : -Mathf.RadToDeg(
            forward.Normalized().SignedAngleTo(targetDirection.Normalized(), Vector3.Up));
        if (visible) headingErrorDegrees += _aimOffset;
        float turn = BotSteeringRules.GetTurnInput(headingErrorDegrees, Tuning.FullTurnErrorDegrees);
        float throttle = visible
            ? (_awareness.CanEngage ? BotSteeringRules.GetThrottleInput(targetDistance,
                Tuning.RetreatDistance, Tuning.ApproachDistance, Tuning.ApproachThrottle, Tuning.RetreatThrottle) : 0)
            : (targetDistance > Tuning.PatrolArrivalDistance ? Tuning.PatrolThrottle : 0);
        float intendedThrottle = throttle;
        NavigationState = "Hold range";
        float steeringError = headingErrorDegrees;
        if (throttle > 0 || !visible)
        {
            if (TryFollowRoute(destination, delta, out Vector3 waypoint))
            {
                Vector3 direction = waypoint - _tank.GlobalPosition;
                direction.Y = 0;
                steeringError = direction.IsZeroApprox() ? 0 : -Mathf.RadToDeg(
                    forward.Normalized().SignedAngleTo(direction.Normalized(), Vector3.Up));
                turn = BotSteeringRules.GetTurnInput(steeringError, Tuning.FullTurnErrorDegrees);
            }
            else throttle = 0;
        }
        // No strafe or position manipulation: every route uses ordinary tank intent.
        if (Mathf.Abs(steeringError) > Tuning.DriveHeadingLimitDegrees) throttle = 0;
        bool fireRequested = _awareness.CanEngage && visible && !_recovery.IsRecovering
            && BotSteeringRules.ShouldFire(headingErrorDegrees, Tuning.FireToleranceDegrees);
        TargetDistance = targetDistance;
        HeadingErrorDegrees = headingErrorDegrees;

        _recovery.Step(
            new System.Numerics.Vector2(_tank.GlobalPosition.X, _tank.GlobalPosition.Z),
            _tank.IsOnFloor(),
            NavigationState == "No ground route" ? intendedThrottle : throttle,
            delta,
            Tuning.StuckMinimumProgress,
            Tuning.StuckDetectionSeconds,
            Tuning.RecoveryDurationSeconds,
            Tuning.RecoveryThrottle);
        if (_recovery.IsRecovering)
        {
            fireRequested = false;
            throttle = _recovery.RecoveryThrottle;
            turn = _recovery.RecoveryTurn;
        }

        DodgeRequested = EvaluateDodge(delta);
        if (DodgeRequested)
        {
            _recovery.Reset();
            _routeRefreshRemaining = 0;
            DodgeJumpCount++;
            fireRequested = false;
            // Preserve the checked takeoff velocity, without an extra turn/acceleration on this tick.
            turn = 0;
            throttle = _tank.ForwardSpeed >= 0
                ? _tank.ForwardSpeed / _tank.Tuning.MaxForwardSpeed
                : _tank.ForwardSpeed / _tank.Tuning.MaxReverseSpeed;
        }
        if (!_tank.IsOnFloor()) fireRequested = false;
        CurrentIntent = new TankInputIntent(
            throttle: throttle,
            turn: turn,
            jumpPressed: DodgeRequested,
            fireRequested: fireRequested,
            lookYawDeltaDegrees: 0.0f);
    }

    public void ResetNavigation()
    {
        _recovery.Reset();
        _awareness.Reset();
        _dodge.Reset();
        DodgeRequested = false;
        ThreatImpactSeconds = float.PositiveInfinity;
        _route = System.Array.Empty<Vector3>();
        _routeIndex = 0;
        _routeRefreshRemaining = 0;
        NavigationState = "Idle";
        _patrolSeconds = 0;
        HasVisibleTarget = false;
        BehaviorState = "Patrol";
        CurrentIntent = TankInputIntent.None;
    }

    private bool TryFollowRoute(Vector3 destination, double delta, out Vector3 waypoint)
    {
        _routeRefreshRemaining -= delta;
        if (_routeRefreshRemaining <= 0 || PlanarDistance(destination, _routeGoal) > Tuning.RouteGoalChangeDistance)
        {
            _route = _navigation.FindRoute(_tank.GlobalPosition, destination);
            _routeIndex = 0;
            _routeGoal = destination;
            _routeRefreshRemaining = Tuning.RouteRefreshSeconds;
        }
        while (_routeIndex < _route.Length
            && PlanarDistance(_tank.GlobalPosition, _route[_routeIndex]) <= Tuning.WaypointArrivalDistance)
            _routeIndex++;
        bool hasRoute = _routeIndex < _route.Length;
        waypoint = hasRoute ? _route[_routeIndex] : _tank.GlobalPosition;
        NavigationState = hasRoute ? "Following route" : (_route.Length == 0 ? "No ground route" : "Arrived");
        return hasRoute;
    }

    private bool EvaluateDodge(double delta)
    {
        ulong threatId = 0;
        float earliest = float.PositiveInfinity;
        Vector3 center = _tank.GlobalPosition + Vector3.Up * 0.675f;
        Vector3 forward = -_tank.GlobalBasis.Z;
        foreach (Node node in GetTree().GetNodesInGroup("radar_projectiles"))
        {
            if (node is not StandardProjectile shot || shot.IsQueuedForDeletion()) continue;
            Vector3 relative = shot.GlobalPosition - center;
            if (relative.Length() > Tuning.DodgeSightRange) continue;
            Vector3 planar = new(relative.X, 0, relative.Z);
            if (!planar.IsZeroApprox() && Mathf.RadToDeg(forward.AngleTo(planar.Normalized())) > Tuning.DodgeFieldOfViewDegrees / 2) continue;
            Vector3 velocity = shot.TravelVelocity - _tank.Velocity;
            float time = BotThreatRules.TimeToImpact(ToNumerics(relative), ToNumerics(velocity),
                Tuning.DodgeThreatRadius, Tuning.DodgeThreatHalfHeight, Tuning.DodgeHorizonSeconds);
            if (time >= earliest || time > shot.RemainingLifetimeSeconds) continue;
            using var query = PhysicsRayQueryParameters3D.Create(center, shot.GlobalPosition, 1,
                new Godot.Collections.Array<Rid> { _tank.GetRid() });
            if (_tank.GetWorld3D().DirectSpaceState.IntersectRay(query).Count > 0) continue;
            earliest = time;
            threatId = shot.GetInstanceId();
        }
        ThreatImpactSeconds = earliest;
        bool noticed = threatId != 0 && (threatId == _dodge.ObservedThreat
            || _dodgeRandom.NextDouble() < Tuning.DodgeNoticeChance);
        bool grounded = _tank.IsOnFloor();
        bool safe = threatId != 0 && grounded && !_damageReceiver.IsSpawnProtected
            && _navigation.CanDodgeJump(_tank.GlobalPosition, _tank.Velocity,
                _tank.Tuning.JumpVelocity, _tank.Tuning.Gravity);
        return _dodge.Step(threatId, earliest, grounded, safe, delta,
            Tuning.DodgeReactionSeconds, Tuning.DodgeCooldownSeconds, Tuning.DodgeJumpWindowSeconds, noticed);
    }

    private static System.Numerics.Vector3 ToNumerics(Vector3 value) => new(value.X, value.Y, value.Z);

    private static float PlanarDistance(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    private bool HasLineOfSight()
    {
        _sightRay.TargetPosition = _sightRay.ToLocal(
            _targetCollision.GlobalPosition);
        _sightRay.ForceRaycastUpdate();

        return _sightRay.IsColliding()
            && _sightRay.GetCollider() == _target;
    }
}
