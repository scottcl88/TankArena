using System;

namespace TankArena.Networking;

/// <summary>Only shipped project-authored layouts can be selected by a wire identifier.</summary>
public static class BuiltInMaps
{
    public const int Count = 3;
    public static bool IsValidId(int id) => id >= 0 && id < Count;
    public static int IdFor(string name) => name switch
    {
        "circuit" => 0, "causeway" => 1, "switchback" => 2, _ => -1
    };
    public static string NameFor(int id) => id switch
    {
        0 => "Circuit", 1 => "Causeway", 2 => "Switchback",
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };
    public static string SceneFor(int id) => id switch
    {
        0 => "res://scenes/arena/m0_obstacle_course.tscn",
        1 => "res://scenes/arena/multiplayer_causeway.tscn",
        2 => "res://scenes/arena/multiplayer_switchback.tscn",
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };
}
