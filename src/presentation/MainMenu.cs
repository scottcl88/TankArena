using Godot;
using TankArena.Preferences;

namespace TankArena.Presentation;

/// <summary>Normal player entry point; development server launchers remain optional.</summary>
public partial class MainMenu : Control
{
    public override void _Ready()
    {
        Input.MouseMode = Input.MouseModeEnum.Visible;
        var background = new ColorRect { Color = new Color(0.025f, 0.045f, 0.07f) };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer { Name = "CenterContainer" };
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new VBoxContainer { Name = "Menu", CustomMinimumSize = new Vector2(520, 0) };
        panel.AddThemeConstantOverride("separation", 18);
        center.AddChild(panel);
        var title = new Label { Text = "TankArena", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 48);
        panel.AddChild(title);
        panel.AddChild(new Label { Text = "Drive. Jump. Bank a shot. Try again.", HorizontalAlignment = HorizontalAlignment.Center });
        AddButton(panel, "Solo", "Play Solo", () => OpenScene("res://scenes/bootstrap.tscn"));
        AddButton(panel, "Host", "Host a Match", () => OpenNetwork("Host"));
        AddButton(panel, "Join", "Join a Match", () => OpenNetwork("Join"));
        var settings = new SettingsPanel { Name = "SettingsPanel" };
        AddChild(settings);
        AddButton(panel, "Settings", "Settings", () => { center.Hide(); settings.Open(); });
        settings.Closed += () => { center.Show(); panel.GetNode<Button>("Settings").GrabFocus(); };
        var controls = new AcceptDialog { Title = "Controls", DialogText = "W / S: drive forward / reverse\nMouse: steer the tank • A / D: extra turning\nSpace: jump • Left mouse: fire\nEscape: release mouse • Click arena: resume\nUse Settings or Return to menu after Escape.\nThe arena keeps running while Settings is open.\nF11: return to windowed mode\nSettings: volume and mouse sensitivity" };
        AddChild(controls);
        AddButton(panel, "Controls", "Controls", () => controls.PopupCentered());
        AddButton(panel, "Quit", "Quit", () => GetTree().Quit());
        var preferences = PlayerSettings.Instance;
        if (!preferences.Current.FirstRunTipDismissed)
        {
            var guide = new VBoxContainer { Name = "FirstRunGuide" };
            panel.AddChild(guide);
            guide.AddChild(new Label { Text = "New here? Start with Play Solo.\nW/S drive • Mouse steers • Space jumps • Left click fires\nUse radar to watch opponents and shots. Shots bank off solid walls.\nEscape releases the mouse so you can return to this menu.",
                AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(520, 0) });
            AddButton(guide, "Dismiss", "Got it", () =>
            {
                if (preferences.TrySave(preferences.Current with { FirstRunTipDismissed = true })) guide.Hide();
                else guide.GetNode<Button>("Dismiss").Text = "Could not save — check Settings";
            });
        }
        if (!string.IsNullOrEmpty(preferences.StorageStatus))
            panel.AddChild(new Label { Text = preferences.StorageStatus, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        panel.GetNode<Button>("Solo").GrabFocus();
    }

    private static void AddButton(VBoxContainer panel, string name, string text, System.Action action)
    {
        var button = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(0, 54) };
        button.Pressed += action;
        panel.AddChild(button);
    }

    private void OpenScene(string path)
    {
        if (GetTree().ChangeSceneToFile(path) != Error.Ok) GD.PushError("Could not open the selected game screen.");
    }

    private void OpenNetwork(string mode)
    {
        var scene = GD.Load<PackedScene>("res://scenes/multiplayer.tscn").Instantiate<ConnectionScreen>();
        scene.MenuMode = mode;
        scene.ReadStartupArguments = false;
        if (GetTree().ChangeSceneToNode(scene) != Error.Ok)
        {
            scene.Free();
            GD.PushError("Could not open the match screen.");
        }
    }
}
