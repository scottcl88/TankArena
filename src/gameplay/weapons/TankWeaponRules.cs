using System;

namespace TankArena.Gameplay.Weapons;

/// <summary>
/// Deterministic firing rules that can later run under server authority.
/// </summary>
public static class TankWeaponRules
{
    public static bool CanFire(
        float cooldownRemainingSeconds,
        int activeProjectileCount,
        int maxActiveProjectiles)
    {
        return cooldownRemainingSeconds <= 0.0f
            && activeProjectileCount >= 0
            && maxActiveProjectiles > 0
            && activeProjectileCount < maxActiveProjectiles;
    }

    public static float StepCooldown(float cooldownRemainingSeconds, float deltaSeconds)
    {
        float safeCooldown = Math.Max(0.0f, cooldownRemainingSeconds);
        float safeDelta = Math.Max(0.0f, deltaSeconds);
        return Math.Max(0.0f, safeCooldown - safeDelta);
    }
}
