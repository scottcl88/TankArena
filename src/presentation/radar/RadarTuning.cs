using Godot;

namespace TankArena.Presentation.Radar;

/// <summary>
/// Central readability values for the prototype arena radar.
/// </summary>
[GlobalClass]
public partial class RadarTuning : Resource
{
    [Export(PropertyHint.Range, "8.0,80.0,1.0,or_greater")]
    public float WorldRange { get; set; } = 36.0f;

    [Export(PropertyHint.Range, "0.016,0.5,0.001,or_greater")]
    public float RefreshIntervalSeconds { get; set; } = 0.05f;

    [Export(PropertyHint.Range, "2.0,12.0,0.5,or_greater")]
    public float TargetMarkerRadius { get; set; } = 5.0f;

    [Export(PropertyHint.Range, "1.0,8.0,0.5,or_greater")]
    public float ProjectileMarkerRadius { get; set; } = 2.5f;

    [Export(PropertyHint.Range, "0.5,5.0,0.5,or_greater")]
    public float GeometryLineWidth { get; set; } = 1.5f;
}
