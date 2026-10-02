using System;

namespace TankArena.Gameplay.Input;

/// <summary>
/// Player intent for one physics tick. This contains commands, not resulting
/// movement state, so the same contract can later be produced locally or from
/// validated network input.
/// </summary>
public readonly record struct TankInputIntent
{
    public static readonly TankInputIntent None = new(0.0f, 0.0f, false, false, 0.0f);

    public TankInputIntent(
        float throttle,
        float turn,
        bool jumpPressed,
        bool fireRequested,
        float lookYawDeltaDegrees)
    {
        Throttle = Math.Clamp(throttle, -1.0f, 1.0f);
        Turn = Math.Clamp(turn, -1.0f, 1.0f);
        JumpPressed = jumpPressed;
        FireRequested = fireRequested;
        LookYawDeltaDegrees = lookYawDeltaDegrees;
    }

    /// <summary>
    /// Forward is positive and reverse is negative.
    /// </summary>
    public float Throttle { get; }

    /// <summary>
    /// Right is positive and left is negative.
    /// </summary>
    public float Turn { get; }

    /// <summary>
    /// True only on the tick where the jump action was newly pressed.
    /// </summary>
    public bool JumpPressed { get; }

    /// <summary>
    /// True for one requested shot. Weapon rules still
    /// decide whether cooldown and active-projectile limits allow a shot.
    /// </summary>
    public bool FireRequested { get; }

    /// <summary>
    /// Requested horizontal heading change for this physics tick.
    /// </summary>
    public float LookYawDeltaDegrees { get; }
}
