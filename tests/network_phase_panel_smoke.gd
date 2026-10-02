extends "res://tests/player_roster_smoke.gd"

func wait_phase(reflecting: bool):
    var panel = roster.get_node("World/Arena/PhasePanel")
    var deadline = Time.get_ticks_msec() + 12000
    while panel.get("IsReflecting") != reflecting and Time.get_ticks_msec() < deadline:
        await physics_frame
    check(panel.get("IsReflecting") == reflecting, "Panel phase did not arrive")

func run():
    var args = OS.get_cmdline_user_args()
    var role = args[0]
    var port = int(args[1])
    prefix = "res://.godot/phase-network-" + str(port) + "-"
    var scene = load("res://scenes/multiplayer.tscn").instantiate()
    scene.set("ReadStartupArguments", false)
    scene.get_node("Roster").set("EnableBots", false)
    root.add_child(scene)
    current_scene = scene
    session = scene.get_node("Session")
    roster = scene.get_node("Roster")
    roster.get_node("Movement").set("SendLocalInput", false)
    var panel = roster.get_node("World/Arena/PhasePanel")
    var west_bank = roster.get_node("World/Arena/WestBankPanel")
    var west_pass = roster.get_node("World/Arena/WestPassPanel")
    var channel = roster.get_node("PhasePanel")
    for i in range(3): await physics_frame
    check(panel != null and panel.get_node("PanelCollision").shape != null, "Network panel lacks tank collision")
    check(west_bank.collision_layer == 1 and west_pass.collision_layer == 1, "Network fixed pair lacks tank collision")
    check(not west_bank.get("ProjectilesPassThrough") and west_pass.get("ProjectilesPassThrough"), "Network fixed pair rules wrong")

    if role == "server":
        check(session.call("StartServer", port, "127.0.0.1",14), "Server failed")
        write_stage("listening")
        await wait_count(1)
        var human_id = int(await wait_stage("a-ready"))
        # Give a graphical client the complete cycle after it finishes joining.
        panel.call("SetPhaseTime", 0.0)
        var human = roster.get_node("Player_" + str(human_id))
        human.call("RestoreNetworkState", Vector3(9, 0.05, 0), -PI / 2, Vector3.ZERO, 0)
        human.get_node("DamageReceiver").call("CancelSpawnProtection")
        await physics_frame
        check(panel.get("IsReflecting") and not panel.get("ProjectilesPassThrough"), "Server panel not reflecting")
        check(human.get_node("Weapon").call("TryFire"), "Server reflect shot failed")
        for i in range(8): await physics_frame
        var shells = get_nodes_in_group("radar_projectiles")
        check(shells.size() == 1 and shells[0].get("TravelVelocity").x < 0, "Server physical shell did not reflect")
        shells[0].queue_free()
        human.call("RestoreNetworkState", Vector3(-5, 0.05, -1.6), PI / 2, Vector3.ZERO, 0)
        await physics_frame
        check(human.get_node("Weapon").call("TryFire"), "Server west bank shot failed")
        for i in range(10): await physics_frame
        shells = get_nodes_in_group("radar_projectiles")
        check(shells.size() == 1 and shells[0].get("TravelVelocity").x > 0, "Server west fixed bank did not reflect")
        shells[0].queue_free()
        human.call("RestoreNetworkState", Vector3(-5, 0.05, 1.6), PI / 2, Vector3.ZERO, 0)
        await physics_frame
        check(human.get_node("Weapon").call("TryFire"), "Server west pass shot failed")
        for i in range(10): await physics_frame
        shells = get_nodes_in_group("radar_projectiles")
        check(shells.size() == 1 and shells[0].global_position.x < -11.5 and shells[0].get("TravelVelocity").x < 0, "Server west fixed pass did not transmit")
        shells[0].queue_free()
        human.call("RestoreNetworkState", Vector3(9, 0.05, 0), -PI / 2, Vector3.ZERO, 0)
        write_stage("reflected")
        var warning_deadline = Time.get_ticks_msec() + 6000
        while not panel.get("IsWarning") and Time.get_ticks_msec() < warning_deadline: await physics_frame
        check(panel.get("IsWarning") and panel.get("IsReflecting"), "Server warning missing")
        write_stage("warning")
        await wait_phase(false)
        check(panel.get("ProjectilesPassThrough") and panel.get_node("PhaseLabel").text == "SHELLS PASS", "Server pass rule missing")
        write_stage("passing")
        await wait_stage("a-pass")
        channel.call("ReceivePhase", 999999, 0.0)
        check(channel.get("RejectedSnapshots") > 0 and panel.get("ProjectilesPassThrough"), "Forged client phase affected server")
        await wait_stage("b-ready")
        check(human.get_node("Weapon").call("TryFire"), "Server pass shot failed")
        for i in range(10): await physics_frame
        shells = get_nodes_in_group("radar_projectiles")
        check(shells.size() == 1 and shells[0].global_position.x > 15.5 and shells[0].get("TravelVelocity").x > 0, "Server physical shell did not pass")
        shells[0].queue_free()
        write_stage("passed")
        await wait_stage("a-done")
        await wait_stage("b-done")
        session.call("Disconnect")
    elif role == "a":
        check(session.call("Join", "127.0.0.1", port,14), "A join failed")
        await wait_state("Connected")
        await wait_count(1)
        write_stage("a-ready", str(roster.multiplayer.get_unique_id()))
        await wait_stage("reflected")
        check(channel.get("AppliedSnapshots") > 0 and panel.get("IsReflecting"), "A did not receive server reflect phase")
        await wait_stage("warning")
        print("PHASE_WARNING_START phase=", panel.get("PhaseTimeSeconds"), " snapshots=", channel.get("AppliedSnapshots"))
        var warning_deadline = Time.get_ticks_msec() + 2000
        while not panel.get("IsWarning") and Time.get_ticks_msec() < warning_deadline: await physics_frame
        print("PHASE_WARNING_END phase=", panel.get("PhaseTimeSeconds"), " snapshots=", channel.get("AppliedSnapshots"), " label=", panel.get_node("PhaseLabel").text)
        check(panel.get("IsWarning") and panel.get_node("PhaseLabel").text == "PASS SOON", "A did not receive warning")
        await wait_stage("passing")
        await wait_phase(false)
        check(panel.get_node("PhaseLabel").text == "SHELLS PASS", "A pass label missing")
        # A client RPC cannot change the server's phase.
        channel.rpc_id(1, "ReceivePhase", 999999, 0.0)
        write_stage("a-pass")
        await wait_stage("passed")
        check(channel.get("AppliedSnapshots") > 1, "A did not receive ongoing updates")
        if DisplayServer.get_name() != "headless":
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("res://.godot/network-phase-panel-client.png")
        session.call("Disconnect")
        check(abs(panel.get("PhaseTimeSeconds")) < 0.001, "A phase did not reset")
        write_stage("a-done")
    else:
        await wait_stage("passing")
        check(session.call("Join", "127.0.0.1", port,14), "B join failed")
        await wait_state("Connected")
        await wait_count(2)
        await wait_phase(false)
        check(channel.get("AppliedSnapshots") > 0, "Late join did not receive phase")
        write_stage("b-ready")
        await wait_stage("passed")
        session.call("Disconnect")
        write_stage("b-done")
    print("NETWORK_PHASE_PANEL_PASS " + role)
    quit(0)
