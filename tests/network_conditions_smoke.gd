extends "res://tests/network_combat_smoke.gd"

var condition_metrics={}
var death_times={}
var respawn_times={}

func wait_move_stage(name: String):
    var deadline=Time.get_ticks_msec()+30000
    while not FileAccess.file_exists(prefix+name) and Time.get_ticks_msec()<deadline:
        # Match the shipping input sender: neutral commands continue while a live client waits.
        if not session.get("IsServer") and session.get("State")=="Connected":
            movement.call("SendInput",0,0,false,0,false)
        await physics_frame
        wait_bounded_snapshot()
    check(FileAccess.file_exists(prefix+name),"Missing conditions stage "+name)
    return FileAccess.get_file_as_string(prefix+name)

func wait_destroyed(peer: int, value: bool):
    var deadline=Time.get_ticks_msec()+8000
    var report=Time.get_ticks_msec()+500
    while damage(peer).get("IsDestroyed")!=value and Time.get_ticks_msec()<deadline:
        await physics_frame
        if session.get("IsServer") and Time.get_ticks_msec()>report:
            report=Time.get_ticks_msec()+1000
            print("CONDITIONS_LIFECYCLE target="+str(peer)+" expected="+str(value)+" protected="+str(damage(peer).get("IsSpawnProtected"))+" shots_created="+str(combat.get("TotalProjectilesCreated"))+" rejected="+str(movement.get("RejectedInputMessages")))
            for shell in get_nodes_in_group("radar_projectiles"): print("CONDITIONS_SHELL "+str(shell.global_position))
    check(damage(peer).get("IsDestroyed")==value,"Missing impairment lifecycle transition")

func verify_state(value: String):
    var expected=JSON.parse_string(value)
    var deadline=Time.get_ticks_msec()+3000
    var matched=false
    while Time.get_ticks_msec()<deadline:
        matched=true
        for name in expected:
            var tank=roster.get_node_or_null(name)
            var pose=expected[name]
            if not tank or tank.position.distance_to(Vector3(pose[0],pose[1],pose[2]))>=0.15 or abs(wrapf(tank.rotation.y-pose[3],-PI,PI))>=0.02:
                matched=false
        if matched: return
        if session.get("State")=="Connected": movement.call("SendInput",0,0,false,0,false)
        await physics_frame
        wait_bounded_snapshot()
    if not matched:
        print("CONDITIONS_POSE_MISMATCH expected=", value, " actual=", state_json(), " ack=", movement.get("LastAcknowledgedSequence"), " correction=", movement.get("LastCorrectionDistance"))
    check(matched,"Impaired poses did not converge within three seconds")

func set_link(mode: String):
    write_stage("a-control",mode)
    var deadline=Time.get_ticks_msec()+2000
    while Time.get_ticks_msec()<deadline:
        var stats=JSON.parse_string(FileAccess.get_file_as_string(prefix+"a-stats.json"))
        if stats and stats.get("Mode")==mode: return
        await physics_frame
    check(false,"Relay did not acknowledge control mode "+mode)
func wait_bounded_snapshot():
    check(movement.get("PendingPredictionCount")<=120,"Unbounded prediction history")
    check(movement.get("BufferedSnapshotCount")<=8*32,"Unbounded remote snapshot history")
    check(combat.get("ProjectileCount")<=32,"Unbounded shell replica set")

func run():
    var args=OS.get_cmdline_user_args()
    var role=args[0]
    var port=int(args[1])
    var relay_port=int(args[2])
    prefix="res://.godot/conditions-"+str(port)+"-"
    var scene=load("res://scenes/multiplayer.tscn").instantiate()
    scene.get_node("Roster").set("EnableBots",false)
    scene.set("ReadStartupArguments",false)
    root.add_child(scene)
    current_scene=scene
    session=scene.get_node("Session")
    roster=scene.get_node("Roster")
    movement=roster.get_node("Movement")
    combat=roster.get_node("Combat")
    movement.set("SendLocalInput",false)
    for i in range(3): await physics_frame
    if role=="server":
        check(session.call("StartServer",port,"127.0.0.1",14),"Server failed")
        write_stage("listening")
        await wait_count(2)
        moving_peer=int(await wait_move_stage("a-ready"))
        observer_peer=int(await wait_move_stage("b-ready"))
        var a=roster.get_node("Player_"+str(moving_peer))
        var b=roster.get_node("Player_"+str(observer_peer))
        a.call("RestoreNetworkState",Vector3(-27,0.05,20),0,Vector3.ZERO,0)
        b.call("RestoreNetworkState",Vector3(-23,0.05,20),0,Vector3.ZERO,0)
        a.get_node("Muzzle").position.y=10
        b.get_node("Muzzle").position.y=10
        await create_timer(0.8).timeout
        write_stage("go",str(moving_peer)+","+str(observer_peer))
        await wait_move_stage("a-driven")
        await wait_move_stage("b-fired")
        await create_timer(0.7).timeout
        print("CONDITIONS_DRIVE_DISTANCE "+str(20-a.position.z))
        check(a.position.z<18,"Impaired commands did not move server tank")
        check(abs(a.get("ForwardSpeed"))<0.01,"Impaired neutral input did not brake")
        check(b.get_node("Weapon").get("ActiveProjectileCount")>=1 and b.get_node("Weapon").get("ActiveProjectileCount")<=4,"Impaired firing lost/bypassed shot cap")
        check(combat.get("TotalProjectilesCreated")>=1 and combat.get("TotalProjectilesCreated")<=4,"Impaired input repeated/bypassed firing")
        write_stage("quiet",state_json())
        await wait_move_stage("a-quiet")
        # Pause A only. Queue flushing makes this an actual transport outage, not delayed application state.
        await set_link("pause")
        write_stage("blackout")
        await wait_move_stage("a-blackout-start")
        await create_timer(0.9).timeout
        check(abs(a.get("ForwardSpeed"))<0.01,"Outage retained stale driving input")
        check(roster.get("PlayerCount")==2,"Short outage disconnected a healthy session")
        await set_link("resume")
        write_stage("resume")
        await wait_move_stage("a-neutral")
        await create_timer(0.7).timeout
        write_stage("recovered",state_json())
        await wait_move_stage("a-recovered")
        a.get_node("Muzzle").position.y=1.03
        b.get_node("Muzzle").position.y=1.03
        # Do not teleport the target into the shooter's previous physics location.
        a.call("RestoreNetworkState",Vector3(-29.5,0.05,20),0,Vector3.ZERO,0)
        for i in range(3): await physics_frame
        b.call("RestoreNetworkState",Vector3(-29.5,0.05,9),0,Vector3.ZERO,0)
        damage(observer_peer).call("CancelSpawnProtection")
        await create_timer(0.8).timeout
        print("CONDITIONS_HIT_READY a_destroyed="+str(damage(moving_peer).get("IsDestroyed"))+" a_weapon="+str(a.get_node("Weapon").get("IsFiringEnabled"))+" b_destroyed="+str(damage(observer_peer).get("IsDestroyed"))+" a_active="+str(a.get_node("Weapon").get("ActiveProjectileCount")))
        damage(observer_peer).connect("Destroyed",func(): death_times[observer_peer]=Time.get_ticks_msec())
        damage(observer_peer).connect("Respawned",func(): respawn_times[observer_peer]=Time.get_ticks_msec())
        write_stage("hit")
        var hit_deadline=Time.get_ticks_msec()+8000
        var next_report=Time.get_ticks_msec()+500
        while not death_times.has(observer_peer) and Time.get_ticks_msec()<hit_deadline:
            await physics_frame
            if Time.get_ticks_msec()>next_report:
                next_report=Time.get_ticks_msec()+1000
                print("HIT_TRACE a="+str(a.position)+" b="+str(b.position)+" heading="+str(a.rotation.y)+" b_collision="+str(b.get_node("Collision").disabled)+" protected="+str(damage(observer_peer).get("IsSpawnProtected"))+" revision="+str(combat.call("Revision",observer_peer)))
                for shell in get_nodes_in_group("radar_projectiles"): print("HIT_SHELL "+str(shell.global_position))
        check(death_times.has(observer_peer),"Server never received a valid damaging fire request; total shots="+str(combat.get("TotalProjectilesCreated")))
        write_stage("dead")
        await wait_move_stage("b-dead")
        var respawn_deadline=Time.get_ticks_msec()+5000
        while not respawn_times.has(observer_peer) and Time.get_ticks_msec()<respawn_deadline: await physics_frame
        check(respawn_times.has(observer_peer),"Server respawn missing")
        check(respawn_times[observer_peer]-death_times[observer_peer]>=1850,"Impairment changed server respawn timing")
        check(damage(observer_peer).get("IsSpawnProtected"),"Server respawn protection missing")
        write_stage("respawn",state_json())
        await wait_move_stage("b-respawn")
        # A prolonged partition must clean up only A while B continues playing.
        var survivor_position=b.position
        await set_link("pause")
        write_stage("partition")
        await wait_count(1)
        check(roster.has_node("Player_"+str(observer_peer)),"Partition removed unaffected client")
        write_stage("isolated")
        await wait_move_stage("a-dropped")
        await wait_move_stage("b-isolated")
        await create_timer(0.3).timeout
        check(b.position.distance_to(survivor_position)>0.5,"Unaffected client controls stopped during partition")
        await set_link("resume")
        write_stage("reconnect")
        var fresh=int(await wait_move_stage("a-returned"))
        await wait_count(2)
        check(fresh!=moving_peer and not roster.has_node("Player_"+str(moving_peer)),"Partition reconnect reused stale entity")
        write_stage("final",roster.get("RosterKey"))
        await wait_move_stage("a-final")
        await wait_move_stage("b-final")
        write_stage("leave")
        await wait_count(0)
        await create_timer(0.3).timeout
        check(combat.get("ProjectileCount")==0,"Impaired disconnect leaked shells")
        session.call("Disconnect")
    else:
        check(session.call("Join","127.0.0.1",relay_port,14),"Join through relay failed")
        await wait_state("Connected")
        await wait_count(2)
        var own=roster.multiplayer.get_unique_id()
        write_stage(role+"-ready",str(own))
        var peers=(await wait_move_stage("go")).split(",")
        moving_peer=int(peers[0]); observer_peer=int(peers[1])
        if role=="a":
            await command_ticks(60,1)
            await neutral_for(0.3)
            write_stage("a-driven")
            await verify_state(await wait_move_stage("quiet"))
            write_stage("a-quiet")
            await wait_move_stage("blackout")
            write_stage("a-blackout-start")
            var cutoff=Time.get_ticks_msec()+850
            while Time.get_ticks_msec()<cutoff:
                movement.call("SendInput",1,0,false,0,false)
                await physics_frame
                wait_bounded_snapshot()
            await wait_move_stage("resume")
            await neutral_for(0.8)
            write_stage("a-neutral")
            await verify_state(await wait_move_stage("recovered"))
            check(session.get("State")=="Connected","Short outage dropped client")
            check(movement.get("PredictionOverflowCount")==0,"Short outage overflowed prediction")
            round_trips.sort()
            var median=round_trips[round_trips.size()/2] if not round_trips.is_empty() else 0
            check(median>80,"Relay did not add measurable real transport delay")
            condition_metrics={"median_ack_ms":median,"maximum_replay":movement.get("MaximumReplayCount"),"overflow":movement.get("PredictionOverflowCount")}
            write_stage("a-recovered")
            await wait_move_stage("hit")
            print("CONDITIONS_FIRE_START state="+str(session.get("State"))+" ack="+str(movement.get("LastAcknowledgedSequence")))
            var fire_until=Time.get_ticks_msec()+4000
            var next_click=0
            while not FileAccess.file_exists(prefix+"dead") and Time.get_ticks_msec()<fire_until:
                var now=Time.get_ticks_msec()
                var click=now>=next_click
                movement.call("SendInput",0,0,false,0,click)
                if click: next_click=now+140
                await physics_frame
            print("CONDITIONS_FIRE_SENT state="+str(session.get("State"))+" ack="+str(movement.get("LastAcknowledgedSequence")))
            await neutral_for(0.3)
            await wait_move_stage("partition")
            await wait_state("Failed")
            check(roster.get("PlayerCount")==0 and combat.get("ProjectileCount")==0,"Partition left client entities")
            write_stage("a-dropped")
            await wait_move_stage("reconnect")
            check(session.call("Join","127.0.0.1",relay_port,14),"Partition rejoin failed")
            await wait_state("Connected")
            await wait_count(2)
            write_stage("a-returned",str(roster.multiplayer.get_unique_id()))
        else:
            await fire_for(0.8)
            await neutral_for(0.3)
            write_stage("b-fired")
            await wait_move_stage("dead")
            var life_deadline=Time.get_ticks_msec()+5000
            while combat.call("Revision",own)<1 and Time.get_ticks_msec()<life_deadline: await physics_frame
            check(combat.call("Revision",own)>=1,"Loss prevented replicated death revision")
            write_stage("b-dead")
            await verify_state(await wait_move_stage("respawn"))
            var alive_deadline=Time.get_ticks_msec()+3000
            while (combat.call("Revision",own)<2 or damage(own).get("IsDestroyed")) and Time.get_ticks_msec()<alive_deadline: await physics_frame
            check(combat.call("Revision",own)>=2 and not damage(own).get("IsDestroyed"),"Loss prevented replicated respawn")
            check(movement.get("PendingPredictionCount")<=120,"Loss revived unbounded prediction history")
            write_stage("b-respawn")
            var prior_tick=movement.get("LastStateTick")
            await wait_move_stage("isolated")
            await wait_count(1)
            check(session.get("State")=="Connected" and roster.get("PlayerCount")==1,"Unaffected client did not remain connected")
            check(movement.get("LastStateTick")>prior_tick,"Unaffected stream stalled during partition")
            moving_peer=own
            await command_ticks(30,1)
            await neutral_for(0.3)
            write_stage("b-isolated")
        await wait_key(await wait_move_stage("final"))
        wait_bounded_snapshot()
        if role=="a":
            write_stage("metrics",JSON.stringify(condition_metrics))
        if role=="b" and DisplayServer.get_name()!="headless":
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("res://.godot/network-conditions-client.png")
        write_stage(role+"-final")
        await wait_move_stage("leave")
        session.call("Disconnect")
        check(roster.get("PlayerCount")==0 and combat.get("ProjectileCount")==0,"Disconnect leaked replicas")
    print("NETWORK_CONDITIONS_PASS "+role)
    quit(0)
