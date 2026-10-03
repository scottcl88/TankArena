# Included only in an isolated QA copy, never in the normal exported pack.
extends SceneTree

func _initialize():
    var args = OS.get_cmdline_user_args()
    var fixture = ""
    if args.size() > 0:
        match args[0]:
            "startup": fixture = "packaged_startup_smoke.gd"
            "player", "helper": fixture = "packaged_player_flow_smoke.gd"
            "write", "read", "broken", "readonly": fixture = "packaged_preferences_smoke.gd"
    if fixture.is_empty():
        push_error("Missing QA probe mode")
        quit(1)
        return
    set_script(load("res://tests/" + fixture))
    call_deferred("run")
