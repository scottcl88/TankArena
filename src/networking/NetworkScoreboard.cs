using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TankArena.Networking;

/// <summary>Server-owned FFA kills/deaths; clients only display validated snapshots.</summary>
public partial class NetworkScoreboard : Node
{
    public int RejectedScoreMessages { get; private set; }
    public int Kills(int peer) => _scores.GetValueOrDefault(peer).Kills;
    public int Deaths(int peer) => _scores.GetValueOrDefault(peer).Deaths;
    public FfaStanding[] Standings => _scores.Select(pair => new FfaStanding(pair.Key, pair.Value.Kills)).ToArray();
    public bool RoundActive { get; private set; }
    public string DisplayName(int peer) => _names.GetValueOrDefault(peer,
        _roster.IsBot(peer) ? "Bot" : PlayerNameRules.DefaultName);
    internal int ScoreRevision => _revision;
    internal IEnumerable<(int Peer, string Name, int Kills, int Deaths)> OrderedRows() =>
        _scores.OrderByDescending(pair => pair.Value.Kills)
            .ThenBy(pair => pair.Value.Deaths).ThenBy(pair => pair.Key)
            .Select(pair => (pair.Key, DisplayName(pair.Key), pair.Value.Kills, pair.Value.Deaths));

    private NetworkPlayerRoster _roster = null!;
    private ConnectionSession _session = null!;
    private NetworkCombat _combat = null!;
    private readonly Dictionary<int, (int Kills, int Deaths)> _scores = new();
    private readonly Dictionary<int, string> _names = new();
    private int _revision;
    private bool _dirty;

    public override void _Ready()
    {
        ProcessPhysicsPriority = 20;
        _roster = GetParent<NetworkPlayerRoster>();
        _session = _roster.GetNode<ConnectionSession>("../Session");
        _combat = _roster.GetNode<NetworkCombat>("Combat");
        _combat.TankDestroyed += RecordDeath;
        _combat.ProjectileKill += RecordKill;
        _session.SessionReset += ResetScores;
    }

    private void RecordDeath(int victim)
    {
        if (!_session.IsServer || !RoundActive || !_scores.TryGetValue(victim, out var score)) return;
        _scores[victim] = (score.Kills, score.Deaths + 1);
        _dirty = true;
    }

    private void RecordKill(int shooter, int victim)
    {
        if (!_session.IsServer || !RoundActive || shooter == victim || !_scores.TryGetValue(shooter, out var score)) return;
        _scores[shooter] = (score.Kills + 1, score.Deaths);
        _dirty = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_session.IsServer || _session.State != "Listening") return;
        foreach (int peer in _scores.Keys.Where(id => !_roster.Players.ContainsKey(id)).ToArray())
        { _scores.Remove(peer); _names.Remove(peer); _dirty = true; }
        foreach (int peer in _roster.Players.Keys.Where(id => !_scores.ContainsKey(id)))
        {
            _scores.Add(peer, (0, 0));
            _names[peer] = _roster.IsBot(peer) ? "Bot" : _session.NameOf(peer);
            _dirty = true;
        }
        if (!_dirty) return;
        _dirty = false;
        int[] peers = _scores.Keys.OrderBy(id => id).ToArray();
        int[] kills = peers.Select(id => _scores[id].Kills).ToArray();
        int[] deaths = peers.Select(id => _scores[id].Deaths).ToArray();
        string[] names = peers.Select(id => _names[id]).ToArray();
        _revision++;
        foreach (int peer in _session.ReadyClientIds)
            RpcId(peer, MethodName.ReceiveScores, _revision, peers, kills, deaths, names);
    }

    public void BeginRound()
    {
        if (!_session.IsServer) return;
        foreach (int peer in _scores.Keys.ToArray()) _scores[peer] = (0, 0);
        RoundActive = true;
        _dirty = true;
    }

    public void EndRound() { if (_session.IsServer) RoundActive = false; }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void ReceiveScores(int revision, int[] peers, int[] kills, int[] deaths, string[] names)
    {
        if (_session.IsServer || Multiplayer.GetRemoteSenderId() != 1 || revision <= _revision
            || peers is null || kills is null || deaths is null || names is null
            || peers.Length > ConnectionProtocol.MaximumClients || peers.Length != kills.Length
            || peers.Length != deaths.Length || peers.Length != names.Length
            || peers.Distinct().Count() != peers.Length)
        { RejectedScoreMessages++; return; }
        for (int i = 0; i < peers.Length; i++)
            if (peers[i] <= 1 || kills[i] < 0 || deaths[i] < 0 || kills[i] > 10000 || deaths[i] > 10000
                || !PlayerNameRules.IsSafeDisplayName(names[i]))
            { RejectedScoreMessages++; return; }
        _revision = revision;
        _scores.Clear(); _names.Clear();
        for (int i = 0; i < peers.Length; i++)
        { _scores.Add(peers[i], (kills[i], deaths[i])); _names.Add(peers[i], names[i]); }
    }

    private void ResetScores() { _scores.Clear(); _names.Clear(); _revision = 0; _dirty = false; RoundActive = false; }
    public override void _ExitTree()
    {
        _combat.TankDestroyed -= RecordDeath;
        _combat.ProjectileKill -= RecordKill;
        _session.SessionReset -= ResetScores;
    }
}
