extends "res://tests/player_roster_smoke.gd"

var movement: Node
var combat: Node
var phase: Node
var scores: Node

func active_shots(peer: int) -> int:
    return roster.get_node("Player_" + str(peer) + "/Weapon").get("ActiveProjectileCount")

func send_bad_snapshots(peer: int):
    var p = PackedInt32Array([peer])
    var z = PackedInt32Array([0])
    var e = PackedInt32Array()
    var v = PackedVector3Array([Vector3.ZERO])
    var huge = PackedVector3Array([Vector3(1e30, 0, 0)])
    var f = PackedFloat32Array([0.0])
    var empty_v = PackedVector3Array()
    # Huge finite values and mismatched lengths must not poison later revisions.
    movement.rpc_id(peer, "ReceiveState", 0, 2000000000, p, huge, f, v, f, z, z, z)
    movement.rpc_id(peer, "ReceiveState", 0, 2000000000, p, v, f, huge, f, z, z, z)
    movement.rpc_id(peer, "ReceiveState", 0, 2000000000, p, v, f, v, f, z, e, z)
    combat.rpc_id(peer, "ReceiveCombat", 2000000000, p, z, z, f, huge, f, PackedInt32Array([4]), e, e, empty_v, empty_v)
    combat.rpc_id(peer, "ReceiveCombat", 2000000000, p, z, z, f, v, f, PackedInt32Array([4]), PackedInt32Array([1]), p, huge, v)
    combat.rpc_id(peer, "ReceiveCombat", 2000000000, p, z, z, f, v, f, PackedInt32Array([4]), PackedInt32Array([1]), p, v, huge)
    scores.rpc_id(peer, "ReceiveScores", 2000000000, p, z, z, PackedStringArray(["bad\nname"]))
    roster.rpc_id(peer, "ReceiveRoster", PackedInt32Array([peer, peer]), PackedInt32Array([0, 1]))
    phase.rpc_id(peer, "ReceivePhase", 2000000000, NAN)

func run():
    var args = OS.get_cmdline_user_args()
    var role = args[0]
    var port = int(args[1])
    prefix = args[2] + "/stage-"
    var scene = load("res://scenes/multiplayer.tscn").instantiate()
    scene.set("ReadStartupArguments", false)
    scene.get_node("Roster").set("EnableBots", false)
    root.add_child(scene)
    current_scene = scene
    session = scene.get_node("Session")
    roster = scene.get_node("Roster")
    movement = roster.get_node("Movement")
    combat = roster.get_node("Combat")
    phase = roster.get_node("PhasePanel")
    scores = roster.get_node("Scoreboard")
    movement.set("SendLocalInput", false)
    roster.get_node("Match").set("RoundSeconds", 600.0)
    if role == "server":
        check(session.call("StartServer", port, "127.0.0.1", 14), "Security server failed")
        write_stage("listening")
        await wait_count(2)
        var attacker = int(await wait_stage("a-ready"))
        var observer = int(await wait_stage("b-ready"))
        await create_timer(0.2).timeout
        check(roster.get_node("Match").get("State") == "Playing", "Security match not active")
        for id in [attacker, observer]:
            roster.get_node("Player_" + str(id) + "/Muzzle").position.y = 6
        write_stage("go")
        await wait_stage("a-sent")
        await wait_stage("b-fired")
        var deadline = Time.get_ticks_msec() + 5000
        while (combat.get("RejectedFireRequests") < 128 or roster.get("RejectedRosterMessages") < 128 or phase.get("RejectedSnapshots") < 128 or active_shots(observer) != 1) and Time.get_ticks_msec() < deadline:
            await physics_frame
        check(combat.get("RejectedFireRequests") >= 128, "Fire burst was not rate limited")
        print("SECURITY_BURST_DIAGNOSTIC fire_rejected=" + str(combat.get("RejectedFireRequests")) + " roster_rejected=" + str(roster.get("RejectedRosterMessages")) + " phase_rejected=" + str(phase.get("RejectedSnapshots")) + " observer_shots=" + str(active_shots(observer)))
        check(roster.get("RejectedRosterMessages") == 128 and phase.get("RejectedSnapshots") == 128, "Forged states changed server or were not processed")
        check(active_shots(observer) == 1, "Other peer could not fire during burst")
        check(combat.get("FireRequestPeerCount") == 2 and roster.get("PlayerCount") == 2, "Burst exceeded per-peer storage bound")
        check(combat.get("ProjectileCount") <= 5, "Fire burst exceeded weapon cap")
        write_stage("burst-ok")
        await create_timer(3.4).timeout
        write_stage("recover")
        await wait_stage("a-recovered")
        deadline = Time.get_ticks_msec() + 2000
        while active_shots(attacker) != 1 and Time.get_ticks_msec() < deadline: await physics_frame
        check(active_shots(attacker) == 1, "Fresh click did not recover after flood")
        send_bad_snapshots(observer)
        write_stage("bad-sent")
        await wait_stage("b-rejected")
        write_stage("leave-a")
        await wait_stage("a-left")
        await wait_count(1)
        await physics_frame
        check(combat.get("FireRequestPeerCount") == 1, "Disconnect retained fire request gate")
        write_stage("rejoin")
        var rejoined = int(await wait_stage("a-rejoined"))
        await wait_count(2)
        roster.get_node("Player_" + str(rejoined) + "/Muzzle").position.y = 6
        write_stage("fresh-fire")
        await wait_stage("a-fresh-fired")
        deadline = Time.get_ticks_msec() + 2000
        while active_shots(rejoined) != 1 and Time.get_ticks_msec() < deadline: await physics_frame
        check(active_shots(rejoined) == 1, "Reconnect inherited old sequence/budget")
        write_stage("done")
        await wait_stage("a-done")
        await wait_stage("b-done")
        await wait_count(0)
        await physics_frame
        check(combat.get("FireRequestPeerCount") == 0 and combat.get("ProjectileCount") == 0, "Final disconnect leaked gates/shells")
        session.call("Disconnect")
    else:
        check(session.call("Join", "127.0.0.1", port, 14), "Security client failed")
        await wait_state("Connected")
        await wait_count(2)
        var own = roster.multiplayer.get_unique_id()
        write_stage(role + "-ready", str(own))
        await wait_stage("go")
        if role == "a":
            for sequence in range(1, 257): combat.rpc_id(1, "RequestFire", 0, sequence)
            for i in range(128):
                roster.rpc_id(1, "ReceiveRoster", PackedInt32Array(), PackedInt32Array())
                phase.rpc_id(1, "ReceivePhase", i + 1, 0.0)
            write_stage("a-sent")
            await wait_stage("recover")
            combat.rpc_id(1, "RequestFire", 0, 257)
            write_stage("a-recovered")
            await wait_stage("leave-a")
            session.call("Disconnect")
            write_stage("a-left")
            await wait_stage("rejoin")
            check(session.call("Join", "127.0.0.1", port, 14), "Security reconnect failed")
            await wait_state("Connected")
            await wait_count(2)
            own = roster.multiplayer.get_unique_id()
            write_stage("a-rejoined", str(own))
            await wait_stage("fresh-fire")
            combat.rpc_id(1, "RequestFire", 0, 1)
            write_stage("a-fresh-fired")
        else:
            combat.rpc_id(1, "RequestFire", 0, 1)
            write_stage("b-fired")
            await wait_stage("bad-sent")
            var deadline = Time.get_ticks_msec() + 3000
            while (movement.get("RejectedStateMessages") < 3 or combat.get("RejectedCombatMessages") < 3 or scores.get("RejectedScoreMessages") < 1 or roster.get("RejectedRosterMessages") < 1 or phase.get("RejectedSnapshots") < 1) and Time.get_ticks_msec() < deadline: await physics_frame
            check(movement.get("RejectedStateMessages") == 3 and combat.get("RejectedCombatMessages") == 3, "Malformed server vectors/arrays were accepted")
            check(scores.get("RejectedScoreMessages") == 1 and roster.get("RejectedRosterMessages") == 1 and phase.get("RejectedSnapshots") == 1, "Malformed server metadata accepted")
            var tick = movement.get("LastStateTick")
            await create_timer(0.3).timeout
            check(movement.get("LastStateTick") > tick and movement.get("LastStateTick") < 2000000000, "Rejected snapshots poisoned normal playback")
            check(roster.get("PlayerCount") == 2 and session.get("State") == "Connected", "Bad snapshots broke the client")
            write_stage("b-rejected")
        await wait_stage("done")
        session.call("Disconnect")
        write_stage(role + "-done")
    print("NETWORK_SECURITY_PASS " + role)
    scene.queue_free()
    for i in range(4): await process_frame
    quit()
