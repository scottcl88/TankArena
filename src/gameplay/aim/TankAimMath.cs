using System;

namespace TankArena.Gameplay.Aim;

/// <summary>
/// Deterministic mouse-to-tank steering calculations kept independent from
/// Godot input and scene nodes.
/// </summary>
public static class TankAimMath
{
    public static float GetMouseYawDeltaDegrees(
        float mouseDeltaX,
        float sensitivityDegreesPerPixel)
    {
        return mouseDeltaX * Math.Max(0.0f, sensitivityDegreesPerPixel);
    }
}
