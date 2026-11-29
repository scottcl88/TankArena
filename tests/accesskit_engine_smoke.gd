extends SceneTree

var elapsed := 0.0
var invoked := false
var finish_after := 0.0

func _initialize() -> void:
    if not AccessibilityServer.is_supported():
        push_error("Native accessibility driver is unavailable")
        quit(1)
        return
    root.title = "TankArena native accessibility probe"
    root.size = Vector2i(480, 180)
    var button := Button.new()
    button.text = "TankArena native accessibility action"
    button.accessibility_name = "TankArena native accessibility action"
    button.position = Vector2(30, 40)
    button.size = Vector2(400, 70)
    button.pressed.connect(_activated)
    root.add_child(button)
    print("ACCESSKIT_ENGINE_READY")

func _activated() -> void:
    invoked = true
    finish_after = elapsed + 0.5
    print("ACCESSKIT_ENGINE_INVOKE_PASS")

func _process(delta: float) -> bool:
    elapsed += delta
    if invoked and elapsed >= finish_after:
        quit(0)
    elif elapsed > 15.0:
        push_error("Native accessibility action timed out")
        quit(1)
    return false
