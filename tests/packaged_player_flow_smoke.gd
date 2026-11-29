# External developer fixture. Runs shipped resources through the exported executable.
extends SceneTree

var run_folder: String

func _initialize():
    call_deferred("run")

func check(value, message: String):
    if not value:
        push_error(message)
        quit(1)
        assert(false, message)

func frames(count: int = 4):
    for frame in range(count): await process_frame

func capture(name: String):
    await RenderingServer.frame_post_draw
    check(root.get_texture().get_image().save_png(run_folder.path_join(name + ".png")) == OK,
        "Could not capture exported UI")

func wait_for(predicate: Callable, message: String, seconds: float = 10.0):
    var deadline = Time.get_ticks_msec() + int(seconds * 1000)
    while not predicate.call() and Time.get_ticks_msec() < deadline: await process_frame
    check(predicate.call(), message)

func marker(name: String):
    var file = FileAccess.open(run_folder.path_join(name), FileAccess.WRITE)
    check(file != null, "Could not write package probe marker")
    file.store_string("ready")
    file.close()

func click_button(button: Button):
    check(button.is_visible_in_tree() and not button.disabled, "Packaged button is unavailable: " + str(button.name))
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    var center = button.get_global_rect().get_center()
    var motion = InputEventMouseMotion.new()
    motion.position = center
    motion.global_position = center
    root.push_input(motion, true)
    var click = InputEventMouseButton.new()
    click.button_index = MOUSE_BUTTON_LEFT
    click.position = center
    click.global_position = center
    click.pressed = true
    root.push_input(click, true)
    await process_frame
    click.pressed = false
    root.push_input(click, true)
    await frames()

func title_click(name: String):
    await click_button(current_scene.get_node("CenterContainer/Menu/" + name))

func release_mouse():
    var escape = InputEventKey.new()
    escape.keycode = KEY_ESCAPE
    escape.pressed = true
    Input.parse_input_event(escape)
    escape = InputEventKey.new()
    escape.keycode = KEY_ESCAPE
    escape.pressed = false
    Input.parse_input_event(escape)
    await frames()

func check_menu():
    check(current_scene.name == "MainMenu", "Package did not return to title")
    check(get_multiplayer().multiplayer_peer is OfflineMultiplayerPeer, "Packaged client transport survived menu return")
    check(not root.get_node("PlayerSettings").get("IsBlockingGameplayInput"), "Package retained a settings input block")

func helper(port: int):
    check(DisplayServer.get_name() == "headless", "Package helper must be headless")
    var scene = load("res://scenes/multiplayer.tscn").instantiate()
    scene.set("ReadStartupArguments", false)
    scene.set("BuildInterface", false)
    root.add_child(scene)
    current_scene = scene
    var session = scene.get_node("Session")
    check(session.call("StartMappedServer", port, "127.0.0.1", 14, 2), "Packaged helper could not listen")
    marker("helper-ready")
    await wait_for(func(): return FileAccess.file_exists(run_folder.path_join("player-done")), "Package player did not finish", 70.0)
    session.call("Disconnect")
    print("PACKAGED_HELPER_PASS")
    quit(0)

func run():
    var args = Array(OS.get_cmdline_user_args())
    check("--no-player-settings" in args, "Package probe must preserve real preferences")
    args.erase("--no-player-settings")
    check(args.size() >= 3, "Missing package fixture arguments")
    run_folder = args[-1]
    if args[0] == "helper":
        await helper(int(args[1]))
        return
    check(args[0] == "player" and args.size() == 4, "Unexpected package player arguments")
    check(DisplayServer.get_name() != "headless", "Player flow requires graphics")
    check(not Engine.is_embedded_in_editor(), "Player flow must use the exported window")
    # Running from the package folder must not accidentally fall back to source files.
    check(ProjectSettings.get_setting("application/config/name").begins_with("TankArena-M9-QA-"), "Player flow needs the isolated QA pack")
    check(not ResourceLoader.exists("res://global.json"), "Developer configuration leaked into package")
    var host_port = int(args[1])
    var join_port = int(args[2])
    var main_scene = ProjectSettings.get_setting("application/run/main_scene", "")
    check(main_scene == "res://scenes/main_menu.tscn" and change_scene_to_file(main_scene) == OK, "Packaged title failed")
    await frames(20)
    await capture("title")
    await click_button(current_scene.get_node("CenterContainer/Menu/FirstRunGuide/Dismiss"))
    await title_click("Settings")
    var settings = current_scene.get_node("SettingsPanel")
    var fields = settings.get_node("Form/Fields")
    fields.get_node("Volume").value = 50
    fields.get_node("Sensitivity").value = 150
    await click_button(fields.get_node("Apply"))
    check(fields.get_node("Status").text == "Settings saved.", "Packaged settings did not apply")
    check(abs(AudioServer.get_bus_volume_linear(AudioServer.get_bus_index("Master")) - 0.5) < 0.001, "Packaged audio preference failed")
    await capture("settings")
    await click_button(fields.get_node("Back"))
    await title_click("Solo")
    check(current_scene.name == "Bootstrap", "Packaged solo scene failed")
    check(current_scene.get_node("PlayerTank/Weapon").get("IsFiringEnabled"), "Packaged solo controls are disabled")
    await capture("solo")
    await release_mouse()
    await click_button(current_scene.get_node("MapOverlay/Settings"))
    settings = current_scene.get_node("SettingsOverlay/SettingsPanel")
    check(settings.visible and root.get_node("PlayerSettings").get("IsBlockingGameplayInput"), "Packaged solo settings did not block input")
    await click_button(settings.get_node("Form/Fields/Back"))
    await click_button(current_scene.get_node("MapOverlay/ReturnMenu"))
    check_menu()
    await title_click("Host")
    var panel = current_scene.get_node("ConnectionPanel")
    panel.get_node("HostLanAccess").button_pressed = false
    panel.get_node("ServerPort").value = host_port
    panel.get_node("HostMap").select(1)
    await click_button(panel.get_node("HostButton"))
    var scene = current_scene
    var session = scene.get_node("Session")
    var roster = scene.get_node("Roster")
    await wait_for(func(): return session.get("State") == "Connected" and roster.get("BotCount") == 1, "Packaged host did not autojoin with a bot")
    check(scene.get("IsHosting") and roster.get("MapName") == "Causeway", "Packaged host map/lifetime failed")
    check(roster.get_node("Movement").get("UsesLocalAuthority"), "Packaged host lost per-tick input binding")
    await release_mouse()
    check(not scene.get_node("ArenaPanel/InviteAddress").visible
        and scene.get_node("ArenaPanel/InviteAddress").item_count == 0, "Packaged loopback host advertised another interface")
    await click_button(scene.get_node("ArenaPanel/Settings"))
    settings = scene.get_node("SettingsOverlay/SettingsPanel")
    check(settings.visible and session.get("State") == "Connected" and not paused, "Packaged settings interrupted hosting")
    check(settings.get_node("Form/Fields/Sensitivity").value == 150, "Packaged scene transition lost preferences")
    await capture("host-settings")
    await click_button(settings.get_node("Form/Fields/Back"))
    await click_button(scene.get_node("ArenaPanel/ReturnMenu"))
    check_menu()
    # Port reuse proves the exported authority stopped with its menu return.
    var reservation = ENetMultiplayerPeer.new()
    reservation.set_bind_ip("127.0.0.1")
    check(reservation.create_server(host_port, 1) == OK, "Packaged host port remained occupied")
    reservation.close()
    await title_click("Join")
    panel = current_scene.get_node("ConnectionPanel")
    # Empty input exercises game-owned feedback without a DNS lookup or network target.
    panel.get_node("JoinAddress").text = ""
    await click_button(panel.get_node("JoinButton"))
    await wait_for(func(): return current_scene.get_node("Session").get("State") == "Failed", "Packaged empty-address join did not recover")
    await frames()
    check(panel.visible and panel.get_node("JoinButton").text == "Try again", "Package hid join retry")
    panel.get_node("JoinAddress").text = "127.0.0.1"
    panel.get_node("ServerPort").value = join_port
    await click_button(panel.get_node("JoinButton"))
    session = current_scene.get_node("Session")
    roster = current_scene.get_node("Roster")
    await wait_for(func(): return session.get("State") == "Connected" and roster.get("PlayerCount") == 2, "Package did not join another exported process")
    check(not current_scene.get("IsHosting") and roster.get("MapName") == "Switchback", "Packaged guest retained old host state/map")
    check(not roster.get_node("Movement").get("UsesLocalAuthority"), "Packaged guest retained host movement binding")
    await release_mouse()
    await click_button(current_scene.get_node("ArenaPanel/ReturnMenu"))
    check_menu()
    marker("player-done")
    print("PACKAGED_PLAYER_FLOW_PASS")
    await title_click("Quit")
