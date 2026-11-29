using System;

namespace TankArena.Gameplay.Movement;

/// <summary>
/// Deterministic vertical movement rules, kept independent from Godot scene state.
/// </summary>
public static class TankJumpMath
{
    public static float StepVerticalVelocity(
        float currentVerticalVelocity,
        bool isGrounded,
        bool jumpPressed,
        float jumpVelocity,
        float gravity,
        float deltaSeconds)
    {
        if (isGrounded)
        {
            return jumpPressed ? Math.Max(0.0f, jumpVelocity) : 0.0f;
        }

        float gravityStep = Math.Max(0.0f, gravity) * Math.Max(0.0f, deltaSeconds);
        return currentVerticalVelocity - gravityStep;
    }
}
