using Godot;

namespace TankArena.Gameplay.Bots;

/// <summary>
/// Explicit first-pass bot difficulty values. These are original prototype
/// values intended for playtesting rather than final opponent behavior.
/// </summary>
[GlobalClass]
public partial class BotControllerTuning : Resource
{
    [Export(PropertyHint.Range, "1.0,180.0,1.0,or_greater")]
    public float FullTurnErrorDegrees { get; set; } = 30.0f;

    [Export(PropertyHint.Range, "0.0,45.0,0.5,or_greater")]
    public float FireToleranceDegrees { get; set; } = 2.0f;

    [Export(PropertyHint.Range, "0.0,100.0,0.5,or_greater")]
    public float RetreatDistance { get; set; } = 12.0f;

    [Export(PropertyHint.Range, "0.0,100.0,0.5,or_greater")]
    public float ApproachDistance { get; set; } = 20.0f;

    [Export(PropertyHint.Range, "0.0,1.0,0.05")]
    public float ApproachThrottle { get; set; } = 0.45f;

    [Export] public float SightRange { get; set; } = 28.0f;
    [Export] public float FieldOfViewDegrees { get; set; } = 140.0f;
    [Export] public float ReactionSeconds { get; set; } = 0.9f;
    [Export] public float ObservationIntervalSeconds { get; set; } = 0.45f;
    [Export] public float MemorySeconds { get; set; } = 1.8f;
    [Export] public float AimErrorDegrees { get; set; } = 6.0f;
    [Export] public int AimSeed { get; set; } = 37;
    [Export] public float PatrolThrottle { get; set; } = 0.4f;
    [Export] public float PatrolArrivalDistance { get; set; } = 3.0f;
    [Export] public float PatrolLegSeconds { get; set; } = 18.0f;
    [Export] public float RouteRefreshSeconds { get; set; } = 0.65f;
    [Export] public float WaypointArrivalDistance { get; set; } = 1.1f;
    [Export] public float RouteGoalChangeDistance { get; set; } = 2.5f;
    [Export] public float DriveHeadingLimitDegrees { get; set; } = 65;
    [Export] public float DodgeSightRange { get; set; } = 22;
    [Export] public float DodgeFieldOfViewDegrees { get; set; } = 220;
    [Export] public float DodgeHorizonSeconds { get; set; } = 0.8f;
    [Export] public float DodgeReactionSeconds { get; set; } = 0.18f;
    [Export] public float DodgeCooldownSeconds { get; set; } = 1.25f;
    [Export] public float DodgeJumpWindowSeconds { get; set; } = 0.45f;
    [Export] public float DodgeNoticeChance { get; set; } = 0.8f;
    [Export] public int DodgeSeed { get; set; } = 91;
    [Export] public float DodgeThreatRadius { get; set; } = 2.2f;
    [Export] public float DodgeThreatHalfHeight { get; set; } = 0.85f;

    [Export(PropertyHint.Range, "0.0,1.0,0.05")]
    public float RetreatThrottle { get; set; } = 0.55f;

    [Export(PropertyHint.Range, "0.01,2.0,0.01,or_greater")]
    public float StuckMinimumProgress { get; set; } = 0.25f;

    [Export(PropertyHint.Range, "0.1,5.0,0.05,or_greater")]
    public float StuckDetectionSeconds { get; set; } = 1.0f;

    [Export(PropertyHint.Range, "0.1,3.0,0.05,or_greater")]
    public float RecoveryDurationSeconds { get; set; } = 0.75f;

    [Export(PropertyHint.Range, "0.05,1.0,0.05")]
    public float RecoveryThrottle { get; set; } = 0.55f;
}
