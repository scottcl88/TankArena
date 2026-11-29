extends SceneTree

func _initialize(): call_deferred("run")

func check(condition: bool, message: String):
    if not condition:
        push_error(message)
        quit(1)
    assert(condition, message)

func ticks(count: int):
    for i in range(count): await physics_frame
    await process_frame

func fire_at(player: Node3D, weapon: Node, panel_x: float, z: float, expected_pass: bool):
    var east = panel_x > 0
    player.global_position = Vector3(9 if east else -5, 0.05, z)
    player.rotation.y = -PI / 2 if east else PI / 2
    await ticks(2)
    check(weapon.call("TryFire"), "Fixed panel shot failed")
    await ticks(10)
    var shells = get_nodes_in_group("radar_projectiles")
    check(shells.size() == 1, "Fixed panel shot count wrong")
    var direction = 1 if east else -1
    if expected_pass:
        check((shells[0].global_position.x - panel_x) * direction > 0.5 and shells[0].get("TravelVelocity").x * direction > 0, "Fixed pass panel did not transmit shell")
    else:
        check(shells[0].get("TravelVelocity").x * direction < 0, "Fixed bank panel did not reflect shell")
    shells[0].queue_free()
    await ticks(2)

func run():
    var scene = load("res://scenes/bootstrap.tscn").instantiate()
    root.add_child(scene)
    current_scene = scene
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    var player = scene.get_node("PlayerTank")
    var bot = scene.get_node("PracticeBot")
    var weapon = player.get_node("Weapon")
    var comparison = scene.get_node("SurfaceComparison")
    var changing = scene.get_node("Arena/PhasePanel")
    var bank = scene.get_node("Arena/FixedBankPanel")
    var pass_panel = scene.get_node("Arena/FixedPassPanel")
    var west_bank = scene.get_node("Arena/WestBankPanel")
    var west_pass = scene.get_node("Arena/WestPassPanel")
    player.get_node("InputReader").call("SetReadingEnabled", false)
    player.call("SetMovementEnabled", false)
    bot.get_node("BotController").set_physics_process(false)
    bot.get_node("Weapon").call("SetFiringEnabled", false)
    bot.call("SetMovementEnabled", false)
    bot.global_position = Vector3(-25, 0.05, -25)
    await ticks(3)
    check(not comparison.get("FixedPairActive") and changing.collision_layer == 1, "Changing layout not default")
    check(bank.collision_layer == 0 and pass_panel.collision_layer == 0, "Inactive fixed panels still collide")
    check(not bank.is_in_group("radar_geometry") and changing.is_in_group("radar_geometry"), "Default radar layout wrong")
    check(west_bank.collision_layer == 1 and west_pass.collision_layer == 1, "Permanent west pair lacks tank collision")
    check(west_bank.is_in_group("radar_geometry") and west_pass.is_in_group("radar_geometry"), "Permanent west pair missing from radar")
    check(not west_bank.get("ProjectilesPassThrough") and west_pass.get("ProjectilesPassThrough"), "Permanent west pair rules wrong")
    await fire_at(player, weapon, -11, -1.6, false)
    await fire_at(player, weapon, -11, 1.6, true)

    var key = InputEventKey.new()
    key.keycode = KEY_F4
    key.pressed = true
    Input.parse_input_event(key)
    await ticks(2)
    check(comparison.get("FixedPairActive"), "F4 did not select fixed pair")
    check(changing.collision_layer == 0 and not changing.visible, "Inactive changing panel still blocks")
    check(bank.collision_layer == 1 and pass_panel.collision_layer == 1, "Fixed pair lacks tank collision")
    check(not changing.is_in_group("radar_geometry") and bank.is_in_group("radar_geometry") and pass_panel.is_in_group("radar_geometry"), "Fixed radar layout wrong")
    check(bank.get_node("PhaseLabel").text == "BANK" and pass_panel.get_node("PhaseLabel").text == "PASS", "Fixed rule labels wrong")
    await fire_at(player, weapon, 15, -1.6, false)
    await fire_at(player, weapon, 15, 1.6, true)
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/fixed-surface-comparison.png")

    key.pressed = false
    Input.parse_input_event(key)
    await ticks(1)
    key.pressed = true
    Input.parse_input_event(key)
    await ticks(2)
    check(not comparison.get("FixedPairActive") and changing.collision_layer == 1, "F4 did not restore changing panel")
    check(bank.collision_layer == 0 and pass_panel.collision_layer == 0, "Fixed pair still blocks after restore")
    check(changing.get("IsReflecting") and changing.get("AdvanceLocally"), "Changing panel did not restart")
    print("FIXED_SURFACE_COMPARISON_PASS")
    quit(0)
