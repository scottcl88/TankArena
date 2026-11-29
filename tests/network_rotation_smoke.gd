extends "res://tests/network_maps_smoke.gd"

var match_node: Node
var movement: Node
var combat: Node

func wait_round(number: int, id: int):
    var deadline = Time.get_ticks_msec() + 16000
    while (match_node.get("RoundNumber") < number or match_node.get("State") != "Playing" or roster.get("MapId") != id) and Time.get_ticks_msec() < deadline:
        await physics_frame
    check(match_node.get("RoundNumber") == number and roster.get("MapId") == id, "Rotation order/round differs")
    for i in range(6): await physics_frame
    verify_map(id)
    check(roster.get("MapRevision") == number - 1, "Map revision lost")
    check(combat.get("ProjectileCount") == 0, "Old shells survived transition")
    check(movement.get("PendingPredictionCount") == 0 and movement.get("PredictionOverflowCount") == 0, "Old prediction survived transition")

func wait_finished():
    var deadline = Time.get_ticks_msec() + 12000
    while match_node.get("State") != "Finished" and Time.get_ticks_msec() < deadline: await physics_frame
    check(match_node.get("State") == "Finished", "Round did not finish")

func run():
    var args = OS.get_cmdline_user_args()
    var server = args[0] == "--server-config"
    var settings = JSON.parse_string(FileAccess.get_file_as_string(args[1])) if server else {}
    var port = int(settings.port) if server else int(args[1])
    var join_port = int(args[2]) if not server and args.size() > 2 else port
    var role = "server" if server else args[0]
    prefix = "res://.godot/rotation-" + str(port) + "-"
    var scene = load("res://scenes/multiplayer.tscn").instantiate()
    scene.set("ReadStartupArguments", server)
    root.add_child(scene)
    current_scene = scene
    session = scene.get_node("Session")
    roster = scene.get_node("Roster")
    movement = roster.get_node("Movement")
    combat = roster.get_node("Combat")
    match_node = roster.get_node("Match")
    movement.set("SendLocalInput", false)
    for i in range(3): await physics_frame
    if server:
        check(session.get("State") == "Listening", "Configured server failed")
        verify_map(0)
        verify_spawns()
        write_stage("listening")
        await wait_round(1, 0)
        await wait_humans(1, 1)
        # Disable pilot intents only in this fixture, so transition spawn positions are measurable.
        for tank in roster.get_children():
            if tank is CharacterBody3D and tank.has_node("BotController"):
                tank.get_node("BotController").set_physics_process(false)
        write_stage("one", roster.get("RosterKey"))
        while match_node.get("TimeRemaining") > 0.2: await physics_frame
        var shooter = roster.get_node("Player_" + roster.get("RosterKey").split(":")[0])
        check(shooter.get_node("Weapon").call("TryFire"), "Could not create end-of-round shell")
        check(combat.get("ProjectileCount") > 0, "Shell missing before boundary")
        await wait_finished()
        check(combat.get("ProjectileCount") == 0, "Round finish did not clear live shell")
        check(match_node.get("NextMapId") == 1 and "Causeway" in match_node.get("MatchText"), "Next map not announced")
        await wait_round(2, 1)
        await wait_stage("a-two")
        await wait_humans(2, 0)
        verify_tanks(true)
        write_stage("two", roster.get("RosterKey"))
        var bad_inputs = movement.get("RejectedInputMessages")
        var bad_fire = combat.get("RejectedFireRequests")
        var bad_maps = roster.get("RejectedMapMessages")
        write_stage("inject")
        await wait_stage("injected")
        var reject_deadline = Time.get_ticks_msec() + 4000
        while (movement.get("RejectedInputMessages") <= bad_inputs or combat.get("RejectedFireRequests") <= bad_fire or roster.get("RejectedMapMessages") <= bad_maps) and Time.get_ticks_msec() < reject_deadline:
            await physics_frame
        check(movement.get("RejectedInputMessages") > bad_inputs and combat.get("RejectedFireRequests") > bad_fire and roster.get("RejectedMapMessages") > bad_maps, "Stale/forged client messages accepted")
        check(combat.get("ProjectileCount") == 0, "Stale fire produced a shell")
        for peer in scene.multiplayer.get_peers():
            movement.rpc_id(peer, "ReceiveState", 0, 2147483646, PackedInt32Array(), PackedVector3Array(), PackedFloat32Array(), PackedVector3Array(), PackedFloat32Array(), PackedInt32Array(), PackedInt32Array(), PackedInt32Array())
        write_stage("stale-sent")
        await wait_round(3, 2)
        await wait_stage("b-left")
        await wait_humans(1, 1)
        for tank in roster.get_children():
            if tank is CharacterBody3D and tank.has_node("BotController"):
                tank.get_node("BotController").set_physics_process(false)
        write_stage("refilled")
        await wait_humans(2, 0)
        write_stage("rejoined", roster.get("RosterKey"))
        await wait_round(4, 0)
        await wait_stage("a-wrap")
        await wait_stage("b-wrap")
        write_stage("done")
        await wait_stage("a-left")
        await wait_stage("b-final-left")
        await wait_count(0)
        session.call("Disconnect")
        check(roster.get("MapRevision") == 0 and match_node.get("RoundNumber") == 0, "Rotation reset failed")
    elif role == "a":
        check(session.call("Join", "127.0.0.1", join_port, 14), "First join failed")
        await wait_state("Connected")
        await wait_key(await wait_stage("one"))
        await wait_round(1, 0)
        var first_key = roster.get("RosterKey")
        await wait_finished()
        check(match_node.get("NextMapId") == 1, "Client next map differs")
        await wait_round(2, 1)
        check(roster.get("RosterKey") == first_key, "Rotation changed slot identities")
        write_stage("a-two")
        await wait_key(await wait_stage("two"))
        await wait_stage("inject")
        movement.rpc_id(1, "SubmitIntent", 0, 1, 1.0, 0.0, false, 0.0, false)
        combat.rpc_id(1, "RequestFire", 0, 1)
        roster.rpc_id(1, "ReceiveMap", 200, 2)
        var rejected = roster.get("RejectedMapMessages")
        roster.call("ReceiveMap", 200, 2)
        check(roster.get("RejectedMapMessages") == rejected + 1 and roster.get("MapId") == 1, "Local forged map accepted")
        write_stage("injected")
        await wait_stage("stale-sent")
        for i in range(18): await physics_frame
        check(movement.get("LastStateTick") < 2147483646, "Old-map movement applied")
        await wait_round(3, 2)
        await wait_key(await wait_stage("rejoined"))
        await wait_round(4, 0)
        if DisplayServer.get_name() != "headless":
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("res://.godot/network-rotation.png")
        write_stage("a-wrap")
        await wait_stage("done")
        session.call("Disconnect")
        check(roster.get("MapId") == 0 and roster.get("MapRevision") == 0, "Client map reset failed")
        write_stage("a-left")
    else:
        await wait_stage("a-two")
        check(session.call("Join", "127.0.0.1", join_port, 14), "Late join failed")
        await wait_state("Connected")
        check(roster.get("MapId") == 1, "Late hello sent original map")
        await wait_key(await wait_stage("two"))
        await wait_round(2, 1)
        await wait_round(3, 2)
        session.call("Disconnect")
        write_stage("b-left")
        await wait_stage("refilled")
        check(session.call("Join", "127.0.0.1", join_port, 14), "Rejoin failed")
        await wait_state("Connected")
        check(roster.get("MapId") == 2, "Rejoin hello sent original map")
        await wait_key(await wait_stage("rejoined"))
        await wait_round(3, 2)
        await wait_round(4, 0)
        write_stage("b-wrap")
        await wait_stage("done")
        session.call("Disconnect")
        write_stage("b-final-left")
    print("NETWORK_ROTATION_PASS " + role)
    quit(0)
