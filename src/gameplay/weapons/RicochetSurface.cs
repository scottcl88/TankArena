using Godot;

namespace TankArena.Gameplay.Weapons;

/// <summary>
/// Allows authored solid geometry to opt into shot pass-through.
/// All ordinary collision geometry reflects standard projectiles by default.
/// </summary>
[GlobalClass]
public partial class RicochetSurface : StaticBody3D
{
    [Export]
    public bool ProjectilesPassThrough { get; set; }
}
