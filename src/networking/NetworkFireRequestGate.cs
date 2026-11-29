using System;

namespace TankArena.Networking;

/// <summary>Per-ready-peer application budget; weapon cooldown/slots still decide shots.</summary>
public sealed class NetworkFireRequestGate
{
    public const double RequestsPerSecond = 20;
    public const double Burst = 4;
    public int LastSequence { get; private set; }
    private double _tokens = Burst;
    private double _refillAt;

    public bool Accept(int sequence, double now)
    {
        if (!double.IsFinite(now) || now < 0) return false;
        // Never earn extra credit by moving the clock backwards.
        if (now > _refillAt)
        {
            _tokens = Math.Min(Burst, _tokens + (now - _refillAt) * RequestsPerSecond);
            _refillAt = now;
        }
        if (_tokens < 1) return false;
        _tokens -= 1; // Stale/malformed sequence attempts also spend the budget.
        if (sequence <= LastSequence || (long)sequence - LastSequence > NetworkIntentBuffer.MaximumSequenceAdvance)
            return false;
        LastSequence = sequence;
        return true;
    }
}
