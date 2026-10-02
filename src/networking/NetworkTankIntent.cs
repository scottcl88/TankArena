using Godot;
using TankArena.Gameplay.Input;

namespace TankArena.Networking;

public partial class NetworkTankIntent : Node, ITankIntentSource
{
    public TankInputIntent CurrentIntent { get; set; } = TankInputIntent.None;
}
