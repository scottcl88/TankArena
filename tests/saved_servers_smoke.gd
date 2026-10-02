extends "res://tests/network_maps_smoke.gd"

func run():
    var args = OS.get_cmdline_user_args()
    var role = args[0]
    var port = int(args[1])
    var path = args[2]
    var scene = load("res://scenes/multiplayer.tscn").instantiate()
    scene.set("ReadStartupArguments", false)
    scene.set("SavedServersPath", path)
    root.add_child(scene)
    current_scene = scene
    session = scene.get_node("Session")
    roster = scene.get_node("Roster")
    roster.get_node("Movement").set("SendLocalInput", false)
    for i in range(3): await process_frame
    var panel = scene.get_node("ConnectionPanel")
    var choices = panel.get_node("SavedServersRow/SavedServers")
    var save = panel.get_node("SavedServersRow/SaveServer")
    var remove = panel.get_node("SavedServersRow/RemoveServer")
    var address = panel.get_node("JoinAddress")
    var port_input = panel.get_node("ServerPort")
    if role == "save":
        check(choices.item_count == 1, "Missing file did not start empty")
        address.text = " LOCALHOST. "
        port_input.value = port
        save.emit_signal("pressed")
        check(choices.item_count == 2, "First address not saved")
        address.text = "localhost"
        save.emit_signal("pressed")
        check(choices.item_count == 2, "Duplicate saved")
        address.text = "127.0.0.1"
        save.emit_signal("pressed")
        address.text = "localhost"
        port_input.value = port + 1
        save.emit_signal("pressed")
        check(choices.item_count == 4 and session.get("State") == "Idle", "Saving contacted a server or lost port distinction")
        choices.select(1)
        choices.emit_signal("item_selected", 1)
        check(address.text == "localhost" and port_input.value == port, "Saved address not applied")
        remove.emit_signal("pressed")
        check(choices.item_count == 3 and remove.disabled, "Removal failed")
        save.emit_signal("pressed")
        check(choices.item_count == 4, "Removed address could not be restored")
        address.text = "a".repeat(63) + "." + "b".repeat(63) + "." + "c".repeat(63) + "." + "d".repeat(61)
        save.emit_signal("pressed")
        choices.select(4)
        choices.emit_signal("item_selected", 4)
        await process_frame
        check(panel.get_global_rect().end.x < root.get_visible_rect().end.x, "Long address expanded menu beyond viewport")
        remove.emit_signal("pressed")
        address.text = "https://bad.example"
        save.emit_signal("pressed")
        check(choices.item_count == 4 and "IPv4" in panel.get_node("SavedServerNotice").text, "Invalid address changed bookmarks")
        address.text = "127.0.0.1"
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/saved-servers-menu.png")
        # Every button/status remains within the fixed render viewport.
        for node in panel.get_children():
            if node is Control: check(node.get_global_rect().end.y < root.get_visible_rect().end.y, "Saved-server menu clipped")
    elif role == "join":
        check(choices.item_count == 4, "Bookmarks did not persist across processes")
        choices.select(1)
        choices.emit_signal("item_selected", 1)
        check(address.text == "127.0.0.1" and port_input.value == port and session.get("State") == "Idle", "Selection did not fill endpoint or auto-joined")
        panel.get_node("JoinButton").emit_signal("pressed")
        await wait_state("Connected")
        await wait_humans(1, 1)
        verify_map(1)
        session.call("Disconnect")
        for i in range(4): await process_frame
        check(choices.item_count == 4 and panel.visible, "Leaving discarded bookmarks")
    else:
        check(save.disabled and choices.item_count == 1, "Corrupt file enabled overwriting")
        check("file was kept" in panel.get_node("SavedServerNotice").text, "Corrupt-file feedback missing")
        check(FileAccess.get_file_as_string(path) == "broken", "Corrupt file overwritten")
        address.text = "127.0.0.1"
        port_input.value = port
        panel.get_node("JoinButton").emit_signal("pressed")
        await wait_state("Connected")
        await wait_humans(1, 1)
        verify_map(1)
        check(FileAccess.get_file_as_string(path) == "broken", "Joining rewrote corrupt bookmarks")
        session.call("Disconnect")
    print("SAVED_SERVERS_PASS " + role)
    quit(0)
