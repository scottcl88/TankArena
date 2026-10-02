namespace TankArena.Gameplay.Input;

/// <summary>
/// Supplies gameplay intent for one tank. Local input, bots, and future
/// validated network input can share the motor and weapon without either
/// component depending on who produced the commands.
/// </summary>
public interface ITankIntentSource
{
    TankInputIntent CurrentIntent { get; }
}
