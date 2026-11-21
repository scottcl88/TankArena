using Godot;
using TankArena.Networking;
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
    internal static int SelectedLayout { get; set; }
    internal static bool DuelSelected { get; set; }
    private Button _menuButton;
    private Button _settingsButton;
    private SettingsPanel _settingsPanel;
    private bool _pausedForDuelResult;

    public int MapIndex => SelectedLayout;
    public string MapName => BuiltInMaps.NameFor(MapIndex).ToUpperInvariant();
    public bool IsDuel => DuelSelected;

    public override void _Ready()
    {
        if (MapIndex != 0)
        {
            Node3D arena = GetNode<Node3D>("Arena");
            Node3D oldLayout = arena.GetNode<Node3D>("M0ObstacleCourse");
            Node3D newLayout = GD.Load<PackedScene>(LayoutPaths[MapIndex]).Instantiate<Node3D>();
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
        _menuButton.Pressed += ReturnToMenu;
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
        if (IsDuel)
        {
            var feedback = GetNode<PracticeCombatFeedback>("CombatFeedback");
            feedback.DuelFinished += playerWon => Callable.From(() => ShowDuelResult(feedback, playerWon)).CallDeferred();
        }
    }

    public override void _Process(double delta) => UpdateMenuVisibility();

    private void UpdateMenuVisibility()
    {
        bool visible = Input.MouseMode != Input.MouseModeEnum.Captured && !_settingsPanel.Visible;
        _menuButton.Visible = visible;
        _settingsButton.Visible = visible;
    }

    private void ShowDuelResult(PracticeCombatFeedback feedback, bool playerWon)
    {
        if (!IsInsideTree()) return;
        _settingsPanel.Close();
        _menuButton.Hide();
        _settingsButton.Hide();
        Input.MouseMode = Input.MouseModeEnum.Visible;

        var layer = new CanvasLayer { Name = "DuelResult", Layer = 40, ProcessMode = ProcessModeEnum.Always };
        AddChild(layer);
        var shade = new ColorRect { Name = "Backdrop", Color = new Color(0.02f, 0.035f, 0.055f, 0.82f) };
        layer.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var center = new CenterContainer { Name = "Center" };
        shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var content = new VBoxContainer { Name = "Actions", CustomMinimumSize = new Vector2(300, 0) };
        content.AddThemeConstantOverride("separation", 14);
        center.AddChild(content);
        var title = new Label { Text = playerWon ? "You win" : "Bot wins", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 42);
        content.AddChild(title);
        content.AddChild(new Label
        {
            Text = $"You  {feedback.BotKnockouts}     Bot  {feedback.OpponentKnockouts}\nBank knockouts  {feedback.BankShotKnockouts}",
            HorizontalAlignment = HorizontalAlignment.Center
        });
        var replay = new Button { Name = "Replay", Text = "Rematch", CustomMinimumSize = new Vector2(0, 48) };
        content.AddChild(replay);
        replay.Pressed += () =>
        {
            if (GetTree().ReloadCurrentScene() != Error.Ok)
                GD.PushError("Could not start a rematch.");
        };
        var menu = new Button { Name = "ReturnMenu", Text = "Return to menu", CustomMinimumSize = new Vector2(0, 48) };
        content.AddChild(menu);
        menu.Pressed += ReturnToMenu;

        _pausedForDuelResult = true;
        GetTree().Paused = true;
        replay.GrabFocus();
    }

    private void ReturnToMenu()
    {
        if (GetTree().ChangeSceneToFile("res://scenes/main_menu.tscn") != Error.Ok)
            GD.PushError("Could not return to the title menu.");
    }

    public override void _ExitTree()
    {
        if (_pausedForDuelResult) GetTree().Paused = false;
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (PlayerSettings.GameplayInputBlocked) return;
        if (@event is not InputEventKey key || !key.Pressed || key.Echo || key.Keycode != Key.F6) return;
        int nextLayout = (MapIndex + 1) % BuiltInMaps.Count;
        GetViewport().SetInputAsHandled();
        if (GetTree().ReloadCurrentScene() == Error.Ok)
            SelectedLayout = nextLayout;
        else
            GD.PushError("Could not load the next practice arena.");
    }
}
