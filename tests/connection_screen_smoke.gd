extends SceneTree

func _initialize():
    call_deferred("run")

func run():
    var scene = load("res://scenes/connection_test.tscn").instantiate()
    root.add_child(scene)
    current_scene = scene
    await process_frame
    var panel = scene.get_child(1)
    var session = scene.get_node("Session")
    panel.get_node("HostBindAddress").text = "0.0.0.0"
    panel.get_node("HostButton").emit_signal("pressed")
    assert(session.get("State") == "Idle", "Wildcard host address should be rejected")
    assert("wildcard" in panel.get_node("HostHelp").text, "Missing host address guidance")
    panel.get_node("HostBindAddress").text = "127.0.0.1"
    panel.get_node("ServerPort").value = 48739
    panel.get_node("HostButton").emit_signal("pressed")
    await process_frame
    assert(session.get("State") == "Listening", "Host button failed")
    assert(session.get("ListeningAddress") == "127.0.0.1" and session.get("ListeningPort") == 48739,
        "Host endpoint was not retained")
    assert("Listening" in panel.get_node("SessionStatus").text, "Missing visible status")
    await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png("res://.godot/connection-screen.png")
    panel.get_node("DisconnectButton").emit_signal("pressed")
    assert(session.get("State") == "Idle", "Stop button failed")
    assert(session.get("ListeningPort") == 0, "Host endpoint was not cleared")
    panel.get_node("PracticeButton").emit_signal("pressed")
    await process_frame
    await process_frame
    assert(current_scene.name == "Bootstrap", "Return to practice failed")
    assert(current_scene.get_node("PlayerTank/Weapon").get("IsFiringEnabled"), "Practice weapon disabled")
    print("CONNECTION_SCREEN_PASS")
    quit(0)
