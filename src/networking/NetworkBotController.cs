using Godot;
using System;
using System.Linq;
using TankArena.Gameplay.Bots;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Input;
using TankArena.Gameplay.Movement;

namespace TankArena.Networking;

/// <summary>Server-only small-population opponent. Produces ordinary tank intent, never state or hit RPCs.</summary>
public partial class NetworkBotController : Node, ITankIntentSource
{
    public TankInputIntent CurrentIntent { get; private set; } = TankInputIntent.None;
    public string BehaviorState { get; private set; } = "Patrol";
    public bool HasVisibleTarget { get; private set; }
    public int FiredIntentTicks { get; private set; }
    private readonly BotControllerTuning _tuning = GD.Load<BotControllerTuning>("res://config/bot_default.tres");
    private NetworkPlayerRoster _roster = null!;
    private TankMotor _tank = null!;
    private TankDamageReceiver _damage = null!;
    private Marker3D[] _patrol = Array.Empty<Marker3D>();
    private int _patrolIndex;
    private double _patrolTime, _visibleTime, _observationTime, _progressTime, _stuckTime, _recoveryTime;
    private Vector3 _lastPosition;
    private Random _aimRandom = null!;
    private float _aimError;

    public override void _Ready()
    {
        ProcessPhysicsPriority = -25;
        _tank = GetParent<TankMotor>();
        _roster = GetNode<NetworkPlayerRoster>("../..");
        _damage = _tank.GetNode<TankDamageReceiver>("DamageReceiver");
        _patrol = _roster.GetNode("World/Arena").GetChildren().OfType<Marker3D>()
            .Where(marker => marker.IsInGroup("arena_spawn"))
            .OrderBy(marker => marker.Name.ToString(), StringComparer.Ordinal).ToArray();
        _aimRandom = new Random(_tuning.AimSeed);
        _lastPosition = _tank.GlobalPosition;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_roster.GetNode<ConnectionSession>("../Session").IsServer || _damage.IsDestroyed)
        {
            CurrentIntent = TankInputIntent.None;
            _visibleTime = 0;
            _observationTime = _progressTime = _stuckTime = _recoveryTime = 0;
            _lastPosition = _tank.GlobalPosition;
            return;
        }
        var target = _roster.Players.Where(pair => !_roster.IsBot(pair.Key))
            .Select(pair => pair.Value).Where(tank => !tank.GetNode<TankDamageReceiver>("DamageReceiver").IsDestroyed)
            .OrderBy(tank => tank.GlobalPosition.DistanceSquaredTo(_tank.GlobalPosition)).FirstOrDefault();
        Vector3 forward = -_tank.GlobalBasis.Z;
        forward.Y = 0;
        Vector3 toTarget = target is null ? Vector3.Zero : target.GlobalPosition - _tank.GlobalPosition;
        toTarget.Y = 0;
        float distance = toTarget.Length();
        float targetAngle = toTarget.IsZeroApprox() ? 180 : -Mathf.RadToDeg(
            forward.Normalized().SignedAngleTo(toTarget.Normalized(), Vector3.Up));
        var targetDamage = target?.GetNode<TankDamageReceiver>("DamageReceiver");
        bool vulnerable = targetDamage is not null && !targetDamage.IsSpawnProtected && !_damage.IsSpawnProtected;
        HasVisibleTarget = vulnerable && distance <= _tuning.SightRange
            && Mathf.Abs(targetAngle) <= _tuning.FieldOfViewDegrees * 0.5f && CanSee(target!);
        if (HasVisibleTarget)
        {
            _visibleTime += delta;
            _observationTime -= delta;
            if (_observationTime <= 0)
            {
                _aimError = ((float)_aimRandom.NextDouble() * 2 - 1) * _tuning.AimErrorDegrees;
                _observationTime = _tuning.ObservationIntervalSeconds;
            }
        }
        else { _visibleTime = 0; _observationTime = 0; }

        Vector3 destination;
        if (HasVisibleTarget) { destination = target!.GlobalPosition; BehaviorState = "Engage"; }
        else
        {
            BehaviorState = "Patrol";
            _patrolTime += delta;
            destination = _patrol.Length == 0 ? _tank.GlobalPosition : _patrol[_patrolIndex].GlobalPosition;
            if (_patrol.Length > 0 && (destination.DistanceTo(_tank.GlobalPosition) < _tuning.PatrolArrivalDistance
                || _patrolTime >= _tuning.PatrolLegSeconds))
            {
                _patrolIndex = (_patrolIndex + 1) % _patrol.Length;
                _patrolTime = 0;
                destination = _patrol[_patrolIndex].GlobalPosition;
            }
        }
        Vector3 direction = destination - _tank.GlobalPosition;
        direction.Y = 0;
        float angle = direction.IsZeroApprox() ? 0 : -Mathf.RadToDeg(
            forward.Normalized().SignedAngleTo(direction.Normalized(), Vector3.Up));
        float turn = BotSteeringRules.GetTurnInput(angle, _tuning.FullTurnErrorDegrees);
        float throttle = HasVisibleTarget ? BotSteeringRules.GetThrottleInput(distance,
            _tuning.RetreatDistance, _tuning.ApproachDistance,
            _tuning.ApproachThrottle, _tuning.RetreatThrottle) : _tuning.PatrolThrottle;
        if (Mathf.Abs(angle) > _tuning.DriveHeadingLimitDegrees) throttle = 0;

        // Keep a blocked patrol from pushing forever against a wall.
        _progressTime += delta;
        if (_progressTime >= 0.5)
        {
            if (Mathf.Abs(throttle) > 0.1f && _tank.GlobalPosition.DistanceTo(_lastPosition) < _tuning.StuckMinimumProgress)
                _stuckTime += _progressTime;
            else _stuckTime = 0;
            _lastPosition = _tank.GlobalPosition;
            _progressTime = 0;
        }
        if (_stuckTime >= _tuning.StuckDetectionSeconds)
        { _stuckTime = 0; _recoveryTime = _tuning.RecoveryDurationSeconds; _lastPosition = _tank.GlobalPosition; }
        bool recovering = _recoveryTime > 0;
        if (recovering) { _recoveryTime -= delta; throttle = -_tuning.RecoveryThrottle; turn = 1; }

        bool fire = HasVisibleTarget && _visibleTime >= _tuning.ReactionSeconds && !recovering
            && _tank.IsOnFloor() && BotSteeringRules.ShouldFire(targetAngle + _aimError, _tuning.FireToleranceDegrees);
        if (fire) FiredIntentTicks++;
        CurrentIntent = new TankInputIntent(throttle, turn, false, fire, 0);
    }

    private bool CanSee(Node3D target)
    {
        Vector3 from = _tank.GlobalPosition + Vector3.Up * 1.03f;
        Vector3 to = target.GlobalPosition + Vector3.Up;
        using var query = PhysicsRayQueryParameters3D.Create(from, to, 1,
            new Godot.Collections.Array<Rid> { _tank.GetRid() });
        var hit = _tank.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 && hit["collider"].AsGodotObject() == target;
    }
}
