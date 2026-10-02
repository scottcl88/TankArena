namespace TankArena.Gameplay.Combat;

/// <summary>
/// Deterministic lifecycle rules that can later be evaluated by an
/// authoritative server without depending on scene presentation.
/// </summary>
public static class TankLifecycleRules
{
    public static bool CanReceiveProjectileHit(
        bool isConfigured,
        bool isDestroyed,
        bool isSpawnProtected)
    {
        return isConfigured && !isDestroyed && !isSpawnProtected;
    }

    public static bool IsOutsideRecoveryBounds(
        float worldY,
        float planarDistanceFromSpawn,
        float minimumWorldY,
        float maximumPlanarDistanceFromSpawn)
    {
        return worldY < minimumWorldY
            || planarDistanceFromSpawn > maximumPlanarDistanceFromSpawn;
    }
}
