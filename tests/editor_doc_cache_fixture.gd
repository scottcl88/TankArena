extends SceneTree

func _initialize() -> void:
	var args := Array(OS.get_cmdline_user_args())
	args.erase("--no-player-settings")
	if args.size() != 2:
		quit(1)
		return
	var cache := ResourceLoader.load(args[0])
	if cache == null:
		quit(1)
		return
	cache.set_meta("version_hash", "original-fixture-stale-version")
	if ResourceSaver.save(cache, args[1], ResourceSaver.FLAG_COMPRESS) != OK:
		quit(1)
		return
	print("STALE_DOC_CACHE_FIXTURE_PASS")
	quit(0)
