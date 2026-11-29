extends SceneTree

# Developer-only extraction from the pinned engine's built-in notice database.
func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() != 1:
		push_error("Pass one output directory after --.")
		quit(1)
		return
	var folder := args[0]
	var license_file := FileAccess.open(folder.path_join("GODOT_LICENSE.txt"), FileAccess.WRITE)
	var copyright_file := FileAccess.open(folder.path_join("GODOT_COPYRIGHT.txt"), FileAccess.WRITE)
	if license_file == null or copyright_file == null:
		push_error("Cannot write engine notices.")
		quit(1)
		return
	license_file.store_string(Engine.get_license_text())
	copyright_file.store_string("Godot Engine bundled third-party copyrights and licenses\n\n")
	for component in Engine.get_copyright_info():
		copyright_file.store_string("Component: " + str(component.name) + "\n")
		for part in component.parts:
			copyright_file.store_string("Files:\n" + "\n".join(part.files) + "\nCopyright:\n" + "\n".join(part.copyright) + "\nLicense: " + str(part.license) + "\n\n")
	var licenses := Engine.get_license_info()
	var keys := licenses.keys()
	keys.sort()
	for key in keys:
		copyright_file.store_string("License text: " + str(key) + "\n" + str(licenses[key]) + "\n\n")
	license_file.close()
	copyright_file.close()
	print("ENGINE_NOTICES_PASS " + str(Engine.get_version_info().string))
	quit()
