using Godot;

namespace TankArena.Gameplay.Combat;

/// <summary>
/// Tunable timing for the prototype one-hit destruction and respawn loop.
/// </summary>
[GlobalClass]
public partial class TankLifecycleTuning : Resource
{
    [Export(PropertyHint.Range, "0.1,10.0,0.1,or_greater")]
    public float RespawnDelaySeconds { get; set; } = 2.0f;

    [Export(PropertyHint.Range, "0.05,2.0,0.05,or_greater")]
    public float DestructionFlashSeconds { get; set; } = 0.25f;

    [Export(PropertyHint.Range, "0.0,10.0,0.1,or_greater")]
    public float SpawnProtectionSeconds { get; set; } = 2.0f;

    [Export(PropertyHint.Range, "-100.0,0.0,1.0")]
    public float OutOfBoundsMinimumWorldY { get; set; } = -10.0f;

    [Export(PropertyHint.Range, "1.0,500.0,1.0,or_greater")]
    public float OutOfBoundsMaximumSpawnDistance { get; set; } = 100.0f;
}
