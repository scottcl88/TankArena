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

func mouse_press(pressed: bool):
    var event=InputEventMouseButton.new()
    event.button_index=MOUSE_BUTTON_LEFT
    event.pressed=pressed
    Input.parse_input_event(event)
    if pressed: Input.action_press("tank_fire")
    else: Input.action_release("tank_fire")

func run():
    var scene=load("res://scenes/bootstrap.tscn").instantiate()
    root.add_child(scene)
    current_scene=scene
    for target in get_nodes_in_group("radar_targets"):
        if target.has_node("Sentry"):
            target.get_node("Sentry").set_physics_process(false)
    var player=scene.get_node("PlayerTank")
    var bot=scene.get_node("PracticeBot")
    bot.get_node("BotController").set_physics_process(false)
    bot.get_node("Weapon").call("SetFiringEnabled",false)
    player.call("SetMovementEnabled",false)
    player.global_position=Vector3(0,6,8)
    Input.mouse_mode=Input.MOUSE_MODE_CAPTURED
    await ticks(3)
    var weapon=player.get_node("Weapon")
    mouse_press(true)
    await ticks(20)
    check(weapon.get("ActiveProjectileCount")==1,"Holding left mouse fired more than one practice shot")
    mouse_press(false)
    await ticks(10)
    mouse_press(true)
    await ticks(2)
    check(weapon.get("ActiveProjectileCount")==2,"Second click did not fire")
    mouse_press(false)
    Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
    await ticks(3)
    mouse_press(true)
    await ticks(2)
    check(Input.mouse_mode==Input.MOUSE_MODE_CAPTURED,"Click did not recapture the practice mouse")
    check(weapon.get("ActiveProjectileCount")==2,"Recapture click also fired")
    mouse_press(false)
    print("CLICK_FIRE_PASS")
    quit(0)
