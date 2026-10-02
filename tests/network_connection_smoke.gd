extends SceneTree

var session: Node
var deadline: int

func _initialize():
    call_deferred("run")

func check(condition: bool, message: String):
    if not condition:
        push_error(message)
        quit(1)
    assert(condition, message)

func wait_state(expected: String):
    deadline = Time.get_ticks_msec() + 8000
    while session.get("State") != expected and Time.get_ticks_msec() < deadline:
        await process_frame
    check(session.get("State") == expected, "Expected " + expected + ": " + session.get("Status"))

func run():
    var args = OS.get_cmdline_user_args()
    check(args.size() == 2, "Expected role and port")
    var role = args[0]
    var port = int(args[1])
    # Use the shipped session, with the same node path on every process.
    var scene = load("res://scenes/connection_test.tscn").instantiate()
    scene.set_script(null) # The harness supplies startup arguments, not the screen.
    root.add_child(scene)
    current_scene = scene
    session = scene.get_node("Session")
    if role == "server":
        check(session.call("StartServer", port, "127.0.0.1", 1), "Server start failed")
        deadline = Time.get_ticks_msec() + 20000
        while session.get("AcceptedConnections") < 3 and Time.get_ticks_msec() < deadline:
            await process_frame
        check(session.get("AcceptedConnections") == 3, "Missing reconnects")
        check(session.get("RejectedConnections") >= 1, "Mismatch was not rejected")
        check(session.get("ConnectedClientCount") == 1, "Stale disconnected peers")
        await create_timer(0.5).timeout
        session.call("Disconnect")
        await create_timer(0.5).timeout
    elif role == "client":
        for i in range(3):
            check(session.call("Join", "127.0.0.1", port, 1), "Join startup failed")
            await wait_state("Connected")
            # ConnectedToServer can precede the server's final handshake event.
            await create_timer(0.5).timeout
            if i < 2:
                session.call("Disconnect")
                await create_timer(0.25).timeout
        await wait_state("Failed")
        check("server disconnected" in session.get("Status"), "Missing server-stop message")
    elif role == "mismatch":
        check(session.call("Join", "127.0.0.1", port, 99), "Mismatch startup failed")
        await wait_state("Failed")
    elif role == "occupied":
        check(not session.call("StartServer", port, "127.0.0.1", 1), "Occupied port accepted")
        check(session.get("State") == "Failed", "Missing bind failure")
    elif role == "timeout":
        check(session.call("Join", "127.0.0.1", port, 1), "Timeout startup failed")
        await wait_state("Failed")
        check("timed out" in session.get("Status"), "Missing timeout message")
    else:
        check(false, "Unknown role")
    session.call("Disconnect")
    print("NETWORK_SMOKE_PASS " + role)
    quit(0)
