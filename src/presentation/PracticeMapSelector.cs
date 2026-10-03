using Godot;
using TankArena.Preferences;

namespace TankArena.Presentation;

/// <summary>Small M6 practice gallery; each layout keeps the shared arena rules and shot surfaces.</summary>
public partial class PracticeMapSelector : Node3D
{
    private static readonly string[] LayoutPaths =
    {
        "",
        "res://scenes/arena/m6_causeway.tscn",
        "res://scenes/arena/m6_switchback.tscn"
    };
    private static readonly string[] LayoutNames = { "CIRCUIT", "CAUSEWAY", "SWITCHBACK" };
    private static int _selectedLayout;
    private Button _menuButton;
    private Button _settingsButton;
    private SettingsPanel _settingsPanel;

    public int MapIndex => _selectedLayout;
    public string MapName => LayoutNames[_selectedLayout];

    public override void _Ready()
    {
        if (_selectedLayout != 0)
        {
            Node3D arena = GetNode<Node3D>("Arena");
            Node3D oldLayout = arena.GetNode<Node3D>("M0ObstacleCourse");
            Node3D newLayout = GD.Load<PackedScene>(LayoutPaths[_selectedLayout]).Instantiate<Node3D>();
            arena.RemoveChild(oldLayout);
            oldLayout.Free();
            arena.AddChild(newLayout);
        }

        var overlay = new CanvasLayer { Name = "MapOverlay", Layer = 9 };
        AddChild(overlay);
        var label = new Label
        {
            Name = "MapLabel",
            Position = new Vector2(520, 43),
            Size = new Vector2(560, 30),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Text = $"{MapName}  •  F6: NEXT ARENA"
        };
        label.AddThemeColorOverride("font_color", new Color(0.91f, 0.97f, 1f));
        overlay.AddChild(label);
        _menuButton = new Button { Name = "ReturnMenu", Text = "Return to menu", Position = new Vector2(20, 820),
            Size = new Vector2(220, 48), Visible = false };
        _menuButton.Pressed += () => GetTree().ChangeSceneToFile("res://scenes/main_menu.tscn");
        overlay.AddChild(_menuButton);
        var settingsOverlay = new CanvasLayer { Name = "SettingsOverlay", Layer = 30 };
        AddChild(settingsOverlay);
        _settingsPanel = new SettingsPanel { Name = "SettingsPanel", InMatch = true };
        settingsOverlay.AddChild(_settingsPanel);
        _settingsButton = new Button { Name = "Settings", Text = "Settings", Position = new Vector2(250, 820),
            Size = new Vector2(220, 48), Visible = false };
        _settingsButton.Pressed += () => { _settingsPanel.Open(); UpdateMenuVisibility(); };
        _settingsPanel.Closed += () => { UpdateMenuVisibility(); _settingsButton.GrabFocus(); };
        overlay.AddChild(_settingsButton);
    }

    public override void _Process(double delta) => UpdateMenuVisibility();

    private void UpdateMenuVisibility()
    {
        bool visible = Input.MouseMode != Input.MouseModeEnum.Captured && !_settingsPanel.Visible;
        _menuButton.Visible = visible;
        _settingsButton.Visible = visible;
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (PlayerSettings.GameplayInputBlocked) return;
        if (@event is not InputEventKey key || !key.Pressed || key.Echo || key.Keycode != Key.F6) return;
        _selectedLayout = (_selectedLayout + 1) % LayoutPaths.Length;
        GetViewport().SetInputAsHandled();
        if (GetTree().ReloadCurrentScene() != Error.Ok)
            GD.PushError("Could not load the next practice arena.");
    }
}
