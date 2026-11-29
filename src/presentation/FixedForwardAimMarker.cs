using Godot;

namespace TankArena.Presentation;

/// <summary>Projects a point on the muzzle centerline, without influencing aim or querying hidden targets.</summary>
public partial class FixedForwardAimMarker : Control
{
    [Export] public float ReferenceDistance { get; set; } = 24.0f;
    [Export] public NodePath CameraPath { get; set; } = new("../../PlayerTank/ViewController/AimPitchPivot/Camera");
    [Export] public NodePath MuzzlePath { get; set; } = new("../../PlayerTank/Muzzle");
    [Export] public NodePath VisualsPath { get; set; } = new("../../PlayerTank/Visuals");
    private Camera3D _camera = null!;
    private Node3D _muzzle = null!;
    private Node3D _visuals = null!;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _camera = GetNode<Camera3D>(CameraPath);
        _muzzle = GetNode<Node3D>(MuzzlePath);
        _visuals = GetNode<Node3D>(VisualsPath);
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        if (_camera == null || !_camera.IsCurrent() || !_visuals.Visible) return;
        Vector3 point = _muzzle.GlobalPosition - _muzzle.GlobalBasis.Z * Mathf.Max(1, ReferenceDistance);
        if (_camera.IsPositionBehind(point)) return;
        Vector2 center = _camera.UnprojectPosition(point);
        DrawCircle(center, 3.5f, new Color(0.02f, 0.04f, 0.06f, 0.85f));
        DrawCircle(center, 1.5f, new Color(0.9f, 0.98f, 1, 0.95f));
    }
}
