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

func frames(count: int):
    for i in range(count):
        await process_frame

func click_result(button: Button):
    if DisplayServer.get_name() == "headless":
        button.emit_signal("pressed")
        return
    var click = InputEventMouseButton.new()
    click.button_index = MOUSE_BUTTON_LEFT
    click.position = button.get_global_rect().get_center()
    click.global_position = click.position
    var motion = InputEventMouseMotion.new()
    motion.position = click.position
    motion.global_position = click.position
    root.push_input(motion, true)
    click.pressed = true
    root.push_input(click, true)
    await process_frame
    click.pressed = false
    root.push_input(click, true)

func score_duel_point(shooter: Node3D, victim: Node3D, bank: bool):
    shooter.call("SetMovementEnabled", false)
    victim.call("SetMovementEnabled", false)
    shooter.global_position = Vector3(26, 0.05, 26)
    shooter.rotation.y = -PI / 2 if bank else PI / 2
    victim.global_position = Vector3(16, 0.05, 26)
    var damage = victim.get_node("DamageReceiver")
    damage.call("CancelSpawnProtection")
    await ticks(3)
    check(shooter.get_node("Weapon").call("TryFire"), "Duel shot did not fire")
    if bank: shooter.global_position.z = 20
    for i in range(40):
        if damage.get("IsDestroyed"): break
        await physics_frame
    check(damage.get("IsDestroyed"), "Duel shot did not connect")
    await frames(3)

func run_duel():
    change_scene_to_file("res://scenes/main_menu.tscn")
    await scene_changed
    var menu = current_scene.get_node("CenterContainer/Menu")
    var mode_picker = menu.get_node("SoloArenaRow/SoloMode")
    check(mode_picker.get_item_text(mode_picker.selected) == "Practice", "Practice lost its default")
    mode_picker.select(1)
    menu.get_node("Solo").emit_signal("pressed")
    await scene_changed
    for player_wins in [true, false]:
        var scene = current_scene
        check(scene.get("IsDuel") and scene.get("MapIndex") == 0 and not paused, "Duel did not start on Circuit")
        var feedback = scene.get_node("CombatFeedback")
        check(feedback.get("BotKnockouts") == 0 and feedback.get("OpponentKnockouts") == 0, "Duel scores were not reset")
        var hud = feedback.get_node_or_null("CueOverlay/CueHost")
        var player = scene.get_node("PlayerTank")
        var bot = scene.get_node("PracticeBot")
        player.get_node("InputReader").call("SetReadingEnabled", false)
        bot.get_node("BotController").set_physics_process(false)
        if player_wins:
            var damage = player.get_node("DamageReceiver")
            damage.call("CancelSpawnProtection")
            check(damage.call("TryDestroy"), "Could not simulate an uncredited death")
            check(feedback.get("OpponentKnockouts") == 0, "Uncredited death scored for the bot")
            check(feedback.get("PlayerKnockoutText") == "Tank knocked out", "Uncredited death inherited a shot cause")
            await ticks(135)
        for point in range(1, 4):
            var bank = not player_wins and point == 1
            await score_duel_point(player if player_wins else bot, bot if player_wins else player, bank)
            check(feedback.get("BotKnockouts") == (point if player_wins else 0), "Wrong player score")
            check(feedback.get("OpponentKnockouts") == (0 if player_wins else point), "Wrong opponent score")
            if point < 3:
                check(not paused and not feedback.get("IsDuelFinished"), "Duel ended before three knockouts")
                if not player_wins:
                    var expected = "Bot landed a bank shot" if bank else "Bot knocked you out"
                    check(feedback.get("PlayerKnockoutText") == expected, "Wrong knockout cause")
                if hud:
                    var score_path = "PracticeScore/Player/Content/Value" if player_wins else "PracticeScore/Opponent/Content/Value"
                    check(hud.get_node(score_path).text == str(point), "Duel scoreboard showed the wrong count")
                    var status = hud.get_node("BotRespawn" if player_wins else "RespawnHud/RespawnStatus")
                    check(status.is_visible_in_tree() and "s" in status.text, "Respawn countdown missing")
                    if not player_wins:
                        check(hud.get_node("RespawnHud/DeathReason").text == feedback.get("PlayerKnockoutText"),
                            "Knockout cause missing from the HUD")
                        check(not scene.get_node("WeaponStatus/Host/Panel").visible,
                            "Weapon HUD obscured respawn feedback")
                        check((player.get_node("DestructionFlash").layers & get_root().get_camera_3d().cull_mask) == 0,
                            "Local destruction flash remained visible to the first-person camera")
                        if bank:
                            await RenderingServer.frame_post_draw
                            root.get_texture().get_image().save_png("res://.godot/solo-duel-respawn.png")
                    var before = status.text
                    await ticks(25)
                    check(status.text != before, "Respawn countdown did not advance")
                await ticks(135)
                if hud:
                    check(not hud.get_node("BotRespawn").visible and not hud.get_node("RespawnHud").visible,
                        "A respawn indicator stayed visible after the tank returned")
                    check(scene.get_node("WeaponStatus/Host/Panel").visible, "Weapon HUD did not return after respawn")
        check(paused and feedback.get("IsDuelFinished"), "Winning point did not finish the duel")
        var actions = scene.get_node("DuelResult/Backdrop/Center/Actions")
        check(actions.get_child(0).text == ("You win" if player_wins else "Bot wins"), "Wrong duel result")
        if DisplayServer.get_name() != "headless":
            await RenderingServer.frame_post_draw
            if player_wins:
                root.get_texture().get_image().save_png("res://.godot/solo-duel-result.png")
        await click_result(actions.get_node("Replay" if player_wins else "ReturnMenu"))
        await frames(5)
        check(current_scene != scene and not paused, "Duel result did not exit cleanly")
    check(current_scene.name == "MainMenu", "Duel did not return to title")
    print("SOLO_DUEL_PASS")
    quit(0)

func run():
    if "--test-duel" in OS.get_cmdline_user_args():
        await run_duel()
        return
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
    check(feedback.get("BotKnockouts") == 0, "Uncredited bot destruction counted as a player knockout")
    player.global_position = Vector3(26, 0.05, 26)
    player.rotation.y = PI / 2
    bot.global_position = Vector3(16, 0.05, 26)
    bot.get_node("DamageReceiver").call("CancelSpawnProtection")
    await ticks(3)
    check(weapon.call("TryFire"), "Direct knockout shot did not fire")
    await ticks(22)
    check(feedback.get("BotKnockouts") == 1 and feedback.get("BankShotKnockouts") == 0,
        "Direct bot knockout was not credited correctly")
    check(feedback.get("LastLocalCueText") == "BOT KNOCKOUT", "Direct knockout cue missing")
    await ticks(135)
    player.rotation.y = -PI / 2
    bot.global_position = Vector3(16, 0.05, 26)
    bot.get_node("DamageReceiver").call("CancelSpawnProtection")
    await ticks(3)
    check(weapon.call("TryFire"), "Bank knockout shot did not fire")
    player.global_position = Vector3(26, 0.05, 20)
    await ticks(42)
    check(feedback.get("BotKnockouts") == 2 and feedback.get("BankShotKnockouts") == 1,
        "Bank shot bot knockout was not credited correctly")
    check(feedback.get("LastLocalCueText") == "BANK SHOT KNOCKOUT", "Bank shot knockout cue missing")
    if DisplayServer.get_name() != "headless":
        var board = feedback.get_node("CueOverlay/CueHost/PracticeScore")
        check(board.get_node("Player/Content/Value").text == "2" and board.get_node("Opponent/Content/Value").text == "1",
            "Practice HUD did not reflect the credited knockouts")
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("res://.godot/encounter-ready.png")
    print("ENCOUNTER_PASS")
    quit(0)
