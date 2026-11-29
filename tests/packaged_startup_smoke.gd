# External developer fixture; the export preset excludes tests from the game pack.
extends SceneTree

func _initialize():
    call_deferred("run")

func run():
    var main_scene = ProjectSettings.get_setting("application/run/main_scene", "")
    if main_scene != "res://scenes/main_menu.tscn" or change_scene_to_file(main_scene) != OK:
        push_error("Export did not load the normal title scene")
        quit(1)
        return
    for frame in range(30):
        await process_frame
    for name in ["Solo", "Host", "Join", "Settings", "Controls", "Quit"]:
        var button = current_scene.get_node_or_null("CenterContainer/Menu/" + name)
        if not button is Button:
            push_error("Exported C# menu did not create " + name)
            quit(1)
            return
    if not ResourceLoader.exists("res://scenes/bootstrap.tscn") or not ResourceLoader.exists("res://scenes/multiplayer.tscn"):
        push_error("Export is missing a player scene")
        quit(1)
        return
    # Trusted original inputs identify capabilities in the actual exported binary.
    # This is not an adversarial parser test or proof of a vulnerability fix.
    var svg = Image.new()
    var svg_available = svg.load_svg_from_string('<svg xmlns="http://www.w3.org/2000/svg" width="1" height="1"><rect width="1" height="1" fill="red"/></svg>') == OK
    var expression = RegEx.new()
    var regex_available = expression.compile("^TankArena$") == OK and expression.search("TankArena") != null
    print("PACKAGED_NATIVE_CAPABILITIES svg=", svg_available, " regex=", regex_available)
    print("PACKAGED_STARTUP_PASS")
    quit(0)
