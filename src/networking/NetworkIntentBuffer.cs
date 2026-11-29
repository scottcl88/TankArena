using System;
using TankArena.Gameplay.Input;

namespace TankArena.Networking;

/// <summary>Bounded commands, never positions. One-shot yaw/jump/fire are consumed once.</summary>
public sealed class NetworkIntentBuffer
{
    public const double InputTimeoutSeconds = 0.25;
    public const float MaximumYawPerTickDegrees = 12;
    public const int MaximumSequenceAdvance = 4096;
    public const double PacketsPerSecond = 120;
    public const double PacketBurst = 12;
    public int LastSequence { get; private set; }
    public int AppliedSequence { get; private set; }
    private double _receivedAt = double.NegativeInfinity;
    private double _refillAt;
    private double _tokens = PacketBurst;
    private float _throttle, _turn, _yaw;
    private bool _jump, _fire;

    public bool Accept(int sequence, float throttle, float turn, bool jump, float yaw, double now, bool fire = false)
    {
        _tokens = Math.Min(PacketBurst, _tokens + Math.Max(0, now - _refillAt) * PacketsPerSecond);
        _refillAt = now;
        if (_tokens < 1) return false;
        _tokens -= 1;
        if (sequence <= LastSequence || (long)sequence - LastSequence > MaximumSequenceAdvance
            || !float.IsFinite(throttle) || Math.Abs(throttle) > 1
            || !float.IsFinite(turn) || Math.Abs(turn) > 1
            || !float.IsFinite(yaw) || Math.Abs(yaw) > MaximumYawPerTickDegrees) return false;
        LastSequence = sequence;
        _receivedAt = now;
        _throttle = throttle;
        _turn = turn;
        _fire |= fire;
        _jump |= jump;
        _yaw = Math.Clamp(_yaw + yaw, -MaximumYawPerTickDegrees, MaximumYawPerTickDegrees);
        return true;
    }

    public void ClearControls()
    {
        _throttle = _turn = _yaw = 0; _jump = _fire = false;
        _receivedAt = double.NegativeInfinity;
    }

    public TankInputIntent Consume(double now)
    {
        AppliedSequence = LastSequence;
        bool stale = now - _receivedAt >= InputTimeoutSeconds;
        var intent = stale ? TankInputIntent.None : new TankInputIntent(_throttle, _turn, _jump, _fire, _yaw);
        _jump = false;
        _fire = false;
        _yaw = 0;
        return intent;
    }
}
