extends SceneTree
## Bounded externally by Play-TankArena.ps1 -SmokeTest. Exercises the real scene.

func _initialize():
    call_deferred("run")

func check(condition: bool, message: String) -> bool:
    if not condition:
        push_error(message)
        quit(1)
    return condition

func settle():
    for frame in range(30):
        await process_frame
    await RenderingServer.frame_post_draw

func run():
    print("SMOKE loading bootstrap")
    var scene = load("res://scenes/bootstrap.tscn").instantiate()
    root.add_child(scene)
    current_scene = scene
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    if not check(root.get_camera_3d() != null, "No active startup camera"):
        return
    print("SMOKE scene ready; driver=", RenderingServer.get_current_rendering_driver_name())
    await settle()
    var player = scene.get_node("PlayerTank")
    if not check(player.global_position.distance_to(scene.get_node("Arena/PlayerSpawn").global_position) < 1.0, "Player did not settle at authored safe spawn"):
        return
    if not check(player.get("IsCollisionReady") and scene.get_node("PracticeBot").get("IsCollisionReady"), "Tank collisions not ready"):
        return
    if not check(scene.get_node("RadarOverlay/RadarHost/ArenaRadar").size == Vector2(220, 220), "Radar layout invalid"):
        return
    root.get_texture().get_image().save_png("res://.godot/startup-smoke.png")
    print("SMOKE rendered startup; camera=", root.get_camera_3d().get_path())
    if not check(not root.unresizable, "Window resizing is disabled"):
        return
    for cycle in range(3):
        for size in [Vector2i(960,540), Vector2i(1600,900), Vector2i(1280,800), Vector2i(1920,1080)]:
            root.size = size
            await settle()
            if not check(root.size == size, "Window size did not apply"):
                return
            if not check(root.get_texture().get_size() == Vector2(1600,900), "Render viewport changed size"):
                return
            print("SMOKE resize ", cycle, " ", root.size)
        root.mode = Window.MODE_MAXIMIZED
        await settle()
        root.mode = Window.MODE_MINIMIZED
        # Minimized windows may not emit frame_post_draw.
        await create_timer(0.25).timeout
        root.mode = Window.MODE_WINDOWED
        await settle()
        print("SMOKE maximize/minimize/restore ", cycle)
    root.get_texture().get_image().save_png("res://.godot/resized-smoke.png")
    print("STARTUP_RESIZE_PASS")
    quit(0)
