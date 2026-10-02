extends "res://tests/player_roster_smoke.gd"

const PLATFORM_POSITIONS = [Vector3(-19, 1.75, -10), Vector3(0, 1.75, -13), Vector3(1, 1.75, 13)]

func verify_map(id: int):
    check(session.get("MapId") == id and roster.get("MapId") == id, "Session/roster map differs")
    var course = roster.get_node("World/Arena/M0ObstacleCourse")
    var platform = course.get_node("RaisedPlatform")
    check(platform.position.is_equal_approx(PLATFORM_POSITIONS[id]), "Wrong layout transform")
    var bodies = 0
    for piece in course.get_children():
        if piece is StaticBody3D: bodies += 1
    check(bodies == 9, "Duplicate or missing layout pieces")
    check(roster.get_node("World/Arena/PhasePanel") != null, "Changing panel lost")
    check(roster.get_node("World/Arena/WestPassPanel").get("ProjectilesPassThrough"), "Fixed shot rule lost")
    var ray = PhysicsRayQueryParameters3D.create(platform.global_position + Vector3.UP * 5, platform.global_position - Vector3.UP * 5, 1)
    var hit = roster.get_world_3d().direct_space_state.intersect_ray(ray)
    check(not hit.is_empty() and hit.collider == platform, "Layout collider differs from presentation")

func verify_spawns():
    var shape = BoxShape3D.new()
    shape.size = Vector3(4, 1.3, 4)
    var query = PhysicsShapeQueryParameters3D.new()
    query.shape = shape
    query.collision_mask = 1
    var space = roster.get_world_3d().direct_space_state
    check(markers().size() == 8, "Map lost eight spawn slots")
    for marker in markers():
        query.transform = Transform3D(Basis.IDENTITY, marker.global_position + Vector3.UP * 0.8)
        check(space.intersect_shape(query).is_empty(), "Blocked marker on selected map: " + marker.name)
        var ray = PhysicsRayQueryParameters3D.create(marker.global_position + Vector3.UP * 0.2, marker.global_position - Vector3.UP * 0.4, 1)
        check(not space.intersect_ray(ray).is_empty(), "Unsupported marker")

func wait_humans(count: int, bots: int):
    var deadline = Time.get_ticks_msec() + 12000
    while (roster.get("PlayerCount") - roster.get("BotCount") != count or roster.get("BotCount") != bots) and Time.get_ticks_msec() < deadline:
        await physics_frame
    check(roster.get("PlayerCount") - roster.get("BotCount") == count and roster.get("BotCount") == bots, "Wrong human/bot handoff")

func run():
    var args = OS.get_cmdline_user_args()
    var server = args[0] == "--server-config"
    var settings = JSON.parse_string(FileAccess.get_file_as_string(args[1])) if server else {}
    var port = int(settings.port) if server else int(args[1])
    var id = ["circuit", "causeway", "switchback"].find(settings.map) if server else int(args[2])
    var role = "server" if server else args[0]
    prefix = "res://.godot/maps-" + str(port) + "-"
    var scene = load("res://scenes/multiplayer.tscn").instantiate()
    scene.set("ReadStartupArguments", server)
    root.add_child(scene)
    current_scene = scene
    session = scene.get_node("Session")
    roster = scene.get_node("Roster")
    roster.get_node("Movement").set("SendLocalInput", false)
    for i in range(3): await physics_frame
    if server:
        check(session.get("State") == "Listening", "Configured server failed")
        verify_map(id)
        verify_spawns()
        write_stage("listening")
        await wait_stage("a-ready")
        await wait_humans(2, 0)
        write_stage("two", roster.get("RosterKey"))
        await wait_stage("a-two")
        await wait_stage("b-two")
        write_stage("both")
        await wait_stage("b-first-left")
        await wait_humans(1, 1)
        write_stage("rejoin")
        await wait_humans(2, 0)
        write_stage("rejoined", roster.get("RosterKey"))
        await wait_stage("b-rejoined")
        write_stage("leave-again")
        await wait_stage("b-left")
        await wait_humans(1, 1)
        await wait_stage("a-left")
        await wait_count(0)
        session.call("Disconnect")
        for i in range(3): await physics_frame
        verify_map(0)
    elif role == "a":
        check(session.call("Join", "127.0.0.1", port, 14), "First join failed")
        await wait_state("Connected")
        # Connected is only reached after the server's map has been applied during authentication.
        check(roster.get("MapId") == id, "Client became connected before selecting server map")
        for i in range(3): await physics_frame
        verify_map(id)
        await wait_humans(1, 1)
        write_stage("a-ready")
        await wait_key(await wait_stage("two"))
        verify_map(id)
        if DisplayServer.get_name() != "headless":
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("res://.godot/network-map-" + str(id) + ".png")
        write_stage("a-two")
        await wait_stage("b-left")
        await wait_humans(1, 1)
        session.call("Disconnect")
        for i in range(3): await physics_frame
        check(roster.get("PlayerCount") == 0, "First-client cleanup failed")
        verify_map(0)
        write_stage("a-left")
    else:
        await wait_stage("a-ready")
        check(session.call("Join", "127.0.0.1", port, 14), "Late join failed")
        await wait_state("Connected")
        check(roster.get("MapId") == id, "Late client admitted with wrong map")
        await wait_key(await wait_stage("two"))
        for i in range(3): await physics_frame
        verify_map(id)
        write_stage("b-two")
        await wait_stage("both")
        session.call("Disconnect")
        for i in range(3): await physics_frame
        verify_map(0)
        check(roster.get("PlayerCount") == 0, "Late-client cleanup failed")
        write_stage("b-first-left")
        await wait_stage("rejoin")
        check(session.call("Join", "127.0.0.1", port, 14), "Reconnect failed")
        await wait_state("Connected")
        check(roster.get("MapId") == id, "Reconnect admitted wrong map")
        await wait_key(await wait_stage("rejoined"))
        for i in range(3): await physics_frame
        verify_map(id)
        write_stage("b-rejoined")
        await wait_stage("leave-again")
        session.call("Disconnect")
        for i in range(3): await physics_frame
        verify_map(0)
        write_stage("b-left")
    print("NETWORK_MAPS_PASS " + role + " map=" + str(id))
    quit(0)
