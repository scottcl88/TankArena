using System;
using System.IO;
using System.Text;
using System.Text.Json;
using TankArena.Preferences;

namespace TankArena.Gameplay.Tests;

internal static class PlayerPreferencesTests
{
    public static void Run()
    {
        var defaults = new PlayerPreferences();
        Check(!defaults.Fullscreen && defaults.MasterVolumePercent == 100
            && defaults.MouseSensitivityPercent == 100 && !defaults.FirstRunTipDismissed, "Accepted defaults changed.");
        Check(Parse("{\"formatVersion\":1}") == defaults, "Missing optional fields should use defaults.");
        var changed = defaults with { Fullscreen = true, MasterVolumePercent = 0,
            MouseSensitivityPercent = 200, FirstRunTipDismissed = true };
        changed.Validate();
        (changed with { MasterVolumePercent = 100, MouseSensitivityPercent = 25 }).Validate();
        foreach (string invalid in new[] {
            "null", "[]", "{}", "{\"formatVersion\":2}", "{\"formatVersion\":\"1\"}", "{\"formatVersion\":null}",
            "{\"formatVersion\":1,\"formatVersion\":1}", "{\"formatVersion\":1,\"unknown\":true}",
            "{\"formatVersion\":1,\"fullscreen\":\"yes\"}", "{\"formatVersion\":1,\"masterVolumePercent\":-1}",
            "{\"formatVersion\":1,\"masterVolumePercent\":101}", "{\"formatVersion\":1,\"masterVolumePercent\":50.5}",
            "{\"formatVersion\":1,\"mouseSensitivityPercent\":24}", "{\"formatVersion\":1,\"mouseSensitivityPercent\":201}",
            "{\"formatVersion\":1,\"mouseSensitivityPercent\":100,\"mouseSensitivityPercent\":110}",
            "{\"formatVersion\":1,\"firstRunTipDismissed\":null}" })
            Reject(() => Parse(invalid), "Invalid preference JSON accepted: " + invalid);
        Reject(() => Parse(new string(' ', PlayerPreferences.MaximumFileBytes + 1)), "Oversized file accepted.");
        Reject(() => (defaults with { MouseSensitivityPercent = int.MaxValue }).Validate(), "Unbounded sensitivity accepted.");
        byte[] bom = Encoding.UTF8.GetPreamble();
        byte[] content = Encoding.UTF8.GetBytes("{\"formatVersion\":1}");
        var withBom = new byte[bom.Length + content.Length];
        bom.CopyTo(withBom, 0); content.CopyTo(withBom, bom.Length);
        Check(PlayerPreferences.Parse(withBom) == defaults, "UTF-8 BOM failed.");

        string folder = Path.Combine(Directory.GetCurrentDirectory(), ".godot", "preferences-test-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, "player settings.json");
        try
        {
            Check(PlayerPreferences.Load(path) == defaults, "Missing preferences did not use defaults.");
            changed.Save(path);
            Check(PlayerPreferences.Load(path) == changed, "Restart persistence lost settings.");
            defaults.Save(path);
            Check(PlayerPreferences.Load(path) == defaults, "Atomic update failed.");
            Reject(() => (defaults with { MasterVolumePercent = -1 }).Save(path), "Invalid save accepted.");
            Check(PlayerPreferences.Load(path) == defaults, "Invalid save changed previous settings.");
            File.WriteAllText(path, "broken");
            Reject(() => PlayerPreferences.Load(path), "Unreadable JSON accepted.");
            Check(File.ReadAllText(path) == "broken", "Invalid file was modified while loading.");
            try { defaults.Save(folder); throw new InvalidOperationException("Saving over a directory succeeded."); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            Check(File.ReadAllText(path) == "broken", "Failed save changed existing data.");
            Check(Directory.GetFiles(Path.GetDirectoryName(folder)!, Path.GetFileName(folder) + ".*.tmp").Length == 0,
                "Failed save retained temporary output.");
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (Directory.Exists(folder)) Directory.Delete(folder);
        }
    }

    private static PlayerPreferences Parse(string json) => PlayerPreferences.Parse(Encoding.UTF8.GetBytes(json));
    private static void Reject(Action action, string message)
    {
        try { action(); }
        catch (Exception error) when (error is InvalidDataException or JsonException) { return; }
        throw new InvalidOperationException(message);
    }
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
