using System.Numerics;

namespace TankArena.Gameplay.Weapons;

/// <summary>
/// Deterministic ricochet rules and reflection math, independent of scene
/// presentation and physics-node ownership.
/// </summary>
public static class ProjectileRicochetMath
{
    private const float MinimumLengthSquared = 0.00000001f;

    public static bool CanRicochet(int ricochetCount, int maxRicochets)
    {
        return ricochetCount >= 0
            && (maxRicochets == -1 || (maxRicochets > 0 && ricochetCount < maxRicochets));
    }

    public static Vector3 Reflect(Vector3 incidentDirection, Vector3 surfaceNormal)
    {
        if (incidentDirection.LengthSquared() <= MinimumLengthSquared
            || surfaceNormal.LengthSquared() <= MinimumLengthSquared)
        {
            return Vector3.Zero;
        }

        Vector3 incident = Vector3.Normalize(incidentDirection);
        Vector3 normal = Vector3.Normalize(surfaceNormal);
        Vector3 reflected = incident - (2.0f * Vector3.Dot(incident, normal) * normal);

        return reflected.LengthSquared() <= MinimumLengthSquared
            ? Vector3.Zero
            : Vector3.Normalize(reflected);
    }
}
