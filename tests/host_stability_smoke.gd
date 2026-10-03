extends SceneTree

func _initialize(): call_deferred("run")
func check(condition: bool, message: String):
    if not condition:
        push_error(message)
        quit(1)
        assert(false, message)
func settle(count: int = 8):
    for i in range(count): await process_frame
func run():
    var menu = load("res://scenes/main_menu.tscn").instantiate()
    root.add_child(menu)
    current_scene = menu
    await settle()
    check(root.size == Vector2i(1280,720) and not root.unresizable, "Normal title launch is not a manageable resizable window")
    for size in [Vector2i(960,540), Vector2i(1280,800), Vector2i(1920,1080)]:
        root.size = size
        await settle()
        check(root.size == size and root.get_visible_rect().size == Vector2(1600,900), "Title resize or fixed render viewport changed")
    root.mode = Window.MODE_MAXIMIZED
    await settle()
    root.mode = Window.MODE_WINDOWED
    root.size = Vector2i(1280,720)
    await settle()
    menu.get_node("CenterContainer/Menu/Host").emit_signal("pressed")
    await settle()
    var scene = current_scene
    var panel = scene.get_node("ConnectionPanel")
    panel.get_node("HostLanAccess").button_pressed = false
    panel.get_node("ServerPort").value = int(OS.get_cmdline_user_args()[0])
    # Hold controls before spawn instead of allowing the host to warm up first.
    # Four physics ticks per rendered frame expose loopback input batching.
    var previous_fps = Engine.max_fps
    Engine.max_fps = 15
    Input.action_press("tank_move_forward", 0.6)
    Input.action_press("tank_turn_right", 0.2)
    panel.get_node("HostButton").emit_signal("pressed")
    var roster = scene.get_node("Roster")
    var deadline = Time.get_ticks_msec() + 6000
    while roster.get("PlayerCount") < 2 and Time.get_ticks_msec() < deadline: await process_frame
    check(roster.get("PlayerCount") == 2, "Host did not spawn with filler")
    var movement = roster.get_node("Movement")
    var server = scene.get_node("HostedMatch/Server/Multiplayer/Roster")
    var id = roster.get("LocalPeerId")
    var client_tank = roster.get_node("Player_" + str(id))
    var server_tank = server.get_node("Player_" + str(id))
    check(movement.get("UsesLocalAuthority"), "Host still sends its own movement through loopback")
    check(server.get_node("Movement").process_physics_priority > movement.process_physics_priority
        and server.get_node("Movement").process_physics_priority < server_tank.process_physics_priority,
        "Host commands are not consumed between input reading and motor simulation")
    check(roster.get_world_3d().space != server.get_world_3d().space, "Host physics spaces overlap")
    for tank in server.get_children():
        if tank.has_node("BotController"): tank.get_node("BotController").set_physics_process(false)
    var initial_position = server_tank.position
    var startup_gap = 0.0
    for i in range(60):
        var mouse = InputEventMouseMotion.new()
        mouse.screen_relative = Vector2(2, 0)
        mouse.relative = mouse.screen_relative
        Input.parse_input_event(mouse)
        await physics_frame
        startup_gap = max(startup_gap, client_tank.position.distance_to(server_tank.position))
    Input.action_release("tank_move_forward")
    Input.action_release("tank_turn_right")
    for i in range(30): await physics_frame
    Engine.max_fps = previous_fps
    check(server_tank.position.distance_to(initial_position) > 1, "Held startup input did not reach the host")
    check(startup_gap < 0.3 and movement.get("HardCorrections") == 0, "Immediate host movement diverged during catch-up ticks")
    print("HOST_STABILITY_STARTUP gap=", startup_gap)
    movement.set("SendLocalInput", false)
    await check_local_input_without_poll(movement, server_tank)
    var peak = 0.0
    var starting_ack = movement.get("LastAcknowledgedSequence")
    for i in range(300):
        movement.call("SendInput", 0.6, 0.2, i == 150, 0.3, false)
        await physics_frame
        peak = max(peak, server_tank.position.y)
        if i > 60: check(movement.get("LastAcknowledgedSequence") >= starting_ack + i - 12, "Local input acknowledgements stalled")
    check(movement.get("HardCorrections") == 0 and movement.get("LargestCorrectionDistance") < 0.8, "Host driving/jump causes excessive corrections")
    check(peak > 1.4, "Host jump was lost")
    var peer = scene.multiplayer.multiplayer_peer.get_peer(1)
    check(peer.get_statistic(8) == 32, "Server still advertises a restrictive bandwidth limit")
    print("HOST_STABILITY_METRICS largest=", movement.get("LargestCorrectionDistance"), " hard=", movement.get("HardCorrections"), " peak=", peak)
    await check_grounded_camera(movement, client_tank, server_tank)
    await check_input_reader(movement, client_tank, server_tank)
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    for size in [Vector2i(960,540), Vector2i(1600,900)]:
        root.size = size
        await settle()
        check(root.size == size, "Hosted match window resize failed")
    scene.get_node("Session").call("Disconnect")
    check(not movement.get("UsesLocalAuthority"), "Disconnect retained the host authority binding")
    await settle()
    check(not scene.get("IsHosting"), "Disconnected host retained its server")
    scene.get_node("ArenaPanel/ReturnMenu").emit_signal("pressed")
    await settle()
    check(current_scene.name == "MainMenu", "Host did not return to title")
    print("HOST_STABILITY_PASS")
    quit(0)

func check_local_input_without_poll(movement: Node, server_tank: CharacterBody3D):
    # Pause transport polling briefly after admission: host movement must still
    # reach the authoritative motor once per tick, not wait for ENet packets.
    var previous_poll = multiplayer_poll
    multiplayer_poll = false
    var heading = server_tank.rotation.y
    for i in range(8):
        movement.call("SendInput", 0.0, 0.0, false, 1.0, false)
        await physics_frame
    await process_frame
    multiplayer_poll = previous_poll
    check(abs(wrapf(server_tank.rotation.y - heading, -PI, PI)) > 0.1, "Host input waited for transport polling")
    print("HOST_STABILITY_LOCAL_INPUT_PASS")

func check_grounded_camera(movement: Node, client_tank: CharacterBody3D, server_tank: CharacterBody3D):
    # A small authoritative correction must ease out while the tank remains on
    # the floor. Counting hard corrections alone misses visible soft snaps.
    var safe_position = Vector3(-27, 0.05, 20)
    client_tank.call("RestoreNetworkState", safe_position, 0.0, Vector3.ZERO, 0.0)
    server_tank.call("RestoreNetworkState", safe_position, 0.0, Vector3.ZERO, 0.0)
    for i in range(45):
        movement.call("SendInput", 0.0, 0.0, false, 0.0, false)
        await physics_frame
    var camera = client_tank.get_node("Camera") as Camera3D
    var camera_base = Vector3(0, 1.41, -0.35)
    print("HOST_STABILITY_FLOOR position=", client_tank.position, " grounded=", client_tank.is_on_floor(),
        " telemetry=", client_tank.get("LastSlideCollisionCount"), " collisions=", client_tank.get_slide_collision_count())
    # A stationary snapped body can remain grounded without a slide collision.
    check(client_tank.is_on_floor(), "Camera probe is not grounded")
    check(camera.position.distance_to(camera_base) < 0.03, "Camera probe did not settle before correction")
    server_tank.position += Vector3(0.35, 0, 0)
    var largest_offset = 0.0
    var deadline = Time.get_ticks_msec() + 1500
    while Time.get_ticks_msec() < deadline and largest_offset < 0.1:
        await process_frame
        largest_offset = max(largest_offset, camera.position.distance_to(camera_base))
    check(largest_offset > 0.1, "Ordinary floor contact discarded the camera correction")
    check(client_tank.is_on_floor(), "Camera correction probe left the floor")
    check(camera.rotation.is_zero_approx(), "Correction introduced independent camera aim")
    await create_timer(0.5).timeout
    check(camera.position.distance_to(camera_base) < 0.03, "Grounded camera correction did not decay")
    check(client_tank.position.distance_to(server_tank.position) < 0.03, "Camera smoothing changed authoritative convergence")
    print("HOST_STABILITY_GROUNDED_CAMERA offset=", largest_offset)

func check_input_reader(movement: Node, client_tank: CharacterBody3D, server_tank: CharacterBody3D):
    # Exercise the normal reader rather than calling SendInput directly. These
    # are synthetic Godot events/actions, not a physical keyboard/mouse test.
    movement.set("SendLocalInput", true)
    Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
    for i in range(3): await physics_frame
    var mouse_heading = server_tank.rotation.y
    for i in range(12):
        var mouse = InputEventMouseMotion.new()
        mouse.screen_relative = Vector2(4, 0)
        mouse.relative = mouse.screen_relative
        Input.parse_input_event(mouse)
        await physics_frame
    for i in range(6): await physics_frame
    check(abs(wrapf(server_tank.rotation.y - mouse_heading, -PI, PI)) > 0.03, "Normal mouse input did not steer the host")
    var start_position = server_tank.position
    var start_heading = server_tank.rotation.y
    var camera = client_tank.get_node("Camera") as Camera3D
    var hard_before = movement.get("HardCorrections")
    var peak = server_tank.position.y
    Input.action_press("tank_move_forward")
    Input.action_press("tank_turn_right")
    for i in range(75):
        var mouse = InputEventMouseMotion.new()
        mouse.screen_relative = Vector2(2, 0)
        mouse.relative = mouse.screen_relative
        Input.parse_input_event(mouse)
        if i == 15: Input.action_press("tank_jump")
        if i == 16: Input.action_release("tank_jump")
        await physics_frame
        peak = max(peak, server_tank.position.y)
        check(camera.rotation.is_zero_approx(), "Normal input introduced independent camera aim")
    Input.action_release("tank_move_forward")
    Input.action_release("tank_turn_right")
    Input.action_release("tank_jump")
    for i in range(45): await physics_frame
    check(server_tank.position.distance_to(start_position) > 2, "Normal input reader did not drive the host")
    check(abs(wrapf(server_tank.rotation.y - start_heading, -PI, PI)) > 0.2, "Normal input reader did not steer the host")
    check(peak > 1.4, "Normal input reader lost the jump")
    check(movement.get("HardCorrections") == hard_before, "Normal input caused a hard camera snap")
    check(client_tank.position.distance_to(server_tank.position) < 0.1, "Normal input failed to converge after release")
    movement.set("SendLocalInput", false)
    print("HOST_STABILITY_INPUT_READER peak=", peak)
