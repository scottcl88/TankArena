using Godot;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Weapons;

namespace TankArena.Presentation;

/// <summary>Read-only firing feedback; no input capture or gameplay timers.</summary>
public partial class WeaponStatusHud : CanvasLayer
{
    private TankWeapon _weapon = null!;
    private TankDamageReceiver _damage = null!;
    private PanelContainer _panel = null!;
    private Label _status = null!;
    private Label _hint = null!;
    private ProgressBar _cycle = null!;
    private HBoxContainer _shield = null!;
    private ProgressBar _shieldMeter = null!;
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
        _panel = panel;
        host.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        panel.OffsetLeft = -162;
        panel.OffsetRight = 162;
        panel.OffsetTop = -102;
        panel.OffsetBottom = -22;
        panel.AddThemeStyleboxOverride("panel", HudStyle.Card(HudStyle.Edge));
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddChild(column);
        _status = new Label { Name = "Status", HorizontalAlignment = HorizontalAlignment.Center };
        HudStyle.StyleLabel(_status, 15, Colors.White);
        column.AddChild(_status);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(row);
        _slots = new ProgressBar[_weapon.Tuning.MaxActiveProjectiles];
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = MakeBar(10);
            slot.Name = $"Shot{i + 1}";
            slot.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(slot);
            _slots[i] = slot;
        }
        _cycle = MakeBar(4);
        column.AddChild(_cycle);
        _shield = new HBoxContainer { Name = "Shield", MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(_shield);
        var shieldLabel = new Label { Text = "SHIELD" };
        HudStyle.StyleLabel(shieldLabel, 12, HudStyle.Violet);
        _shield.AddChild(shieldLabel);
        _shieldMeter = MakeBar(5);
        _shieldMeter.Name = "Time";
        _shieldMeter.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _shieldMeter.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _shieldMeter.AddThemeStyleboxOverride("fill", HudStyle.Box(HudStyle.Violet, 3));
        _shield.AddChild(_shieldMeter);
        _hint = new Label { Name = "Hint", HorizontalAlignment = HorizontalAlignment.Center };
        HudStyle.StyleLabel(_hint, 13, HudStyle.Muted);
        column.AddChild(_hint);
        UpdateStatus();
    }

    public override void _Process(double delta) => UpdateStatus();

    private void UpdateStatus()
    {
        _panel.Visible = !_damage.IsDestroyed;
        if (!_panel.Visible) return;

        bool disabled = !_weapon.IsFiringEnabled;
        int available = disabled ? 0 : _weapon.AvailableShotCount;
        _status.Text = disabled ? "RESPAWNING" : $"SHOTS  {available} / {_slots.Length}";
        _hint.Text = disabled ? "Back in a moment"
            : _weapon.AvailableShotCount == 0 ? $"Shells in flight · next slot within {_weapon.NextSlotMaximumWaitSeconds:0.0}s"
            : "";
        _hint.Visible = _hint.Text.Length > 0;
        _shield.Visible = _damage.IsSpawnProtected;
        _shieldMeter.Value = _shield.Visible
            ? _damage.SpawnProtectionTimeRemaining / Mathf.Max(0.001f, _damage.Tuning.SpawnProtectionSeconds)
            : 0;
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
        bar.AddThemeStyleboxOverride("background", HudStyle.Box(new Color(0.16f, 0.2f, 0.25f), 4));
        bar.AddThemeStyleboxOverride("fill", HudStyle.Box(Colors.White, 4));
        return bar;
    }
}
