using System;
using System.IO;
using System.Text;
using System.Text.Json;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class SavedServerListTests
{
    public static void Run()
    {
        var list = new SavedServerList().Add(" Example.COM. ", 28740).Add("example.com", 28740).Add("example.com", 28741);
        Check(list.Servers.Length == 2 && list.Servers[0].Address == "example.com", "Normalization/deduplication failed.");
        foreach (string invalid in new[] { "", "http://example.com", "example.com/path", "host:1234", "::1", "0.0.0.0", "224.1.1.1", "bad host", "-bad.com", "bad-.com", "a..b", "a..", "../custom", "x\nstatus", new string('a',64)+".com" })
            Check(!SavedServerList.TryAddress(invalid, 28740, out _), "Invalid bookmark accepted: " + invalid);
        Check(!SavedServerList.TryAddress("localhost", 1023, out _) && !SavedServerList.TryAddress("localhost", 65536, out _), "Invalid ports accepted.");
        list = new();
        for (int i = 0; i < 8; i++) list = list.Add("host"+i,28740);
        try { list.Add("ninth",28740); throw new Exception("Ninth address accepted."); } catch (InvalidDataException) { }
        Check(list.Remove(3).Servers.Length == 7 && list.Remove(3).Servers[3].Address == "host4", "Removal/order failed.");
        foreach (string bad in new[] { "null", "[]", "{}", "{\"formatVersion\":2}", "{\"formatVersion\":\"1\"}", "{\"formatVersion\":null}", "{\"formatVersion\":1,\"servers\":null}", "{\"formatVersion\":1,\"unknown\":1}",
            "{\"formatVersion\":1,\"servers\":[{\"address\":\"localhost\",\"port\":1}]}", "{\"formatVersion\":1,\"servers\":[{\"address\":\"localhost\",\"port\":28740,\"port\":28741}]}",
            "{\"formatVersion\":1,\"servers\":[{\"address\":\"LOCALHOST\",\"port\":28740},{\"address\":\"localhost\",\"port\":28740}]}" })
        {
            try { SavedServerList.Parse(Encoding.UTF8.GetBytes(bad)); throw new Exception("Bad file accepted."); }
            catch (Exception error) when (error is InvalidDataException || error is JsonException) { }
        }
        string folder = Path.Combine(Directory.GetCurrentDirectory(), ".godot", "bookmark-test-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, "saved servers.json");
        try
        {
            Check(SavedServerList.Load(path).Servers.Length == 0, "Missing file failed.");
            list.Save(path); Check(SavedServerList.Load(path).Servers.Length == 8, "Save/load failed.");
            list.Remove(0).Save(path); Check(SavedServerList.Load(path).Servers[0].Address == "host1", "Atomic replacement failed.");
            File.WriteAllText(path, "broken");
            try { SavedServerList.Load(path); } catch (JsonException) { }
            Check(File.ReadAllText(path) == "broken", "Broken file was overwritten.");
            try { list.Save(folder); throw new Exception("Replacing a directory was accepted."); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) { }
            Check(File.ReadAllText(path) == "broken" && Directory.GetFiles(Path.GetDirectoryName(folder)!, Path.GetFileName(folder)+".*.tmp").Length == 0,
                "Failed save lost data or retained temporary file.");
        }
        finally { if (File.Exists(path)) File.Delete(path); if (Directory.Exists(folder)) Directory.Delete(folder); }
    }
    private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
}
