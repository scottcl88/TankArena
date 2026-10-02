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
    check(roster.get_world_3d().space != server.get_world_3d().space, "Host physics spaces overlap")
    for tank in server.get_children():
        if tank.has_node("BotController"): tank.get_node("BotController").set_physics_process(false)
    movement.set("SendLocalInput", false)
    var peak = 0.0
    for i in range(300):
        movement.call("SendInput", 0.6, 0.2, i == 150, 0.3, false)
        await physics_frame
        peak = max(peak, server_tank.position.y)
        if i > 60: check(movement.get("LastAcknowledgedSequence") >= i - 12, "Local input stalled despite loopback transport")
    check(movement.get("HardCorrections") == 0 and movement.get("LargestCorrectionDistance") < 0.8, "Host driving/jump causes excessive corrections")
    check(peak > 1.4, "Host jump was lost")
    var peer = scene.multiplayer.multiplayer_peer.get_peer(1)
    check(peer.get_statistic(8) == 32, "Server still advertises a restrictive bandwidth limit")
    print("HOST_STABILITY_METRICS largest=", movement.get("LargestCorrectionDistance"), " hard=", movement.get("HardCorrections"), " peak=", peak)
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    for size in [Vector2i(960,540), Vector2i(1600,900)]:
        root.size = size
        await settle()
        check(root.size == size, "Hosted match window resize failed")
    scene.get_node("ArenaPanel/ReturnMenu").emit_signal("pressed")
    await settle()
    check(current_scene.name == "MainMenu", "Host did not return to title")
    print("HOST_STABILITY_PASS")
    quit(0)
