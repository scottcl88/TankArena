# Clone the exported resources, adding a QA entry point and isolated identity.
# Uses the pinned Godot PCK index layout; no source scenes are re-exported.
extends SceneTree

func fail(message: String):
    push_error(message)
    quit(1)

func _initialize(): call_deferred("run")

func run():
    var args = OS.get_cmdline_user_args()
    if args.size() != 3 or not args[2].begins_with("TankArena-M9-QA-"):
        fail("Missing isolated QA arguments")
        return
    var original = FileAccess.open(args[0], FileAccess.READ)
    if original == null or original.get_32() != 0x43504447:
        fail("Not a standalone Godot pack")
        return
    var version = original.get_32()
    original.seek(20)
    var flags = original.get_32()
    original.get_64() # File-data base; only the index is needed here.
    if flags != 0 and flags != 2:
        fail("QA copier supports plain, nonsparse packs only")
        return
    if version == 3 or version == 4:
        original.seek(original.get_64())
    elif version == 2:
        original.seek(96)
    else:
        fail("Unexpected pinned pack version")
        return
    var count = original.get_32()
    if count < 1 or count > 10000:
        fail("Unexpected pack resource count")
        return
    var paths: Array[String] = []
    var hashes: Array[String] = []
    for index in range(count):
        var length = original.get_32()
        if length < 1 or length > 4096:
            fail("Invalid pack resource path")
            return
        var encoded_path = original.get_buffer(length)
        while encoded_path.size() > 0 and encoded_path[-1] == 0:
            encoded_path.resize(encoded_path.size() - 1)
        var path = encoded_path.get_string_from_utf8()
        original.get_64()
        original.get_64()
        hashes.append(original.get_buffer(16).hex_encode())
        if original.get_32() != 0 or path.contains(".."):
            fail("Unsupported pack resource entry")
            return
        paths.append("res://" + path.trim_prefix("res://"))
        if path.begins_with("tests/") or path.begins_with("docs/") or path == "global.json" or path.ends_with(".ps1"):
            fail("Developer file entered the normal resource pack: " + path)
            return
    original.close()
    if not ProjectSettings.load_resource_pack(args[0], true):
        fail("Cannot mount original exported resources")
        return
    for index in range(paths.size()):
        if FileAccess.get_md5(paths[index]) != hashes[index]:
            fail("Mounted resource differs from the original export: " + paths[index])
            return
    var class_cache = ConfigFile.new()
    if class_cache.load("res://.godot/global_script_class_cache.cfg") != OK:
        fail("Cannot read exported script class cache")
        return
    var classes = class_cache.get_value("", "list", [])
    classes.append({"base": &"SceneTree", "class": &"TankArenaPackagedQa", "icon": "",
        "is_abstract": false, "is_tool": false, "language": &"GDScript",
        "path": "res://tests/packaged_qa_boot.gd"})
    class_cache.set_value("", "list", classes)
    var folder = args[1].get_base_dir()
    var cache_path = folder.path_join("qa-class-cache.cfg")
    var settings_path = folder.path_join("qa-override.cfg")
    if class_cache.save(cache_path) != OK:
        fail("Cannot save QA class cache")
        return
    # Keep the exported project.binary intact. This QA-only packed override
    # changes only the entry point and user-data identity before autoloads start.
    var qa_override = ConfigFile.new()
    qa_override.set_value("application", "run/main_loop_type", "TankArenaPackagedQa")
    qa_override.set_value("application", "config/name", args[2])
    qa_override.set_value("application", "config/use_custom_user_dir", false)
    if qa_override.save(settings_path) != OK:
        fail("Cannot save QA project settings")
        return
    var packer = PCKPacker.new()
    if packer.pck_start(args[1]) != OK:
        fail("Cannot create QA pack")
        return
    for path in paths:
        var source = path
        if path == "res://.godot/global_script_class_cache.cfg": source = cache_path
        if packer.add_file(path, source) != OK:
            fail("Cannot copy exported resource: " + path)
            return
    if packer.add_file("res://override.cfg", settings_path) != OK:
        fail("Cannot add QA settings override")
        return
    for fixture in ["packaged_qa_boot.gd", "packaged_startup_smoke.gd", "packaged_player_flow_smoke.gd", "packaged_preferences_smoke.gd"]:
        var path = "res://tests/" + fixture
        if packer.add_file(path, path) != OK:
            fail("Cannot add QA fixture")
            return
    if packer.flush() != OK:
        fail("Cannot finish QA pack")
        return
    print("PACKAGED_QA_BUILD_PASS resources=", count)
    quit(0)
