using System;
using System.IO;
using System.Text;
using System.Text.Json;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class ServerSettingsTests
{
    public static void Run()
    {
        var defaults = Parse("{\"formatVersion\":1}");
        Check(defaults.Map == "circuit", "Old settings must retain Circuit.");
        Check(defaults.MapRotation.Length == 0, "Rotation must be opt-in.");
        var rotation = Parse("""{"formatVersion":1,"map":"causeway","mapRotation":["causeway","switchback","circuit"]}""");
        Check(rotation.MapRotation.Length == 3 && rotation.MapRotation[1] == "switchback", "Rotation order lost.");
        Parse("""{"formatVersion":1,"mapRotation":["circuit"]}""");
        Parse("""{"formatVersion":1,"mapRotation":["circuit","causeway","circuit"]}""");
        foreach (string value in new[] { "null", "\"circuit\"", "[\"causeway\",\"circuit\"]", "[null]", "[\"circuit\",\"unknown\"]",
            "[\"circuit\",\"../custom\"]", "[\"circuit\",\"circuit\",\"circuit\",\"circuit\",\"circuit\",\"circuit\",\"circuit\",\"circuit\",\"circuit\"]" })
            Reject("{\"formatVersion\":1,\"mapRotation\":" + value + "}");
        Check(Parse("{\"formatVersion\":1,\"map\":\"causeway\"}").Map == "causeway", "Causeway rejected.");
        Check(Parse("{\"formatVersion\":1,\"map\":\"switchback\"}").Map == "switchback", "Switchback rejected.");
        foreach (string map in new[] { "", "Circuit", "res://scenes/arena/m6_causeway.tscn", "../custom", "unknown" })
            Reject("{\"formatVersion\":1,\"map\":\"" + map + "\"}");
        Reject("{\"formatVersion\":1,\"map\":null}");
        Parse("\uFEFF{\"formatVersion\":1}");
        Check(defaults.BindAddress == "127.0.0.1" && defaults.Port == 28740 && defaults.EnableBots
            && defaults.RoundSeconds == 180 && defaults.ScoreTarget == 5 && defaults.IntermissionSeconds == 8,
            "Omitted settings must preserve the accepted defaults.");
        var configured = Parse("""
            {"formatVersion":1,"bindAddress":"192.168.1.23","port":1024,
             "roundSeconds":5,"scoreTarget":1,"intermissionSeconds":2,"enableBots":false}
            """);
        Check(configured.BindAddress == "192.168.1.23" && configured.Port == 1024 && !configured.EnableBots
            && configured.RoundSeconds == 5 && configured.ScoreTarget == 1 && configured.IntermissionSeconds == 2,
            "Operator values must survive parsing.");
        Parse("{\"formatVersion\":1,\"port\":65535,\"roundSeconds\":1800,\"scoreTarget\":1000,\"intermissionSeconds\":30}");
        foreach (string bad in new[] { "{}", "null", "[]", "{", "{\"formatVersion\":2}",
            "{\"formatVersion\":1,\"scoreTargt\":5}", "{\"formatVersion\":1,\"port\":28740,\"port\":30000}",
            "{\"formatVersion\":1,\"enableBots\":\"false\"}", "{\"formatVersion\":1,\"roundSeconds\":5.5}" }) Reject(bad);
        foreach (string ip in new[] { "0.0.0.0", "0.1.2.3", "224.1.1.1", "255.255.255.255", "::1", "localhost", "127.1", "", "127.0.0.1 " })
            Reject("{\"formatVersion\":1,\"bindAddress\":\"" + ip + "\"}");
        Reject("{\"formatVersion\":1,\"bindAddress\":null}");
        foreach (var entry in new[] { ("port", 1023), ("port", 65536), ("roundSeconds", 4), ("roundSeconds", 1801),
            ("scoreTarget", 0), ("scoreTarget", 1001), ("intermissionSeconds", 1), ("intermissionSeconds", 31) })
            Reject($"{{\"formatVersion\":1,\"{entry.Item1}\":{entry.Item2}}}");
        Reject(new string(' ', ServerSettings.MaximumFileBytes + 1));
    }

    private static ServerSettings Parse(string json) => ServerSettings.Parse(Encoding.UTF8.GetBytes(json));
    private static void Reject(string json)
    {
        try { Parse(json); }
        catch (Exception error) when (error is JsonException || error is InvalidDataException) { return; }
        throw new InvalidOperationException("Invalid server settings were accepted: " + json);
    }
    private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
}
