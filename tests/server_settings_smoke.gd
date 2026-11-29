extends SceneTree

var session: Node
var roster: Node
var match_node: Node
var prefix: String
var failure = false

func _initialize():
    call_deferred("run")

func check(ok: bool, message: String):
    if not ok:
        failure = true
        push_error(message)
        quit(1)
        assert(ok, message)

func wait_for(test: Callable, message: String):
    var deadline = Time.get_ticks_msec() + 15000
    while not test.call() and Time.get_ticks_msec() < deadline:
        await physics_frame
    check(test.call(), message)

func stage(name: String):
    var file = FileAccess.open(prefix + name, FileAccess.WRITE)
    file.store_string("ready")
    file.close()

func run():
    var args = OS.get_cmdline_user_args()
    var server = args[0] == "--server-config"
    var settings = JSON.parse_string(FileAccess.get_file_as_string(args[1])) if server else {}
    var port = int(settings.port) if server else int(args[2])
    prefix = "res://.godot/settings-" + str(port) + "-"
    var scene = load("res://scenes/multiplayer.tscn").instantiate()
    # Exercise the production startup parser, not a direct test-only settings application.
    root.add_child(scene)
    current_scene = scene
    session = scene.get_node("Session")
    roster = scene.get_node("Roster")
    match_node = roster.get_node("Match")
    roster.get_node("Movement").set("SendLocalInput", false)
    if server:
        check(session.get("State") == "Listening", "Configured server did not listen")
        check(session.get("ListeningAddress") == "127.0.0.1" and session.get("ListeningPort") == port, "Wrong endpoint")
        check(match_node.get("RoundSeconds") == 6 and match_node.get("ScoreTarget") == 17
            and match_node.get("IntermissionSeconds") == 2, "Round settings were not applied")
        check(roster.get("EnableBots") == settings.enableBots, "Bot setting was not applied")
        check(roster.get("PlayerCount") == 0, "Empty server had a tank")
        stage("listening")
        await wait_for(func(): return roster.get("PlayerCount") >= 1, "Client did not spawn")
        await create_timer(0.3).timeout
        check(roster.get("BotCount") == (1 if settings.enableBots else 0), "Wrong filler behavior")
        stage("population")
        await wait_for(func(): return match_node.get("State") == "Finished", "Custom clock did not end the round")
        await wait_for(func(): return match_node.get("RoundNumber") >= 2, "Custom break did not rematch")
        await wait_for(func(): return FileAccess.file_exists(prefix + "client-done"), "Client did not see configured round flow")
        await wait_for(func(): return roster.get("PlayerCount") == 0, "Disconnect left tanks")
        session.call("Disconnect")
    else:
        await wait_for(func(): return session.get("State") == "Connected" and roster.get("LocalPeerId") != 0 and roster.get("PlayerCount") > 0, "Join failed")
        await wait_for(func(): return match_node.get("State") == "Playing", "Custom round did not replicate")
        check(match_node.get("ScoreTarget") == 17 and match_node.get("TimeRemaining") <= 6, "Client kept default round values")
        await wait_for(func(): return FileAccess.file_exists(prefix + "population"), "Population check failed")
        if DisplayServer.get_name() != "headless":
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("res://.godot/server-settings-client.png")
        await wait_for(func(): return match_node.get("State") == "Finished", "Client missed round finish")
        check(match_node.get("TimeRemaining") <= 2, "Client kept default break")
        await wait_for(func(): return match_node.get("RoundNumber") >= 2 and match_node.get("State") == "Playing", "Client missed rematch")
        check(match_node.get("ScoreTarget") == 17, "Rematch lost settings")
        stage("client-done")
        session.call("Disconnect")
        check(roster.get("PlayerCount") == 0, "Client did not clean up")
    if not failure:
        print("SERVER_SETTINGS_PASS " + ("server" if server else "client"))
        quit(0)
