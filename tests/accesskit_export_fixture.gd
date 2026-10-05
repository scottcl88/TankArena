extends Node

var elapsed := 0.0
var invoked := false
var finish_after := 0.0

func _ready() -> void:
    if not AccessibilityServer.is_supported():
        push_error("Native accessibility driver is unavailable")
        get_tree().quit(1)
        return
    get_tree().root.title = "TankArena native accessibility probe"
    var button := Button.new()
    button.text = "TankArena native accessibility action"
    button.accessibility_name = button.text
    button.position = Vector2(30, 40)
    button.size = Vector2(400, 70)
    button.pressed.connect(_activated)
    add_child(button)
    print("ACCESSKIT_ENGINE_READY")

func _activated() -> void:
    invoked = true
    finish_after = elapsed + 0.5
    print("ACCESSKIT_ENGINE_INVOKE_PASS")

func _process(delta: float) -> void:
    elapsed += delta
    if invoked and elapsed >= finish_after:
        get_tree().quit(0)
    elif elapsed > 15.0:
        push_error("Native accessibility action timed out")
        get_tree().quit(1)
