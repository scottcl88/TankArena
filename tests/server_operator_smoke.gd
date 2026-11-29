extends "res://tests/network_maps_smoke.gd"

func run():
    var args = OS.get_cmdline_user_args()
    var role = args[0]
    var port = int(args[1])
    prefix = "res://.godot/operator-" + str(port) + "-"
    var scene = load("res://scenes/multiplayer.tscn").instantiate()
    scene.set("ReadStartupArguments", false)
    root.add_child(scene)
    current_scene = scene
    session = scene.get_node("Session")
    roster = scene.get_node("Roster")
    roster.get_node("Movement").set("SendLocalInput", false)
    session.set("RequestedPlayerName", "Operator test " + role)
    if role == "b": await wait_stage("a-ready")
    check(session.call("Join", "127.0.0.1", port, 14), "Join failed")
    await wait_state("Connected")
    if role == "a":
        await wait_humans(1, 1)
        write_stage("a-ready", str(scene.multiplayer.get_unique_id()))
        await wait_humans(2, 0)
        verify_map(1)
        check(not session.call("KickClient", scene.multiplayer.get_unique_id()), "Client obtained local operator authority")
        write_stage("a-two")
        await wait_stage("b-removed")
        await wait_humans(1, 1)
        check(session.get("State") == "Connected", "Removing other peer disconnected remaining client")
        write_stage("refilled")
        await wait_stage("b-returned")
        await wait_humans(2, 0)
        write_stage("a-returned")
        await wait_stage("remove-a")
        await wait_state("Failed")
        for i in range(4): await physics_frame
        check(roster.get("PlayerCount") == 0 and roster.get("MapId") == 0, "Removed client kept world state")
        if DisplayServer.get_name() != "headless":
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("res://.godot/operator-disconnect.png")
        write_stage("a-removed")
    else:
        await wait_humans(2, 0)
        verify_map(1)
        write_stage("b-ready", str(scene.multiplayer.get_unique_id()))
        await wait_state("Failed")
        for i in range(4): await physics_frame
        check(roster.get("PlayerCount") == 0 and roster.get("MapId") == 0, "Removed client kept world state")
        write_stage("b-removed")
        await wait_stage("refilled")
        check(session.call("Join", "127.0.0.1", port, 14), "Rejoin after removal failed")
        await wait_state("Connected")
        await wait_humans(2, 0)
        verify_map(1)
        write_stage("b-returned", str(scene.multiplayer.get_unique_id()))
        await wait_stage("remove-b-final")
        await wait_state("Failed")
        for i in range(4): await physics_frame
        check(roster.get("PlayerCount") == 0, "Final client removal cleanup failed")
        write_stage("b-final-removed")
    print("SERVER_OPERATOR_PASS " + role)
    quit(0)
