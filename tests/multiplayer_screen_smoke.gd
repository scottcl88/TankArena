extends SceneTree

func _initialize(): call_deferred("run")
func run():
    var scene = load("res://scenes/multiplayer.tscn").instantiate()
    root.add_child(scene)
    current_scene = scene
    await process_frame
    var panel = scene.get_node("ConnectionPanel")
    var arena = scene.get_node("ArenaPanel")
    var session = scene.get_node("Session")
    panel.get_node("ServerPort").value = 48739
    panel.get_node("HostMap").select(2)
    await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png("res://.godot/multiplayer-map-menu.png")
    panel.get_node("HostButton").emit_signal("pressed")
    for i in range(3): await process_frame
    assert(session.get("State") == "Listening")
    assert(scene.get_node("Roster").get("MapName") == "Switchback", "Host menu ignored selected map")
    assert(arena.visible and not panel.visible)
    assert("Hosting 127.0.0.1:48739" in arena.get_child(0).text)
    await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png("res://.godot/multiplayer-screen.png")
    arena.get_child(3).emit_signal("pressed")
    for i in range(3): await process_frame
    assert(session.get("State") == "Idle" and panel.visible and not arena.visible)
    panel.get_node("PracticeButton").emit_signal("pressed")
    for i in range(3): await process_frame
    assert(current_scene.name == "Bootstrap")
    assert(current_scene.get_node("PlayerTank/Weapon").get("IsFiringEnabled"))
    print("MULTIPLAYER_SCREEN_PASS")
    quit(0)
