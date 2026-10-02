using System;

namespace TankArena.Gameplay.Combat;

public static class SpawnSelectionRules
{
    public static float Score(float opponentDistance, bool covered, bool repeated,
        float projectileDistance, float preferredDistance, float coverBonus, float repeatPenalty,
        float projectileClearance)
    {
        if (!float.IsFinite(opponentDistance) || opponentDistance < 0) return float.NegativeInfinity;
        // A distant start wins over a nearby covered start. Cover breaks safer ties.
        float score = opponentDistance + (covered ? coverBonus : 0) - (repeated ? repeatPenalty : 0);
        if (opponentDistance < preferredDistance) score -= 100 + preferredDistance - opponentDistance;
        if (projectileDistance < projectileClearance) score -= 200;
        return score;
    }
}
