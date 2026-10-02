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
    var weapon = player.get_node("Weapon")
    var damage = player.get_node("DamageReceiver")
    var feedback = scene.get_node("CombatFeedback")
    player.get_node("InputReader").call("SetReadingEnabled", false)
    bot.get_node("Weapon").call("SetFiringEnabled", false)
    controller.set_physics_process(false)
    player.call("SetMovementEnabled", false)
    bot.call("SetMovementEnabled", false)
    await ticks(3)
    check(player.global_position.distance_to(bot.global_position) > 45, "Initial spawns too close")
    var shape = BoxShape3D.new()
    shape.size = Vector3(4, 1.3, 4)
    var query = PhysicsShapeQueryParameters3D.new()
    query.shape = shape
    query.collision_mask = 1
    query.exclude = [player.get_rid(), bot.get_rid()]
    for marker in get_nodes_in_group("arena_spawn"):
        query.transform = Transform3D(Basis.IDENTITY, marker.global_position + Vector3.UP * 0.8)
        check(player.get_world_3d().direct_space_state.intersect_shape(query).is_empty(), "Blocked marker: " + marker.name)
    print("ENCOUNTER spawn markers clear")

    player.global_position = Vector3(0, 6, 8)
    player.rotation = Vector3.ZERO
    for i in range(4):
        check(weapon.call("TryFire"), "Shot should fire")
        check(not weapon.call("TryFire"), "Cooldown must reject an immediate second shot")
        await ticks(9)
    check(weapon.get("ActiveProjectileCount") == 4, "Four shots should remain in flight")
    check(weapon.get("AvailableShotCount") == 0, "HUD count must show zero slots")
    check(not weapon.call("TryFire"), "Fifth shot must be rejected")
    check(weapon.get("NextSlotMaximumWaitSeconds") > 0, "Missing recovery countdown")
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/encounter-shots.png")
    await ticks(185)
    check(weapon.get("AvailableShotCount") == 4, "Expiry must return all slots")
    player.global_position = Vector3(-5, 0.05, -14)
    check(weapon.call("TryFire"), "Impact test shot failed")
    await ticks(2)
    check(weapon.get("AvailableShotCount") == 3, "World ricochet must retain the live shell slot")
    for shell in get_nodes_in_group("radar_projectiles"): shell.queue_free()
    await ticks(10)
    print("ENCOUNTER firing cooldown, limit, ricochet, and expiry recovery pass")

    player.global_position = Vector3(0, 0.05, -12)
    bot.global_position = Vector3(0, 0.05, 0)
    bot.rotation = Vector3.ZERO
    damage.call("CancelSpawnProtection")
    bot.get_node("DamageReceiver").call("CancelSpawnProtection")
    controller.call("ResetNavigation")
    controller.set_physics_process(true)
    await ticks(25)
    check(controller.get("BehaviorState") == "Spotting", "Bot should take time to react")
    await ticks(40)
    check(controller.get("BehaviorState") == "Engage", "Bot should engage visible player after delay")
    bot.global_position = Vector3(-5, 0.05, -12)
    player.global_position = Vector3(-5, 0.05, -26)
    await ticks(2)
    check(not controller.get("HasVisibleTarget"), "Cover must block sight")
    check(controller.get("BehaviorState") == "Search", "Bot should search old sighting")
    await ticks(115)
    check(controller.get("BehaviorState") == "Patrol", "Bot should forget concealed player")
    controller.set_physics_process(false)
    print("ENCOUNTER reaction, cover, and forgetting pass")

    bot.global_position = Vector3(-5, 0.05, 26)
    damage.call("CancelSpawnProtection")
    check(damage.call("TryDestroy"), "Player destruction failed")
    check(feedback.get("LastLocalCueText") == "DESTROYED", "Practice destruction cue missing")
    await ticks(135)
    check(not damage.get("IsDestroyed"), "Player did not respawn")
    check(feedback.get("LastLocalCueText") == "BACK IN", "Practice respawn cue missing")
    check(player.global_position.distance_to(bot.global_position) >= 24, "Player respawn too close")
    check(weapon.get("IsFiringEnabled"), "Weapon did not resume")
    check(not player.get_node("Collision").disabled, "Player collision not restored")
    check(weapon.call("TryFire"), "Cannot fire after respawn")
    check(not damage.get("IsSpawnProtected"), "Firing must cancel protection")
    player.call("SetMovementEnabled", false)
    player.get_node("InputReader").call("SetReadingEnabled", false)
    bot.get_node("DamageReceiver").call("CancelSpawnProtection")
    check(bot.get_node("DamageReceiver").call("TryDestroy"), "Bot destruction failed")
    await ticks(135)
    check(not bot.get_node("DamageReceiver").get("IsDestroyed"), "Bot did not respawn")
    check(bot.global_position.distance_to(player.global_position) >= 24, "Bot respawn too close")
    check(not bot.get_node("Collision").disabled, "Bot collision not restored")
    var bot_weapon = bot.get_node("Weapon")
    bot_weapon.call("SetFiringEnabled", true)
    var cues_before_bot_fire = feedback.get("ObservedCueCount")
    check(bot_weapon.call("TryFire"), "Bot feedback test shot failed")
    check(feedback.get("ObservedCueCount") > cues_before_bot_fire, "Practice bot fire cue missing")
    bot_weapon.call("SetFiringEnabled", false)
    print("ENCOUNTER lifecycle and separated respawns pass")
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/encounter-ready.png")
    print("ENCOUNTER_PASS")
    quit(0)
