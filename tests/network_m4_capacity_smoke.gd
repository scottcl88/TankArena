extends "res://tests/player_roster_smoke.gd"

var movement: Node
var combat: Node

func wait_capacity_stage(name: String):
    var deadline=Time.get_ticks_msec()+45000
    while not FileAccess.file_exists(prefix+name) and Time.get_ticks_msec()<deadline:
        await physics_frame
    check(FileAccess.file_exists(prefix+name),"Missing capacity stage "+name)
    return FileAccess.get_file_as_string(prefix+name)

func wait_roster(count: int):
    var deadline=Time.get_ticks_msec()+30000
    while roster.get("PlayerCount")!=count and Time.get_ticks_msec()<deadline:
        await physics_frame
    check(roster.get("PlayerCount")==count,"Expected "+str(count)+" tanks, got "+str(roster.get("PlayerCount")))

func wait_clients(count: int):
    var deadline=Time.get_ticks_msec()+30000
    while session.get("ReadyClientCount")!=count and Time.get_ticks_msec()<deadline: await physics_frame
    check(session.get("ReadyClientCount")==count,"Expected "+str(count)+" ready clients")

func run():
    var args=OS.get_cmdline_user_args()
    var role=args[0]
    var port=int(args[1])
    prefix="res://.godot/m4-capacity-"+str(port)+"-"
    var scene=load("res://scenes/multiplayer.tscn").instantiate()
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
        await wait_clients(8)
        await wait_roster(8)
        check(roster.get("BotCount")==0,"Bot held a seat at eight humans")
        check(roster.get("RosterKey").split(",").size()==8,"Eight unique slots missing")
        print("M4_CAPACITY_ROSTER eight_humans=true bot_count=0")
        await wait_capacity_stage("ninth-rejected")
        check(session.get("ReadyClientCount")==8 and roster.get("PlayerCount")==8,"Ninth connection displaced an admitted human")
        for tank in roster.get_children():
            if tank is CharacterBody3D: tank.get_node("Muzzle").position.y=10
        write_stage("full",roster.get("RosterKey"))
        for i in range(1,9): await wait_capacity_stage("observed-"+str(i))
        write_stage("fire")
        for i in range(1,9): await wait_capacity_stage("fired-"+str(i))
        check(combat.get("TotalProjectilesCreated")==32,"Eight humans did not produce 32 capped shells: "+str(combat.get("TotalProjectilesCreated")))
        check(combat.get("ProjectileCount")==32,"32-shell capacity did not remain bounded and live")
        print("M4_CAPACITY_SHELLS live="+str(combat.get("ProjectileCount")))
        write_stage("leave-two")
        await wait_capacity_stage("left-7")
        await wait_capacity_stage("left-8")
        await wait_clients(6)
        await wait_roster(6)
        check(roster.get("BotCount")==0 and combat.get("ProjectileCount")<=24,"Leave retained bots or owned shells")
        write_stage("six",roster.get("RosterKey"))
        await wait_capacity_stage("six-observed")
        write_stage("rejoin")
        await wait_clients(8)
        await wait_roster(8)
        check(roster.get("BotCount")==0,"Bot appeared on rejoin")
        write_stage("full-again",roster.get("RosterKey"))
        for i in range(1,9): await wait_capacity_stage("final-"+str(i))
        write_stage("done")
        await wait_clients(0)
        await wait_roster(0)
        await create_timer(0.2).timeout
        check(combat.get("ProjectileCount")==0,"Final leave leaked shells")
        session.call("Disconnect")
    else:
        var index=int(role.substr(0,1))
        var is_rejoin=role.ends_with("r")
        if index==9:
            check(session.call("Join","127.0.0.1",port,14),"Ninth connection was not attempted")
            await wait_state("Failed")
            check(roster.get("PlayerCount")==0,"Rejected ninth client received a tank")
            write_stage("ninth-rejected")
            print("M4_CAPACITY_PASS "+role)
            quit(0)
            return
        if is_rejoin: await wait_capacity_stage("rejoin")
        check(session.call("Join","127.0.0.1",port,14),"Join failed: "+role)
        await wait_state("Connected")
        var expected=2 if index<=2 else index
        await wait_roster(expected if not is_rejoin else 8)
        if not is_rejoin: write_stage("joined-"+str(index),str(roster.multiplayer.get_unique_id()))
        if not is_rejoin:
            await wait_key(await wait_capacity_stage("full"))
            check(roster.get("BotCount")==0,"Client still saw filler bot at capacity")
            write_stage("observed-"+str(index))
            await wait_capacity_stage("fire")
            var fire_end=Time.get_ticks_msec()+1600
            var next_click=0
            while Time.get_ticks_msec()<fire_end:
                var now=Time.get_ticks_msec()
                var click=now>=next_click
                movement.call("SendInput",0,0,false,0,click)
                if click: next_click=now+140
                await physics_frame
            movement.call("SendInput",0,0,false,0,false)
            write_stage("fired-"+str(index))
            if index>=7:
                await wait_capacity_stage("leave-two")
                session.call("Disconnect")
                write_stage("left-"+str(index))
                print("M4_CAPACITY_PASS "+role)
                quit(0)
                return
            await wait_key(await wait_capacity_stage("six"))
            if index==1: write_stage("six-observed")
        await wait_key(await wait_capacity_stage("full-again"))
        check(roster.get("PlayerCount")==8 and roster.get("BotCount")==0,"Final eight-player mirror differs")
        write_stage("final-"+str(index))
        await wait_capacity_stage("done")
        session.call("Disconnect")
        check(roster.get("PlayerCount")==0,"Client cleanup retained tanks")
    print("M4_CAPACITY_PASS "+role)
    quit(0)
