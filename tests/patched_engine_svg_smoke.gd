extends SceneTree

func _initialize() -> void:
	var version := Engine.get_version_info()
	if version.get("build", "") != "tankarena-svg2" or version.get("hash", "") != "ed1daf0bf001b61586d9930840f2f1394092c079":
		push_error("SVG regression fixture requires the isolated reviewed patched engine.")
		quit(1)
		return
	var trusted := '<svg xmlns="http://www.w3.org/2000/svg" width="16" height="16"><rect width="16" height="16" fill="#ff0000"/></svg>'
	for buffer in [trusted.to_utf8_buffer(), '<svg xmlns="http://www.w3.org/2000/svg" width="16" height="16"/>'.to_utf8_buffer()]:
		var image := Image.new()
		if image.load_svg_from_buffer(buffer) != OK or image.get_width() != 16 or image.get_height() != 16:
			push_error("Trusted SVG failed to load at the expected dimensions.")
			quit(1)
			return
	var red := Image.new()
	red.load_svg_from_buffer(trusted.to_utf8_buffer())
	if not red.get_pixel(8, 8).is_equal_approx(Color.RED):
		push_error("Trusted SVG pixel did not render red.")
		quit(1)
		return
	# These are generic original bounded XML buffers, not image assets or executable mods.
	# Run only in this candidate process; never send them to the official installed engine.
	var buffers := [
		PackedByteArray([60, 115, 118, 103, 0, 47, 62]),
		PackedByteArray([60, 115, 118, 103, 0, 32, 47, 62]),
		PackedByteArray([60, 115, 118, 103, 0, 0, 47, 62]),
		"<svg/>".to_utf8_buffer(),
		"<svg".to_utf8_buffer(),
		PackedByteArray(),
	]
	for index in buffers.size():
		print("PATCHED_SVG_EXPECTED_INVALID_BEGIN case=", index)
		var image := Image.new()
		var error := image.load_svg_from_buffer(buffers[index])
		# ThorVG explicitly defaults dimensionless documents to 1 x 1. A failed
		# size query must be rejected, rather than allocating from unwritten values.
		if (error == OK and image.get_size() != Vector2i(1, 1)) or (error != OK and not image.is_empty()):
			push_error("Dimensionless SVG produced unexpected canvas dimensions.")
			quit(1)
			return
		print("PATCHED_SVG_EXPECTED_INVALID_END case=", index, " result=", error, " size=", image.get_size())
		var recovery := Image.new()
		if recovery.load_svg_from_buffer(trusted.to_utf8_buffer()) != OK or not recovery.get_pixel(8, 8).is_equal_approx(Color.RED):
			push_error("Trusted SVG failed after bounded malformed input.")
			quit(1)
			return
	print("PATCHED_ENGINE_SVG_PASS trusted=2 renderedPixel=red boundedInvalid=", buffers.size())
	quit(0)
