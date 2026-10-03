using Godot;
using System;
using TankArena.Preferences;

namespace TankArena.Presentation;

/// <summary>Shared player preferences with reversible display preview and explicit saving.</summary>
public partial class SettingsPanel : Control
{
    public const double DisplayConfirmationSeconds = 15;
    public bool InMatch { get; set; }
    public event Action Closed;
    private PlayerSettings _settings;
    private CenterContainer _form;
    private CenterContainer _confirmation;
    private CheckButton _fullscreen;
    private HSlider _volume;
    private HSlider _sensitivity;
    private Label _volumeValue;
    private Label _sensitivityValue;
    private Label _status;
    private Label _countdown;
    private Button _keep;
    private PlayerPreferences _pending;
    private PlayerSettings.DisplayState _previousDisplay;
    private ulong _deadline;
    private bool _inputBlocked;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ProcessMode = ProcessModeEnum.Always;
        _settings = PlayerSettings.Instance;
        var background = new ColorRect { Color = new Color(0.025f, 0.045f, 0.07f) };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _form = new CenterContainer { Name = "Form" };
        AddChild(_form);
        _form.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer { Name = "Fields", CustomMinimumSize = new Vector2(620, 0) };
        column.AddThemeConstantOverride("separation", 18);
        _form.AddChild(column);
        var title = new Label { Text = "Settings" };
        title.AddThemeFontSizeOverride("font_size", 36);
        column.AddChild(title);
        if (InMatch) column.AddChild(new Label { Text = "The arena keeps running while Settings is open." });
        _fullscreen = new CheckButton { Name = "Fullscreen", Text = "Fullscreen", Disabled = !_settings.CanChangeDisplay };
        column.AddChild(_fullscreen);
        column.AddChild(new Label { Text = _settings.CanChangeDisplay
            ? "F11 returns to a safe window at any time."
            : "Fullscreen is available in a standalone game window." });
        _volumeValue = new Label();
        column.AddChild(_volumeValue);
        _volume = new HSlider { Name = "Volume", MinValue = 0, MaxValue = 100, Step = 5 };
        _volume.ValueChanged += _ => UpdateValues();
        column.AddChild(_volume);
        _sensitivityValue = new Label();
        column.AddChild(_sensitivityValue);
        _sensitivity = new HSlider { Name = "Sensitivity", MinValue = PlayerPreferences.MinimumSensitivityPercent,
            MaxValue = PlayerPreferences.MaximumSensitivityPercent, Step = 5 };
        _sensitivity.ValueChanged += _ => UpdateValues();
        column.AddChild(_sensitivity);
        column.AddChild(new Label { Text = "Mouse sensitivity applies in solo and multiplayer.\nW/S: drive • A/D: turn • Space: jump • Left click: fire" });
        _status = new Label { Name = "Status", AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(620, 50) };
        column.AddChild(_status);
        AddButton(column, "Apply", "Apply and save", Apply);
        AddButton(column, "Defaults", "Restore defaults", () => LoadFields(new PlayerPreferences(), true));
        AddButton(column, "Back", "Back", Close);

        _confirmation = new CenterContainer { Name = "DisplayConfirmation", Visible = false };
        AddChild(_confirmation);
        _confirmation.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var confirmColumn = new VBoxContainer { Name = "Fields", CustomMinimumSize = new Vector2(620, 0) };
        confirmColumn.AddThemeConstantOverride("separation", 18);
        _confirmation.AddChild(confirmColumn);
        _countdown = new Label { Name = "Countdown" };
        confirmColumn.AddChild(_countdown);
        _keep = AddButton(confirmColumn, "Keep", "Keep and save", KeepDisplay);
        AddButton(confirmColumn, "Revert", "Revert", () => RevertDisplay("Display change reverted. Settings were not saved."));
        _settings.DisplayRecovered += OnDisplayRecovered;
        Hide();
    }

    public void Open()
    {
        if (!_inputBlocked) { _settings.BlockGameplayInput(); _inputBlocked = true; }
        Input.MouseMode = Input.MouseModeEnum.Visible;
        LoadFields(_settings.Current, false);
        _status.Text = _settings.StorageStatus;
        Show();
        _form.GetNode<Button>("Fields/Back").GrabFocus();
    }

    private void LoadFields(PlayerPreferences preferences, bool defaults)
    {
        _fullscreen.ButtonPressed = _settings.CanChangeDisplay ? preferences.Fullscreen : _settings.Current.Fullscreen;
        _volume.Value = preferences.MasterVolumePercent;
        _sensitivity.Value = preferences.MouseSensitivityPercent;
        UpdateValues();
        if (defaults) _status.Text = "Defaults selected. Choose Apply and save to use them.";
    }

    private void UpdateValues()
    {
        if (_volume is null || _sensitivity is null) return;
        _volumeValue.Text = $"Master volume: {_volume.Value:0}%";
        _sensitivityValue.Text = $"Mouse sensitivity: {_sensitivity.Value / 100:0.00}×";
    }

    private void Apply()
    {
        var preferences = _settings.Current with
        {
            Fullscreen = _fullscreen.ButtonPressed,
            MasterVolumePercent = (int)_volume.Value,
            MouseSensitivityPercent = (int)_sensitivity.Value
        };
        if (_settings.CanChangeDisplay && preferences.Fullscreen != _settings.IsFullscreen)
        {
            _previousDisplay = _settings.CaptureDisplay();
            _pending = preferences;
            _deadline = Time.GetTicksMsec() + (ulong)(DisplayConfirmationSeconds * 1000);
            _form.Hide();
            _confirmation.Show();
            UpdateCountdown();
            _keep.GrabFocus();
            _settings.SetFullscreen(preferences.Fullscreen);
            return;
        }
        Save(preferences);
    }

    private bool Save(PlayerPreferences preferences)
    {
        bool saved = _settings.TrySave(preferences);
        _status.Text = saved ? "Settings saved." : _settings.StorageStatus;
        return saved;
    }

    private void KeepDisplay()
    {
        if (_pending is null) return;
        // A stalled render cannot turn an expired display preview into a persisted choice.
        if (Time.GetTicksMsec() >= _deadline) { RevertDisplay("Display change timed out. Settings were not saved."); return; }
        var preferences = _pending;
        _pending = null;
        _confirmation.Hide();
        _form.Show();
        if (!Save(preferences))
        {
            _settings.RestoreDisplay(_previousDisplay);
            LoadFields(_settings.Current, false);
        }
        _form.GetNode<Button>("Fields/Back").GrabFocus();
    }

    private void RevertDisplay(string message)
    {
        if (_pending is null) return;
        _pending = null;
        _settings.RestoreDisplay(_previousDisplay);
        _confirmation.Hide();
        _form.Show();
        LoadFields(_settings.Current, false);
        _status.Text = message;
        _form.GetNode<Button>("Fields/Back").GrabFocus();
    }

    private void OnDisplayRecovered()
    {
        // F11 takes precedence over rollback to a prior fullscreen state.
        _pending = null;
        _confirmation.Hide();
        _form.Show();
        LoadFields(_settings.Current, false);
        _status.Text = string.IsNullOrEmpty(_settings.StorageStatus) ? "Returned to windowed mode." : _settings.StorageStatus;
        if (Visible) _form.GetNode<Button>("Fields/Back").GrabFocus();
    }

    public override void _Process(double delta)
    {
        if (_pending is null) return;
        if (Time.GetTicksMsec() >= _deadline) RevertDisplay("Display change timed out. Settings were not saved.");
        else UpdateCountdown();
    }

    private void UpdateCountdown() => _countdown.Text = $"Keep this display setting?\nReverting in {Math.Ceiling(Math.Max(0, ((double)_deadline - Time.GetTicksMsec()) / 1000)):0} seconds.\nF11 returns to windowed mode.";

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (!Visible || !@event.IsActionPressed("ui_cancel")) return;
        if (_pending is not null) RevertDisplay("Display change reverted. Settings were not saved.");
        else Close();
        GetViewport().SetInputAsHandled();
    }

    public void Close()
    {
        if (!Visible) return;
        RevertDisplay("Display change reverted.");
        ReleaseInputBlock();
        Hide();
        Closed?.Invoke();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut) RevertDisplay("Display change reverted after switching away.");
    }

    public override void _ExitTree()
    {
        if (_pending is not null) { _pending = null; _settings.RestoreDisplay(_previousDisplay); }
        ReleaseInputBlock();
        if (_settings is not null) _settings.DisplayRecovered -= OnDisplayRecovered;
    }

    private void ReleaseInputBlock()
    {
        if (!_inputBlocked) return;
        _settings.ReleaseGameplayInput();
        _inputBlocked = false;
    }

    private static Button AddButton(VBoxContainer column, string name, string text, Action action)
    {
        var button = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(0, 48) };
        button.Pressed += action;
        column.AddChild(button);
        return button;
    }
}
