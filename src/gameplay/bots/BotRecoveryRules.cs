using System;
using System.Numerics;

namespace TankArena.Gameplay.Bots;

/// <summary>
/// Tracks actual planar displacement, independently of motor speed and Godot.
/// Recovery produces ordinary driving commands; it never changes position.
/// </summary>
public sealed class BotRecoveryRules
{
    public bool IsRecovering => RecoverySecondsRemaining > 0.0;
    public double StuckSeconds { get; private set; }
    public double RecoverySecondsRemaining { get; private set; }
    public float RecoveryThrottle { get; private set; }
    public float RecoveryTurn { get; private set; }

    private Vector2 _progressAnchor;
    private int _observedThrottleSign;
    private float _nextTurn = 1.0f;

    public void Reset()
    {
        ClearObservation();
        EndRecovery();
        _nextTurn = 1.0f;
    }

    public void Step(
        Vector2 position,
        bool grounded,
        float requestedThrottle,
        double deltaSeconds,
        float minimumProgress,
        float detectionSeconds,
        float recoverySeconds,
        float recoveryThrottle)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y)
            || !float.IsFinite(requestedThrottle)
            || !double.IsFinite(deltaSeconds) || deltaSeconds < 0.0
            || !float.IsFinite(minimumProgress) || minimumProgress <= 0.0f
            || !float.IsFinite(detectionSeconds) || detectionSeconds <= 0.0f
            || !float.IsFinite(recoverySeconds) || recoverySeconds <= 0.0f
            || !float.IsFinite(recoveryThrottle) || recoveryThrottle <= 0.0f
            || recoveryThrottle > 1.0f)
        {
            Reset();
            return;
        }

        if (!grounded)
        {
            ClearObservation();
            EndRecovery();
            return;
        }

        // Finish the maneuver even if normal pursuit would now hold range.
        if (IsRecovering)
        {
            RecoverySecondsRemaining = Math.Max(0.0, RecoverySecondsRemaining - deltaSeconds);
            if (RecoverySecondsRemaining <= 0.000000001)
            {
                EndRecovery();
            }
            return;
        }

        int throttleSign = Math.Sign(requestedThrottle);
        if (throttleSign == 0)
        {
            ClearObservation();
            return;
        }

        // Start a fresh observation after idle, reversal, or a completed maneuver.
        if (_observedThrottleSign != throttleSign)
        {
            _observedThrottleSign = throttleSign;
            _progressAnchor = position;
            StuckSeconds = 0.0;
            return;
        }

        if (Vector2.Distance(position, _progressAnchor) >= minimumProgress)
        {
            _progressAnchor = position;
            StuckSeconds = 0.0;
            return;
        }

        StuckSeconds += deltaSeconds;
        if (StuckSeconds + 0.000000001 < detectionSeconds)
        {
            return;
        }

        RecoveryThrottle = -throttleSign * recoveryThrottle;
        RecoveryTurn = _nextTurn;
        _nextTurn = -_nextTurn;
        RecoverySecondsRemaining = recoverySeconds;
        ClearObservation();
    }

    private void ClearObservation()
    {
        _observedThrottleSign = 0;
        StuckSeconds = 0.0;
    }

    private void EndRecovery()
    {
        RecoverySecondsRemaining = 0.0;
        RecoveryThrottle = 0.0f;
        RecoveryTurn = 0.0f;
    }
}
