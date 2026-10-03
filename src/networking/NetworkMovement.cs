using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using TankArena.Gameplay.Input;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Movement;

namespace TankArena.Networking;

/// <summary>Server simulation, buffered remote playback, and bounded local prediction/reconciliation.</summary>
public partial class NetworkMovement : Node
{
    public const int SnapshotIntervalTicks = 3; // 20 Hz at the pinned 60 Hz physics rate.
    public bool SendLocalInput { get; set; } = true;
    public bool UsesLocalAuthority => GodotObject.IsInstanceValid(_localAuthority);
    public int RejectedInputMessages { get; private set; }
    public int RejectedStateMessages { get; private set; }
    public int LastStateTick { get; private set; }
    public int LastAcknowledgedSequence { get; private set; }
    public double LastRoundTripMilliseconds { get; private set; }
    public double DiagnosticSnapshotDelaySeconds { get; set; }
    public int ReconciliationCount { get; private set; }
    public int HardCorrections { get; private set; }
    public float LastCorrectionDistance { get; private set; }
    public float LargestCorrectionDistance { get; private set; }
    public float LargestSoftCorrectionDistance { get; private set; }
    public int PendingPredictionCount => _prediction.Steps.Count;
    public int PredictionOverflowCount => _prediction.OverflowCount;
    public int MaximumReplayCount { get; private set; }
    public int BufferedSnapshotCount => _remoteFrames.Values.Sum(frames => frames.Count);
    private NetworkPlayerRoster _roster = null!;
    private ConnectionSession _session = null!;
    private TankInputReader _reader = null!;
    private NetworkMovement _localAuthority;
    private readonly Dictionary<int, NetworkIntentBuffer> _inputs = new();
    private readonly Dictionary<int, double> _sentAt = new();
    private int _sequence, _fireSequence, _tick;
    private int _lastReceivedTick, _predictedPeer, _predictionStartSequence;
    private NetworkIntentBuffer _clientInput = new();
    private readonly PendingPredictionInputs _prediction = new();
    private readonly Queue<DelayedState> _incoming = new();
    private readonly Dictionary<int, List<RemoteFrame>> _remoteFrames = new();
    private readonly Dictionary<int, Vector3> _authoritativePositions = new();
    private Camera3D _localCamera;
    private Vector3 _cameraBasePosition, _cameraCorrection;
    private bool? _nextGroundedOverride;
    private double _clockOffset;
    private bool _hasClock;
    private sealed record RemoteFrame(int Tick, Vector3 Position, float Heading);
    private sealed record DelayedState(double Due, int Tick, int[] Peers, Vector3[] Positions, float[] Headings,
        Vector3[] Velocities, float[] Speeds, int[] Grounded, int[] Acknowledgements, int[] Revisions);
    private static double Now => Time.GetTicksMsec() / 1000.0;

    public override void _Ready()
    {
        ProcessPhysicsPriority = -10;
        _roster = GetParent<NetworkPlayerRoster>();
        _session = _roster.GetNode<ConnectionSession>("../Session");
        _reader = new TankInputReader
        {
            Name = "LocalInput", ProcessPhysicsPriority = -20,
            AimTuning = GD.Load<TankArena.Gameplay.Aim.TankAimTuning>("res://config/tank_aim_default.tres")
        };
        AddChild(_reader);
        _reader.SetReadingEnabled(false);
        _session.SessionReset += Reset;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_session.IsServer)
        {
            while (_incoming.Count != 0 && _incoming.Peek().Due <= Now) ApplyState(_incoming.Dequeue());
            foreach (int peer in _remoteFrames.Keys.Where(id => !_roster.Players.ContainsKey(id)).ToArray())
            { _remoteFrames.Remove(peer); _authoritativePositions.Remove(peer); }
            if (_predictedPeer != 0 && !_roster.Players.ContainsKey(_predictedPeer))
            { _prediction.Clear(); _clientInput = new(); _predictedPeer = 0; _localCamera = null; }
        }
        if (_session.IsServer && _session.State == "Listening")
        {
            _tick++;
            foreach (int peer in _inputs.Keys.ToArray())
                if (!_roster.Players.ContainsKey(peer)) _inputs.Remove(peer);
            // Publish the previous completed motor tick, before preparing its next commands.
            if (_tick % SnapshotIntervalTicks == 0) PublishState();
            foreach (var pair in _roster.Players)
            {
                if (_roster.IsBot(pair.Key)) continue;
                if (!_inputs.TryGetValue(pair.Key, out var buffer))
                    _inputs.Add(pair.Key, buffer = new NetworkIntentBuffer());
                var intent = buffer.Consume(Now);
                pair.Value.GetNode<NetworkTankIntent>("NetworkIntent").CurrentIntent =
                    pair.Value.GetNode<TankDamageReceiver>("DamageReceiver").IsDestroyed ? TankInputIntent.None : intent;
            }
        }
        else if (_session.State == "Connected" && _roster.Players.ContainsKey(_roster.LocalPeerId))
        {
            _reader.SetPhysicsProcess(SendLocalInput);
            _reader.SetProcessUnhandledInput(SendLocalInput);
            EnsureLocalPrediction();
            if (SendLocalInput)
            {
                TankInputIntent intent = _reader.CurrentIntent;
                if (Godot.Input.MouseMode != Godot.Input.MouseModeEnum.Captured) intent = TankInputIntent.None;
                SendInput(intent.Throttle, intent.Turn, intent.JumpPressed, intent.LookYawDeltaDegrees, intent.FireRequested);
            }
            var motor = (TankMotor)_roster.Players[_roster.LocalPeerId];
            if (motor.GetNode<TankDamageReceiver>("DamageReceiver").IsDestroyed) return;
            TankInputIntent predicted = _clientInput.Consume(Now);
            motor.SimulateIntent(predicted, delta, _nextGroundedOverride);
            // Floor contact is normal while driving and must not cancel reconciliation
            // smoothing. Clear offsets at walls/ceilings to keep the view out of cover.
            if (motor.IsOnWall() || motor.IsOnCeiling()) _cameraCorrection = Vector3.Zero;
            _nextGroundedOverride = null;
            if (_clientInput.LastSequence > Math.Max(LastAcknowledgedSequence, _predictionStartSequence))
                _prediction.Add(_clientInput.LastSequence, predicted);
        }
        else _reader.SetReadingEnabled(false);
    }

    public void SendInput(float throttle, float turn, bool jump, float yaw, bool fire = false)
    {
        if (_session.State != "Connected" || !_roster.Players.ContainsKey(_roster.LocalPeerId)) return;
        _sequence++;
        EnsureLocalPrediction();
        yaw = Mathf.Clamp(yaw, -NetworkIntentBuffer.MaximumYawPerTickDegrees, NetworkIntentBuffer.MaximumYawPerTickDegrees);
        _clientInput.Accept(_sequence, throttle, turn, jump, yaw, Now);
        _sentAt[_sequence] = Now;
        foreach (int old in _sentAt.Keys.Where(key => key < _sequence - 180).ToArray()) _sentAt.Remove(old);
        if (UsesLocalAuthority)
            _localAuthority.AcceptInput(_roster.LocalPeerId, _roster.MapRevision, _sequence, throttle, turn, jump, yaw, false);
        else
            RpcId(1, MethodName.SubmitIntent, _roster.MapRevision, _sequence, throttle, turn, jump, yaw, false);
        if (fire) _roster.GetNode<NetworkCombat>("Combat").SendFireRequest(++_fireSequence);
    }

    // Local wiring only: connection/admission still uses ENet, and no RPC can
    // select an authority or supply a sender ID through this entry point.
    internal void BindLocalAuthority(NetworkMovement authority)
    {
        if (_session.IsServer || authority == this || !GodotObject.IsInstanceValid(authority)
            || !authority._session.IsServer || authority.GetTree() != GetTree())
            throw new InvalidOperationException("Host movement requires an authority in the same scene tree.");
        _localAuthority = authority;
        // Consume this host's command after it is read, before either motor runs.
        // This avoids collapsing multiple catch-up ticks into one loopback packet batch.
        authority.ProcessPhysicsPriority = ProcessPhysicsPriority + 1;
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered, TransferChannel = 1)]
    public void SubmitIntent(int mapRevision, int sequence, float throttle, float turn, bool jump, float yaw, bool fire)
    {
        AcceptInput(Multiplayer.GetRemoteSenderId(), mapRevision, sequence, throttle, turn, jump, yaw, fire);
    }

    private void AcceptInput(int sender, int mapRevision, int sequence, float throttle, float turn, bool jump, float yaw, bool fire)
    {
        if (!_session.IsServer || mapRevision != _roster.MapRevision || !_session.ReadyClientIds.Contains(sender)
            || !_roster.Players.ContainsKey(sender) || _roster.IsBot(sender)) { RejectedInputMessages++; return; }
        if (!_inputs.TryGetValue(sender, out var buffer)) _inputs.Add(sender, buffer = new NetworkIntentBuffer());
        if (fire || !buffer.Accept(sequence, throttle, turn, jump, yaw, Now)) RejectedInputMessages++;
    }

    private void PublishState()
    {
        int[] peers = _roster.Players.Keys.OrderBy(id => id).ToArray();
        Vector3[] positions = peers.Select(id => _roster.Players[id].GlobalPosition).ToArray();
        float[] headings = peers.Select(id => _roster.Players[id].Rotation.Y).ToArray();
        Vector3[] velocities = peers.Select(id => _roster.Players[id].Velocity).ToArray();
        float[] speeds = peers.Select(id => ((TankMotor)_roster.Players[id]).ForwardSpeed).ToArray();
        int[] grounded = peers.Select(id => _roster.Players[id].IsOnFloor() ? 1 : 0).ToArray();
        int[] acknowledgements = peers.Select(id => _inputs.TryGetValue(id, out var input) ? input.AppliedSequence : 0).ToArray();
        int[] revisions = peers.Select(id => _roster.GetNode<NetworkCombat>("Combat").Revision(id)).ToArray();
        foreach (int peer in _session.ReadyClientIds)
            RpcId(peer, MethodName.ReceiveState, _roster.MapRevision, _tick - 1, peers, positions, headings, velocities, speeds, grounded, acknowledgements, revisions);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered, TransferChannel = 2)]
    public void ReceiveState(int mapRevision, int tick, int[] peers, Vector3[] positions, float[] headings, Vector3[] velocities,
        float[] speeds, int[] grounded, int[] acknowledgements, int[] revisions)
    {
        if (_session.IsServer || Multiplayer.GetRemoteSenderId() != 1 || mapRevision != _roster.MapRevision || tick <= _lastReceivedTick
            || peers is null || positions is null || headings is null || velocities is null
            || speeds is null || grounded is null || acknowledgements is null || revisions is null
            || peers.Length > ConnectionProtocol.MaximumClients || positions.Length != peers.Length
            || headings.Length != peers.Length || velocities.Length != peers.Length || acknowledgements.Length != peers.Length
            || revisions.Length != peers.Length || speeds.Length != peers.Length || grounded.Length != peers.Length || peers.Distinct().Count() != peers.Length)
        { RejectedStateMessages++; return; }
        for (int i = 0; i < peers.Length; i++)
            if (peers[i] <= 1 || revisions[i] < 0 || !positions[i].IsFinite() || !velocities[i].IsFinite()
                || positions[i].LengthSquared() > ConnectionProtocol.MaximumSnapshotMagnitude * ConnectionProtocol.MaximumSnapshotMagnitude
                || velocities[i].LengthSquared() > ConnectionProtocol.MaximumSnapshotMagnitude * ConnectionProtocol.MaximumSnapshotMagnitude
                || Math.Abs(speeds[i]) > ConnectionProtocol.MaximumSnapshotMagnitude
                || !float.IsFinite(headings[i]) || !float.IsFinite(speeds[i]) || grounded[i] < 0 || grounded[i] > 1 || acknowledgements[i] < 0)
            { RejectedStateMessages++; return; }
        _lastReceivedTick = tick;
        if (_incoming.Count == NetworkSmoothingRules.MaximumSnapshots) _incoming.Dequeue();
        _incoming.Enqueue(new DelayedState(Now + Math.Clamp(DiagnosticSnapshotDelaySeconds, 0, 0.5), tick,
            peers, positions, headings, velocities, speeds, grounded, acknowledgements, revisions));
    }

    private void EnsureLocalPrediction()
    {
        if (_predictedPeer == _roster.LocalPeerId) return;
        _predictedPeer = _roster.LocalPeerId;
        _clientInput = new NetworkIntentBuffer();
        _predictionStartSequence = 0;
        _prediction.Clear();
        _localCamera = _roster.Players[_predictedPeer].GetNode<Camera3D>("Camera");
        _cameraBasePosition = _localCamera.Position;
        _cameraCorrection = Vector3.Zero;
    }

    private void ApplyState(DelayedState state)
    {
        LastStateTick = state.Tick;
        double offset = Now - state.Tick / 60.0;
        _clockOffset = _hasClock ? _clockOffset + (offset - _clockOffset) * 0.1 : offset;
        _hasClock = true;
        for (int i = 0; i < state.Peers.Length; i++)
        {
            int peer = state.Peers[i];
            if (!_roster.Players.TryGetValue(peer, out var tank)) continue;
            if (state.Revisions[i] != _roster.GetNode<NetworkCombat>("Combat").Revision(peer)
                || tank.GetNode<TankDamageReceiver>("DamageReceiver").IsDestroyed) continue;
            _authoritativePositions[peer] = state.Positions[i];
            if (peer != _roster.LocalPeerId)
            {
                if (!_remoteFrames.TryGetValue(peer, out var frames)) _remoteFrames.Add(peer, frames = new());
                if (frames.Count != 0 && frames[^1].Position.DistanceTo(state.Positions[i]) >
                    2 + 30 * (state.Tick - frames[^1].Tick) / 60.0) frames.Clear();
                frames.Add(new RemoteFrame(state.Tick, state.Positions[i], state.Headings[i]));
                if (frames.Count > NetworkSmoothingRules.MaximumSnapshots) frames.RemoveAt(0);
                tank.Velocity = state.Velocities[i];
                continue;
            }
            EnsureLocalPrediction();
            Vector3 previousPosition = tank.GlobalPosition;
            float previousHeading = tank.Rotation.Y;
            LastAcknowledgedSequence = state.Acknowledgements[i];
            _prediction.Acknowledge(LastAcknowledgedSequence);
            var motor = (TankMotor)tank;
            motor.RestoreNetworkState(state.Positions[i], state.Headings[i], state.Velocities[i], state.Speeds[i]);
            _nextGroundedOverride = state.Grounded[i] == 1;
            MaximumReplayCount = Math.Max(MaximumReplayCount, _prediction.Steps.Count);
            foreach (var pending in _prediction.Steps)
            {
                motor.SimulateIntent(pending.Intent, 1.0 / 60, _nextGroundedOverride);
                _nextGroundedOverride = null;
            }
            ReconciliationCount++;
            LastCorrectionDistance = previousPosition.DistanceTo(tank.GlobalPosition);
            LargestCorrectionDistance = Math.Max(LargestCorrectionDistance, LastCorrectionDistance);
            float headingError = NetworkSmoothingRules.AngleDifference(tank.Rotation.Y, previousHeading);
            if (LastCorrectionDistance > NetworkSmoothingRules.HardCorrectionDistance || Math.Abs(headingError) > Mathf.Pi / 4)
            { HardCorrections++; _cameraCorrection = Vector3.Zero; }
            else
            {
                LargestSoftCorrectionDistance = Math.Max(LargestSoftCorrectionDistance, LastCorrectionDistance);
                _cameraCorrection += previousPosition - tank.GlobalPosition;
                if (_cameraCorrection.Length() > NetworkSmoothingRules.HardCorrectionDistance) _cameraCorrection = Vector3.Zero;
            }
            if (_sentAt.TryGetValue(LastAcknowledgedSequence, out double sent)) LastRoundTripMilliseconds = (Now - sent) * 1000;
            foreach (int old in _sentAt.Keys.Where(key => key <= LastAcknowledgedSequence).ToArray()) _sentAt.Remove(old);
        }
    }

    public void ResetLife(int peer)
    {
        if (_inputs.TryGetValue(peer, out var input)) input.ClearControls();
        _remoteFrames.Remove(peer);
        if (peer == _roster.LocalPeerId)
        {
            _predictionStartSequence = _clientInput.LastSequence;
            _prediction.Clear(); _clientInput.ClearControls(); _sentAt.Clear();
            _cameraCorrection = Vector3.Zero; _nextGroundedOverride = null;
        }
    }

    public void ResetMap()
    {
        _incoming.Clear(); _remoteFrames.Clear(); _authoritativePositions.Clear();
        foreach (int peer in _roster.Players.Keys) ResetLife(peer);
        foreach (var tank in _roster.Players.Values)
            tank.GetNode<NetworkTankIntent>("NetworkIntent").CurrentIntent = TankInputIntent.None;
    }

    public Vector3 GetAuthoritativePosition(int peer) => _authoritativePositions.TryGetValue(peer, out var position) ? position : Vector3.Zero;

    public override void _Process(double delta)
    {
        if (_session.IsServer || !_hasClock) return;
        double target = Now - _clockOffset - NetworkSmoothingRules.RemoteDelaySeconds;
        foreach (var pair in _remoteFrames)
        {
            if (!_roster.Players.TryGetValue(pair.Key, out var tank) || pair.Value.Count == 0) continue;
            var frames = pair.Value;
            while (frames.Count > 2 && frames[1].Tick / 60.0 <= target) frames.RemoveAt(0);
            RemoteFrame first = frames[0], next = frames.Count > 1 ? frames[1] : first;
            float blend = NetworkSmoothingRules.Blend(first.Tick / 60.0, next.Tick / 60.0, target);
            tank.GlobalPosition = first.Position.Lerp(next.Position, blend);
            tank.Rotation = new Vector3(0, first.Heading + NetworkSmoothingRules.AngleDifference(first.Heading, next.Heading) * blend, 0);
        }
        if (_localCamera == null || !GodotObject.IsInstanceValid(_localCamera)
            || !_roster.Players.TryGetValue(_predictedPeer, out var localTank)) return;
        float retained = NetworkSmoothingRules.RetainedCorrection(delta);
        _cameraCorrection *= retained;
        _localCamera.Position = _cameraBasePosition + localTank.GlobalBasis.Inverse() * _cameraCorrection;
        // Fixed-forward view: prediction/correction never introduces independent camera yaw.
        _localCamera.Rotation = Vector3.Zero;
    }

    private void Reset()
    {
        _localAuthority = null;
        _inputs.Clear(); _sentAt.Clear(); _sequence = _fireSequence = _tick = 0;
        _incoming.Clear(); _remoteFrames.Clear(); _authoritativePositions.Clear(); _prediction.Clear();
        _clientInput = new NetworkIntentBuffer(); _predictedPeer = 0; _lastReceivedTick = 0; _predictionStartSequence = 0;
        _localCamera = null; _hasClock = false; _cameraCorrection = Vector3.Zero; _nextGroundedOverride = null;
        ReconciliationCount = 0; HardCorrections = 0; MaximumReplayCount = 0;
        LastCorrectionDistance = 0; LargestCorrectionDistance = 0; LargestSoftCorrectionDistance = 0;
        LastStateTick = 0; LastAcknowledgedSequence = 0; LastRoundTripMilliseconds = 0;
        _reader.SetReadingEnabled(false);
        if (DisplayServer.GetName() != "headless") Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Visible;
    }
    public override void _ExitTree() => _session.SessionReset -= Reset;
}
