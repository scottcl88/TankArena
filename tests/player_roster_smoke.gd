extends SceneTree

var session: Node
var roster: Node
var prefix: String

func _initialize(): call_deferred("run")
func check(condition: bool, message: String):
    if not condition:
        push_error(message)
        quit(1)
    assert(condition, message)
func write_stage(name: String, value: String = "ready"):
    var file = FileAccess.open(prefix + name, FileAccess.WRITE)
    file.store_string(value)
    file.close()
func wait_stage(name: String):
    var deadline = Time.get_ticks_msec() + 12000
    while not FileAccess.file_exists(prefix + name) and Time.get_ticks_msec() < deadline:
        await process_frame
    check(FileAccess.file_exists(prefix + name), "Missing stage " + name)
    return FileAccess.get_file_as_string(prefix + name)
func wait_count(count: int):
    var deadline = Time.get_ticks_msec() + 12000
    while roster.get("PlayerCount") != count and Time.get_ticks_msec() < deadline:
        await process_frame
    check(roster.get("PlayerCount") == count, "Expected roster count " + str(count) + " got " + str(roster.get("PlayerCount")))
func wait_key(key: String):
    var deadline = Time.get_ticks_msec() + 12000
    while roster.get("RosterKey") != key and Time.get_ticks_msec() < deadline:
        await process_frame
    check(roster.get("RosterKey") == key, "Roster disagrees with server: " + roster.get("RosterKey") + " vs " + key)
func wait_state(state: String):
    var deadline = Time.get_ticks_msec() + 12000
    while session.get("State") != state and Time.get_ticks_msec() < deadline:
        await process_frame
    check(session.get("State") == state, "Expected state " + state)
func markers():
    var result = []
    for node in roster.get_node("World/Arena").get_children():
        if node is Marker3D and node.is_in_group("arena_spawn"): result.append(node)
    result.sort_custom(func(a,b): return str(a.name) < str(b.name))
    return result
func verify_tanks(server: bool):
    var spawn_points = markers()
    var mapping = {}
    for entry in roster.get("RosterKey").split(",",false):
        var pair = entry.split(":")
        mapping[int(pair[0])] = int(pair[1])
    var count = 0
    for tank in roster.get_children():
        if not tank is CharacterBody3D: continue
        count += 1
        var peer = int(str(tank.name).trim_prefix("Player_"))
        check(mapping.has(peer), "Tank without server assignment")
        var spawn = spawn_points[mapping[peer]]
        check(Vector2(tank.position.x,tank.position.z).distance_to(Vector2(spawn.position.x,spawn.position.z)) < 0.01 and abs(tank.position.y-spawn.position.y) < 0.1 and tank.global_basis.is_equal_approx(spawn.global_basis), "Wrong spawn transform")
        check(tank.get_multiplayer_authority() == 1, "Client-authoritative tank")
        var local = not server and peer == roster.multiplayer.get_unique_id()
        check(tank.get_node("Collision").disabled == (not server and not local), "Wrong prediction/authority collision")
        check(tank.collision_layer == (1 if server else 2 if local else 0), "Wrong prediction collision layer")
        for mesh in tank.get_node("Visuals").get_children():
            check(mesh.layers == (524288 if local else 1), "Local/remote mesh visibility wrong")
    check(count == mapping.size(), "Duplicate/missing tank")
func run():
    var args = OS.get_cmdline_user_args()
    var role = args[0]
    var port = int(args[1])
    prefix = "res://.godot/roster-" + str(port) + "-"
    var scene = load("res://scenes/multiplayer.tscn").instantiate()
    scene.set_script(null)
    scene.get_node("Roster").set("EnableBots",false)
    root.add_child(scene)
    current_scene = scene
    session = scene.get_node("Session")
    roster = scene.get_node("Roster")
    roster.get_node("Movement").set("SendLocalInput",false)
    for i in range(3): await physics_frame
    if role == "server":
        var points = markers()
        check(points.size() == 8, "Missing eight spawn markers")
        var query = PhysicsShapeQueryParameters3D.new()
        var shape = BoxShape3D.new()
        shape.size = Vector3(4,1.3,5)
        query.shape = shape
        query.collision_mask = 1
        var space = roster.get_world_3d().direct_space_state
        for point in points:
            query.transform = Transform3D(Basis.IDENTITY,point.global_position+Vector3.UP*0.8)
            check(space.intersect_shape(query).is_empty(), "Blocked authored marker " + point.name)
            var ray = PhysicsRayQueryParameters3D.create(point.global_position+Vector3.UP*0.2,point.global_position-Vector3.UP*0.4,1)
            check(not space.intersect_ray(ray).is_empty(), "Unsupported spawn")
        var blocker = StaticBody3D.new()
        var collision = CollisionShape3D.new()
        collision.shape = shape
        blocker.add_child(collision)
        scene.add_child(blocker)
        blocker.position = points[0].global_position+Vector3.UP*0.8
        await physics_frame
        check(session.call("StartServer",port,"127.0.0.1",14), "Server failed")
        write_stage("listening")
        await wait_count(2)
        check(not ":0" in roster.get("RosterKey"), "Server selected blocked slot")
        verify_tanks(true)
        write_stage("two",roster.get("RosterKey"))
        await wait_stage("a-two")
        check(roster.get("RejectedRosterMessages") >= 1, "Forged client roster not rejected")
        check(roster.get("PlayerCount") == 2, "Forged roster changed server")
        blocker.queue_free()
        await wait_count(1)
        write_stage("one",roster.get("RosterKey"))
        await wait_count(2)
        verify_tanks(true)
        write_stage("rejoined",roster.get("RosterKey"))
        await wait_stage("b-rejoined")
        await wait_count(1)
        await wait_stage("a-final")
        session.call("Disconnect")
        check(roster.get("PlayerCount") == 0, "Server reset retained tanks")
        await create_timer(0.5).timeout
    elif role == "a":
        check(session.call("Join","127.0.0.1",port,14), "Client A failed")
        await wait_key(await wait_stage("two"))
        verify_tanks(false)
        var own_peer = roster.multiplayer.get_unique_id()
        var own_tank = roster.get_node("Player_"+str(own_peer))
        var own_instance = own_tank.get_instance_id()
        var own_transform = own_tank.global_transform
        # Local direct calls and real client-to-server forgeries must both fail.
        var key = roster.get("RosterKey")
        roster.call("ReceiveRoster",PackedInt32Array([666]),PackedInt32Array([0]))
        check(roster.get("RosterKey") == key, "Local forged roster accepted")
        roster.rpc_id(1,"ReceiveRoster",PackedInt32Array([666]),PackedInt32Array([9999]))
        await create_timer(0.3).timeout
        write_stage("a-two")
        await wait_key(await wait_stage("one"))
        check(own_tank.get_instance_id() == own_instance and own_tank.position.distance_to(own_transform.origin)<0.1 and own_tank.basis.is_equal_approx(own_transform.basis), "Other leave changed own tank")
        write_stage("a-one")
        await wait_key(await wait_stage("rejoined"))
        verify_tanks(false)
        check(own_tank.get_instance_id() == own_instance, "Reconnect recreated unrelated tank")
        write_stage("a-rejoined")
        await wait_count(1)
        write_stage("a-final")
        await wait_state("Failed")
        check(roster.get("PlayerCount") == 0, "Server shutdown retained client tanks")
    elif role == "b":
        check(session.call("Join","127.0.0.1",port,14), "Client B failed")
        await wait_key(await wait_stage("two"))
        verify_tanks(false)
        var old_peer = roster.multiplayer.get_unique_id()
        await wait_stage("a-two")
        session.call("Disconnect")
        check(roster.get("PlayerCount") == 0, "Leaving retained client tanks")
        await wait_stage("a-one")
        check(session.call("Join","127.0.0.1",port,14), "Reconnect failed")
        await wait_key(await wait_stage("rejoined"))
        check(roster.multiplayer.get_unique_id() != old_peer, "Reconnect reused stale peer identity")
        verify_tanks(false)
        if DisplayServer.get_name() != "headless":
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("res://.godot/multiplayer-roster-client.png")
        write_stage("b-rejoined")
        await wait_stage("a-rejoined")
        session.call("Disconnect")
    else: check(false,"Unknown role")
    print("PLAYER_ROSTER_PASS " + role)
    quit(0)
