using Godot;
using TankArena.Gameplay.Aim;
using TankArena.Preferences;

namespace TankArena.Gameplay.Input;

/// <summary>
/// Translates local Godot input state into the gameplay-facing intent contract.
/// It does not move the tank or decide whether an action is legal.
/// </summary>
public partial class TankInputReader : Node, ITankIntentSource
{
    public static readonly StringName MoveForwardAction = new("tank_move_forward");
    public static readonly StringName MoveReverseAction = new("tank_move_reverse");
    public static readonly StringName TurnLeftAction = new("tank_turn_left");
    public static readonly StringName TurnRightAction = new("tank_turn_right");
    public static readonly StringName JumpAction = new("tank_jump");
    public static readonly StringName FireAction = new("tank_fire");

    [Export]
    public TankAimTuning AimTuning { get; set; } = null!;

    public TankInputIntent CurrentIntent { get; private set; } = TankInputIntent.None;

    private Vector2 _pendingMouseMotion;
    private bool _wasMouseCaptured;

    public override void _Ready()
    {
        if (AimTuning is null)
        {
            GD.PushError($"{Name} requires a TankAimTuning resource.");
            SetProcessUnhandledInput(false);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion mouseMotion
            && !PlayerSettings.GameplayInputBlocked
            && Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured)
        {
            _pendingMouseMotion += mouseMotion.ScreenRelative;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (PlayerSettings.GameplayInputBlocked || Godot.Input.MouseMode != Godot.Input.MouseModeEnum.Captured)
        {
            _pendingMouseMotion = Vector2.Zero;
            _wasMouseCaptured = false;
            CurrentIntent = TankInputIntent.None;
            return;
        }
        float throttle = Godot.Input.GetAxis(MoveReverseAction, MoveForwardAction);
        float turn = Godot.Input.GetAxis(TurnLeftAction, TurnRightAction);
        bool jumpPressed = Godot.Input.IsActionJustPressed(JumpAction);
        bool mouseCaptured = Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured;
        bool fireRequested = mouseCaptured && _wasMouseCaptured
            && Godot.Input.IsActionJustPressed(FireAction);
        _wasMouseCaptured = mouseCaptured;

        Vector2 mouseMotion = Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured
            ? _pendingMouseMotion
            : Vector2.Zero;
        _pendingMouseMotion = Vector2.Zero;
        _wasMouseCaptured = Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured;

        float sensitivity = AimTuning is null
            ? 0.0f
            : AimTuning.MouseSensitivityDegreesPerPixel * PlayerSettings.MouseSensitivityMultiplier;
        float lookYawDeltaDegrees = TankAimMath.GetMouseYawDeltaDegrees(
            mouseMotion.X,
            sensitivity);

        CurrentIntent = new TankInputIntent(
            throttle,
            turn,
            jumpPressed,
            fireRequested,
            lookYawDeltaDegrees);
    }

    public void SetReadingEnabled(bool enabled)
    {
        _pendingMouseMotion = Vector2.Zero;
        CurrentIntent = TankInputIntent.None;
        SetProcessUnhandledInput(enabled);
        SetPhysicsProcess(enabled);
    }
}
