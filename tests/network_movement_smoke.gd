extends "res://tests/player_roster_smoke.gd"

var movement: Node
var moving_peer: int
var observer_peer: int
var observed_peak = 0.0
var observed_distance = 0.0
var round_trips = []
var first_response_ms = -1

func sample_observer():
    var tank = roster.get_node_or_null("Player_"+str(moving_peer))
    if tank:
        observed_peak = max(observed_peak,tank.position.y)
        observed_distance = max(observed_distance,tank.position.distance_to(Vector3(-27,0,20)))

func wait_move_stage(name: String):
    var deadline = Time.get_ticks_msec()+30000
    while not FileAccess.file_exists(prefix+name) and Time.get_ticks_msec()<deadline:
        sample_observer()
        await physics_frame
    check(FileAccess.file_exists(prefix+name),"Missing movement stage "+name)
    return FileAccess.get_file_as_string(prefix+name)

func state_json():
    var entries = {}
    for tank in roster.get_children():
        if tank is CharacterBody3D and str(tank.name).begins_with("Player_"):
            entries[str(tank.name)] = [tank.position.x,tank.position.y,tank.position.z,tank.rotation.y]
    return JSON.stringify(entries)

func verify_state(value: String):
    var expected = JSON.parse_string(value)
    await create_timer(0.2).timeout
    for name in expected:
        var tank = roster.get_node(name)
        var state = expected[name]
        check(tank.position.distance_to(Vector3(state[0],state[1],state[2]))<0.1,"Client differs from server position")
        check(abs(wrapf(tank.rotation.y-state[3],-PI,PI))<0.01,"Client differs from server heading")

func command_ticks(count: int, throttle: float, turn: float = 0, jump: bool = false, yaw: float = 0):
    var tank = roster.get_node("Player_"+str(moving_peer))
    var before = tank.position
    var sent = Time.get_ticks_msec()
    var deadline=sent+int(count*1000.0/60.0)
    var i=0
    while Time.get_ticks_msec()<deadline:
        movement.call("SendInput",throttle,turn,jump and i==0,yaw if i==0 else 0,false)
        i+=1
        await physics_frame
        sample_observer()
        if first_response_ms<0 and tank.position.distance_to(before)>0.02:
            first_response_ms=Time.get_ticks_msec()-sent
        if movement.get("LastAcknowledgedSequence")>0: round_trips.append(movement.get("LastRoundTripMilliseconds"))

func run():
    var args = OS.get_cmdline_user_args()
    var role = args[0]
    var port = int(args[1])
    prefix="res://.godot/movement-"+str(port)+"-"
    var scene=load("res://scenes/multiplayer.tscn").instantiate()
    scene.get_node("Roster").set("EnableBots",false)
    scene.set_script(null)
    root.add_child(scene)
    current_scene=scene
    session=scene.get_node("Session")
    roster=scene.get_node("Roster")
    movement=roster.get_node("Movement")
    movement.set("SendLocalInput",false)
    for i in range(3): await physics_frame
    if role=="server":
        check(session.call("StartServer",port,"127.0.0.1",14),"Server failed")
        write_stage("listening")
        await wait_count(2)
        moving_peer=int(await wait_move_stage("a-ready"))
        observer_peer=int(await wait_move_stage("b-ready"))
        var tank=roster.get_node("Player_"+str(moving_peer))
        var observer=roster.get_node("Player_"+str(observer_peer))
        tank.position=Vector3(-27,0.05,20)
        tank.rotation=Vector3.ZERO
        var observer_start=observer.position
        var observer_heading=observer.rotation.y
        await create_timer(0.2).timeout
        write_stage("go",str(moving_peer)+","+str(observer_peer))
        await wait_move_stage("driven")
        await create_timer(0.8).timeout
        check(tank.position.z<12,"Forward motor did not move tank")
        check(abs(tank.get("ForwardSpeed"))<0.01,"Neutral input did not brake")
        check(Vector2(observer.position.x,observer.position.z).distance_to(Vector2(observer_start.x,observer_start.z))<0.01,"Another peer's input moved observer: "+str(observer.position)+" velocity="+str(observer.velocity))
        var observer_turn=wrapf(observer.rotation.y-observer_heading,-PI,PI)
        # Graphical catch-up ticks can send a burst; only server elapsed time advances steering.
        check(observer_turn>0.1 and observer_turn<2,"Concurrent second-client turn not isolated: "+str(observer_turn))
        check(abs(tank.rotation.y)<0.01,"Second-client turn rotated the first tank")
        write_stage("drive-pass",state_json())
        await wait_move_stage("turned")
        await create_timer(0.3).timeout
        check(tank.rotation.y < -0.8 and tank.rotation.y > -1.5,"Keyboard/mouse heading commands not applied")
        write_stage("turn-pass")
        tank.position=Vector3(-27,0.05,20)
        tank.rotation=Vector3.ZERO
        tank.call("SetMovementEnabled",true)
        await create_timer(0.2).timeout
        observed_peak=0
        write_stage("jump")
        await wait_move_stage("jumped")
        await create_timer(0.8).timeout
        check(observed_peak>1.4,"Server jump too low or absent")
        check(tank.position.y<0.1 and tank.position.z<13,"Jump did not land with horizontal momentum")
        write_stage("jump-pass")
        tank.position=Vector3(-27,0.05,27)
        tank.rotation=Vector3.ZERO
        tank.call("SetMovementEnabled",true)
        await create_timer(0.2).timeout
        write_stage("wall")
        var collisions=0
        var wall_deadline=Time.get_ticks_msec()+12000
        while not FileAccess.file_exists(prefix+"wall-hit") and Time.get_ticks_msec()<wall_deadline:
            collisions+=tank.get("LastSlideCollisionCount")
            await physics_frame
        check(FileAccess.file_exists(prefix+"wall-hit"),"Wall probe timed out")
        await create_timer(0.4).timeout
        check(collisions>0 and tank.position.z>29 and tank.position.z<30.2,"Authoritative wall collision failed")
        write_stage("wall-pass")
        tank.position=Vector3(-27,0.05,20)
        tank.call("SetMovementEnabled",true)
        await create_timer(0.2).timeout
        write_stage("timeout")
        await wait_move_stage("abandoned")
        await create_timer(1.0).timeout
        check(abs(tank.get("ForwardSpeed"))<0.01 and tank.velocity.length()<0.1,"Input timeout did not stop ground motion")
        var stopped=tank.position
        await create_timer(0.3).timeout
        check(tank.position.distance_to(stopped)<0.01,"Timed-out tank kept moving")
        write_stage("timeout-pass",state_json())
        await wait_move_stage("forged")
        await create_timer(0.2).timeout
        check(movement.get("RejectedInputMessages")>=5,"Invalid/stale input was not rejected")
        check(movement.get("RejectedStateMessages")>=1,"Client-declared state accepted on server")
        check(tank.position.distance_to(stopped)<0.01,"Forged packets moved tank")
        write_stage("forgery-pass")
        var seen=await wait_move_stage("b-seen")
        if seen=="controls":
            check(observer.position.distance_to(observer_start)>1,"Graphical reader did not move its own server tank")
        await wait_count(0)
        session.call("Disconnect")
        print("NETWORK_MOVEMENT_MEASURE server_jump_peak="+str(observed_peak))
    else:
        check(session.call("Join","127.0.0.1",port,14),"Join failed")
        await wait_count(2)
        var own=roster.multiplayer.get_unique_id()
        write_stage(role+"-ready",str(own))
        var peers=(await wait_move_stage("go")).split(",")
        moving_peer=int(peers[0])
        observer_peer=int(peers[1])
        await create_timer(0.3).timeout
        if role=="a":
            var tank=roster.get_node("Player_"+str(own))
            await command_ticks(60,1)
            await command_ticks(6,0)
            write_stage("driven")
            await verify_state(await wait_move_stage("drive-pass"))
            await command_ticks(30,0,1,false,2)
            await command_ticks(6,0)
            write_stage("turned")
            await wait_move_stage("turn-pass")
            await wait_move_stage("jump")
            await create_timer(0.2).timeout
            await command_ticks(45,1)
            await command_ticks(60,1,0,true)
            await command_ticks(6,0)
            write_stage("jumped")
            await wait_move_stage("jump-pass")
            await wait_move_stage("wall")
            await command_ticks(120,-1)
            await command_ticks(6,0)
            write_stage("wall-hit")
            await wait_move_stage("wall-pass")
            await wait_move_stage("timeout")
            await command_ticks(45,1)
            # No neutral packet: simulate loss of the input stream while connected.
            write_stage("abandoned")
            await verify_state(await wait_move_stage("timeout-pass"))
            var stopped=tank.position
            var empty=PackedInt32Array()
            movement.call("ReceiveState",0,2147483647,empty,PackedVector3Array(),PackedFloat32Array(),PackedVector3Array(),PackedFloat32Array(),empty,empty,empty)
            check(movement.get("RejectedStateMessages")>=1 and tank.position==stopped,"Local state forgery accepted")
            movement.rpc_id(1,"ReceiveState",0,2147483647,empty,PackedVector3Array(),PackedFloat32Array(),PackedVector3Array(),PackedFloat32Array(),empty,empty,empty)
            movement.rpc_id(1,"SubmitIntent",0,1,1.0,0.0,false,0.0,false)
            movement.rpc_id(1,"SubmitIntent",0,2147483647,1.0,0.0,false,0.0,false)
            movement.rpc_id(1,"SubmitIntent",0,1000,NAN,0.0,false,0.0,false)
            movement.rpc_id(1,"SubmitIntent",0,1001,2.0,0.0,false,0.0,false)
            movement.rpc_id(1,"SubmitIntent",0,1002,0.0,0.0,false,99.0,false)
            write_stage("forged")
            await wait_move_stage("forgery-pass")
            round_trips.sort()
            check(round_trips.size()>0 and movement.get("LastAcknowledgedSequence")>0,"Missing state acknowledgements")
            print("NETWORK_MOVEMENT_MEASURE response_ms="+str(first_response_ms)+" ack_roundtrip_median_ms="+str(round_trips[round_trips.size()/2])+" ack_roundtrip_max_ms="+str(round_trips[-1]))
        else:
            # Independent simultaneous commands: B turns while A drives.
            await command_ticks(30,0,-1)
            await command_ticks(6,0)
            await verify_state(await wait_move_stage("timeout-pass"))
            check(observed_peak>1.4 and observed_distance>5,"Observer did not see remote driving/jump")
            await wait_move_stage("forgery-pass")
            if DisplayServer.get_name()!="headless":
                # Exercise the real reader/transport seam, not just scripted RPC commands.
                var own_tank=roster.get_node("Player_"+str(own))
                var before=own_tank.position
                var heading=own_tank.rotation.y
                movement.set("SendLocalInput",true)
                Input.mouse_mode=Input.MOUSE_MODE_CAPTURED
                for i in range(3): await physics_frame
                var motion=InputEventMouseMotion.new()
                motion.screen_relative=Vector2(20,0)
                motion.relative=Vector2(20,0)
                motion.position=Vector2(800,450)
                Input.parse_input_event(motion)
                Input.action_press("tank_move_forward")
                for i in range(30): await physics_frame
                Input.action_release("tank_move_forward")
                for i in range(45): await physics_frame
                check(own_tank.position.distance_to(before)>1,"Real graphical input reader did not drive")
                check(abs(wrapf(own_tank.rotation.y-heading,-PI,PI))>0.02,"Real mouse steering not transported")
                # Releasing the mouse sends neutral intent, even with a held key.
                Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
                Input.action_press("tank_move_forward")
                var released=own_tank.position
                for i in range(45): await physics_frame
                Input.action_release("tank_move_forward")
                check(own_tank.position.distance_to(released)<0.1,"Released mouse still drove tank")
                await RenderingServer.frame_post_draw
                root.get_texture().get_image().save_png("res://.godot/network-movement-client.png")
                write_stage("b-seen","controls")
            else: write_stage("b-seen")
        session.call("Disconnect")
        check(roster.get("PlayerCount")==0,"Disconnect retained moving tanks")
    print("NETWORK_MOVEMENT_PASS "+role)
    quit(0)
