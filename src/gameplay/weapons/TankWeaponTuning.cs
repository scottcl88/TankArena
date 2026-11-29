using Godot;

namespace TankArena.Gameplay.Weapons;

/// <summary>
/// Central starting values for the standard prototype weapon. These are
/// original playtest values and remain intentionally easy to revise.
/// </summary>
[GlobalClass]
public partial class TankWeaponTuning : Resource
{
    [Export(PropertyHint.Range, "1.0,80.0,0.5,or_greater")]
    public float ProjectileSpeed { get; set; } = 30.0f;

    [Export(PropertyHint.Range, "0.1,10.0,0.1,or_greater")]
    public float ProjectileLifetimeSeconds { get; set; } = 3.0f;

    [Export(PropertyHint.Range, "0.0,5.0,0.01,or_greater")]
    public float FireCooldownSeconds { get; set; } = 0.12f;

    [Export(PropertyHint.Range, "1,16,1,or_greater")]
    public int MaxActiveProjectiles { get; set; } = 4;

    // -1 reflects until lifetime expiry; a finite exhausted budget passes through world geometry.
    [Export(PropertyHint.Range, "-1,8,1,or_greater")]
    public int MaxRicochets { get; set; } = -1;
}
