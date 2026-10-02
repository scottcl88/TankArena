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
    await process_frame

func run():
    var scene = load("res://scenes/bootstrap.tscn").instantiate()
    root.add_child(scene)
    current_scene = scene
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    var player = scene.get_node("PlayerTank")
    var bot = scene.get_node("PracticeBot")
    var controller = bot.get_node("BotController")
    var navigation = scene.get_node("Arena/Navigation")
    var tuning = controller.get("Tuning")
    player.get_node("InputReader").call("SetReadingEnabled", false)
    player.call("SetMovementEnabled", false)
    player.global_position = Vector3(24, 0.05, 25)
    bot.get_node("Weapon").call("SetFiringEnabled", false)
    controller.set_physics_process(false)
    bot.call("SetMovementEnabled", false)
    await ticks(3)

    var from = Vector3(-5, 0.05, -12)
    var goal = Vector3(-5, 0.05, -26)
    var route = navigation.call("FindRoute", from, goal)
    check(route.size() > 1, "Expected a detour around north cover")
    check(not navigation.call("CanTravel", from, goal), "Direct route should be blocked by cover")
    var anchor = from
    for point in route:
        check(navigation.call("CanTravel", anchor, point), "Route segment clips geometry")
        anchor = point
    check(anchor.distance_to(goal) < 2, "Route endpoint too far from goal")
    # Other geometry: route around the raised deck and angled reflector.
    for pair in [[Vector3(-27,0.05,-10),Vector3(-10,0.05,-10)], [Vector3(5,0.05,-24),Vector3(12,0.05,-11)]]:
        var alternate = navigation.call("FindRoute", pair[0], pair[1])
        check(alternate.size() > 0, "Missing route around arena obstacle: " + str(pair))
        anchor = pair[0]
        for point in alternate:
            check(navigation.call("CanTravel", anchor, point), "Unsafe alternate route segment")
            anchor = point
    check(not navigation.call("CanDodgeJump", Vector3(-19,0.05,-10), Vector3.ZERO, 9.0, 24.0), "Must not jump into deck ceiling")
    check(not navigation.call("CanDodgeJump", Vector3(28,0.05,0), Vector3(14,0,0), 9.0, 24.0), "Must not jump beyond arena boundary")
    print("BOT_SMOKE clearance routes and jump safety pass; walkable cells=", navigation.get("WalkableCellCount"))

    scene.get_node("Arena/NorthPatrol").global_position = goal
    bot.global_position = from
    bot.rotation = Vector3.ZERO
    controller.call("ResetNavigation")
    controller.set_physics_process(true)
    bot.call("SetMovementEnabled", true)
    var reached = false
    var max_sideways = 0.0
    for frame in range(900):
        await physics_frame
        max_sideways = max(max_sideways, abs(bot.global_position.x + 5))
        if bot.global_position.distance_to(goal) < 3.2:
            reached = true
            break
    check(reached, "Bot failed to physically drive around cover: " + str(bot.global_position) + " " + str(controller.get("NavigationState")))
    check(max_sideways > 4, "Bot did not make the expected detour")
    print("BOT_SMOKE actual tank completed cover detour")

    controller.set_physics_process(false)
    bot.call("SetMovementEnabled", false)
    bot.global_position = Vector3(-5, 0.05, -12)
    bot.rotation = Vector3.ZERO
    player.global_position = Vector3(-5, 0.05, -29)
    player.rotation = Vector3(0, PI, 0)
    controller.call("ResetNavigation")
    controller.set_physics_process(true)
    var blocked_before = controller.get("DodgeJumpCount")
    check(player.get_node("Weapon").call("TryFire"), "Could not launch blocked shell")
    await ticks(3)
    check(is_inf(controller.get("ThreatImpactSeconds")), "Bot must not sense a shell through cover")
    # Cover now reflects back toward the shooter; remove this diagnostic shot
    # before it can destroy the frozen player and invalidate the next case.
    for shell in get_nodes_in_group("radar_projectiles"): shell.queue_free()
    await ticks(25)
    check(controller.get("DodgeJumpCount") == blocked_before, "Bot dodged a shot blocked by cover")
    print("BOT_SMOKE cover blocks projectile sensing")
    controller.set_physics_process(false)
    bot.call("SetMovementEnabled", false)
    bot.global_position = Vector3(0, 0.05, 0)
    bot.rotation = Vector3.ZERO
    player.global_position = Vector3(0, 0.05, -23)
    player.rotation = Vector3(0, PI, 0)
    player.get_node("DamageReceiver").call("CancelSpawnProtection")
    bot.get_node("DamageReceiver").call("CancelSpawnProtection")
    controller.call("ResetNavigation")
    # Force notice for the physical jump test; miss probability is covered by rule tests.
    tuning.set("DodgeNoticeChance", 1.0)
    controller.set_physics_process(true)
    bot.call("SetMovementEnabled", true)
    await ticks(3)
    var before = controller.get("DodgeJumpCount")
    check(player.get_node("Weapon").call("TryFire"), "Could not launch dodge test shell")
    await ticks(5)
    check(controller.get("DodgeJumpCount") == before, "Bot jumped before reaction delay")
    var peak = 0.0
    for frame in range(60):
        await physics_frame
        peak = max(peak, bot.global_position.y)
        if frame == 25 and DisplayServer.get_name() != "headless":
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("res://.godot/bot-dodge.png")
    check(controller.get("DodgeJumpCount") == before + 1, "Expected one jump dodge")
    check(peak > 1.4, "Jump did not use actual motor physics")
    check(not bot.get_node("DamageReceiver").get("IsDestroyed"), "Bot did not clear the incoming shell")
    print("BOT_SMOKE real jump cleared shell; peak=", peak)
    # Dodge lifecycle state must reset on death, with normal respawn retained.
    bot.get_node("DamageReceiver").call("CancelSpawnProtection")
    check(bot.get_node("DamageReceiver").call("TryDestroy"), "Cannot destroy bot for reset check")
    check(controller.get("DodgeCooldownRemaining") == 0, "Death must clear dodge cooldown")
    check(controller.get("RouteWaypointCount") == 0, "Death must clear route")
    await ticks(135)
    check(not bot.get_node("DamageReceiver").get("IsDestroyed"), "Bot respawn failed")
    print("BOT_NAVIGATION_DODGE_PASS")
    quit(0)
