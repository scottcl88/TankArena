using Godot;
using TankArena.Preferences;
using TankArena.Gameplay.Aim;
using TankArena.Gameplay.Bots;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Movement;
using TankArena.Gameplay.Weapons;
using TankArena.Presentation.Radar;

namespace TankArena.Presentation.Debug;

/// <summary>
/// Displays local movement state for prototype playtesting. This presentation-only
/// component observes the tank and never changes simulation state.
/// </summary>
public partial class TankMovementDebugOverlay : CanvasLayer
{
    private const double RefreshIntervalSeconds = 0.1;

    [Export]
    public NodePath TankPath { get; set; } = new("../PlayerTank");

    [Export]
    public NodePath BotPath { get; set; } = new("../PracticeBot");

    [Export]
    public TankAimTuning AimTuning { get; set; } = null!;

    [Export]
    public TankWeaponTuning WeaponTuning { get; set; } = null!;

    [Export]
    public TankLifecycleTuning LifecycleTuning { get; set; } = null!;

    [Export]
    public RadarTuning RadarTuning { get; set; } = null!;

    private TankMotor _tank = null!;
    private TankWeapon _playerWeapon = null!;
    private TankMotor _bot = null!;
    private BotController _botController = null!;
    private Label _label = null!;
    private double _refreshTimeRemaining;

    public override void _Ready()
    {
        _tank = GetNodeOrNull<TankMotor>(TankPath);
        _playerWeapon = _tank?.GetNodeOrNull<TankWeapon>("Weapon");
        _bot = GetNodeOrNull<TankMotor>(BotPath);
        _botController = _bot?.GetNodeOrNull<BotController>("BotController");
        _label = GetNodeOrNull<Label>("Panel/Label");

        if (_tank is null
            || _playerWeapon is null
            || _bot is null
            || _botController is null
            || _label is null
            || AimTuning is null
            || WeaponTuning is null
            || LifecycleTuning is null
            || RadarTuning is null)
        {
            GD.PushError(
                $"{Name} requires TankMotor nodes at TankPath and BotPath, player weapon, bot controller, " +
                "a Panel/Label child, " +
                "TankAimTuning, TankWeaponTuning, TankLifecycleTuning, and RadarTuning.");
            SetProcess(false);
            SetProcessUnhandledInput(false);
            return;
        }

        UpdateText();
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        _refreshTimeRemaining -= delta;
        if (_refreshTimeRemaining > 0.0)
        {
            return;
        }

        UpdateText();
        _refreshTimeRemaining = RefreshIntervalSeconds;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey keyEvent
            || keyEvent.Keycode != Key.F3
            || !keyEvent.Pressed
            || keyEvent.Echo)
        {
            return;
        }

        Visible = !Visible;
        if (Visible)
        {
            UpdateText();
        }

        GetViewport().SetInputAsHandled();
    }

    private void UpdateText()
    {
        TankMovementTuning movement = _tank.Tuning;
        float headingDegrees = Mathf.PosMod(
            Mathf.RadToDeg(-_tank.GlobalRotation.Y),
            360.0f);

        _label.Text =
            "PROTOTYPE MOVEMENT DEBUG  [F3]\n" +
            $"Forward speed  {_tank.ForwardSpeed,6:0.0}\n" +
            $"Vertical speed {_tank.Velocity.Y,6:0.0}\n" +
            $"Grounded       {(_tank.IsOnFloor() ? "Yes" : "No")}\n" +
            $"Heading        {headingDegrees,6:0.0}°\n" +
            $"Fire enabled   {(_playerWeapon.IsFiringEnabled ? "Yes" : "No")}\n" +
            $"Collision      {(_tank.IsCollisionReady ? "Ready" : "Invalid")} ({_tank.LastSlideCollisionCount})\n" +
            "\nPRACTICE BOT\n" +
            $"Behavior       {_botController.BehaviorState} / reaction {_botController.ReactionSecondsRemaining:0.00}s\n" +
            $"Operational    {(_botController.IsOperational ? "Yes" : "No")}\n" +
            $"Intent T / R   {_botController.CurrentIntent.Throttle,6:0.00} / {_botController.CurrentIntent.Turn,5:0.00}\n" +
            $"Speed / floor  {_bot.ForwardSpeed,6:0.0} / {(_bot.IsOnFloor() ? "Yes" : "No")}\n" +
            $"Collision      {(_bot.IsCollisionReady ? "Ready" : "Invalid")} ({_bot.LastSlideCollisionCount})\n" +
            $"Range / error  {_botController.TargetDistance,6:0.0} / {_botController.HeadingErrorDegrees,5:0.0}°\n" +
            $"Line of sight  {(_botController.HasVisibleTarget ? "Yes" : "No")}\n" +
            $"Recovery       {(_botController.IsRecovering ? "Active" : "Watching")} / {_botController.RecoverySecondsRemaining:0.00}s\n" +
            $"Stuck timer    {_botController.StuckSeconds:0.00}s\n" +
            $"Navigation     {_botController.NavigationState} ({_botController.RouteWaypointCount})\n" +
            $"Dodge jumps    {_botController.DodgeJumpCount} / cooldown {_botController.DodgeCooldownRemaining:0.00}s\n" +
            "\nACTIVE TUNING\n" +
            $"Forward / reverse  {movement.MaxForwardSpeed:0.0} / {movement.MaxReverseSpeed:0.0}\n" +
            $"Accel / decel      {movement.Acceleration:0.0} / {movement.GroundDeceleration:0.0}\n" +
            $"Keyboard turn      {movement.TurnSpeedDegrees:0}°/s\n" +
            $"Mouse steering     {AimTuning.MouseSensitivityDegreesPerPixel * PlayerSettings.MouseSensitivityMultiplier:0.00}°/px\n" +
            $"Jump / gravity     {movement.JumpVelocity:0.0} / {movement.Gravity:0.0}\n" +
            "\nWEAPON TUNING\n" +
            $"Speed / lifetime   {WeaponTuning.ProjectileSpeed:0.0} / {WeaponTuning.ProjectileLifetimeSeconds:0.0}s\n" +
            $"Cooldown           {WeaponTuning.FireCooldownSeconds:0.00}s\n" +
            $"Active / ricochets {WeaponTuning.MaxActiveProjectiles} / {WeaponTuning.MaxRicochets}\n" +
            $"Respawn / shield   {LifecycleTuning.RespawnDelaySeconds:0.0}s / {LifecycleTuning.SpawnProtectionSeconds:0.0}s\n" +
            $"Radar range / Hz   {RadarTuning.WorldRange:0} / {(1.0f / Mathf.Max(0.016f, RadarTuning.RefreshIntervalSeconds)):0}\n" +
            "Cyan panel and blue arena walls reflect shots.\n" +
            "World: bounce or pass; shells expire after their lifetime.\n" +
            "Shoot the magenta targets directly or around corners.\n" +
            "Reflected shots can destroy you; respawn is automatic.\n" +
            "\nW/S drive  A/D turn  Mouse X steer\n" +
            "Space jump  Click Left Mouse to fire";
    }
}
