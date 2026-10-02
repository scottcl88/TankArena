using Godot;
using TankArena.Gameplay.Weapons;

namespace TankArena.Networking;

/// <summary>Replicates the server's panel clock; clients only display its shot rule.</summary>
public partial class NetworkPhasePanel : Node
{
    public int AppliedSnapshots { get; private set; }
    public int RejectedSnapshots { get; private set; }

    private ConnectionSession _session = null!;
    private PhaseRicochetPanel _panel = null!;
    private int _sequence;
    private int _lastReceivedSequence;
    private float _sendTimer;

    public override void _Ready()
    {
        ProcessPhysicsPriority = 10;
        _session = GetNode<ConnectionSession>("../../Session");
        _panel = GetNode<PhaseRicochetPanel>("../World/Arena/PhasePanel");
        _panel.AdvanceLocally = false;
        _session.ClientJoined += SendToNewClient;
        _session.SessionReset += Reset;
    }

    public override void _PhysicsProcess(double delta)
    {
        bool authoritative = _session.IsServer && _session.State == "Listening";
        _panel.AdvanceLocally = authoritative;
        if (!authoritative || _session.ReadyClientCount == 0) return;
        _sendTimer += (float)delta;
        if (_sendTimer < 0.1f) return;
        _sendTimer = 0;
        _sequence++;
        foreach (int peer in _session.ReadyClientIds)
            RpcId(peer, MethodName.ReceivePhase, _sequence, _panel.PhaseTimeSeconds);
    }

    private void SendToNewClient(long peer)
    {
        if (!_session.IsServer) return;
        _sequence++;
        RpcId(peer, MethodName.ReceivePhase, _sequence, _panel.PhaseTimeSeconds);
    }

    // A skipped one-second warning changes what players can anticipate. These small
    // state updates use reliable delivery, like the existing combat/match state.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void ReceivePhase(int sequence, float phaseTime)
    {
        if (_session.IsServer || _session.State != "Connected" || Multiplayer.GetRemoteSenderId() != 1
            || sequence <= _lastReceivedSequence || !float.IsFinite(phaseTime)
            || phaseTime < 0 || phaseTime >= _panel.CycleSeconds)
        {
            RejectedSnapshots++;
            GD.Print("NETWORK_PHASE_REJECTED");
            return;
        }
        _lastReceivedSequence = sequence;
        _panel.SetPhaseTime(phaseTime);
        AppliedSnapshots++;
    }

    private void Reset()
    {
        _sequence = 0;
        _lastReceivedSequence = 0;
        _sendTimer = 0;
        _panel.AdvanceLocally = false;
        _panel.SetPhaseTime(0);
    }

    public override void _ExitTree()
    {
        _session.ClientJoined -= SendToNewClient;
        _session.SessionReset -= Reset;
    }
}
