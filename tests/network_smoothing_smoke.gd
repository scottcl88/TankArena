extends "res://tests/network_movement_smoke.gd"

var between_snapshot_moves=0
var last_sample_position=Vector3.ZERO
var last_sample_tick=0
var sample_ready=false

func sample_observer():
    var tank=roster.get_node_or_null("Player_"+str(moving_peer))
    if not tank: return
    observed_peak=max(observed_peak,tank.position.y)
    var tick=movement.get("LastStateTick")
    if sample_ready and tick==last_sample_tick and tank.position.distance_to(last_sample_position)>0.0001:
        between_snapshot_moves+=1
    last_sample_position=tank.position
    last_sample_tick=tick
    sample_ready=true

func run():
    var args=OS.get_cmdline_user_args()
    var role=args[0]
    var port=int(args[1])
    prefix="res://.godot/smoothing-"+str(port)+"-"
    var scene=load("res://scenes/multiplayer.tscn").instantiate()
    scene.get_node("Roster").set("EnableBots",false)
    scene.set_script(null)
    root.add_child(scene)
    current_scene=scene
    session=scene.get_node("Session")
    roster=scene.get_node("Roster")
    movement=roster.get_node("Movement")
    movement.set("SendLocalInput",false)
    if role=="a": movement.set("DiagnosticSnapshotDelaySeconds",0.15)
    for i in range(3): await physics_frame
    if role=="server":
        check(session.call("StartServer",port,"127.0.0.1",14),"Server failed")
        write_stage("listening")
        await wait_count(2)
        moving_peer=int(await wait_move_stage("a-ready"))
        observer_peer=int(await wait_move_stage("b-ready"))
        var tank=roster.get_node("Player_"+str(moving_peer))
        tank.position=Vector3(-27,0.05,20)
        tank.rotation=Vector3.ZERO
        tank.call("SetMovementEnabled",true)
        await create_timer(0.2).timeout
        write_stage("go",str(moving_peer)+","+str(observer_peer))
        await wait_move_stage("driven")
        await create_timer(0.8).timeout
        check(tank.position.z<16,"Predicted input did not reach server motor")
        check(abs(tank.get("ForwardSpeed"))<0.01,"Server did not brake")
        write_stage("quiet",state_json())
        await wait_move_stage("a-quiet")
        observed_peak=0
        write_stage("jump")
        await wait_move_stage("jump-done")
        await create_timer(0.8).timeout
        check(observed_peak>1.4 and observed_peak<2.2 and tank.position.y<0.1,"Delayed-input jump did not land normally")
        write_stage("jump-quiet",state_json())
        await wait_move_stage("a-jump-quiet")
        tank.position=Vector3(-27,0.05,27)
        tank.rotation=Vector3.ZERO
        tank.call("SetMovementEnabled",true)
        await create_timer(0.2).timeout
        write_stage("wall")
        await wait_move_stage("wall-done")
        await create_timer(0.8).timeout
        check(tank.position.z>29 and tank.position.z<30.2,"Server wall collision bypassed")
        write_stage("wall-quiet",state_json())
        await wait_move_stage("correction-ready")
        tank.position=Vector3(-26,0.05,24)
        tank.rotation=Vector3.ZERO
        tank.call("SetMovementEnabled",true)
        await create_timer(0.8).timeout
        write_stage("corrected",state_json())
        await wait_move_stage("a-corrected")
        await wait_move_stage("b-seen")
        await wait_count(0)
        session.call("Disconnect")
    else:
        check(session.call("Join","127.0.0.1",port,14),"Join failed")
        await wait_count(2)
        var own=roster.multiplayer.get_unique_id()
        write_stage(role+"-ready",str(own))
        var peers=(await wait_move_stage("go")).split(",")
        moving_peer=int(peers[0])
        observer_peer=int(peers[1])
        await create_timer(0.6).timeout
        if role=="a":
            var tank=roster.get_node("Player_"+str(own))
            var heading=tank.rotation.y
            var sent=Time.get_ticks_msec()
            movement.call("SendInput",0,0,false,5,false)
            for i in range(2): await physics_frame
            var response=Time.get_ticks_msec()-sent
            check(abs(wrapf(tank.rotation.y-heading,-PI,PI))>0.04,"Local steering waited for delayed server state")
            check(movement.get("LastAcknowledgedSequence")==0,"Prediction probe did not precede acknowledgement")
            await command_ticks(45,1)
            await command_ticks(6,0)
            write_stage("driven")
            await verify_state(await wait_move_stage("quiet"))
            check(movement.get("ReconciliationCount")>5 and movement.get("MaximumReplayCount")>0,"No bounded reconciliation replay")
            check(movement.get("PredictionOverflowCount")==0 and movement.get("PendingPredictionCount")<=120,"Prediction history escaped bounds")
            print("NETWORK_SMOOTHING_MEASURE local_yaw_response_ms="+str(response)+" delayed_ack_ms="+str(movement.get("LastRoundTripMilliseconds"))+" replay_max="+str(movement.get("MaximumReplayCount"))+" soft_correction_max="+str(movement.get("LargestSoftCorrectionDistance")))
            write_stage("a-quiet")
            await wait_move_stage("jump")
            observed_peak=0
            await command_ticks(45,1)
            await command_ticks(60,1,0,true)
            await command_ticks(6,0)
            check(observed_peak>1.4 and observed_peak<2.2,"Prediction replay changed jump impulse")
            write_stage("jump-done")
            await verify_state(await wait_move_stage("jump-quiet"))
            write_stage("a-jump-quiet")
            await wait_move_stage("wall")
            await create_timer(0.5).timeout
            await command_ticks(120,-1)
            check(tank.position.z<30.2,"Local prediction passed through static wall")
            await command_ticks(6,0)
            write_stage("wall-done")
            await verify_state(await wait_move_stage("wall-quiet"))
            var corrections=movement.get("HardCorrections")
            write_stage("correction-ready")
            await verify_state(await wait_move_stage("corrected"))
            check(movement.get("HardCorrections")>corrections,"Large authoritative correction was not applied")
            check(movement.get("PendingPredictionCount")==0,"Acknowledged history retained after correction")
            var camera=tank.get_node("Camera")
            check(camera.position.distance_to(Vector3(0,1.41,-0.35))<0.1,"Camera correction did not settle")
            write_stage("a-corrected")
            await wait_move_stage("b-seen")
        else:
            # Stalled state application must hold the last available remote pose, not extrapolate.
            movement.set_physics_process(false)
            await create_timer(0.25).timeout
            var remote=roster.get_node("Player_"+str(moving_peer))
            var held=remote.position
            await create_timer(0.15).timeout
            check(remote.position.distance_to(held)<0.001,"Remote playback extrapolated during a state stall")
            movement.set_physics_process(true)
            await verify_state(await wait_move_stage("corrected"))
            check(between_snapshot_moves>3,"Remote tank only moved on snapshot receipt")
            check(movement.get("BufferedSnapshotCount")<=8*32,"Interpolation buffer unbounded")
            print("NETWORK_SMOOTHING_MEASURE remote_between_snapshot_moves="+str(between_snapshot_moves))
            if DisplayServer.get_name()!="headless":
                await RenderingServer.frame_post_draw
                root.get_texture().get_image().save_png("res://.godot/network-smoothing-client.png")
            write_stage("b-seen")
        session.call("Disconnect")
        check(movement.get("PendingPredictionCount")==0 and movement.get("BufferedSnapshotCount")==0,"Disconnect retained smoothing state")
    print("NETWORK_SMOOTHING_PASS "+role)
    quit(0)
