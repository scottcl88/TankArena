using Godot;
using TankArena.Preferences;
using System.Collections.Generic;
using System.Linq;
using TankArena.Gameplay.Movement;
using TankArena.Gameplay.Bots;
using TankArena.Presentation;

namespace TankArena.Networking;

/// <summary>Server-owned tank assignment; clients mirror roster and authoritative movement state.</summary>
public partial class NetworkPlayerRoster : Node3D
{
    [Export] public PackedScene WorldScene { get; set; } = null!;
    [Export] public PackedScene PlayerScene { get; set; } = null!;
    [Export] public bool EnableBots { get; set; } = true;
    public int BotCount => _session.IsServer ? _bots.Count : _players.Keys.Count(IsBot);
    public bool IsBot(int id) => _session.IsServer ? _bots.Contains(id) : id == BotId && id != LocalPeerId;
    public int PlayerCount => _players.Count;
    public int LocalPeerId => _session.State == "Connected" ? Multiplayer.GetUniqueId() : 0;
    public int RejectedRosterMessages { get; private set; }
    public string RosterKey => string.Join(",", _slots.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}:{pair.Value}"));
    public IReadOnlyDictionary<int, CharacterBody3D> Players => _players;
    public int MapId { get; private set; }
    public int MapRevision { get; private set; }
    public int RejectedMapMessages { get; private set; }
    public string MapName => BuiltInMaps.NameFor(MapId);

    private ConnectionSession _session = null!;
    private Node3D _world = null!;
    private Camera3D _spectator = null!;
    private readonly PlayerSpawnSlots _authority = new(ConnectionProtocol.MaximumClients);
    private readonly Dictionary<int, CharacterBody3D> _players = new();
    private readonly Dictionary<int, int> _slots = new();
    private readonly HashSet<int> _pending = new();
    private readonly HashSet<int> _bots = new();
    private const int BotId = int.MaxValue;
    private Marker3D[] _spawns = null!;
    private Transform3D[] _defaultSpawns = null!;
    private bool _rosterChanged;

    public override void _Ready()
    {
        ProcessPhysicsPriority = -30;
        _session = GetNode<ConnectionSession>("../Session");
        _world = WorldScene.Instantiate<Node3D>();
        _world.Name = "World";
        AddChild(_world);
        _spawns = _world.GetNode("Arena").GetChildren().OfType<Marker3D>()
            .Where(marker => marker.IsInGroup("arena_spawn")).OrderBy(marker => marker.Name.ToString(), System.StringComparer.Ordinal).ToArray();
        _defaultSpawns = _spawns.Select(marker => marker.GlobalTransform).ToArray();
        if (_spawns.Length != ConnectionProtocol.MaximumClients)
            GD.PushError("Multiplayer arena must provide eight authored spawn markers.");
        _spectator = new Camera3D { Name = "Spectator", Position = new Vector3(0, 32, 40), Fov = 75 };
        AddChild(_spectator);
        _spectator.LookAt(Vector3.Zero);
        _spectator.MakeCurrent();
        _session.ClientJoined += QueueJoin;
        _session.ClientLeft += Leave;
        _session.SessionReset += ResetRoster;
        _session.MapSelected += ApplyMap;
        AddChild(new NetworkMovement { Name = "Movement" });
        AddChild(new NetworkCombat { Name = "Combat" });
        AddChild(new NetworkScoreboard { Name = "Scoreboard" });
        AddChild(new NetworkMatch { Name = "Match" });
        AddChild(new NetworkPhasePanel { Name = "PhasePanel" });
        AddChild(new TankArena.Presentation.CombatCueView { Name = "CombatCues" });
        AddChild(new TankArena.Presentation.CombatSoundView { Name = "CombatSounds" });
    }

    private void QueueJoin(long id) => _pending.Add((int)id);
    private void ApplyMap(int mapId)
    {
        if (mapId == MapId) return;
        Node3D arena = _world.GetNode<Node3D>("Arena");
        Node3D oldCourse = arena.GetNode<Node3D>("M0ObstacleCourse");
        Node3D course = GD.Load<PackedScene>(BuiltInMaps.SceneFor(mapId)).Instantiate<Node3D>();
        course.Name = "M0ObstacleCourse";
        arena.RemoveChild(oldCourse);
        oldCourse.Free();
        arena.AddChild(course);
        for (int i = 0; i < _spawns.Length; i++) _spawns[i].GlobalTransform = _defaultSpawns[i];
        foreach (var marker in course.GetChildren().OfType<Marker3D>().Where(marker => marker.IsInGroup("multiplayer_spawn_override")))
        {
            Marker3D target = _spawns.FirstOrDefault(spawn => spawn.Name == marker.Name);
            if (target is null) throw new System.InvalidOperationException("Map spawn override must name an authored slot.");
            target.GlobalTransform = marker.GlobalTransform;
        }
        MapId = mapId;
        if (_players.Count > 0)
        {
            GetNode<NetworkMovement>("Movement").ResetMap();
            GetNode<NetworkCombat>("Combat").ClearMapPresentation();
            foreach (var entry in _players)
            {
                Marker3D spawn = _spawns[_slots[entry.Key]];
                ((TankMotor)entry.Value).RestoreNetworkState(spawn.GlobalPosition, spawn.GlobalRotation.Y, Vector3.Zero, 0);
            }
        }
        GD.Print($"NETWORK_MAP {MapName}");
    }

    public void ChangeRoundMap(int mapId)
    {
        if (!_session.IsServer || !BuiltInMaps.IsValidId(mapId) || MapId == mapId) return;
        MapRevision++;
        _session.ApplyCurrentMap(mapId);
        foreach (int peer in _session.ReadyClientIds)
            RpcId(peer, MethodName.ReceiveMap, MapRevision, MapId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void ReceiveMap(int revision, int mapId)
    {
        if (_session.IsServer || Multiplayer.GetRemoteSenderId() != 1 || revision < MapRevision
            || revision < 0 || !BuiltInMaps.IsValidId(mapId) || (revision == MapRevision && mapId != MapId))
        { RejectedMapMessages++; return; }
        if (revision == MapRevision) return;
        MapRevision = revision;
        _session.ApplyCurrentMap(mapId);
    }
    private void Leave(long id)
    {
        _pending.Remove((int)id);
        if (_authority.Remove((int)id)) _rosterChanged = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_session.IsServer || _session.State != "Listening") return;
        // Humans take priority. The filler never consumes the last available seat.
        if (_pending.Count > 0 && _bots.Count > 0) RemoveBot();
        foreach (int peer in _pending.ToArray())
        {
            if (!Multiplayer.GetPeers().Contains(peer)) { _pending.Remove(peer); continue; }
            var clear = FindClearSlots();
            if (!_authority.TryAssign(peer, clear, out int assigned)) continue;
            _pending.Remove(peer);
            _rosterChanged = true;
            // Commit immediately so subsequent joins see this tank's occupied space.
            Rebuild(_authority.Assignments.Keys.ToArray(), _authority.Assignments.Values.ToArray());
            GD.Print($"PLAYER_SPAWN peer={peer} slot={assigned}");
        }
        int humans = _authority.Assignments.Count - _bots.Count;
        if ((!EnableBots || humans != 1) && _bots.Count > 0) RemoveBot();
        else if (EnableBots && humans == 1 && _bots.Count == 0 && _pending.Count == 0
            && !_session.ReadyClientIds.Contains(BotId))
        {
            var clear = FindClearSlots();
            if (_authority.TryAssign(BotId, clear, out int assigned))
            {
                _bots.Add(BotId);
                _rosterChanged = true;
                Rebuild(_authority.Assignments.Keys.ToArray(), _authority.Assignments.Values.ToArray());
                GD.Print($"BOT_SPAWN id={BotId} slot={assigned}");
            }
        }
        if (!_rosterChanged) return;
        _rosterChanged = false;
        int[] peers = _authority.Assignments.Keys.ToArray();
        int[] slots = _authority.Assignments.Values.ToArray();
        Rebuild(peers, slots);
        foreach (int peer in _session.ReadyClientIds)
        {
            // Correct an authentication hello that overlapped a round boundary before admitting the tank.
            RpcId(peer, MethodName.ReceiveMap, MapRevision, MapId);
            RpcId(peer, MethodName.ReceiveRoster, peers, slots);
        }
    }

    private List<int> FindClearSlots()
    {
        var clear = new List<int>();
        using var shape = new BoxShape3D { Size = new Vector3(4, 1.3f, 4) };
        using var query = new PhysicsShapeQueryParameters3D { Shape = shape, CollisionMask = 1 };
        var space = GetWorld3D().DirectSpaceState;
        for (int slot = 0; slot < _spawns.Length; slot++)
        {
            if (_authority.Assignments.ContainsValue(slot)) continue;
            Vector3 point = _spawns[slot].GlobalPosition;
            query.Transform = new Transform3D(Basis.Identity, point + Vector3.Up * 0.8f);
            if (space.IntersectShape(query, 1).Count != 0) continue;
            using var ray = PhysicsRayQueryParameters3D.Create(point + Vector3.Up * 0.2f, point - Vector3.Up * 0.4f, 1);
            if (space.IntersectRay(ray).Count != 0) clear.Add(slot);
        }
        return clear;
    }

    private void RemoveBot()
    {
        foreach (int id in _bots.ToArray())
        {
            _authority.Remove(id);
            _bots.Remove(id);
            _rosterChanged = true;
            Rebuild(_authority.Assignments.Keys.ToArray(), _authority.Assignments.Values.ToArray());
            GD.Print($"BOT_LEFT id={id}");
        }
    }

    // AnyPeer permits an explicit, testable rejection path. Only remote server 1
    // may update a client's mirror; the server never accepts client roster state.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void ReceiveRoster(int[] peers, int[] slots)
    {
        if (_session.IsServer || Multiplayer.GetRemoteSenderId() != 1
            || !PlayerSpawnSlots.IsValidSnapshot(peers, slots, _spawns.Length))
        {
            RejectedRosterMessages++;
            GD.Print("PLAYER_ROSTER_REJECTED");
            return;
        }
        Rebuild(peers, slots);
    }

    private void Rebuild(int[] peers, int[] slots)
    {
        foreach (int peer in _players.Keys.ToArray())
        {
            if (peers.Contains(peer)) continue;
            RemoveChild(_players[peer]);
            _players[peer].QueueFree();
            _players.Remove(peer);
            _slots.Remove(peer);
        }
        for (int i = 0; i < peers.Length; i++)
        {
            int peer = peers[i];
            if (_players.ContainsKey(peer)) continue;
            var tank = PlayerScene.Instantiate<CharacterBody3D>();
            tank.Name = $"Player_{peer}";
            if (_session.IsServer && IsBot(peer))
            {
                var bot = new NetworkBotController { Name = "BotController" };
                tank.AddChild(bot);
                ((TankMotor)tank).IntentSourcePath = new NodePath("BotController");
                tank.GetNode<TankArena.Gameplay.Weapons.TankWeapon>("Weapon").IntentSourcePath = new NodePath("../BotController");
            }
            AddChild(tank);
            tank.GlobalTransform = _spawns[slots[i]].GlobalTransform;
            _players.Add(peer, tank);
            _slots.Add(peer, slots[i]);
            GetNode<NetworkCombat>("Combat").ConfigurePlayer(peer, tank);
            bool local = !_session.IsServer && peer == Multiplayer.GetUniqueId();
            if (!_session.IsServer)
            {
                ((TankMotor)tank).SetMovementEnabled(false);
                // Local prediction collides with static world layer 1; remote bodies are presentation only.
                tank.CollisionLayer = local ? 2u : 0;
                tank.CollisionMask = local ? 1u : 0;
                tank.GetNode<CollisionShape3D>("Collision").Disabled = !local;
            }
            var material = new StandardMaterial3D
            {
                AlbedoColor = IsBot(peer) ? new Color(0.91f, 0.22f, 0.34f)
                    : Color.FromHsv((slots[i] * 0.137f + 0.45f) % 1, 0.7f, 0.85f),
                Roughness = 0.58f, Metallic = 0.15f
            };
            tank.AddToGroup("radar_targets");
            tank.SetMeta("radar_color", material.AlbedoColor);
            tank.GetNode<TankExteriorVisual>("Visuals").SetIdentity(material.AlbedoColor, local);
            tank.GetNode<MeshInstance3D>("SpawnProtectionVisual").Layers = local ? 1u << 19 : 1;
            if (local)
            {
                var camera = tank.GetNode<Camera3D>("Camera");
                camera.CullMask = (1u << 19) - 1;
                camera.MakeCurrent();
                if (DisplayServer.GetName() != "headless" && !PlayerSettings.GameplayInputBlocked)
                    Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }
        if (!_players.ContainsKey(Multiplayer.GetUniqueId())) _spectator.MakeCurrent();
        GD.Print($"PLAYER_ROSTER count={PlayerCount} key={RosterKey}");
    }

    public bool PlaceRespawn(int peer)
    {
        if (!_session.IsServer || !_players.TryGetValue(peer, out var tank)) return false;
        Marker3D best = null;
        float bestScore = float.NegativeInfinity;
        using var shape = new BoxShape3D { Size = new Vector3(4, 1.3f, 4) };
        using var query = new PhysicsShapeQueryParameters3D
        { Shape = shape, CollisionMask = 1, Exclude = new Godot.Collections.Array<Rid> { tank.GetRid() } };
        var space = GetWorld3D().DirectSpaceState;
        foreach (var marker in _spawns)
        {
            Vector3 point = marker.GlobalPosition;
            query.Transform = new Transform3D(Basis.Identity, point + Vector3.Up * 0.8f);
            if (space.IntersectShape(query, 1).Count != 0) continue;
            using var ray = PhysicsRayQueryParameters3D.Create(point + Vector3.Up * 0.2f, point - Vector3.Up * 0.4f, 1);
            if (space.IntersectRay(ray).Count == 0) continue;
            float distance = 100;
            foreach (var other in _players.Where(pair => pair.Key != peer))
                if (!other.Value.GetNode<TankArena.Gameplay.Combat.TankDamageReceiver>("DamageReceiver").IsDestroyed)
                    distance = System.Math.Min(distance, point.DistanceTo(other.Value.GlobalPosition));
            float projectileDistance = 100;
            foreach (var shot in GetTree().GetNodesInGroup("radar_projectiles").OfType<TankArena.Gameplay.Weapons.StandardProjectile>())
                projectileDistance = System.Math.Min(projectileDistance, point.DistanceTo(shot.GlobalPosition));
            float score = TankArena.Gameplay.Combat.SpawnSelectionRules.Score(distance, false, false,
                projectileDistance, 12, 0, 0, 6);
            if (score > bestScore) { best = marker; bestScore = score; }
        }
        if (best is null) return false; // Retry next tick rather than overlap an occupied spawn.
        ((TankMotor)tank).RestoreNetworkState(best.GlobalPosition, best.GlobalRotation.Y, Vector3.Zero, 0);
        return true;
    }

    public void ResetRoundPositions()
    {
        if (!_session.IsServer) return;
        foreach (var entry in _players)
        {
            Marker3D spawn = _spawns[_slots[entry.Key]];
            var tank = entry.Value;
            tank.GetNode<TankArena.Gameplay.Combat.TankDamageReceiver>("DamageReceiver").RestartRound();
            ((TankMotor)tank).RestoreNetworkState(spawn.GlobalPosition, spawn.GlobalRotation.Y, Vector3.Zero, 0);
        }
    }

    private void ResetRoster()
    {
        MapRevision = 0;
        _pending.Clear();
        _bots.Clear();
        _authority.Clear();
        _rosterChanged = false;
        Rebuild(System.Array.Empty<int>(), System.Array.Empty<int>());
    }

    public override void _ExitTree()
    {
        _session.ClientJoined -= QueueJoin;
        _session.ClientLeft -= Leave;
        _session.SessionReset -= ResetRoster;
        _session.MapSelected -= ApplyMap;
    }
}
