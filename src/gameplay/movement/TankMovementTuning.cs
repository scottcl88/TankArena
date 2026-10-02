using Godot;

namespace TankArena.Gameplay.Movement;

/// <summary>
/// Central tuning values for the standard tank motor. Values are independent
/// starting points for playtesting, not measurements copied from another game.
/// </summary>
[GlobalClass]
public partial class TankMovementTuning : Resource
{
    [Export(PropertyHint.Range, "0.1,40.0,0.1,or_greater")]
    public float MaxForwardSpeed { get; set; } = 14.0f;

    [Export(PropertyHint.Range, "0.1,40.0,0.1,or_greater")]
    public float MaxReverseSpeed { get; set; } = 9.0f;

    [Export(PropertyHint.Range, "0.1,80.0,0.1,or_greater")]
    public float Acceleration { get; set; } = 20.0f;

    [Export(PropertyHint.Range, "0.1,80.0,0.1,or_greater")]
    public float GroundDeceleration { get; set; } = 24.0f;

    [Export(PropertyHint.Range, "1.0,360.0,1.0,or_greater")]
    public float TurnSpeedDegrees { get; set; } = 120.0f;

    [Export(PropertyHint.Range, "0.1,30.0,0.1,or_greater")]
    public float JumpVelocity { get; set; } = 9.0f;

    [Export(PropertyHint.Range, "0.1,80.0,0.1,or_greater")]
    public float Gravity { get; set; } = 24.0f;
}
