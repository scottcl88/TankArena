using Godot;
using TankArena.Presentation;

namespace TankArena.Networking;

/// <summary>Owns an in-process authoritative world and transport, isolated from the player's client.</summary>
public partial class HostedMatch : Node
{
    public ConnectionSession ServerSession { get; private set; }
    public NetworkPlayerRoster ServerRoster { get; private set; }
    private SubViewport _viewport;
    private SceneMultiplayer _api;
    private NodePath _rootPath;

    public bool Start(int port, string bindAddress, int mapId)
    {
        Stop();
        _viewport = new SubViewport { Name = "Server", OwnWorld3D = true, Size = new Vector2I(2, 2),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, GuiDisableInput = true };
        AddChild(_viewport);
        _rootPath = _viewport.GetPath();
        _api = new SceneMultiplayer();
        GetTree().SetMultiplayer(_api, _rootPath);
        var server = GD.Load<PackedScene>("res://scenes/multiplayer.tscn").Instantiate<ConnectionScreen>();
        server.ReadStartupArguments = false;
        server.BuildInterface = false;
        _viewport.AddChild(server);
        ServerSession = server.GetNode<ConnectionSession>("Session");
        ServerRoster = server.GetNode<NetworkPlayerRoster>("Roster");
        if (ServerSession.StartMappedServer(port, bindAddress, ConnectionProtocol.Version, mapId)) return true;
        return false;
    }

    public void Stop()
    {
        if (GodotObject.IsInstanceValid(ServerSession) && ServerSession.IsInsideTree()) ServerSession.Disconnect();
        if (GodotObject.IsInstanceValid(_viewport) && _viewport.IsInsideTree()) _viewport.Free();
        if (_api != null)
        {
            GetTree().SetMultiplayer(null, _rootPath);
            _api.Dispose();
        }
        _api = null;
        _viewport = null;
        ServerSession = null;
        ServerRoster = null;
    }

    public override void _ExitTree() => Stop();
}
