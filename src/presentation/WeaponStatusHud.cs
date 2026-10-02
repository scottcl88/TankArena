using Godot;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Weapons;

namespace TankArena.Presentation;

/// <summary>Read-only firing feedback; no input capture or gameplay timers.</summary>
public partial class WeaponStatusHud : CanvasLayer
{
    private TankWeapon _weapon = null!;
    private TankDamageReceiver _damage = null!;
    private Label _status = null!;
    private Label _hint = null!;
    private ProgressBar _cycle = null!;
    private ProgressBar[] _slots = System.Array.Empty<ProgressBar>();
    private static readonly Color ReadyColor = new(0.18f, 0.9f, 0.73f);
    private static readonly Color FlyingColor = new(1, 0.66f, 0.25f);

    public override void _Ready()
    {
        _weapon = GetNode<TankWeapon>("../PlayerTank/Weapon");
        _damage = GetNode<TankDamageReceiver>("../PlayerTank/DamageReceiver");
        var host = new Control { Name = "Host", MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(host);
        host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer { Name = "Panel", MouseFilter = Control.MouseFilterEnum.Ignore };
        host.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        panel.OffsetLeft = -210;
        panel.OffsetRight = 210;
        panel.OffsetTop = -134;
        panel.OffsetBottom = -22;
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.025f, 0.045f, 0.065f, 0.94f),
            ContentMarginLeft = 16, ContentMarginRight = 16,
            ContentMarginTop = 10, ContentMarginBottom = 10,
            CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
            CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8
        });
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddChild(column);
        _status = new Label { Name = "Status", HorizontalAlignment = HorizontalAlignment.Center };
        _status.AddThemeFontSizeOverride("font_size", 20);
        column.AddChild(_status);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(row);
        _slots = new ProgressBar[_weapon.Tuning.MaxActiveProjectiles];
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = MakeBar(14);
            slot.Name = $"Shot{i + 1}";
            slot.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(slot);
            _slots[i] = slot;
        }
        _cycle = MakeBar(4);
        column.AddChild(_cycle);
        _hint = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _hint.AddThemeFontSizeOverride("font_size", 14);
        column.AddChild(_hint);
        UpdateStatus();
    }

    public override void _Process(double delta) => UpdateStatus();

    private void UpdateStatus()
    {
        bool disabled = _damage.IsDestroyed || !_weapon.IsFiringEnabled;
        int available = disabled ? 0 : _weapon.AvailableShotCount;
        _status.Text = disabled ? "RESPAWNING" : $"SHOTS  {available} / {_slots.Length}";
        _hint.Text = disabled ? "Back in a moment"
            : _weapon.AvailableShotCount == 0 ? $"Shells in flight · next slot within {_weapon.NextSlotMaximumWaitSeconds:0.0}s"
            : _weapon.CooldownRemainingSeconds > 0 ? "Cycling…"
            : _damage.IsSpawnProtected ? "Protected · firing ends protection" : "Ready · click left mouse to fire";
        _cycle.Value = disabled ? 0 : _weapon.CooldownProgress;
        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].Value = disabled ? 0 : _weapon.SlotRecoveryProgress(i);
            _slots[i].Modulate = _weapon.IsSlotAvailable(i) ? ReadyColor : FlyingColor;
        }
    }

    private static ProgressBar MakeBar(float height)
    {
        var bar = new ProgressBar
        {
            MinValue = 0, MaxValue = 1, Step = 0.001, ShowPercentage = false,
            CustomMinimumSize = new Vector2(0, height), MouseFilter = Control.MouseFilterEnum.Ignore
        };
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0.16f, 0.2f, 0.25f) });
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Colors.White });
        return bar;
    }
}
