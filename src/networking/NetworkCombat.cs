using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Movement;
using TankArena.Gameplay.Weapons;

namespace TankArena.Networking;

/// <summary>Server combat rules with bounded, reliable presentation snapshots. No client hit RPC.</summary>
public partial class NetworkCombat : Node
{
    public enum CombatCueKind { Fire, Ricochet, Destruction, Respawn, ProtectedHit }
    public event Action<CombatCueKind, Vector3, int> CueObserved;
    public event Action<int, int, Vector3> ProtectedHitObserved;
    public event Action<int> TankDestroyed;
    public event Action<int, int> ProjectileKill;
    public const int MaximumShots = ConnectionProtocol.MaximumClients * 4;
    public int TotalProjectilesCreated => _nextShot;
    public int ProjectileCount => _session.IsServer ? _shots.Count : _replicas.Count;
    public int RejectedCombatMessages { get; private set; }
    public int RejectedImpactMessages { get; private set; }
    public int RejectedFireRequests { get; private set; }
    public int FireRequestPeerCount => _fireRequests.Count;
    public int ProtectedHitCount { get; private set; }
    public int LastProtectedHitShooter { get; private set; }
    public int Revision(int peer) => _revisions.GetValueOrDefault(peer);
    public int AvailableShots(int peer) => _available.GetValueOrDefault(peer, 4);
    public bool MatchActive { get; private set; } = true;
    private NetworkPlayerRoster _roster = null!;
    private ConnectionSession _session = null!;
    private NetworkMovement _movement = null!;
    private readonly Dictionary<int, int> _revisions = new(), _available = new();
    private readonly Dictionary<int, NetworkFireRequestGate> _fireRequests = new();
    private readonly Dictionary<int, (int Owner, StandardProjectile Shot)> _shots = new();
    private readonly Dictionary<int, Node3D> _replicas = new();
    private readonly Dictionary<int, (Vector3 From, Vector3 To, float Elapsed)> _shellFrames = new();
    private readonly Dictionary<int, Vector3> _shellVelocities = new();
    private int _nextShot, _tick, _lastSnapshot, _impactSequence, _lastImpactSequence;
    private bool _dirty;
    private readonly PackedScene _projectileScene = GD.Load<PackedScene>("res://scenes/projectiles/standard_projectile.tscn");

    public override void _Ready()
    {
        ProcessPhysicsPriority = 10; // After motor, weapon, and projectile rules.
        _roster = GetParent<NetworkPlayerRoster>();
        _session = _roster.GetNode<ConnectionSession>("../Session");
        _movement = _roster.GetNode<NetworkMovement>("Movement");
        _session.SessionReset += Reset;
    }

    public void ConfigurePlayer(int peer, CharacterBody3D tank)
    {
        _revisions[peer] = 0;
        var damage = tank.GetNode<TankDamageReceiver>("DamageReceiver");
        var weapon = tank.GetNode<TankWeapon>("Weapon");
        weapon.ProjectileParent = _roster;
        damage.IsAuthoritative = _session.IsServer;
        weapon.SetFiringEnabled(_session.IsServer && MatchActive);
        if (!_session.IsServer) return;
        damage.RespawnPlacement = () => _roster.PlaceRespawn(peer);
        damage.Destroyed += () =>
        {
            TankDestroyed?.Invoke(peer);
            ((TankMotor)tank).SetMovementEnabled(false);
            weapon.SetFiringEnabled(false);
            AdvanceLife(peer);
        };
        damage.Respawned += () =>
        {
            ((TankMotor)tank).SetMovementEnabled(true);
            weapon.SetFiringEnabled(MatchActive);
            AdvanceLife(peer);
        };
        damage.SpawnProtectionEnded += () => _dirty = true;
        weapon.ProjectileCreated += shot =>
        {
            int id = ++_nextShot;
            _shots.Add(id, (peer, shot));
            shot.TankDestroyed += receiver =>
            {
                int victim = _roster.Players.Where(pair => ReferenceEquals(pair.Value, receiver.GetParent()))
                    .Select(pair => pair.Key).FirstOrDefault();
                if (victim != 0) ProjectileKill?.Invoke(peer, victim);
            };
            shot.ProtectedTankHit += (receiver, position) =>
            {
                int victim = _roster.Players.Where(pair => ReferenceEquals(pair.Value, receiver.GetParent()))
                    .Select(pair => pair.Key).FirstOrDefault();
                if (victim == 0) return;
                ProtectedHitCount++;
                LastProtectedHitShooter = peer;
                int sequence = ++_impactSequence;
                foreach (int client in _session.ReadyClientIds)
                    RpcId(client, MethodName.ReceiveProtectedHit, sequence, peer, victim, position);
            };
            shot.Finished += () => { _shots.Remove(id); _dirty = true; };
            shot.TreeExited += () => _shots.Remove(id);
            _dirty = true;
        };
        _dirty = true;
    }

    private void AdvanceLife(int peer)
    {
        _revisions[peer]++;
        _movement.ResetLife(peer);
        _dirty = true;
    }

    public void SendFireRequest(int sequence)
    {
        if (_session.IsServer || _session.State != "Connected" || sequence <= 0) return;
        RpcId(1, MethodName.RequestFire, _roster.MapRevision, sequence);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void RequestFire(int mapRevision, int sequence)
    {
        int sender = Multiplayer.GetRemoteSenderId();
        if (!_session.IsServer || mapRevision != _roster.MapRevision || !MatchActive || !_session.ReadyClientIds.Contains(sender)
            || !_roster.Players.TryGetValue(sender, out var tank) || _roster.IsBot(sender))
        { RejectedFireRequests++; return; }
        if (!_fireRequests.TryGetValue(sender, out var gate))
            _fireRequests.Add(sender, gate = new NetworkFireRequestGate());
        if (!gate.Accept(sequence, Time.GetTicksMsec() / 1000.0))
        { RejectedFireRequests++; return; }
        tank.GetNode<TankWeapon>("Weapon").TryFire();
    }

    public void SetMatchActive(bool active)
    {
        if (!_session.IsServer || MatchActive == active) return;
        MatchActive = active;
        foreach (var tank in _roster.Players.Values)
        {
            var damage = tank.GetNode<TankDamageReceiver>("DamageReceiver");
            tank.GetNode<TankWeapon>("Weapon").SetFiringEnabled(active && !damage.IsDestroyed);
        }
        if (active) return;
        foreach (var shot in _shots.Values.ToArray())
            if (GodotObject.IsInstanceValid(shot.Shot)) shot.Shot.QueueFree();
        _shots.Clear();
        _dirty = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        foreach (int peer in _revisions.Keys.Where(id => !_roster.Players.ContainsKey(id)).ToArray())
        { _revisions.Remove(peer); _available.Remove(peer); _fireRequests.Remove(peer); }
        if (!_session.IsServer || _session.State != "Listening") return;
        foreach (int id in _shots.Where(pair => !_roster.Players.ContainsKey(pair.Value.Owner)).Select(pair => pair.Key).ToArray())
        { _shots[id].Shot.QueueFree(); _shots.Remove(id); _dirty = true; }
        foreach (var tank in _roster.Players.Values)
        {
            var damage = tank.GetNode<TankDamageReceiver>("DamageReceiver");
            if (!damage.IsDestroyed && (tank.GlobalPosition.Y < damage.Tuning.OutOfBoundsMinimumWorldY
                || tank.GlobalPosition.Length() > damage.Tuning.OutOfBoundsMaximumSpawnDistance))
            { damage.CancelSpawnProtection(); damage.TryDestroy(); }
        }
        _tick++;
        if (_dirty || _tick % 3 == 0) { _dirty = false; Publish(); }
    }

    private void Publish()
    {
        int[] peers = _roster.Players.Keys.OrderBy(id => id).ToArray();
        var damage = peers.Select(id => _roster.Players[id].GetNode<TankDamageReceiver>("DamageReceiver")).ToArray();
        int[] states = damage.Select(d => d.IsDestroyed ? 2 : d.IsSpawnProtected ? 1 : 0).ToArray();
        float[] remaining = damage.Select(d => d.IsDestroyed ? d.RespawnTimeRemaining : d.SpawnProtectionTimeRemaining).ToArray();
        int[] revisions = peers.Select(Revision).ToArray();
        Vector3[] positions = peers.Select(id => _roster.Players[id].GlobalPosition).ToArray();
        float[] headings = peers.Select(id => _roster.Players[id].Rotation.Y).ToArray();
        int[] available = peers.Select(id => _roster.Players[id].GetNode<TankWeapon>("Weapon").AvailableShotCount).ToArray();
        int[] ids = _shots.Keys.OrderBy(id => id).ToArray();
        int[] owners = ids.Select(id => _shots[id].Owner).ToArray();
        Vector3[] shotPositions = ids.Select(id => _shots[id].Shot.GlobalPosition).ToArray();
        Vector3[] velocities = ids.Select(id => _shots[id].Shot.TravelVelocity).ToArray();
        foreach (int peer in _session.ReadyClientIds)
            RpcId(peer, MethodName.ReceiveCombat, _tick, peers, revisions, states, remaining, positions, headings, available,
                ids, owners, shotPositions, velocities);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void ReceiveProtectedHit(int sequence, int shooter, int victim, Vector3 position)
    {
        if (_session.IsServer || Multiplayer.GetRemoteSenderId() != 1 || sequence <= _lastImpactSequence
            || shooter <= 1 || victim <= 1 || !position.IsFinite() || position.LengthSquared() > 1000000)
        { RejectedImpactMessages++; return; }
        _lastImpactSequence = sequence;
        ProtectedHitCount++;
        LastProtectedHitShooter = shooter;
        CueObserved?.Invoke(CombatCueKind.ProtectedHit, position, victim);
        ProtectedHitObserved?.Invoke(shooter, victim, position);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void ReceiveCombat(int tick, int[] peers, int[] revisions, int[] states, float[] remaining,
        Vector3[] positions, float[] headings, int[] available, int[] ids, int[] owners, Vector3[] shotPositions, Vector3[] velocities)
    {
        if (_session.IsServer || Multiplayer.GetRemoteSenderId() != 1 || tick <= _lastSnapshot
            || peers is null || revisions is null || states is null || remaining is null || positions is null
            || headings is null || available is null || ids is null || owners is null || shotPositions is null || velocities is null
            || peers.Length > ConnectionProtocol.MaximumClients || peers.Distinct().Count() != peers.Length
            || revisions.Length != peers.Length || states.Length != peers.Length || remaining.Length != peers.Length
            || positions.Length != peers.Length || headings.Length != peers.Length || available.Length != peers.Length
            || ids.Length > MaximumShots || ids.Distinct().Count() != ids.Length || owners.Length != ids.Length
            || shotPositions.Length != ids.Length || velocities.Length != ids.Length)
        { RejectedCombatMessages++; return; }
        for (int i = 0; i < peers.Length; i++)
            if (peers[i] <= 1 || revisions[i] < 0 || states[i] < 0 || states[i] > 2 || !float.IsFinite(remaining[i])
                || remaining[i] < 0 || remaining[i] > 2 || !positions[i].IsFinite() || !float.IsFinite(headings[i])
                || positions[i].LengthSquared() > ConnectionProtocol.MaximumSnapshotMagnitude * ConnectionProtocol.MaximumSnapshotMagnitude
                || available[i] < 0 || available[i] > 4)
            { RejectedCombatMessages++; return; }
        for (int i = 0; i < ids.Length; i++)
            if (ids[i] <= 0 || !peers.Contains(owners[i]) || !shotPositions[i].IsFinite() || !velocities[i].IsFinite())
            { RejectedCombatMessages++; return; }
        for (int i = 0; i < ids.Length; i++)
            if (shotPositions[i].LengthSquared() > ConnectionProtocol.MaximumSnapshotMagnitude * ConnectionProtocol.MaximumSnapshotMagnitude
                || velocities[i].LengthSquared() > ConnectionProtocol.MaximumSnapshotMagnitude * ConnectionProtocol.MaximumSnapshotMagnitude)
            { RejectedCombatMessages++; return; }
        _lastSnapshot = tick;
        for (int i = 0; i < peers.Length; i++)
        {
            if (!_roster.Players.TryGetValue(peers[i], out var tank)) continue;
            var receiver = tank.GetNode<TankDamageReceiver>("DamageReceiver");
            bool wasDestroyed = receiver.IsDestroyed;
            bool newLife = Revision(peers[i]) != revisions[i];
            _revisions[peers[i]] = revisions[i];
            _available[peers[i]] = available[i];
            if (newLife)
            {
                _movement.ResetLife(peers[i]);
                ((TankMotor)tank).RestoreNetworkState(positions[i], headings[i], Vector3.Zero, 0);
            }
            receiver.ApplyReplicaState(states[i] == 2, states[i] == 1,
                remaining[i], peers[i] == _roster.LocalPeerId);
            if (!wasDestroyed && states[i] == 2)
                CueObserved?.Invoke(CombatCueKind.Destruction, positions[i] + Vector3.Up, peers[i]);
            else if (wasDestroyed && states[i] != 2)
                CueObserved?.Invoke(CombatCueKind.Respawn, positions[i] + Vector3.Up, peers[i]);
        }
        foreach (int id in _replicas.Keys.Where(id => !ids.Contains(id)).ToArray())
        { _replicas[id].QueueFree(); _replicas.Remove(id); _shellFrames.Remove(id); _shellVelocities.Remove(id); }
        for (int i = 0; i < ids.Length; i++)
        {
            if (!_replicas.TryGetValue(ids[i], out var shot))
            {
                shot = new Node3D { Name = $"Shell_{ids[i]}" };
                // Reuse original shell visuals without instantiating a client simulation body.
                var template = _projectileScene.Instantiate<Node3D>();
                foreach (Node child in template.GetChildren())
                    if (child is MeshInstance3D || child is Light3D) shot.AddChild(child.Duplicate());
                template.Free();
                shot.AddToGroup("radar_projectiles");
                _roster.AddChild(shot);
                _replicas.Add(ids[i], shot);
                shot.GlobalPosition = shotPositions[i];
                CueObserved?.Invoke(CombatCueKind.Fire, shotPositions[i], owners[i]);
            }
            else if (_shellVelocities.TryGetValue(ids[i], out var previousVelocity)
                && !previousVelocity.IsZeroApprox() && !velocities[i].IsZeroApprox()
                && previousVelocity.Normalized().Dot(velocities[i].Normalized()) < 0.92f)
                CueObserved?.Invoke(CombatCueKind.Ricochet, shotPositions[i], owners[i]);
            _shellVelocities[ids[i]] = velocities[i];
            _shellFrames[ids[i]] = (shot.GlobalPosition, shotPositions[i], 0);
            if (!velocities[i].IsZeroApprox() && Math.Abs(velocities[i].Normalized().Dot(Vector3.Up)) < 0.999f)
                shot.LookAt(shot.GlobalPosition + velocities[i], Vector3.Up);
        }
    }

    public override void _Process(double delta)
    {
        // Smooth only presentation between received poses; never predict a collision or hit.
        foreach (int id in _shellFrames.Keys.ToArray())
        {
            var frame = _shellFrames[id];
            float elapsed = Math.Min(0.05f, frame.Elapsed + (float)delta);
            _replicas[id].GlobalPosition = frame.From.Lerp(frame.To, elapsed / 0.05f);
            _shellFrames[id] = (frame.From, frame.To, elapsed);
        }
    }

    public void ClearMapPresentation()
    {
        foreach (var shot in _replicas.Values) if (GodotObject.IsInstanceValid(shot)) shot.QueueFree();
        _replicas.Clear(); _shellFrames.Clear(); _shellVelocities.Clear();
    }

    private void Reset()
    {
        foreach (var entry in _shots.Values) if (GodotObject.IsInstanceValid(entry.Shot)) entry.Shot.QueueFree();
        foreach (var shot in _replicas.Values) if (GodotObject.IsInstanceValid(shot)) shot.QueueFree();
        _shots.Clear(); _replicas.Clear(); _shellFrames.Clear(); _shellVelocities.Clear(); _revisions.Clear(); _available.Clear(); _fireRequests.Clear();
        _nextShot = _tick = _lastSnapshot = _impactSequence = _lastImpactSequence = 0;
        ProtectedHitCount = LastProtectedHitShooter = 0; _dirty = false; MatchActive = true;
    }
    public override void _ExitTree() { Reset(); _session.SessionReset -= Reset; }
}
