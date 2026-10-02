using System;
using System.Numerics;

namespace TankArena.Gameplay.Bots;

public static class BotThreatRules
{
    public static float TimeToImpact(Vector3 relativePosition, Vector3 relativeVelocity,
        float radius, float halfHeight, float horizon)
    {
        if (!float.IsFinite(relativePosition.LengthSquared()) || !float.IsFinite(relativeVelocity.LengthSquared())
            || !float.IsFinite(radius) || radius <= 0 || !float.IsFinite(halfHeight) || halfHeight <= 0
            || !float.IsFinite(horizon) || horizon <= 0) return float.PositiveInfinity;
        var p = new Vector2(relativePosition.X, relativePosition.Z);
        var v = new Vector2(relativeVelocity.X, relativeVelocity.Z);
        float a = v.LengthSquared();
        float approach = Vector2.Dot(p, v);
        if (a < 0.001f || approach >= 0) return float.PositiveInfinity;
        float c = p.LengthSquared() - radius * radius;
        float discriminant = approach * approach - a * c;
        if (discriminant < 0) return float.PositiveInfinity;
        float time = Math.Max(0, (-approach - MathF.Sqrt(discriminant)) / a);
        if (time > horizon || Math.Abs(relativePosition.Y + relativeVelocity.Y * time) > halfHeight)
            return float.PositiveInfinity;
        return time;
    }
}

/// <summary>One reaction per observed threat; cooldown and missed observations prevent perfect dodging.</summary>
public sealed class BotDodgeRules
{
    public double CooldownRemaining { get; private set; }
    public double ReactionRemaining { get; private set; }
    public ulong ObservedThreat { get; private set; }
    private bool _willReact;

    public bool Step(ulong threat, float impactSeconds, bool grounded, bool safeToJump,
        double delta, double reaction, double cooldown, float jumpWindow, bool noticeNewThreat)
    {
        if (!double.IsFinite(delta) || delta < 0) return false;
        CooldownRemaining = Math.Max(0, CooldownRemaining - delta);
        if (threat == 0 || !float.IsFinite(impactSeconds))
        {
            ObservedThreat = 0;
            ReactionRemaining = 0;
            return false;
        }
        if (threat != ObservedThreat)
        {
            ObservedThreat = threat;
            ReactionRemaining = Math.Max(0, reaction);
            _willReact = noticeNewThreat;
            return false;
        }
        ReactionRemaining = Math.Max(0, ReactionRemaining - delta);
        if (!_willReact || ReactionRemaining > 0.000001 || CooldownRemaining > 0.000001
            || !grounded || !safeToJump || impactSeconds > jumpWindow) return false;
        _willReact = false;
        CooldownRemaining = Math.Max(0, cooldown);
        return true;
    }

    public void Reset()
    {
        ObservedThreat = 0;
        ReactionRemaining = CooldownRemaining = 0;
        _willReact = false;
    }
}
