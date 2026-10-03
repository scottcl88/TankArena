using Godot;
using TankArena.Preferences;

namespace TankArena.Gameplay.Aim;

/// <summary>
/// Manages mouse capture and keeps the turret, barrel, and camera fixed to the
/// chassis centerline.
/// </summary>
public partial class TankAimController : Node3D
{
    private static readonly StringName CancelAction = new("ui_cancel");

    [Export]
    public TankAimTuning Tuning { get; set; } = null!;

    private Node3D _pitchPivot = null!;
    private Camera3D _camera = null!;

    public override void _Ready()
    {
        _pitchPivot = GetNodeOrNull<Node3D>("AimPitchPivot");
        _camera = GetNodeOrNull<Camera3D>("AimPitchPivot/Camera");

        if (Tuning is null)
        {
            DisableWithError($"{Name} requires a TankAimTuning resource.");
            return;
        }

        if (_pitchPivot is null || _camera is null)
        {
            DisableWithError(
                $"{Name} requires AimPitchPivot and AimPitchPivot/Camera children.");
            return;
        }

        _camera.Fov = Tuning.FieldOfViewDegrees;
        CenterFixedForwardView();
        CaptureMouse();
    }

    public override void _Input(InputEvent @event)
    {
        if (PlayerSettings.GameplayInputBlocked) return;
        if (@event.IsActionPressed(CancelAction))
        {
            Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Visible;
            GetViewport().SetInputAsHandled();
            return;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (PlayerSettings.GameplayInputBlocked) return;
        if (@event is InputEventMouseButton mouseButton
            && mouseButton.ButtonIndex == MouseButton.Left
            && mouseButton.Pressed
            && Godot.Input.MouseMode != Godot.Input.MouseModeEnum.Captured)
        {
            CaptureMouse();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _ExitTree()
    {
        if (Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured)
        {
            Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Visible;
        }
    }

    private void CenterFixedForwardView()
    {
        RotationDegrees = Vector3.Zero;
        _pitchPivot.RotationDegrees = Vector3.Zero;
    }

    private static void CaptureMouse()
    {
        if (PlayerSettings.GameplayInputBlocked) return;
        Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Captured;
    }

    private void DisableWithError(string message)
    {
        GD.PushError(message);
        SetProcessInput(false);
    }
}
