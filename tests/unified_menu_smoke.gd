extends SceneTree

var port: int
var role: String
var prefix: String
func _initialize(): call_deferred("run")
func check(value, message):
    if not value:
        push_error(message)
        quit(1)
        assert(false, message)
func wait_for(predicate: Callable, message: String, seconds: float = 12.0):
    var deadline = Time.get_ticks_msec() + seconds * 1000
    while not predicate.call() and Time.get_ticks_msec() < deadline: await process_frame
    check(predicate.call(), message)
func marker(name: String):
    var file = FileAccess.open(prefix + name, FileAccess.WRITE)
    file.store_string("ready")
    file.close()
func capture(name: String):
    await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png("res://.godot/unified-" + name + ".png")
func click_title(name: String):
    current_scene.get_node("CenterContainer/Menu/" + name).emit_signal("pressed")
    for i in range(4): await process_frame
func return_menu():
    current_scene.get_node("ArenaPanel/ReturnMenu").emit_signal("pressed")
    for i in range(5): await process_frame
    check(current_scene.name == "MainMenu", "Session did not return to title")
    check(root.get_node_or_null("Multiplayer") == null, "Old match survived menu return")
    check(get_multiplayer().multiplayer_peer is OfflineMultiplayerPeer, "Client transport survived return")
func run():
    var args = OS.get_cmdline_user_args()
    role = args[0]
    port = int(args[1])
    prefix = "res://.godot/unified-" + str(port) + "-"
    if role == "helper":
        var scene = load("res://scenes/multiplayer.tscn").instantiate()
        scene.set("ReadStartupArguments", false)
        root.add_child(scene)
        current_scene = scene
        var session = scene.get_node("Session")
        session.set("RequestedPlayerName", "Guest")
        session.call("Join", "127.0.0.1", port, 14)
        var roster = scene.get_node("Roster")
        await wait_for(func(): return roster.get("PlayerCount") == 2 and roster.get("BotCount") == 0, "Guest did not join host player")
        check(roster.get("MapName") == "Switchback", "Guest loaded wrong host map")
        marker("guest-ready")
        await wait_for(func(): return FileAccess.file_exists(prefix + "guest-leave"), "Missing guest leave command")
        session.call("Disconnect")
        marker("guest-left")
        print("UNIFIED_MENU_PASS helper")
        quit(0)
        return
    check(ProjectSettings.get_setting("application/run/main_scene") == "res://scenes/main_menu.tscn", "Normal launch bypasses menu")
    var menu = load("res://scenes/main_menu.tscn").instantiate()
    root.add_child(menu)
    current_scene = menu
    await process_frame
    await capture("title")
    await click_title("Solo")
    check(current_scene.name == "Bootstrap", "Solo failed to load practice")
    check(current_scene.get_node("PlayerTank/Weapon").get("IsFiringEnabled"), "Solo weapon disabled")
    var escape = InputEventKey.new()
    escape.keycode = KEY_ESCAPE
    escape.pressed = true
    Input.parse_input_event(escape)
    for i in range(3): await process_frame
    var leave_solo = current_scene.get_node("MapOverlay/ReturnMenu")
    check(leave_solo.visible, "Solo menu return not visible after Escape")
    var click = InputEventMouseButton.new()
    click.button_index = MOUSE_BUTTON_LEFT
    click.position = leave_solo.get_global_rect().get_center()
    click.global_position = click.position
    var motion = InputEventMouseMotion.new()
    motion.position = click.position
    motion.global_position = click.position
    root.push_input(motion, true)
    click.pressed = true
    root.push_input(click, true)
    await process_frame
    click.pressed = false
    root.push_input(click, true)
    for i in range(5): await process_frame
    check(current_scene.name == "MainMenu", "Solo did not return to title")
    await click_title("Host")
    var scene = current_scene
    var panel = scene.get_node("ConnectionPanel")
    check(panel.get_node("HostLanAccess").button_pressed, "Normal host does not default to LAN access")
    panel.get_node("ServerPort").value = port
    panel.get_node("HostMap").select(2)
    panel.get_node("PlayerName").text = "Host player"
    await capture("host-menu")
    panel.get_node("HostButton").emit_signal("pressed")
    var session = scene.get_node("Session")
    var roster = scene.get_node("Roster")
    await wait_for(func(): return session.get("State") == "Connected" and roster.get("BotCount") == 1, "Host did not autojoin with filler bot")
    check(scene.get("IsHosting") and roster.get("MapName") == "Switchback", "Host map or state incorrect")
    var server_roster = scene.get_node("HostedMatch/Server/Multiplayer/Roster")
    check(server_roster.get_world_3d() != roster.get_world_3d(), "Host server and client share physics world")
    var movement = roster.get_node("Movement")
    movement.set("SendLocalInput", false)
    var local_id = roster.get("LocalPeerId")
    var host_tank = roster.get_node("Player_" + str(local_id))
    var before = host_tank.global_position
    for i in range(35):
        movement.call("SendInput", 0.8, 0.0, false, 0.0, false)
        await physics_frame
    check(host_tank.global_position.distance_to(before) > 0.3, "Host player cannot drive")
    roster.get_node("Combat").call("SendFireRequest", 1)
    await wait_for(func(): return server_roster.get_node("Combat").get("TotalProjectilesCreated") > 0, "Host fire did not reach authority")
    var physical_shots = server_roster.get_children().filter(func(node): return node.is_in_group("radar_projectiles"))
    check(not physical_shots.is_empty(), "Server shell missing")
    for shot in physical_shots: check(shot.get_world_3d() == server_roster.get_world_3d(), "Server shell escaped authoritative world")
    await capture("host-play")
    marker("host-ready")
    await wait_for(func(): return FileAccess.file_exists(prefix + "guest-ready"), "Guest failed to connect")
    await wait_for(func(): return server_roster.get("PlayerCount") == 2 and server_roster.get("BotCount") == 0, "Guest did not replace filler")
    marker("guest-leave")
    await wait_for(func(): return FileAccess.file_exists(prefix + "guest-left") and server_roster.get("BotCount") == 1, "Bot did not refill after guest left")
    await return_menu()
    # Restart the same port/map path to catch stale custom API and server state.
    await click_title("Host")
    panel = current_scene.get_node("ConnectionPanel")
    panel.get_node("HostLanAccess").button_pressed = false
    panel.get_node("ServerPort").value = port
    panel.get_node("HostMap").select(1)
    var occupied = ENetMultiplayerPeer.new()
    occupied.set_bind_ip("127.0.0.1")
    check(occupied.create_server(port, 1) == OK, "Could not reserve retry port")
    panel.get_node("HostButton").emit_signal("pressed")
    for i in range(4): await process_frame
    check(not current_scene.get("IsHosting") and panel.visible, "Failed host left a hidden server or hid retry controls")
    check("Could not listen" in panel.get_node("HostHelp").text, "Failed host did not show feedback")
    occupied.close()
    print("UNIFIED_HOST_RETRY_PASS")
    panel.get_node("HostButton").emit_signal("pressed")
    await wait_for(func(): return current_scene.get_node("Session").get("State") == "Connected" and current_scene.get_node("Roster").get("BotCount") == 1, "Repeated host failed")
    check(current_scene.get_node("Roster").get("MapName") == "Causeway", "Repeated host retained old map")
    await return_menu()
    await click_title("Join")
    panel = current_scene.get_node("ConnectionPanel")
    check(not panel.get_node("HostButton").visible and panel.get_node("JoinButton").visible, "Join screen shows host controls")
    panel.get_node("ServerPort").value = port + 1
    panel.get_node("JoinButton").emit_signal("pressed")
    await wait_for(func(): return current_scene.get_node("Session").get("State") == "Failed", "Failed join did not recover", 8)
    check(panel.visible, "Failed join hid retry controls")
    await capture("failed-join")
    panel.get_node("ReturnMenu").emit_signal("pressed")
    for i in range(5): await process_frame
    check(current_scene.name == "MainMenu", "Failed join did not return to menu")
    var probe = ENetMultiplayerPeer.new()
    check(probe.create_server(port, 1) == OK, "Host port stayed occupied after return")
    probe.close()
    print("UNIFIED_MENU_PASS host")
    quit(0)
