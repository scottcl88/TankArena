using Godot;
using TankArena.Presentation;

namespace TankArena.Gameplay.Weapons;

/// <summary>A permanently marked bank or pass surface for the practice comparison.</summary>
public partial class FixedShotPanel : RicochetSurface
{
    private ShotPanelVisual _visual = null!;

    public override void _Ready()
    {
        _visual = new ShotPanelVisual(this, 2.8f);
        AddChild(new CollisionShape3D
        {
            Name = "PanelCollision",
            Shape = new BoxShape3D { Size = new Vector3(2.8f, 3f, 0.35f) }
        });
        _visual.SetState(!ProjectilesPassThrough, false, true);
    }

    public override void _Process(double delta)
    {
        Camera3D camera = GetViewport().GetCamera3D();
        if (camera is null) return;
        _visual.FaceCamera(camera);
    }
}
