extends SceneTree

func _initialize(): call_deferred("run")
func ticks(n):
    for i in range(n): await physics_frame
    await process_frame
func check(condition: bool, message: String):
    if not condition:
        push_error(message)
        quit(1)
    assert(condition, message)
func wall(scene, position, size, pass_through = false):
    var body = load("res://src/gameplay/weapons/RicochetSurface.cs").new() if pass_through else StaticBody3D.new()
    if pass_through: body.set("ProjectilesPassThrough", true)
    var collision = CollisionShape3D.new()
    var shape = BoxShape3D.new()
    shape.size = size
    collision.shape = shape
    body.add_child(collision)
    scene.add_child(body)
    body.position = position
    return body
func shell(scene, origin, direction, budget = -1):
    var shooter = CharacterBody3D.new()
    scene.add_child(shooter)
    shooter.position = origin
    var shot = load("res://scenes/projectiles/standard_projectile.tscn").instantiate()
    var tuning = load("res://config/tank_weapon_default.tres").duplicate()
    tuning.set("MaxRicochets", budget)
    shot.set("Tuning", tuning)
    scene.add_child(shot)
    shot.call("Launch", Transform3D(Basis.IDENTITY, origin), direction, shooter)
    shooter.queue_free()
    return shot
func run():
    var scene = load("res://scenes/bootstrap.tscn").instantiate()
    root.add_child(scene)
    current_scene = scene
    scene.get_node("PlayerTank/InputReader").call("SetReadingEnabled", false)
    scene.get_node("PracticeBot/BotController").set_physics_process(false)
    scene.get_node("PracticeBot/Weapon").call("SetFiringEnabled", false)
    await ticks(3)
    var left = wall(scene, Vector3(-1.2,8,9), Vector3(0.2,3,9))
    var right = wall(scene, Vector3(1.2,8,9), Vector3(0.2,3,9))
    await ticks(3)
    var shot = shell(scene, Vector3(0,8,9), Vector3.RIGHT)
    await ticks(45)
    check(is_instance_valid(shot), "World absorbed shell after multiple bounces")
    check(shot.get("RicochetCount") > 3, "Expected more than three bounces")
    check(abs(shot.global_position.x) < 1.2, "Shell tunneled out of corridor")
    await ticks(145)
    check(not is_instance_valid(shot), "Lifetime must still expire unlimited-bounce shell")
    left.queue_free()
    right.queue_free()
    await ticks(3)
    var block = wall(scene, Vector3(0,8,9), Vector3(6,3,5), true)
    await ticks(3)
    shot = shell(scene, Vector3(-5,8,9), Vector3.RIGHT)
    await ticks(25)
    check(is_instance_valid(shot) and shot.global_position.x > 3, "Explicit pass-through failed for thick geometry")
    check(shot.get("RicochetCount") == 0, "Pass-through should not bounce")
    shot.queue_free()
    block.queue_free()
    await ticks(3)
    block = wall(scene, Vector3(0,8,9), Vector3(6,3,5))
    await ticks(3)
    shot = shell(scene, Vector3(-5,8,9), Vector3.RIGHT, 0)
    await ticks(25)
    check(is_instance_valid(shot) and shot.global_position.x > 3, "Zero bounce budget should pass, never absorb")
    shot.queue_free()
    shot = shell(scene, Vector3(0,8,9), Vector3.RIGHT)
    await ticks(10)
    check(is_instance_valid(shot) and shot.global_position.x > 3, "Initial world overlap absorbed/stuck shell")
    shot.queue_free()
    block.queue_free()
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/player-clear-view.png")
        var external_camera = Camera3D.new()
        scene.add_child(external_camera)
        external_camera.position = Vector3(-9,2.5,31)
        external_camera.look_at(scene.get_node("PlayerTank").global_position + Vector3.UP)
        external_camera.make_current()
        await process_frame
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/player-external-model.png")
    print("WORLD_SHOT_RULES_PASS")
    quit(0)
