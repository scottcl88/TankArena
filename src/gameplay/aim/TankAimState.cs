namespace TankArena.Gameplay.Aim;

/// <summary>
/// Shared chassis/view heading and local camera pitch.
/// Positive yaw turns right; positive pitch looks up.
/// </summary>
public readonly record struct TankAimState(float YawDegrees, float PitchDegrees)
{
    public static readonly TankAimState Forward = new(0.0f, 0.0f);
}
