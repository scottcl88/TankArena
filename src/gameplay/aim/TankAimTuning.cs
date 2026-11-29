using Godot;

namespace TankArena.Gameplay.Aim;

/// <summary>
/// Central tuning values for whole-tank mouse steering and the first-person camera.
/// </summary>
[GlobalClass]
public partial class TankAimTuning : Resource
{
    [Export(PropertyHint.Range, "0.01,1.0,0.01,or_greater")]
    public float MouseSensitivityDegreesPerPixel { get; set; } = 0.12f;

    [Export(PropertyHint.Range, "40.0,120.0,1.0")]
    public float FieldOfViewDegrees { get; set; } = 75.0f;
}
