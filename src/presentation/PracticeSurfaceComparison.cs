using Godot;
using TankArena.Gameplay.Weapons;

namespace TankArena.Presentation;

/// <summary>Practice-only matched-footprint comparison; F4 swaps the two layouts.</summary>
public partial class PracticeSurfaceComparison : Node
{
    public bool FixedPairActive { get; private set; }

    private PhaseRicochetPanel _changing = null!;
    private FixedShotPanel _bank = null!, _pass = null!;
    private Label _modeLabel = null!;

    public override void _Ready()
    {
        _changing = GetNode<PhaseRicochetPanel>("../Arena/PhasePanel");
        _bank = GetNode<FixedShotPanel>("../Arena/FixedBankPanel");
        _pass = GetNode<FixedShotPanel>("../Arena/FixedPassPanel");

        var overlay = new CanvasLayer { Name = "ComparisonOverlay", Layer = 9 };
        AddChild(overlay);
        _modeLabel = new Label
        {
            Name = "ModeLabel",
            Position = new Vector2(480, 12),
            Size = new Vector2(640, 32),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _modeLabel.AddThemeColorOverride("font_color", new Color(0.91f, 0.97f, 1f));
        overlay.AddChild(_modeLabel);
        SetFixedPairActive(false);
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey key || !key.Pressed || key.Echo || key.Keycode != Key.F4) return;
        SetFixedPairActive(!FixedPairActive);
        GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta) =>
        _modeLabel.Visible = Input.MouseMode != Input.MouseModeEnum.Captured;

    public void SetFixedPairActive(bool active)
    {
        FixedPairActive = active;
        SetSurfaceActive(_changing, !active);
        SetSurfaceActive(_bank, active);
        SetSurfaceActive(_pass, active);
        _changing.AdvanceLocally = !active;
        if (!active) _changing.SetPhaseTime(0);
        _modeLabel.Text = active ? "WEST: FIXED  •  EAST: FIXED COMPARISON  •  F4: CHANGING"
            : "WEST: FIXED  •  EAST: CHANGING  •  F4: FIXED COMPARISON";
    }

    private static void SetSurfaceActive(RicochetSurface surface, bool active)
    {
        surface.Visible = active;
        surface.CollisionLayer = active ? 1u : 0u;
        surface.CollisionMask = active ? 1u : 0u;
        if (active && !surface.IsInGroup("radar_geometry")) surface.AddToGroup("radar_geometry");
        if (!active && surface.IsInGroup("radar_geometry")) surface.RemoveFromGroup("radar_geometry");
    }
}
