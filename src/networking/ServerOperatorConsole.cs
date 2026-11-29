using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace TankArena.Networking;

/// <summary>Dedicated host's local stdin only. All engine access stays on the main thread.</summary>
public partial class ServerOperatorConsole : Node
{
    public const int MaximumCommandsPerFrame = 4;
    private readonly ServerOperatorInbox _inbox = new();
    private readonly CancellationTokenSource _stop = new();
    private ConnectionSession _session = null!;
    private NetworkPlayerRoster _roster = null!;
    private int _ended, _failed;
    private bool _reportedEnd;
    public override void _Ready()
    {
        _session = GetNode<ConnectionSession>("../Session");
        _roster = GetNode<NetworkPlayerRoster>("../Roster");
        PrintHelp();
        _ = Task.Run(() =>
        {
            try { _inbox.Read(Console.In, _stop.Token); }
            catch (Exception error) when (error is IOException || error is InvalidOperationException || error is ObjectDisposedException)
            { Interlocked.Exchange(ref _failed, 1); }
            finally { Interlocked.Exchange(ref _ended, 1); }
        });
    }
    public override void _Process(double delta)
    {
        int dropped = _inbox.TakeDroppedCount();
        if (dropped > 0) GD.Print($"SERVER_COMMAND_REJECTED queue full; dropped={dropped}");
        for (int i = 0; i < MaximumCommandsPerFrame && _inbox.TryTake(out string line); i++) Execute(line);
        if (!_reportedEnd && Volatile.Read(ref _ended) != 0)
        {
            _reportedEnd = true;
            GD.Print(Volatile.Read(ref _failed) != 0 ? "SERVER_CONSOLE_INPUT_UNAVAILABLE" : "SERVER_CONSOLE_INPUT_CLOSED");
        }
    }
    private void Execute(string line)
    {
        if (string.IsNullOrWhiteSpace(line) && line.Length <= ServerOperatorCommand.MaximumLineCharacters) return;
        if (!_session.IsServer || _session.State != "Listening")
        { GD.Print("SERVER_COMMAND_REJECTED server is not listening"); return; }
        if (!ServerOperatorCommand.TryParse(line, out var command))
        { GD.Print("SERVER_COMMAND_REJECTED use help, status, or kick <player-id>; maximum 128 characters"); return; }
        if (command.Verb == "help") PrintHelp();
        else if (command.Verb == "status") PrintStatus();
        else if (!_session.KickClient(command.PeerId))
            GD.Print($"SERVER_COMMAND_REJECTED no connected human player with id={command.PeerId}");
    }
    private static void PrintHelp() => GD.Print("SERVER_CONSOLE_READY Local commands: help | status | kick <player-id>. Enter sends a command; Ctrl+C stops the server. Kick allows rejoining.");
    private void PrintStatus()
    {
        var match = _roster.GetNode<NetworkMatch>("Match");
        var scores = _roster.GetNode<NetworkScoreboard>("Scoreboard");
        GD.Print("SERVER_STATUS " + JsonSerializer.Serialize(new
        {
            address = _session.ListeningAddress, port = _session.ListeningPort,
            map = _roster.MapName, nextMap = match.State == "Finished" ? BuiltInMaps.NameFor(match.NextMapId) : _roster.MapName,
            round = match.RoundNumber, state = match.State, seconds = Math.Ceiling(match.TimeRemaining),
            humans = _session.ReadyClientCount, bots = _roster.BotCount,
            players = _session.ReadyClientIds.OrderBy(id => id).Select(id => new
            { id, name = _session.NameOf(id), kills = scores.Kills(id), deaths = scores.Deaths(id) }).ToArray()
        }));
    }
    public override void _ExitTree() => _stop.Cancel();
}
