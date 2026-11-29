using System;

namespace TankArena.Gameplay.Bots;

/// <summary>
/// Deterministic first-pass bot steering and firing decisions. Positive
/// heading error and positive turn input both mean turn right.
/// </summary>
public static class BotSteeringRules
{
    public static float GetTurnInput(
        float headingErrorDegrees,
        float fullTurnErrorDegrees)
    {
        if (!float.IsFinite(headingErrorDegrees)
            || !float.IsFinite(fullTurnErrorDegrees)
            || fullTurnErrorDegrees <= 0.0f)
        {
            return 0.0f;
        }

        return Math.Clamp(
            headingErrorDegrees / fullTurnErrorDegrees,
            -1.0f,
            1.0f);
    }

    public static bool ShouldFire(
        float headingErrorDegrees,
        float fireToleranceDegrees)
    {
        return float.IsFinite(headingErrorDegrees)
            && float.IsFinite(fireToleranceDegrees)
            && fireToleranceDegrees >= 0.0f
            && Math.Abs(headingErrorDegrees) <= fireToleranceDegrees;
    }

    public static bool ShouldFireAtVisibleTarget(
        float headingErrorDegrees,
        float fireToleranceDegrees,
        bool hasLineOfSight)
    {
        return hasLineOfSight
            && ShouldFire(headingErrorDegrees, fireToleranceDegrees);
    }

    public static float GetThrottleInput(
        float targetDistance,
        float retreatDistance,
        float approachDistance,
        float approachThrottle,
        float retreatThrottle)
    {
        if (!float.IsFinite(targetDistance)
            || !float.IsFinite(retreatDistance)
            || !float.IsFinite(approachDistance)
            || !float.IsFinite(approachThrottle)
            || !float.IsFinite(retreatThrottle)
            || targetDistance < 0.0f
            || retreatDistance < 0.0f
            || approachDistance < retreatDistance)
        {
            return 0.0f;
        }

        if (targetDistance > approachDistance)
        {
            return Math.Clamp(Math.Abs(approachThrottle), 0.0f, 1.0f);
        }

        if (targetDistance < retreatDistance)
        {
            return -Math.Clamp(Math.Abs(retreatThrottle), 0.0f, 1.0f);
        }

        return 0.0f;
    }
}
