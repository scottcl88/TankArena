extends SceneTree
func _initialize(): call_deferred("run")
func check(condition: bool, message: String):
    if not condition:
        push_error(message)
        quit(1)
    assert(condition, message)
func ticks(n):
    for i in range(n): await physics_frame
    await process_frame
func clear_shells():
    for shot in get_nodes_in_group("radar_projectiles"): shot.queue_free()
    await ticks(10)
func run():
    var scene = load("res://scenes/bootstrap.tscn").instantiate()
    root.add_child(scene)
    current_scene = scene
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    var p = scene.get_node("PlayerTank")
    var bot = scene.get_node("PracticeBot")
    var w = p.get_node("Weapon")
    var feedback = scene.get_node("CombatFeedback")
    var weapon_panel = scene.get_node("WeaponStatus/Host/Panel")
    var hint = weapon_panel.find_child("Hint", true, false)
    var shield = weapon_panel.find_child("Shield", true, false)
    p.get_node("InputReader").call("SetReadingEnabled",false)
    p.call("SetMovementEnabled",false)
    bot.get_node("BotController").set_physics_process(false)
    bot.get_node("Weapon").call("SetFiringEnabled",false)
    bot.call("SetMovementEnabled",false)
    await ticks(3)
    check(shield.visible and shield.get_node("Time").value > 0.8, "Spawn shield meter was missing")
    var block = StaticBody3D.new()
    var collider = CollisionShape3D.new()
    var shape = BoxShape3D.new()
    shape.size = Vector3(6,3,0.3)
    collider.shape = shape
    block.add_child(collider)
    scene.add_child(block)
    block.global_position = Vector3(0,1.5,-6)
    for thickness in [0.3,1.0,6.0]:
        shape.size.z = thickness
        p.global_position = Vector3(0,0.05,-6+thickness/2+1.65)
        p.rotation = Vector3.ZERO
        await ticks(10)
        for i in range(8):
            check(w.call("TryFire"), "Close block shot failed")
            check(w.get("AvailableShotCount") == 3, "Reflected shell should keep its live slot")
            var reflected = get_nodes_in_group("radar_projectiles")[0]
            check(reflected.get("TravelVelocity").z > 0, "Unmarked world block did not ricochet")
            check(reflected.global_position.z > -6+thickness/2, "Shot tunneled beyond the block")
            await clear_shells()
    print("SHOT_RADAR repeated close ricochets pass for unmarked thin and thick blocks")
    check(feedback.get("ObservedCueCount") > 0, "Practice firing/ricochet feedback was not observed")
    check(feedback.get("LastLocalCueText").is_empty(), "Routine shots or ricochets showed a text callout")
    check(hint.text.is_empty(), "Ready weapon showed redundant status text")
    check(not shield.visible, "Shield meter stayed visible after firing")
    if DisplayServer.get_name() != "headless":
        check(feedback.get_node("CombatCues").get("RicochetCueCount") > 0, "Practice ricochet pulse missing")
        check(feedback.get_node("CombatSounds").get("PlayedCount") > 0, "Practice combat audio missing")
    # Reuse a released slot following a real tank hit and check subsequent cleanup.
    var target_for_hit = scene.get_node("Arena/RicochetTarget")
    target_for_hit.global_position = Vector3(0,0.05,10)
    var target_damage = target_for_hit.get_node("DamageReceiver")
    target_damage.call("RestartRound")
    p.global_position = Vector3(0,0.05,14)
    p.rotation = Vector3.ZERO
    await ticks(10)
    var protected_before = feedback.get("ProtectedHitCount")
    check(w.call("TryFire"), "Protected target shot failed")
    for frame in range(30):
        await physics_frame
        if feedback.get("ProtectedHitCount") > protected_before: break
    check(feedback.get("ProtectedHitCount") > protected_before, "Practice protected-hit cue missing")
    check(not target_damage.get("IsDestroyed") and target_damage.get("IsSpawnProtected"), "Practice protected hit changed life")
    check(feedback.get("LastLocalCueText") == "SHIELDED", "Practice shooter shield text missing")
    check(w.get("AvailableShotCount") == 4, "Protected hit did not release shot slot")
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/practice-shield-client.png")
    target_damage.call("CancelSpawnProtection")
    await ticks(10)
    check(w.call("TryFire"), "Tank-hit slot setup failed")
    for frame in range(30):
        await physics_frame
        if w.get("ActiveProjectileCount") == 0: break
    check(w.get("ActiveProjectileCount") == 0, "Tank hit must complete shell and release slot")
    p.global_position = Vector3(0,6,9)
    w.call("SetFiringEnabled",true)
    check(w.call("TryFire"), "Reused slot launch failed")
    check(w.get("ActiveProjectileCount") == 1, "Live replacement missing")
    await ticks(3)
    check(w.get("ActiveProjectileCount") == 1, "Old exit incorrectly released new shell")
    await clear_shells()
    check(w.get("AvailableShotCount") == 4, "External cleanup did not release slot")
    block.queue_free()
    await ticks(3)
    var panel = scene.get_node("Arena/M0ObstacleCourse/NorthRicochet")
    p.global_position = panel.global_position + panel.global_basis.z*1.85
    p.global_position.y = 0.05
    p.rotation.y = panel.rotation.y
    check(w.call("TryFire"), "Close reflector shot failed")
    var shells = get_nodes_in_group("radar_projectiles")
    check(shells.size() == 1, "Expected reflected shell before next tick")
    check(shells[0].get("TravelVelocity").dot(panel.global_basis.z) > 0, "Close shot tunneled through reflector")
    check(panel.to_local(shells[0].global_position).z > 0.25, "Reflected shell spawned beyond panel")
    await clear_shells()
    print("SHOT_RADAR muzzle sweep, tank-hit release, and reused-slot cleanup pass")

    # The impact fixture used this practice target; restore its normal respawn
    # before checking the marker's color, rather than sampling a destroyed tank.
    await ticks(135)

    p.get_node("DamageReceiver").call("CancelSpawnProtection")
    bot.get_node("DamageReceiver").call("CancelSpawnProtection")
    p.global_position = Vector3.ZERO
    p.rotation = Vector3.ZERO
    bot.global_position = Vector3(8,0.05,-8)
    var target = scene.get_node("Arena/RicochetTarget")
    target.global_position = Vector3(-8,0,-8)
    var turret_color = bot.get_node("Visuals/Turret").material_override.albedo_color
    check(bot.get_meta("radar_color") == turret_color, "Bot marker color differs from visible identity paint")
    await ticks(8)
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        var capture = root.get_texture().get_image()
        var red = capture.get_pixel(145,99)
        var pink = capture.get_pixel(99,99)
        check(red.r > 0.8 and red.g < 0.4 and red.b < 0.5, "Rendered bot marker is not red")
        check(pink.r > 0.8 and pink.b > 0.6, "Practice target should remain pink")
        capture.save_png("res://.godot/shot-radar-fix.png")
    print("SHOT_RADAR_FIX_PASS")
    quit(0)
