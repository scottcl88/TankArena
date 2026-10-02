extends SceneTree

func _initialize():
    call_deferred("run")

func check(condition: bool, message: String):
    if not condition:
        push_error(message)
        quit(1)
    assert(condition, message)

func ticks(count: int):
    for i in range(count):
        await physics_frame

func run():
    var scene = load("res://scenes/bootstrap.tscn").instantiate()
    root.add_child(scene)
    current_scene = scene
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE

    var player = scene.get_node("PlayerTank")
    player.get_node("InputReader").call("SetReadingEnabled", false)
    player.call("SetMovementEnabled", false)
    scene.get_node("PracticeBot/BotController").set_physics_process(false)
    scene.get_node("PracticeBot/Weapon").call("SetFiringEnabled", false)
    for target in get_nodes_in_group("radar_targets"):
        if target.has_node("Sentry") and target.name != "EastTarget":
            target.get_node("Sentry").set_physics_process(false)

    var target = scene.get_node("Arena/EastTarget")
    var sentry = target.get_node("Sentry")
    var start_transform = target.global_transform
    player.global_position = Vector3(23, 0.05, 12)
    player.get_node("DamageReceiver").call("CancelSpawnProtection")
    var fired = false
    for i in range(450):
        await physics_frame
        check(target.global_transform.is_equal_approx(start_transform),
            "Stationary target moved or rotated")
        if sentry.get("TotalShotsFired") > 0:
            fired = true
            break
    check(fired, "Target did not fire during its cadence")
    check(target.get_node("Weapon").get("ActiveProjectileCount") > 0,
        "Target shot did not create a live shell")
    check(scene.get_node("CombatFeedback").get("ObservedCueCount") > 0,
        "Target shot should enter combat feedback")
    print("STATIONARY_TARGET_FIRE_PASS")
    quit(0)
