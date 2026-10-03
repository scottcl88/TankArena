# Runs against a copied export with a unique QA application-name override.
extends SceneTree

func _initialize(): call_deferred("run")
func check(value, message: String):
    if not value:
        push_error(message)
        quit(1)
        assert(false, message)
func frames():
    for frame in range(6): await process_frame
func click_title(name: String):
    current_scene.get_node("CenterContainer/Menu/" + name).emit_signal("pressed")
    await frames()
func run():
    var args = OS.get_cmdline_user_args()
    check(args.size() == 2 and args[1].begins_with("TankArena-M9-QA-"), "Missing isolated QA identity")
    check(ProjectSettings.get_setting("application/config/name") == args[1]
        and OS.get_user_data_dir().replace("\\", "/").get_file() == args[1], "User-data isolation did not apply")
    check(not "--no-player-settings" in args and DisplayServer.get_name() != "headless", "Persistence needs real graphical preference loading")
    check(change_scene_to_file("res://scenes/main_menu.tscn") == OK, "Exported persistence title failed")
    await frames()
    var mode = args[0]
    if mode == "write":
        current_scene.get_node("CenterContainer/Menu/FirstRunGuide/Dismiss").emit_signal("pressed")
    elif mode == "read" or mode == "readonly":
        check(current_scene.get_node_or_null("CenterContainer/Menu/FirstRunGuide") == null, "Guide dismissal did not survive restart")
    await click_title("Settings")
    var fields = current_scene.get_node("SettingsPanel/Form/Fields")
    if mode == "write":
        fields.get_node("Volume").value = 35
        fields.get_node("Sensitivity").value = 175
        fields.get_node("Apply").emit_signal("pressed")
        check(fields.get_node("Status").text == "Settings saved." and FileAccess.file_exists("user://player_settings.json"), "Exported preference write failed")
    elif mode == "read":
        check(fields.get_node("Volume").value == 35 and fields.get_node("Sensitivity").value == 175,
            "Exported settings did not survive process/folder change")
        check(abs(AudioServer.get_bus_volume_linear(AudioServer.get_bus_index("Master")) - 0.35) < 0.001,
            "Persisted exported audio was not applied")
    elif mode == "broken" or mode == "readonly":
        var previous = FileAccess.get_file_as_string("user://player_settings.json")
        if mode == "broken":
            check(fields.get_node("Volume").value == 100 and fields.get_node("Sensitivity").value == 100, "Corrupt preferences did not fall back safely")
        fields.get_node("Volume").value = 60
        fields.get_node("Apply").emit_signal("pressed")
        check("could not be saved" in fields.get_node("Status").text, "Exported storage failure did not explain the problem")
        check(FileAccess.get_file_as_string("user://player_settings.json") == previous, "Exported failure replaced prior player data")
    else:
        check(false, "Unknown persistence fixture mode")
    fields.get_node("Back").emit_signal("pressed")
    if mode == "write" or mode == "read":
        await click_title("Join")
        var panel = current_scene.get_node("ConnectionPanel")
        if mode == "write":
            panel.get_node("JoinAddress").text = "127.0.0.1"
            panel.get_node("ServerPort").value = 31777
            panel.get_node("SavedServersRow/SaveServer").emit_signal("pressed")
            check(panel.get_node("SavedServerNotice").text == "Saved addresses updated.", "Exported saved-address write failed")
        else:
            var choices = panel.get_node("SavedServersRow/SavedServers")
            check(choices.item_count == 2, "Saved address did not survive update/restart")
            choices.select(1)
            choices.emit_signal("item_selected", 1)
            check(panel.get_node("JoinAddress").text == "127.0.0.1" and panel.get_node("ServerPort").value == 31777,
                "Persisted address no longer populates Join")
    print("PACKAGED_PREFERENCES_PASS ", mode)
    quit(0)
