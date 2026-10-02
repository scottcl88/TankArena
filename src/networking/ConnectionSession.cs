using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TankArena.Networking;

/// <summary>First M4 experiment: transport and compatibility, with no game authority on clients.</summary>
public partial class ConnectionSession : Node
{
    public event Action<long> ClientJoined;
    public event Action<long> ClientLeft;
    public event Action SessionReset;
    public event Action<int> MapSelected;
    public int MapId { get; private set; }
    public string State { get; private set; } = "Idle";
    public string Status { get; private set; } = "Ready to connect.";
    public int ConnectedClientCount { get; private set; }
    public int AcceptedConnections { get; private set; }
    public int RejectedConnections { get; private set; }
    public bool IsServer { get; private set; }
    public string ListeningAddress { get; private set; } = "";
    public int ListeningPort { get; private set; }
    public string RequestedPlayerName { get; set; } = PlayerNameRules.DefaultName;
    public string NameOf(int peer) => _displayNames.GetValueOrDefault(peer, PlayerNameRules.DefaultName);

    public int ReadyClientCount => _readyClients.Count;
    public IReadOnlyCollection<int> ReadyClientIds => _readyClients;
    private readonly HashSet<int> _readyClients = new();
    private readonly Dictionary<int, string> _displayNames = new();
    private readonly Dictionary<int, double> _awaitingReady = new();

    private SceneMultiplayer _api = null!;
    private ENetMultiplayerPeer _peer;
    private int _version;
    private double _remaining;
    private bool _closing;

    public override void _Ready()
    {
        _api = (SceneMultiplayer)Multiplayer;
        _api.ServerRelay = false;
        _api.AllowObjectDecoding = false;
        _api.AuthTimeout = ConnectionProtocol.TimeoutSeconds;
        _api.AuthCallback = Callable.From<long, byte[]>(ReceiveHello);
        _api.PeerAuthenticating += SendHello;
        _api.PeerAuthenticationFailed += AuthenticationFailed;
        _api.PeerConnected += PeerConnected;
        _api.PeerDisconnected += PeerDisconnected;
        _api.ConnectedToServer += Connected;
        _api.ConnectionFailed += Failed;
        _api.ServerDisconnected += ServerStopped;
    }

    public bool StartServer(int port, string bindAddress = "127.0.0.1", int version = ConnectionProtocol.Version)
        => StartMappedServer(port, bindAddress, version, 0);

    public bool StartMappedServer(int port, string bindAddress, int version, int mapId)
    {
        Disconnect();
        if (!ConnectionProtocol.IsValidPort(port) || string.IsNullOrWhiteSpace(bindAddress))
            return Fail("Use a port from 1024 to 65535 and a bind address.");
        if (!BuiltInMaps.IsValidId(mapId)) return Fail("Choose a shipped TankArena map.");
        SelectMap(mapId);
        IsServer = true;
        _version = version;
        _peer = new ENetMultiplayerPeer();
        _peer.SetBindIP(bindAddress);
        Error error = _peer.CreateServer(port, ConnectionProtocol.MaximumClients, 3);
        if (error != Error.Ok)
            return Fail($"Could not listen on {bindAddress}:{port} ({error}). The port may be in use.");
        // Reassert unlimited bandwidth: this engine's server creation can put the
        // channel count into the receive limit, starving unreliable player input.
        _peer.Host.BandwidthLimit(0, 0);
        _api.MultiplayerPeer = _peer;
        ListeningAddress = bindAddress;
        ListeningPort = port;
        SetStatus("Listening", $"Listening on {bindAddress}:{port}.");
        return true;
    }

    public bool Join(string address, int port, int version = ConnectionProtocol.Version)
    {
        Disconnect();
        address = address?.Trim();
        if (!ConnectionProtocol.IsValidPort(port) || string.IsNullOrEmpty(address) || address.Length > 253)
            return Fail("Enter an address and a port from 1024 to 65535.");
        _version = version;
        _peer = new ENetMultiplayerPeer();
        Error error = _peer.CreateClient(address, port, 3);
        if (error != Error.Ok)
            return Fail($"Could not connect ({error}). Check the address.");
        _api.MultiplayerPeer = _peer;
        _remaining = ConnectionProtocol.TimeoutSeconds;
        SetStatus("Connecting", $"Connecting to {address}:{port}...");
        return true;
    }

    public override void _Process(double delta)
    {
        if (IsServer)
        {
            foreach (int peer in new List<int>(_awaitingReady.Keys))
            {
                _awaitingReady[peer] -= delta;
                if (_awaitingReady[peer] > 0) continue;
                _awaitingReady.Remove(peer);
                _api.DisconnectPeer(peer);
                GD.Print($"NETWORK_READY_TIMEOUT peer={peer}");
            }
        }
        if (State != "Connecting") return;
        _remaining -= delta;
        if (_remaining <= 0) Fail("Connection timed out. Check the server, address, and UDP port.");
    }

    public void Disconnect()
    {
        _closing = true;
        if (_peer != null)
        {
            // Notify remote peers before Close destroys the transport immediately.
            foreach (int id in _api.GetPeers())
                _peer.GetPeer(id).PeerDisconnectNow();
            _peer.Close();
            _api.MultiplayerPeer = new OfflineMultiplayerPeer();
            _peer.Dispose();
            _peer = null;
        }
        _readyClients.Clear(); _awaitingReady.Clear(); _displayNames.Clear();
        IsServer = false;
        ListeningAddress = "";
        ListeningPort = 0;
        ConnectedClientCount = 0;
        _remaining = 0;
        _closing = false;
        SessionReset?.Invoke();
        SelectMap(0);
        SetStatus("Idle", "Disconnected. Ready to reconnect.");
    }

    private bool Fail(string message)
    {
        Disconnect();
        SetStatus("Failed", message);
        return false;
    }

    private void SendHello(long id)
    {
        // Bound detection of a crashed server/client as well as initial connection attempts.
        // Established peers get the full five-second grace period for lost acknowledgements.
        // The separate 0.25-second input timeout still stops stale controls promptly.
        _peer.GetPeer((int)id).SetTimeout(8, 5000, 5000);
        _api.SendAuth((int)id, ConnectionProtocol.CreateHello(_version, IsServer ? MapId : 0));
    }

    private void ReceiveHello(long id, byte[] data)
    {
        if (!ConnectionProtocol.IsCompatible(data, _version))
        {
            if (IsServer)
            {
                RejectedConnections++;
                GD.Print($"NETWORK_REJECTED peer={id} incompatible protocol");
                _api.DisconnectPeer((int)id);
            }
            else Fail("Incompatible server version. Use matching TankArena builds.");
            return;
        }
        // Load client geometry before authentication/ready can admit a tank.
        // The server deliberately ignores a client's map preference.
        if (!IsServer) SelectMap(data[8]);
        _api.CompleteAuth((int)id);
    }

    private void SelectMap(int id)
    {
        MapId = id;
        MapSelected?.Invoke(id);
    }

    // Called only by local startup or the roster's server-validated transition.
    internal void ApplyCurrentMap(int id) => SelectMap(id);

    private void AuthenticationFailed(long id)
    {
        if (_closing) return;
        if (IsServer) GD.Print($"NETWORK_AUTH_FAILED peer={id}");
        else if (State == "Connecting") Fail("Connection rejected or version check timed out. Use matching builds.");
    }

    private void PeerConnected(long id)
    {
        if (!IsServer) return;
        ConnectedClientCount = _api.GetPeers().Length;
        AcceptedConnections++;
        GD.Print($"NETWORK_ACCEPTED peer={id} clients={ConnectedClientCount}");
        // Server auth completion can precede the client's completion under loss/reordering.
        _awaitingReady[(int)id] = ConnectionProtocol.TimeoutSeconds;
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void ConfirmClientReady(string requestedName)
    {
        int sender = Multiplayer.GetRemoteSenderId();
        if (!IsServer || sender <= 1 || !_awaitingReady.ContainsKey(sender) || Array.IndexOf(_api.GetPeers(), sender) < 0 || !_readyClients.Add(sender)) return;
        _awaitingReady.Remove(sender);
        _displayNames[sender] = PlayerNameRules.MakeUnique(PlayerNameRules.Normalize(requestedName),
            _displayNames.Values.Concat(new[] { "Bot" }));
        GD.Print($"NETWORK_READY peer={sender}");
        ClientJoined?.Invoke(sender);
    }

    private void PeerDisconnected(long id)
    {
        if (!IsServer) return;
        ConnectedClientCount = _api.GetPeers().Length;
        GD.Print($"NETWORK_LEFT peer={id} clients={ConnectedClientCount}");
        bool wasReady = _readyClients.Remove((int)id);
        _awaitingReady.Remove((int)id); _displayNames.Remove((int)id);
        if (wasReady) ClientLeft?.Invoke(id);
    }

    // Deliberately has no RPC attribute: the host terminal is the only operator entry point.
    public bool KickClient(int peer)
    {
        if (!IsServer || State != "Listening" || Multiplayer.GetRemoteSenderId() != 0 || !_readyClients.Contains(peer)) return false;
        string name = NameOf(peer);
        _api.DisconnectPeer(peer);
        // DisconnectPeer does not promise a local PeerDisconnected signal. Make cleanup idempotent.
        if (_readyClients.Contains(peer)) PeerDisconnected(peer);
        GD.Print($"SERVER_PLAYER_REMOVED id={peer} name={System.Text.Json.JsonSerializer.Serialize(name)}");
        return true;
    }

    private void Connected()
    {
        SetStatus("Connected", "Connected to the server.");
        RpcId(1, MethodName.ConfirmClientReady, RequestedPlayerName);
    }
    private void Failed() { if (!_closing) Fail("Connection failed. Check the server and address."); }
    private void ServerStopped() { if (!_closing) Fail("The server disconnected. You can reconnect or return to practice."); }

    private void SetStatus(string state, string message)
    {
        State = state;
        Status = message;
        GD.Print($"NETWORK_{state.ToUpperInvariant()} {message}");
    }

    public override void _ExitTree()
    {
        Disconnect();
        _api.AuthCallback = default;
        _api.PeerAuthenticating -= SendHello;
        _api.PeerAuthenticationFailed -= AuthenticationFailed;
        _api.PeerConnected -= PeerConnected;
        _api.PeerDisconnected -= PeerDisconnected;
        _api.ConnectedToServer -= Connected;
        _api.ConnectionFailed -= Failed;
        _api.ServerDisconnected -= ServerStopped;
    }
}
