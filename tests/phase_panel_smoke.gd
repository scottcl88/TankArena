extends SceneTree

func _initialize(): call_deferred("run")

func check(condition: bool, message: String):
    if not condition:
        push_error(message)
        quit(1)
    assert(condition, message)

func ticks(count: int):
    for i in range(count): await physics_frame
    await process_frame

func run():
    var scene=load("res://scenes/bootstrap.tscn").instantiate()
    root.add_child(scene)
    current_scene=scene
    for target in get_nodes_in_group("radar_targets"):
        if target.has_node("Sentry"):
            target.get_node("Sentry").set_physics_process(false)
    Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
    var player=scene.get_node("PlayerTank")
    var bot=scene.get_node("PracticeBot")
    var panel=scene.get_node("Arena/PhasePanel")
    var weapon=player.get_node("Weapon")
    player.get_node("InputReader").call("SetReadingEnabled",false)
    player.call("SetMovementEnabled",false)
    bot.get_node("BotController").set_physics_process(false)
    bot.get_node("Weapon").call("SetFiringEnabled",false)
    bot.call("SetMovementEnabled",false)
    bot.global_position=Vector3(-25,0.05,-25)
    player.global_position=Vector3(9,0.05,0)
    player.rotation.y=-PI/2
    await ticks(3)
    check(panel.get("IsReflecting") and not panel.get("ProjectilesPassThrough"),"Panel did not begin reflective")
    check(panel.get_node("PhaseLabel").text=="BANK SHOTS","Reflect phase label missing")
    check(weapon.call("TryFire"),"Reflect test shot failed")
    await ticks(8)
    var shells=get_nodes_in_group("radar_projectiles")
    check(shells.size()==1 and shells[0].get("TravelVelocity").x<0,"Reflect phase did not bank a real shell")
    check(scene.get_node("CombatFeedback/CombatCues").get("RicochetCueCount")>0 or DisplayServer.get_name()=="headless","Reflect cue missing")
    shells[0].queue_free()
    await ticks(2)
    for i in range(310):
        if panel.get("IsWarning"): break
        await physics_frame
    check(panel.get("IsWarning") and panel.get("IsReflecting"),"Reflect phase did not warn before switching")
    check(panel.get_node("PhaseLabel").text=="PASS SOON","Warning label missing")
    if DisplayServer.get_name()!="headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/phase-panel-warning.png")
    for i in range(100):
        if panel.get("ProjectilesPassThrough"): break
        await physics_frame
    check(panel.get("ProjectilesPassThrough") and not panel.get("IsReflecting"),"Panel did not enter pass phase")
    check(panel.get_node("PhaseLabel").text=="SHELLS PASS","Pass phase label missing")
    check(weapon.call("TryFire"),"Pass test shot failed")
    await ticks(10)
    shells=get_nodes_in_group("radar_projectiles")
    check(shells.size()==1 and shells[0].global_position.x>15.5 and shells[0].get("TravelVelocity").x>0,"Pass phase did not let a real shell through")
    check(panel.get_node("PanelCollision").shape!=null,"Phase panel lost tank collision")
    if DisplayServer.get_name()!="headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/phase-panel-pass.png")
    print("PHASE_PANEL_PASS")
    quit(0)
