extends "res://tests/player_roster_smoke.gd"

const BOT_ID=2147483647
var combat: Node

func wait_bot_stage(name: String):
    var deadline=Time.get_ticks_msec()+30000
    while not FileAccess.file_exists(prefix+name) and Time.get_ticks_msec()<deadline:
        await physics_frame
    check(FileAccess.file_exists(prefix+name),"Missing bot stage "+name)
    return FileAccess.get_file_as_string(prefix+name)

func wait_bots(count: int):
    var deadline=Time.get_ticks_msec()+10000
    while roster.get("BotCount")!=count and Time.get_ticks_msec()<deadline: await physics_frame
    check(roster.get("BotCount")==count,"Wrong bot count "+str(roster.get("BotCount")))

func run():
    var args=OS.get_cmdline_user_args()
    var role=args[0]
    var port=int(args[1])
    prefix="res://.godot/bots-"+str(port)+"-"
    var scene=load("res://scenes/multiplayer.tscn").instantiate()
    scene.set("ReadStartupArguments",false)
    root.add_child(scene)
    current_scene=scene
    session=scene.get_node("Session")
    roster=scene.get_node("Roster")
    combat=roster.get_node("Combat")
    var scoreboard=roster.get_node("Scoreboard")
    roster.get_node("Movement").set("SendLocalInput",false)
    for i in range(3): await physics_frame
    if role=="server":
        check(session.call("StartServer",port,"127.0.0.1",14),"Server failed")
        await create_timer(0.2).timeout
        check(roster.get("PlayerCount")==0 and roster.get("BotCount")==0,"Empty server spawned a bot")
        write_stage("listening")
        await wait_count(2)
        await wait_bots(1)
        check(roster.call("IsBot",BOT_ID),"Server has no owned bot")
        var bot=roster.get_node("Player_"+str(BOT_ID))
        var bot_start=bot.position
        await create_timer(2.5).timeout
        check(bot.position.distance_to(bot_start)>0.4,"Bot did not move through the shared motor")
        var human_id=int(await wait_bot_stage("a-ready"))
        var human=roster.get_node("Player_"+str(human_id))
        check(bot.get_node("Weapon").get("IsFiringEnabled"),"Server bot weapon disabled")
        write_stage("bot-ready")
        # Clear lane. The human is stationary; any hit must be from the physical server shell.
        human.call("RestoreNetworkState",Vector3(-29.5,0.05,9),0,Vector3.ZERO,0)
        for i in range(3): await physics_frame
        bot.call("RestoreNetworkState",Vector3(-29.5,0.05,20),0,Vector3.ZERO,0)
        human.get_node("DamageReceiver").call("CancelSpawnProtection")
        bot.get_node("DamageReceiver").call("CancelSpawnProtection")
        var shots_before=combat.get("TotalProjectilesCreated")
        var deadline=Time.get_ticks_msec()+15000
        while not human.get_node("DamageReceiver").get("IsDestroyed") and Time.get_ticks_msec()<deadline:
            await physics_frame
        check(bot.get_node("BotController").get("FiredIntentTicks")>0,"Bot never requested fire")
        check(combat.get("TotalProjectilesCreated")>shots_before,"Bot did not fire a server shell")
        check(human.get_node("DamageReceiver").get("IsDestroyed"),"Bot shell did not destroy human")
        check(scoreboard.call("Kills",BOT_ID)==1 and scoreboard.call("Deaths",human_id)==1,"Bot kill score was not recorded")
        write_stage("human-dead")
        var life_deadline=Time.get_ticks_msec()+5000
        while human.get_node("DamageReceiver").get("IsDestroyed") and Time.get_ticks_msec()<life_deadline: await physics_frame
        check(not human.get_node("DamageReceiver").get("IsDestroyed"),"Human did not respawn")
        write_stage("human-respawn")
        bot.get_node("DamageReceiver").call("CancelSpawnProtection")
        check(bot.get_node("DamageReceiver").call("TryDestroy"),"Bot cannot be destroyed")
        check(scoreboard.call("Kills",human_id)==0 and scoreboard.call("Deaths",BOT_ID)==1,"Unattributed bot death awarded a kill")
        write_stage("bot-dead")
        life_deadline=Time.get_ticks_msec()+5000
        while bot.get_node("DamageReceiver").get("IsDestroyed") and Time.get_ticks_msec()<life_deadline: await physics_frame
        check(not bot.get_node("DamageReceiver").get("IsDestroyed"),"Bot did not respawn")
        write_stage("bot-respawn")
        await wait_bot_stage("a-lifecycle")
        write_stage("join-b")
        await wait_bot_stage("b-ready")
        await wait_count(2)
        await wait_bots(0)
        check(not roster.has_node("Player_"+str(BOT_ID)),"Bot kept a human seat")
        write_stage("two-humans",roster.get("RosterKey"))
        await wait_bot_stage("a-two")
        await wait_bot_stage("b-two")
        await wait_bot_stage("b-left")
        await wait_count(2)
        await wait_bots(1)
        write_stage("bot-returned")
        await wait_bot_stage("a-returned")
        write_stage("leave")
        await wait_count(0)
        await wait_bots(0)
        await create_timer(0.2).timeout
        check(combat.get("ProjectileCount")==0,"Bot/human shells leaked on leave")
        session.call("Disconnect")
    elif role=="a":
        check(session.call("Join","127.0.0.1",port,14),"A join failed")
        await wait_state("Connected")
        await wait_count(2)
        await wait_bots(1)
        var own=roster.multiplayer.get_unique_id()
        write_stage("a-ready",str(own))
        await wait_bot_stage("bot-ready")
        check(roster.has_node("Player_"+str(BOT_ID)),"Client missing bot replica")
        await wait_bot_stage("human-dead")
        var deadline=Time.get_ticks_msec()+3000
        while combat.call("Revision",own)<1 and Time.get_ticks_msec()<deadline: await physics_frame
        check(combat.call("Revision",own)>=1,"Bot hit did not replicate")
        await wait_bot_stage("human-respawn")
        deadline=Time.get_ticks_msec()+3000
        while combat.call("Revision",own)<2 and Time.get_ticks_msec()<deadline: await physics_frame
        check(combat.call("Revision",own)>=2,"Human respawn did not replicate")
        await wait_bot_stage("bot-dead")
        deadline=Time.get_ticks_msec()+3000
        while combat.call("Revision",BOT_ID)<1 and Time.get_ticks_msec()<deadline: await physics_frame
        check(combat.call("Revision",BOT_ID)>=1,"Bot death did not replicate")
        await wait_bot_stage("bot-respawn")
        deadline=Time.get_ticks_msec()+3000
        while combat.call("Revision",BOT_ID)<2 and Time.get_ticks_msec()<deadline: await physics_frame
        check(combat.call("Revision",BOT_ID)>=2,"Bot respawn did not replicate")
        write_stage("a-lifecycle")
        await wait_bot_stage("two-humans")
        await wait_count(2)
        await wait_bots(0)
        write_stage("a-two")
        await wait_bot_stage("bot-returned")
        await wait_count(2)
        await wait_bots(1)
        write_stage("a-returned")
        if DisplayServer.get_name()!="headless":
            await process_frame
            check(scene.get_node("MultiplayerRadar").visible,"One-human bot match has no radar")
            check(scene.get_node("MultiplayerRadar/ArenaRadar").get("BoundPlayerTank")==roster.get_node("Player_"+str(own)),"Bot-match radar lost local tank")
            check(get_nodes_in_group("radar_targets").size()==2,"Bot-match radar target roster is incomplete")
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("res://.godot/network-bots-client.png")
        await wait_bot_stage("leave")
        session.call("Disconnect")
        check(roster.get("PlayerCount")==0,"A retained roster after leave")
    else:
        await wait_bot_stage("join-b")
        check(session.call("Join","127.0.0.1",port,14),"B join failed")
        await wait_state("Connected")
        await wait_count(2)
        await wait_bots(0)
        write_stage("b-ready")
        await wait_key(await wait_bot_stage("two-humans"))
        write_stage("b-two")
        session.call("Disconnect")
        write_stage("b-left")
    print("NETWORK_BOTS_PASS "+role)
    quit(0)
