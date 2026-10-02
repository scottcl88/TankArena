extends "res://tests/network_movement_smoke.gd"

var combat: Node
var scoreboard: Node
var match_node: Node
func wait_match_state(value: String, round_number: int):
    var deadline=Time.get_ticks_msec()+10000
    while (match_node.get("State")!=value or match_node.get("RoundNumber")!=round_number) and Time.get_ticks_msec()<deadline: await physics_frame
    check(match_node.get("State")==value and match_node.get("RoundNumber")==round_number,"Missing match_node state "+value+" round "+str(round_number))
func fire_for(seconds: float):
    var deadline=Time.get_ticks_msec()+int(seconds*1000)
    var next_click=0
    while Time.get_ticks_msec()<deadline:
        var now=Time.get_ticks_msec()
        var click=now>=next_click
        movement.call("SendInput",0,0,false,0,click)
        if click: next_click=now+140
        await physics_frame
func neutral_for(seconds: float):
    var deadline=Time.get_ticks_msec()+int(seconds*1000)
    while Time.get_ticks_msec()<deadline:
        movement.call("SendInput",0,0,false,0,false)
        await physics_frame
func damage(peer: int): return roster.get_node("Player_"+str(peer)+"/DamageReceiver")
func wait_destroyed(peer: int, value: bool):
    var deadline=Time.get_ticks_msec()+8000
    while damage(peer).get("IsDestroyed")!=value and Time.get_ticks_msec()<deadline: await physics_frame
    check(damage(peer).get("IsDestroyed")==value,"Missing lifecycle transition")
func forge_combat():
    var e=PackedInt32Array()
    var v=PackedVector3Array()
    var f=PackedFloat32Array()
    var names=PackedStringArray()
    combat.call("ReceiveCombat",2147483647,e,e,e,f,v,f,e,e,e,v,v)
    check(combat.get("RejectedCombatMessages")>0,"Local combat state accepted")
    combat.rpc_id(1,"ReceiveCombat",2147483647,e,e,e,f,v,f,e,e,e,v,v)
    combat.call("ReceiveProtectedHit",2147483647,2,3,Vector3.ZERO)
    check(combat.get("RejectedImpactMessages")>0,"Local impact state accepted")
    combat.rpc_id(1,"ReceiveProtectedHit",2147483647,2,3,Vector3.ZERO)
    combat.call("RequestFire",0,2147483647)
    check(combat.get("RejectedFireRequests")>0,"Local fire request accepted")
    combat.rpc_id(1,"RequestFire",0,2147483647)
    scoreboard.call("ReceiveScores",2147483647,e,e,e,names)
    check(scoreboard.get("RejectedScoreMessages")>0,"Local score state accepted")
    scoreboard.rpc_id(1,"ReceiveScores",2147483647,e,e,e,names)
    match_node.call("ReceiveMatch",2147483647,2,0.0,0,999,1,"",0)
    check(match_node.get("RejectedMatchMessages")>0,"Local match state accepted")
    match_node.rpc_id(1,"ReceiveMatch",2147483647,2,0.0,0,999,1,"",0)

func run():
    var args=OS.get_cmdline_user_args()
    var role=args[0]
    var port=int(args[1])
    var address=args[2] if args.size()>2 else "127.0.0.1"
    prefix="res://.godot/combat-"+str(port)+"-"
    var scene=load("res://scenes/multiplayer.tscn").instantiate()
    scene.get_node("Roster").set("EnableBots",false)
    scene.set("ReadStartupArguments",false)
    root.add_child(scene)
    current_scene=scene
    session=scene.get_node("Session")
    if role=="a": session.set("RequestedPlayerName","Ace")
    if role=="b": session.set("RequestedPlayerName","Ace")
    roster=scene.get_node("Roster")
    movement=roster.get_node("Movement")
    combat=roster.get_node("Combat")
    scoreboard=roster.get_node("Scoreboard")
    match_node=roster.get_node("Match")
    movement.set("SendLocalInput",false)
    for i in range(3): await physics_frame
    if role=="b": movement.set("DiagnosticSnapshotDelaySeconds",0.15)
    if role=="server":
        check(session.call("StartServer",port,address,14),"Server failed")
        write_stage("listening")
        await wait_count(2)
        moving_peer=int(await wait_move_stage("a-ready"))
        observer_peer=int(await wait_move_stage("b-ready"))
        check(scoreboard.call("DisplayName",moving_peer)=="Ace","First player name missing")
        check(scoreboard.call("DisplayName",observer_peer)=="Ace 2","Duplicate name not made unique")
        var a=roster.get_node("Player_"+str(moving_peer))
        var b=roster.get_node("Player_"+str(observer_peer))
        a.call("RestoreNetworkState",Vector3(-27,0.05,20),PI/2,Vector3.ZERO,0)
        b.call("RestoreNetworkState",Vector3(-23,0.05,20),0,Vector3.ZERO,0)
        # Isolate cap/ricochet checks above tank collision height; restore real muzzle before combat.
        a.get_node("Muzzle").position.y=2.5
        b.get_node("Muzzle").position.y=2.5
        await create_timer(0.2).timeout
        write_stage("go",str(moving_peer)+","+str(observer_peer))
        await wait_move_stage("a-cap")
        await wait_move_stage("b-cap")
        print("COMBAT_CAP_DIAGNOSTIC total="+str(combat.get("TotalProjectilesCreated"))+" a="+str(a.get_node("Weapon").get("ActiveProjectileCount"))+" b="+str(b.get_node("Weapon").get("ActiveProjectileCount")))
        check(a.get_node("Weapon").get("ActiveProjectileCount")==4,"A bypassed/lost shot cap")
        check(b.get_node("Weapon").get("ActiveProjectileCount")==4,"B bypassed/lost shot cap: "+str(b.get_node("Weapon").get("ActiveProjectileCount")))
        check(combat.get("TotalProjectilesCreated")==8,"Cooldown or shot cap bypassed")
        check(not damage(moving_peer).get("IsSpawnProtected"),"Firing retained protection")
        var bounced=false
        for shell in get_nodes_in_group("radar_projectiles"):
            if shell.get("RicochetCount")>0: bounced=true
        check(bounced,"Server did not reflect shells")
        write_stage("cap-ok")
        await wait_move_stage("a-cap-seen")
        await wait_move_stage("b-cap-seen")
        var rejection_deadline=Time.get_ticks_msec()+2000
        while (combat.get("RejectedCombatMessages")<2 or combat.get("RejectedFireRequests")<2 or scoreboard.get("RejectedScoreMessages")<2 or match_node.get("RejectedMatchMessages")<2) and Time.get_ticks_msec()<rejection_deadline: await physics_frame
        check(combat.get("RejectedCombatMessages")>=2,"Forged combat state accepted")
        check(combat.get("RejectedFireRequests")>=2,"Forged fire request accepted")
        check(scoreboard.get("RejectedScoreMessages")>=2,"Forged score state accepted")
        check(match_node.get("RejectedMatchMessages")>=2,"Forged match state accepted")
        write_stage("forgery-checked")
        await wait_move_stage("b-left")
        await wait_count(1)
        await create_timer(0.1).timeout
        check(combat.get("ProjectileCount")==4,"Disconnect retained old owner's shells")
        write_stage("rejoin")
        observer_peer=int(await wait_move_stage("b-return-ready"))
        await wait_count(2)
        check(scoreboard.call("DisplayName",observer_peer)=="Ace 2","Reconnect name not restored")
        b=roster.get_node("Player_"+str(observer_peer))
        write_stage("b-returned")
        await wait_move_stage("b-return-seen")
        await create_timer(3.3).timeout
        check(combat.get("ProjectileCount")==0,"Expiry or input timeout failed")
        check(combat.get("RejectedCombatMessages")>=2,"Forged combat state accepted")
        a.get_node("Muzzle").position.y=1.03
        b.get_node("Muzzle").position.y=1.03
        a.call("RestoreNetworkState",Vector3(-27,0.05,20),0,Vector3.ZERO,0)
        b.call("RestoreNetworkState",Vector3(-27,0.05,9),0,Vector3.ZERO,0)
        damage(observer_peer).call("CancelSpawnProtection")
        await create_timer(0.25).timeout
        write_stage("hit")
        await wait_destroyed(observer_peer,true)
        check(scoreboard.call("Kills",moving_peer)==1,"Shooter was not credited for a projectile kill")
        check(scoreboard.call("Deaths",observer_peer)==1,"Victim death was not recorded")
        check(scoreboard.call("Kills",observer_peer)==0,"Victim gained an incorrect kill")
        var death_at=Time.get_ticks_msec()
        check(not b.is_physics_processing(),"Destroyed tank motor still active")
        var blockers=[]
        for marker in markers():
            var body=StaticBody3D.new()
            var collision=CollisionShape3D.new()
            var box=BoxShape3D.new()
            box.size=Vector3(4,2,4)
            collision.shape=box
            body.add_child(collision)
            roster.add_child(body)
            body.global_position=marker.global_position+Vector3.UP
            blockers.append(body)
        write_stage("dead")
        await wait_move_stage("b-dead-seen")
        await create_timer(2.2).timeout
        check(damage(observer_peer).get("IsDestroyed"),"Respawn overlapped blocked markers")
        for body in blockers: body.queue_free()
        await wait_destroyed(observer_peer,false)
        var delay=Time.get_ticks_msec()-death_at
        check(delay>=1850 and delay<3500,"Respawn delay changed: "+str(delay))
        check(damage(observer_peer).get("IsSpawnProtected"),"Respawn protection absent")
        check(not damage(observer_peer).call("TryDestroy"),"Protection allowed destruction")
        check(b.position.distance_to(a.position)>20,"Respawn did not choose a safer clear marker")
        check(b.velocity.length()<0.01 and abs(b.get("ForwardSpeed"))<0.01,"Respawn retained momentum")
        write_stage("respawn",JSON.stringify([b.position.x,b.position.y,b.position.z]))
        await wait_move_stage("b-respawn-seen")
        combat.call("SetMatchActive",false)
        combat.call("SetMatchActive",true)
        b.call("RestoreNetworkState",Vector3(-27,0.05,9),0,Vector3.ZERO,0)
        damage(observer_peer).call("RestartRound")
        await create_timer(0.25).timeout
        check(damage(observer_peer).get("IsSpawnProtected"),"Protected-hit setup lost shield")
        var protected_before=combat.get("ProtectedHitCount")
        write_stage("shield-test")
        a.call("RestoreNetworkState",Vector3(-27,0.05,13),0,Vector3.ZERO,0)
        check(a.get_node("Weapon").call("TryFire"),"Server could not fire protected-hit probe")
        var protected_deadline=Time.get_ticks_msec()+2000
        while combat.get("ProtectedHitCount")==protected_before and Time.get_ticks_msec()<protected_deadline: await physics_frame
        check(combat.get("ProtectedHitCount")>protected_before,"Server missed protected projectile impact")
        check(combat.get("LastProtectedHitShooter")==moving_peer,"Protected impact lost shooter attribution")
        check(not damage(observer_peer).get("IsDestroyed") and damage(observer_peer).get("IsSpawnProtected"),"Protected impact changed tank life")
        check(scoreboard.call("Deaths",observer_peer)==1,"Protected impact changed score")
        await wait_move_stage("b-shield-seen")
        write_stage("shield-done")
        await wait_move_stage("b-moved")
        check(not damage(observer_peer).get("IsSpawnProtected"),"Post-respawn firing retained protection")
        check(b.position.distance_to(Vector3(-27,0.05,9))>0.5,"Movement after protected hit failed")
        match_node.set("ScoreTarget",1)
        match_node.set("IntermissionSeconds",2.0)
        match_node.set("RoundSeconds",5.0)
        await wait_match_state("Finished",1)
        check(match_node.get("WinnerPeerId")==moving_peer,"Score target chose wrong winner")
        check(match_node.get("WinnerName")=="Ace","Winner name missing")
        write_stage("target-finished")
        await wait_move_stage("a-target-seen")
        await wait_move_stage("b-target-seen")
        await wait_match_state("Playing",2)
        check(scoreboard.call("Kills",moving_peer)==0 and scoreboard.call("Deaths",observer_peer)==0,"Round restart retained scores")
        check(a.get_node("Weapon").get("IsFiringEnabled"),"Rematch left weapon disabled")
        check(a.get_node("Weapon").get("AvailableShotCount")==4 and combat.get("ProjectileCount")==0,"Rematch retained live shells")
        check(damage(moving_peer).get("IsSpawnProtected") and damage(observer_peer).get("IsSpawnProtected"),"Rematch did not restore spawn protection")
        write_stage("round-restarted")
        await wait_move_stage("a-round-seen")
        await wait_move_stage("b-round-seen")
        await wait_match_state("Finished",2)
        check(match_node.get("WinnerPeerId")==0,"Time-limit tie did not draw")
        write_stage("clock-finished")
        await wait_move_stage("a-clock-seen")
        await wait_move_stage("b-clock-seen")
        await wait_move_stage("a-done")
        await wait_move_stage("b-done")
        await wait_count(0)
        await create_timer(0.15).timeout
        check(combat.get("ProjectileCount")==0,"Disconnect leaked owned shells")
        session.call("Disconnect")
    else:
        check(session.call("Join",address,port,14),"Join failed")
        await wait_state("Connected")
        await wait_count(2)
        var own=roster.multiplayer.get_unique_id()
        var expected_name="Ace" if role=="a" else "Ace 2"
        var name_deadline=Time.get_ticks_msec()+2000
        while scoreboard.call("DisplayName",own)!=expected_name and Time.get_ticks_msec()<name_deadline: await physics_frame
        check(scoreboard.call("DisplayName",own)==expected_name,"Client name snapshot missing")
        write_stage(role+"-ready",str(own))
        var peers=(await wait_move_stage("go")).split(",")
        moving_peer=int(peers[0]); observer_peer=int(peers[1])
        var scorer_peer=moving_peer
        var tank=roster.get_node("Player_"+str(own))
        check(not tank.get_node("Weapon").get("IsFiringEnabled"),"Client simulates authoritative shots")
        check(not damage(own).call("TryDestroy"),"Client decided destruction")
        if role=="b" and DisplayServer.get_name()!="headless":
            movement.set("SendLocalInput",true)
            Input.mouse_mode=Input.MOUSE_MODE_CAPTURED
            for i in range(3): await physics_frame
            var press=InputEventMouseButton.new()
            press.button_index=MOUSE_BUTTON_LEFT; press.pressed=true
            Input.parse_input_event(press)
            Input.action_press("tank_fire")
            for i in range(25): await physics_frame
            check(combat.call("AvailableShots",own)==3,"Holding the mouse fired more than once")
            press=InputEventMouseButton.new()
            press.button_index=MOUSE_BUTTON_LEFT; press.pressed=false
            Input.parse_input_event(press)
            Input.action_release("tank_fire")
            await physics_frame
            for click in range(3):
                await create_timer(0.14).timeout
                press=InputEventMouseButton.new()
                press.button_index=MOUSE_BUTTON_LEFT; press.pressed=true
                Input.parse_input_event(press)
                Input.action_press("tank_fire")
                await physics_frame
                press=InputEventMouseButton.new()
                press.button_index=MOUSE_BUTTON_LEFT; press.pressed=false
                Input.parse_input_event(press)
                Input.action_release("tank_fire")
                await physics_frame
            var fire_deadline=Time.get_ticks_msec()+2000
            while combat.call("AvailableShots",own)!=0 and Time.get_ticks_msec()<fire_deadline: await physics_frame
            check(combat.call("AvailableShots",own)==0,"Graphical fire reader did not fill shot slots")
            movement.set("SendLocalInput",false)
        else: await fire_for(0.8)
        write_stage(role+"-cap")
        await wait_move_stage("cap-ok")
        await create_timer(0.1).timeout
        check(combat.get("ProjectileCount")==8,"Client shot roster differs from server")
        check(combat.call("AvailableShots",own)==0,"Shot availability differs")
        if DisplayServer.get_name()!="headless":
            await process_frame
            check(roster.get_node("CombatCues").get("CueCount")>0,"Graphical client missed confirmed fire cues")
            check(roster.get_node("CombatCues").get("RicochetCueCount")>0,"Graphical client missed ricochet cue")
            var radar_host=scene.get_node("MultiplayerRadar")
            check(radar_host.visible,"Local multiplayer radar is hidden")
            check(radar_host.size.x>=210 and radar_host.size.y>=210,"Multiplayer radar has wrong size")
            check(radar_host.get_node("ArenaRadar").get("BoundPlayerTank")==tank,"Radar is not bound to local tank")
            check(get_nodes_in_group("radar_targets").size()==2,"Radar target roster is incomplete")
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("res://.godot/network-radar-close-client.png")
        for shell in get_nodes_in_group("radar_projectiles"):
            check(not shell is CollisionObject3D and not shell.is_physics_processing(),"Client shell has game physics")
        forge_combat()
        write_stage(role+"-cap-seen")
        await wait_move_stage("forgery-checked")
        if role=="b":
            session.call("Disconnect")
            await wait_count(0)
            write_stage("b-left")
            await wait_move_stage("rejoin")
            check(session.call("Join",address,port,14),"Rejoin failed")
            await wait_state("Connected")
            await wait_count(2)
            own=roster.multiplayer.get_unique_id()
            name_deadline=Time.get_ticks_msec()+2000
            while scoreboard.call("DisplayName",own)!=expected_name and Time.get_ticks_msec()<name_deadline: await physics_frame
            check(scoreboard.call("DisplayName",own)==expected_name,"Reconnect name snapshot missing")
            observer_peer=own
            tank=roster.get_node("Player_"+str(own))
            if DisplayServer.get_name()!="headless":
                await process_frame
                check(scene.get_node("MultiplayerRadar/ArenaRadar").get("BoundPlayerTank")==tank,"Radar did not rebind after reconnect")
            write_stage("b-return-ready",str(own))
            await wait_move_stage("b-returned")
            await wait_match_state("Playing",1)
            await create_timer(0.1).timeout
            check(combat.get("ProjectileCount")==4,"Late join missed live shells")
            write_stage("b-return-seen")
        await wait_move_stage("hit")
        if role=="a":
            await fire_for(0.15)
            await neutral_for(0.15)
            await wait_move_stage("shield-done")
            check(combat.get("LastProtectedHitShooter")==own,"Shooter missed protected-hit event")
            await wait_move_stage("b-moved")
        else:
            await wait_destroyed(own,true)
            if DisplayServer.get_name()!="headless":
                check(roster.get_node("CombatCues").get("LastCueKind")==2,"Graphical client missed destruction cue")
            var score_deadline=Time.get_ticks_msec()+2000
            while scoreboard.call("Kills",moving_peer)!=1 and Time.get_ticks_msec()<score_deadline: await physics_frame
            check(scoreboard.call("Kills",moving_peer)==1 and scoreboard.call("Deaths",own)==1,"Client scoreboard did not converge")
            check(not tank.get_node("Visuals").visible,"Destroyed replica still visible")
            # Held motion sent while dead must not be replayed into the new life.
            var deadline=Time.get_ticks_msec()+300
            while Time.get_ticks_msec()<deadline:
                movement.call("SendInput",1,0,false,0,false)
                await physics_frame
            write_stage("b-dead-seen")
            var pos=JSON.parse_string(await wait_move_stage("respawn"))
            await wait_destroyed(own,false)
            if DisplayServer.get_name()!="headless":
                check(roster.get_node("CombatCues").get("LastCueKind")==3,"Graphical client missed respawn cue")
            check(tank.position.distance_to(Vector3(pos[0],pos[1],pos[2]))<0.2,"Respawn pose not synchronized")
            check(movement.get("PendingPredictionCount")==0,"Respawn retained old prediction history")
            check(damage(own).get("IsSpawnProtected"),"Replica missed spawn protection")
            var sound_before=roster.get_node("CombatSounds").get("PlayedCount")
            write_stage("b-respawn-seen")
            await wait_move_stage("shield-test")
            var impact_deadline=Time.get_ticks_msec()+2000
            while combat.get("ProtectedHitCount")==0 and Time.get_ticks_msec()<impact_deadline: await physics_frame
            check(combat.get("ProtectedHitCount")>0,"Client missed protected-hit event")
            check(not damage(own).get("IsDestroyed") and damage(own).get("IsSpawnProtected"),"Protected hit changed client life")
            if DisplayServer.get_name()!="headless":
                check(scene.get_node("LocalCombatCue").text=="BLOCKED","Protected-hit HUD cue missing")
                check(roster.get_node("CombatSounds").get("PlayedCount")>sound_before,"Graphical client did not play protected-hit audio")
                check(roster.get_node("CombatCues").get("LastCueKind")==4,"Protected-hit world cue missing")
                await RenderingServer.frame_post_draw
                root.get_texture().get_image().save_png("res://.godot/network-shield-client.png")
            write_stage("b-shield-seen")
            await wait_move_stage("shield-done")
            moving_peer=own
            var before=tank.position
            await fire_for(0.12)
            await command_ticks(30,1)
            await neutral_for(0.2)
            check(tank.position.distance_to(before)>0.5,"Respawn controls did not recover")
            if DisplayServer.get_name()!="headless":
                await RenderingServer.frame_post_draw
                check("Click left mouse" in scene.get_node("ArenaPanel").get_child(0).text,"Combat controls missing from UI")
                check("Shots ready:" in scene.get_node("ArenaPanel").get_child(0).text,"Combat availability missing from UI")
                check("FFA score" in scene.get_node("ArenaPanel/Scoreboard").text,"Scoreboard missing from UI")
                root.get_texture().get_image().save_png("res://.godot/network-combat-client.png")
            write_stage("b-moved")
        await wait_move_stage("target-finished")
        await wait_match_state("Finished",1)
        check(match_node.get("WinnerPeerId")==scorer_peer,"Client received wrong target winner")
        check(match_node.get("WinnerName")=="Ace","Client received wrong winner name")
        write_stage(role+"-target-seen")
        await wait_move_stage("round-restarted")
        var reset_deadline=Time.get_ticks_msec()+2000
        while scoreboard.call("Kills",scorer_peer)!=0 and Time.get_ticks_msec()<reset_deadline: await physics_frame
        await wait_match_state("Playing",2)
        check(scoreboard.call("Kills",scorer_peer)==0,"Client retained old round score")
        write_stage(role+"-round-seen")
        await wait_move_stage("clock-finished")
        await wait_match_state("Finished",2)
        check(match_node.get("WinnerPeerId")==0,"Client did not receive draw")
        write_stage(role+"-clock-seen")
        session.call("Disconnect")
        await wait_count(0)
        if DisplayServer.get_name()!="headless":
            await process_frame
            check(not scene.get_node("MultiplayerRadar").visible,"Radar stayed visible after disconnect")
        check(combat.get("ProjectileCount")==0,"Client disconnect leaked shell replicas")
        write_stage(role+"-done")
    print("NETWORK_COMBAT_PASS "+role)
    quit(0)
