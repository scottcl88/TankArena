using Godot;
using System;

namespace TankArena.Networking;

/// <summary>Server-owned short FFA rounds; clients receive display state only.</summary>
public partial class NetworkMatch : Node
{
    [Export] public float RoundSeconds { get; set; } = 180;
    [Export] public int ScoreTarget { get; set; } = 5;
    [Export] public float IntermissionSeconds { get; set; } = 8;
    public int[] MapRotation { get; set; } = Array.Empty<int>();
    public int NextMapId { get; private set; }

    public string State { get; private set; } = "Waiting";
    public float TimeRemaining { get; private set; }
    public int WinnerPeerId { get; private set; }
    public int RoundNumber { get; private set; }
    public int RejectedMatchMessages { get; private set; }
    public string WinnerName { get; private set; } = "";
    public string MatchText
    {
        get
        {
            if (State == "Waiting") return "Waiting for a player";
            int seconds = (int)Math.Ceiling(TimeRemaining);
            string clock = $"{seconds / 60}:{seconds % 60:00}";
            if (State == "Playing") return $"Round {RoundNumber} • First to {ScoreTarget} • {clock}";
            string result = WinnerPeerId == 0 ? "Draw" : $"{WinnerName} wins";
            return $"{result} • Next: {BuiltInMaps.NameFor(NextMapId)} in {Math.Ceiling(TimeRemaining)}s";
        }
    }

    private NetworkPlayerRoster _roster = null!;
    private ConnectionSession _session = null!;
    private NetworkScoreboard _scores = null!;
    private NetworkCombat _combat = null!;
    private int _revision, _tick;
    private bool _dirty;
    private int _rotationIndex;
    private bool _rotateNextRound;

    public override void _Ready()
    {
        ProcessPhysicsPriority = 30;
        _roster = GetParent<NetworkPlayerRoster>();
        _session = _roster.GetNode<ConnectionSession>("../Session");
        _scores = _roster.GetNode<NetworkScoreboard>("Scoreboard");
        _combat = _roster.GetNode<NetworkCombat>("Combat");
        _session.SessionReset += Reset;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_session.IsServer || _session.State != "Listening") return;
        int humans = _roster.PlayerCount - _roster.BotCount;
        if (humans == 0)
        {
            if (State != "Waiting")
            {
                _scores.EndRound();
                _combat.SetMatchActive(false);
                State = "Waiting";
                TimeRemaining = 0;
                WinnerPeerId = 0;
                _dirty = true;
            }
            else _combat.SetMatchActive(false);
        }
        else if (State == "Waiting") BeginRound();
        else if (State == "Playing")
        {
            TimeRemaining = FfaMatchRules.StepClock(TimeRemaining, (float)delta);
            if (FfaMatchRules.HasReachedTarget(_scores.Standings, ScoreTarget) || TimeRemaining <= 0)
                FinishRound();
        }
        else
        {
            TimeRemaining = FfaMatchRules.StepClock(TimeRemaining, (float)delta);
            if (TimeRemaining <= 0) BeginRound();
        }
        _tick++;
        if (!_dirty && _tick % 30 != 0) return;
        _dirty = false;
        _revision++;
        int state = State == "Waiting" ? 0 : State == "Playing" ? 1 : 2;
        foreach (int peer in _session.ReadyClientIds)
            RpcId(peer, MethodName.ReceiveMatch, _revision, state, TimeRemaining, WinnerPeerId, RoundNumber, ScoreTarget, WinnerName, NextMapId);
    }

    private void BeginRound()
    {
        ScoreTarget = Math.Clamp(ScoreTarget, 1, 1000);
        _combat.SetMatchActive(false);
        if (_rotateNextRound)
        {
            _roster.ChangeRoundMap(NextMapId);
            if (MapRotation.Length > 0) _rotationIndex = (_rotationIndex + 1) % MapRotation.Length;
            _rotateNextRound = false;
        }
        _roster.ResetRoundPositions();
        _scores.BeginRound();
        _combat.SetMatchActive(true);
        State = "Playing";
        TimeRemaining = Math.Clamp(RoundSeconds, 5, 1800);
        WinnerPeerId = 0;
        WinnerName = "";
        RoundNumber++;
        NextMapId = _roster.MapId;
        _dirty = true;
    }

    private void FinishRound()
    {
        WinnerPeerId = FfaMatchRules.Winner(_scores.Standings);
        WinnerName = WinnerPeerId == 0 ? "" : _scores.DisplayName(WinnerPeerId);
        State = "Finished";
        TimeRemaining = Math.Clamp(IntermissionSeconds, 2, 30);
        _scores.EndRound();
        _combat.SetMatchActive(false);
        NextMapId = MapRotation.Length == 0 ? _roster.MapId : MapRotation[(_rotationIndex + 1) % MapRotation.Length];
        _rotateNextRound = true;
        _dirty = true;
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void ReceiveMatch(int revision, int state, float remaining, int winner, int round, int target, string winnerName, int nextMapId)
    {
        if (_session.IsServer || Multiplayer.GetRemoteSenderId() != 1 || revision <= _revision
            || state < 0 || state > 2 || !BuiltInMaps.IsValidId(nextMapId) || !float.IsFinite(remaining) || remaining < 0 || remaining > 1800
            || winner < 0 || round < 0 || round > 1000000 || target < 1 || target > 1000
            || (state != 2 && winner != 0)
            || (winner == 0 && winnerName != "")
            || (winner != 0 && !PlayerNameRules.IsSafeDisplayName(winnerName)))
        { RejectedMatchMessages++; return; }
        _revision = revision;
        State = state == 0 ? "Waiting" : state == 1 ? "Playing" : "Finished";
        TimeRemaining = remaining;
        WinnerPeerId = winner;
        WinnerName = winnerName;
        RoundNumber = round;
        ScoreTarget = target;
        NextMapId = nextMapId;
    }

    private void Reset()
    {
        State = "Waiting";
        TimeRemaining = 0;
        WinnerPeerId = 0;
        WinnerName = "";
        RoundNumber = 0;
        _revision = _tick = 0;
        _dirty = false;
        _rotationIndex = NextMapId = 0;
        _rotateNextRound = false;
        MapRotation = Array.Empty<int>();
    }

    public override void _ExitTree() { _session.SessionReset -= Reset; }
}
