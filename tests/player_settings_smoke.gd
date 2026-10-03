extends SceneTree

func _initialize():
    call_deferred("run")

func check(value, message):
    if not value:
        push_error(message)
        quit(1)
        assert(false, message)

func frames(count = 4):
    for frame in range(count): await process_frame

func press_title(name):
    current_scene.get_node("CenterContainer/Menu/" + name).emit_signal("pressed")
    await frames()

func run():
    check("--no-player-settings" in OS.get_cmdline_user_args(), "Probe must not modify real player settings")
    check(DisplayServer.get_name() != "headless", "Settings UI probe requires graphical Godot")
    check(change_scene_to_file("res://scenes/main_menu.tscn") == OK, "Title failed")
    await frames()
    var guide = current_scene.get_node("CenterContainer/Menu/FirstRunGuide")
    guide.get_node("Dismiss").emit_signal("pressed")
    check(not guide.visible, "First-run guide did not dismiss")
    await press_title("Settings")
    var settings = current_scene.get_node("SettingsPanel")
    var fields = settings.get_node("Form/Fields")
    fields.get_node("Volume").value = 50
    fields.get_node("Sensitivity").value = 150
    fields.get_node("Apply").emit_signal("pressed")
    check(fields.get_node("Status").text == "Settings saved.", "Preferences did not apply")
    var master = AudioServer.get_bus_index("Master")
    check(abs(AudioServer.get_bus_volume_linear(master) - 0.5) < 0.001, "Master volume did not apply")
    fields.get_node("Back").emit_signal("pressed")
    await press_title("Solo")
    await frames(10)
    var tank = current_scene.get_node("PlayerTank")
    var heading = tank.rotation.y
    var mouse = InputEventMouseMotion.new()
    mouse.screen_relative = Vector2(16, 0)
    mouse.relative = mouse.screen_relative
    Input.parse_input_event(mouse)
    for frame in range(3): await physics_frame
    check(abs(abs(wrapf(tank.rotation.y - heading, -PI, PI)) - deg_to_rad(2.88)) < 0.01,
        "Solo input did not use the saved 1.5x mouse sensitivity")
    var escape = InputEventKey.new()
    escape.keycode = KEY_ESCAPE
    escape.pressed = true
    Input.parse_input_event(escape)
    await frames()
    current_scene.get_node("MapOverlay/Settings").emit_signal("pressed")
    await frames()
    var match_settings = current_scene.get_node("SettingsOverlay/SettingsPanel")
    check(match_settings.visible and root.get_node("PlayerSettings").get("IsBlockingGameplayInput"), "Solo settings did not block controls")
    var position = tank.global_position
    heading = tank.rotation.y
    var shot_count = tank.get_node("Weapon").get("ActiveProjectileCount")
    for action in ["tank_move_forward", "tank_turn_right", "tank_jump", "tank_fire"]: Input.action_press(action)
    Input.parse_input_event(mouse)
    for frame in range(20): await physics_frame
    check(Vector2(tank.global_position.x, tank.global_position.z).distance_to(Vector2(position.x, position.z)) < 0.01
        and abs(wrapf(tank.rotation.y - heading, -PI, PI)) < 0.001
        and tank.get_node("Weapon").get("ActiveProjectileCount") == shot_count, "Solo controls leaked through settings")
    match_settings.get_node("Form/Fields/Apply").emit_signal("pressed")
    Input.parse_input_event(escape)
    await frames()
    check(not match_settings.visible and not root.get_node("PlayerSettings").get("IsBlockingGameplayInput"), "Escape did not close solo settings")
    check(Input.mouse_mode == Input.MOUSE_MODE_VISIBLE, "Closing settings recaptured the mouse")
    for frame in range(5): await physics_frame
    check(abs(wrapf(tank.rotation.y - heading, -PI, PI)) < 0.001, "Held controls resumed before capture")
    for action in ["tank_move_forward", "tank_turn_right", "tank_jump", "tank_fire"]: Input.action_release(action)
    # Teardown while open must not leave subsequent scenes blocked.
    current_scene.get_node("MapOverlay/Settings").emit_signal("pressed")
    current_scene.get_node("MapOverlay/ReturnMenu").emit_signal("pressed")
    await frames()
    check(not root.get_node("PlayerSettings").get("IsBlockingGameplayInput"), "Scene teardown retained an input block")
    check(current_scene.get_node_or_null("CenterContainer/Menu/FirstRunGuide") == null, "Dismissed guide returned")
    await press_title("Settings")
    settings = current_scene.get_node("SettingsPanel")
    fields = settings.get_node("Form/Fields")
    check(fields.get_node("Volume").value == 50 and fields.get_node("Sensitivity").value == 150, "Scene return lost settings")
    fields.get_node("Defaults").emit_signal("pressed")
    fields.get_node("Back").emit_signal("pressed")
    await press_title("Settings")
    check(fields.get_node("Volume").value == 50 and fields.get_node("Sensitivity").value == 150, "Cancelled defaults were applied")
    check(not Engine.is_embedded_in_editor(), "Display probe requires a native game window")
    var prior_size = DisplayServer.window_get_size()
    fields.get_node("Volume").value = 25
    fields.get_node("Fullscreen").button_pressed = true
    fields.get_node("Apply").emit_signal("pressed")
    await frames()
    check(settings.get_node("DisplayConfirmation").visible, "Display preview missing")
    check(abs(AudioServer.get_bus_volume_linear(master) - 0.5) < 0.001, "Unconfirmed preview applied audio")
    var deadline = Time.get_ticks_msec() + 17000
    while settings.get_node("DisplayConfirmation").visible and Time.get_ticks_msec() < deadline:
        await process_frame
    check(not settings.get_node("DisplayConfirmation").visible and "timed out" in fields.get_node("Status").text,
        "Display timeout did not revert")
    check(DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_WINDOWED
        and not DisplayServer.window_get_flag(DisplayServer.WINDOW_FLAG_BORDERLESS)
        and DisplayServer.window_get_size() == prior_size, "Window geometry did not recover")
    check(fields.get_node("Volume").value == 50, "Rejected preview changed saved values")
    fields.get_node("Fullscreen").button_pressed = true
    fields.get_node("Volume").value = 25
    fields.get_node("Apply").emit_signal("pressed")
    await frames()
    settings.get_node("DisplayConfirmation/Fields/Keep").emit_signal("pressed")
    check(abs(AudioServer.get_bus_volume_linear(master) - 0.25) < 0.001, "Confirmed settings did not apply")
    var recovery = InputEventKey.new()
    recovery.keycode = KEY_F11
    recovery.pressed = true
    Input.parse_input_event(recovery)
    await frames()
    check(DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_WINDOWED
        and not fields.get_node("Fullscreen").button_pressed, "F11 failed to recover windowed mode")
    fields.get_node("Volume").value = 0
    fields.get_node("Apply").emit_signal("pressed")
    check(AudioServer.is_bus_mute(master), "Zero volume did not mute")
    fields.get_node("Defaults").emit_signal("pressed")
    fields.get_node("Apply").emit_signal("pressed")
    check(not AudioServer.is_bus_mute(master) and abs(AudioServer.get_bus_volume_linear(master) - 1.0) < 0.001,
        "Defaults did not restore sound")
    print("PLAYER_SETTINGS_PASS")
    quit(0)
