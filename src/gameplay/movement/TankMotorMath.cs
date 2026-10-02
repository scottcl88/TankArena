using System;

namespace TankArena.Gameplay.Movement;

/// <summary>
/// Deterministic scalar movement calculations kept separate from Godot scene
/// and collision concerns so they can be tested without running the engine.
/// </summary>
public static class TankMotorMath
{
    private const float InputEpsilon = 0.0001f;

    public static float GetTargetSpeed(
        float throttle,
        float maxForwardSpeed,
        float maxReverseSpeed)
    {
        float clampedThrottle = Math.Clamp(throttle, -1.0f, 1.0f);
        float forwardLimit = Math.Max(0.0f, maxForwardSpeed);
        float reverseLimit = Math.Max(0.0f, maxReverseSpeed);

        return clampedThrottle >= 0.0f
            ? clampedThrottle * forwardLimit
            : clampedThrottle * reverseLimit;
    }

    public static float StepForwardSpeed(
        float currentSpeed,
        float throttle,
        float maxForwardSpeed,
        float maxReverseSpeed,
        float acceleration,
        float groundDeceleration,
        float deltaSeconds)
    {
        float targetSpeed = GetTargetSpeed(throttle, maxForwardSpeed, maxReverseSpeed);
        float rate = Math.Abs(throttle) > InputEpsilon
            ? Math.Max(0.0f, acceleration)
            : Math.Max(0.0f, groundDeceleration);
        float maxChange = rate * Math.Max(0.0f, deltaSeconds);

        return MoveTowards(currentSpeed, targetSpeed, maxChange);
    }

    private static float MoveTowards(float current, float target, float maxChange)
    {
        float difference = target - current;

        if (Math.Abs(difference) <= maxChange)
        {
            return target;
        }

        return current + MathF.CopySign(maxChange, difference);
    }
}
