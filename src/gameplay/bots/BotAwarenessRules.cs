using System;
using System.Numerics;

namespace TankArena.Gameplay.Bots;

/// <summary>Stores only observed positions; a lost sighting never follows a hidden target.</summary>
public sealed class BotAwarenessRules
{
    public Vector3 LastSeenPosition { get; private set; }
    public bool HasMemory { get; private set; }
    public bool CanEngage { get; private set; }
    public double VisibleSeconds { get; private set; }
    private double _unseenSeconds;
    private double _sampleRemaining;

    public bool Step(bool visible, Vector3 observedPosition, double delta,
        double reactionSeconds, double sampleSeconds, double memorySeconds)
    {
        delta = double.IsFinite(delta) ? Math.Max(0, delta) : 0;
        _sampleRemaining = Math.Max(0, _sampleRemaining - delta);
        if (!visible)
        {
            VisibleSeconds = 0;
            CanEngage = false;
            _unseenSeconds += delta;
            if (_unseenSeconds >= Math.Max(0, memorySeconds)) HasMemory = false;
            return false;
        }

        bool acquired = VisibleSeconds == 0;
        VisibleSeconds += delta;
        _unseenSeconds = 0;
        CanEngage = VisibleSeconds >= Math.Max(0, reactionSeconds);
        if (!acquired && _sampleRemaining > 0) return false;
        LastSeenPosition = observedPosition;
        HasMemory = true;
        _sampleRemaining = Math.Max(0, sampleSeconds);
        return true;
    }

    public void Reset()
    {
        HasMemory = CanEngage = false;
        VisibleSeconds = _unseenSeconds = _sampleRemaining = 0;
        LastSeenPosition = Vector3.Zero;
    }
}
