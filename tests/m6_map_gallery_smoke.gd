extends SceneTree

func _initialize(): call_deferred("run")

func check(condition: bool, message: String):
    if condition: return
    push_error(message)
    quit(1)
    assert(condition, message)

func ticks(count: int):
    for i in range(count): await physics_frame
    await process_frame

func check_layout(scene: Node, index: int, layout_name: String):
    check(scene.get("MapIndex") == index, "Wrong selected layout")
    var arena = scene.get_node("Arena")
    var layout = arena.get_node(layout_name)
    check(layout != null, "Missing layout: " + layout_name)
    check(layout.get_child_count() >= 9, "Layout lost obstacle pieces")
    check(not layout.has_node("LaneWest") and not layout.has_node("LaneEast"),
        "Removed floor markings returned")
    check(arena.get_node("PhasePanel").collision_layer == 1, "Changing panel missing")
    check(arena.get_node("WestBankPanel").collision_layer == 1, "Fixed bank missing")
    check(arena.get_node("WestPassPanel").get("ProjectilesPassThrough"), "Fixed pass rule missing")
    var player = scene.get_node("PlayerTank")
    var bot = scene.get_node("PracticeBot")
    player.get_node("InputReader").call("SetReadingEnabled", false)
    player.call("SetMovementEnabled", false)
    bot.get_node("BotController").set_physics_process(false)
    bot.get_node("Weapon").call("SetFiringEnabled", false)
    bot.call("SetMovementEnabled", false)
    await ticks(3)
    var space = scene.get_world_3d().direct_space_state
    for tank in [player, bot]:
        var shape = tank.get_node("Collision")
        var query = PhysicsShapeQueryParameters3D.new()
        query.shape = shape.shape
        query.transform = shape.global_transform
        query.collision_mask = 1
        query.exclude = [tank.get_rid(), player.get_rid(), bot.get_rid()]
        check(space.intersect_shape(query).is_empty(), str(tank.name) + " starts inside map geometry on " + layout_name)
    var tank_rids = [player.get_rid(), bot.get_rid()]
    for target in get_nodes_in_group("radar_targets"):
        if target is CollisionObject3D: tank_rids.append(target.get_rid())
    var spawn_shape = BoxShape3D.new()
    spawn_shape.size = Vector3(3.2, 1.3, 3.2)
    var clear_spawns = 0
    for marker in get_nodes_in_group("arena_spawn"):
        var query = PhysicsShapeQueryParameters3D.new()
        query.shape = spawn_shape
        query.transform = Transform3D(Basis.IDENTITY, marker.global_position + Vector3.UP * 0.8)
        query.collision_mask = 1
        query.exclude = tank_rids
        if space.intersect_shape(query, 1).is_empty(): clear_spawns += 1
    check(clear_spawns >= 5, "Too few clear practice spawns on " + layout_name + ": " + str(clear_spawns))
    var navigation = arena.get_node("Navigation")
    var route = navigation.call("FindRoute", player.global_position, bot.global_position)
    check(route.size() > 0, "Bot cannot route across " + layout_name)
    if DisplayServer.get_name() != "headless":
        var camera = Camera3D.new()
        scene.add_child(camera)
        camera.projection = Camera3D.PROJECTION_ORTHOGONAL
        camera.size = 74
        camera.position = Vector3(0, 80, 0)
        camera.look_at(Vector3.ZERO, Vector3.FORWARD)
        camera.current = true
        await process_frame
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/m6-map-" + str(index) + ".png")
        camera.queue_free()

func run():
    var scene = load("res://scenes/bootstrap.tscn").instantiate()
    root.add_child(scene)
    current_scene = scene
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    for index in range(3):
        scene = current_scene
        var name = ["M0ObstacleCourse", "Causeway", "Switchback"][index]
        await check_layout(scene, index, name)
        if index == 2: break
        var key = InputEventKey.new()
        key.keycode = KEY_F6
        key.pressed = true
        Input.parse_input_event(key)
        await ticks(3)
        check(current_scene != scene, "F6 did not reload practice")
        key.pressed = false
        Input.parse_input_event(key)
        await ticks(1)
    print("M6_MAP_GALLERY_PASS")
    quit(0)
