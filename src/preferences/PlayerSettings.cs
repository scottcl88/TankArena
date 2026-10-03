using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace TankArena.Preferences;

/// <summary>One client-local preference lifetime across menu, practice and network scenes.</summary>
public partial class PlayerSettings : Node
{
    public static PlayerSettings Instance { get; private set; }
    public PlayerPreferences Current { get; private set; } = new();
    public string StorageStatus { get; private set; } = "";
    public bool CanChangeDisplay => DisplayServer.GetName() != "headless" && !Engine.IsEmbeddedInEditor();
    public bool IsFullscreen => CanChangeDisplay && DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
    public static float MouseSensitivityMultiplier => (Instance?.Current.MouseSensitivityPercent ?? 100) / 100f;
    public bool IsBlockingGameplayInput => _inputBlocks > 0;
    public static bool GameplayInputBlocked => Instance?.IsBlockingGameplayInput ?? false;
    public event Action DisplayRecovered;
    private string _path;
    private bool _ephemeral;
    private bool _loadFailed;
    private DisplayState _windowedState;
    private int _inputBlocks;

    public void BlockGameplayInput() => _inputBlocks++;
    public void ReleaseGameplayInput() => _inputBlocks = Math.Max(0, _inputBlocks - 1);

    public readonly record struct DisplayState(DisplayServer.WindowMode Mode, Vector2I Size, Vector2I Position, bool Borderless);

    public override void _EnterTree() => Instance = this;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        // Server/headless probes must not read player files or touch display/audio state.
        if (DisplayServer.GetName() == "headless" || Engine.IsEditorHint())
        { _ephemeral = true; SetProcessInput(false); return; }
        _ephemeral = OS.GetCmdlineUserArgs().Contains("--no-player-settings");
        _path = ProjectSettings.GlobalizePath("user://player_settings.json");
        if (!_ephemeral)
        {
            try { Current = PlayerPreferences.Load(_path); }
            catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException or JsonException)
            {
                _loadFailed = true;
                StorageStatus = "Saved settings could not be read. Using defaults; the existing file has been kept.";
            }
        }
        ApplyAudio();
        if (CanChangeDisplay)
        {
            _windowedState = CaptureDisplay();
            if (Current.Fullscreen && !OS.GetCmdlineUserArgs().Contains("--safe-window")) SetFullscreen(true);
        }
    }

    public bool TrySave(PlayerPreferences preferences)
    {
        preferences.Validate();
        if (_loadFailed)
        { StorageStatus = "Settings could not be saved because the existing file could not be read. Your file has been kept."; return false; }
        try
        {
            if (!_ephemeral) preferences.Save(_path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { StorageStatus = "Settings could not be saved. Your previous settings have been kept."; return false; }
        Current = preferences;
        StorageStatus = "";
        ApplyAudio();
        return true;
    }

    private void ApplyAudio()
    {
        if (DisplayServer.GetName() == "headless") return;
        int master = AudioServer.GetBusIndex("Master");
        if (master < 0) return;
        AudioServer.SetBusMute(master, Current.MasterVolumePercent == 0);
        AudioServer.SetBusVolumeLinear(master, Current.MasterVolumePercent / 100f);
    }

    public DisplayState CaptureDisplay() => new(DisplayServer.WindowGetMode(), DisplayServer.WindowGetSize(),
        DisplayServer.WindowGetPosition(), DisplayServer.WindowGetFlag(DisplayServer.WindowFlags.Borderless));

    public void RestoreDisplay(DisplayState state)
    {
        if (!CanChangeDisplay) return;
        DisplayServer.WindowSetMode(state.Mode);
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, state.Borderless);
        if (state.Mode == DisplayServer.WindowMode.Windowed)
        { DisplayServer.WindowSetSize(state.Size); DisplayServer.WindowSetPosition(state.Position); }
    }

    public void SetFullscreen(bool fullscreen)
    {
        if (!CanChangeDisplay) return;
        if (fullscreen)
        {
            if (!IsFullscreen) _windowedState = CaptureDisplay();
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        }
        else
        {
            RestoreDisplay(_windowedState);
            // A saved fullscreen startup may have no usable prior windowed state.
            if (IsFullscreen) RecoverWindow();
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventKey key || !key.Pressed || key.Echo || key.Keycode != Key.F11 || !CanChangeDisplay) return;
        RecoverWindow();
        var preferences = Current with { Fullscreen = false };
        if (!TrySave(preferences)) Current = preferences; // Recovery must work even when persistence fails.
        DisplayRecovered?.Invoke();
        GetViewport().SetInputAsHandled();
    }

    private void RecoverWindow()
    {
        Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Visible;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, false);
        Rect2I usable = DisplayServer.ScreenGetUsableRect();
        var size = new Vector2I(Math.Min(1280, Math.Max(320, usable.Size.X - 80)),
            Math.Min(720, Math.Max(240, usable.Size.Y - 80)));
        DisplayServer.WindowSetSize(size);
        DisplayServer.WindowSetPosition(usable.Position + (usable.Size - size) / 2);
        _windowedState = CaptureDisplay();
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }
}
