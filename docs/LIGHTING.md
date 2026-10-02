# Arena daylight and readability — 2026-09-27

## Goal and diagnosis

The owner reported very dark shadows and poor visibility when facing away from the light. The previous environment selected `ambient_light_source = 3` (Sky) but had no Sky resource. Its ambient color/energy settings therefore did not provide reliable fill. Graphical captures on the pinned Mobile/D3D12 renderer show black wall, ramp, cover, and tank faces.

The overhaul uses bright stylized daylight with a stable minimum illumination from every direction. Shadows still communicate height and ground contact; they should not hide opponents or traversable geometry. No exposure adaptation or camera-mounted light changes visibility as the player turns.

## Editable settings

`config/arena_environment.tres` is shared-ready presentation configuration:

| Setting | Value |
|---|---|
| Background | Original procedural daylight sky |
| Sky top / horizon | `(0.25, 0.42, 0.64)` / `(0.68, 0.78, 0.88)` |
| Ground sky bottom / horizon | `(0.20, 0.25, 0.32)` / same horizon |
| Ambient source | Color (`2`), independent of sky irradiance |
| Ambient color / energy | `(0.82, 0.88, 1.0)` / `0.65` |
| Ambient sky contribution | `0.0`, so the explicit ambient settings actually apply |
| Reflections | Procedural sky (`2`) |
| Tonemap / exposure | Linear / `1.0` |

`scenes/bootstrap.tscn` supplies the lights and two material adjustments:

| Setting | Before | After |
|---|---|---|
| Sun rotation | `(-52, -32, 0)` | Unchanged |
| Sun color / energy | White / `1.15` | `(1.0, 0.95, 0.86)` / `0.9` |
| Sun shadow opacity / blur | Defaults `1.0` / `1.0` | `0.8` / `1.5` |
| Directional shadow distance | Default | Explicit `100` |
| Opposing fill | None | Rotation `(-35, 148, 0)`, color `(0.78, 0.87, 1.0)`, energy `0.3` |
| Fill specular / shadows / sky mode | — | `0.25` / disabled / Light Only (`2`) |
| Ground albedo | `(0.18, 0.23, 0.28)` | `(0.23, 0.28, 0.34)` |
| Boundary metallic / roughness | `0.18` / `0.42` | `0.08` / `0.68` |

The sky adds an original gradient and a valid reflection source. The warm key and cool fill preserve shape/color differences. Only the key casts shadows; the extra fill adds no second shadow map. No costly GI, baked lightmaps, external textures, high-end renderer change, or new dependency was introduced. This is a readability pass, not final art direction or a performance benchmark.

## Validation and owner review

Owner accepted this lighting playtest on 2026-09-27. Historical pending-review wording below describes the initial handoff; acceptance is now recorded. Subsequent player-view and shot-rule work is a separate playtest gate.

Pinned Godot .NET 4.7.2 and .NET SDK 10.0.401 confirmed. Graphical editor import passes. The normal launcher builds with zero warnings/errors and passes startup, 12 resizes, three maximize/minimize/restore cycles, and clean shutdown. Multi-view graphical captures cover north/south/east/west, the deck underside, and a close unprotected bot. Shaded surfaces retain color, the deck shadow remains distinguishable from the lit ground, and tank silhouette/face differences remain visible. The actual normal camera startup capture was also reviewed. Logs and before/after images are generated under `.godot/lighting-*`; the temporary capture script is a diagnostic artifact, not production gameplay code.

Restart the scene and play from all four directions. Drive under the deck, inspect cover from its shaded side, watch a moving bot, and check projectile/protection visibility. Judge whether brightness is comfortable and whether shadows still explain shapes. The owner accepted this lighting playtest; other GPUs/displays and sustained performance have not been evaluated.

No C# rules, movement, collisions, bot awareness, projectile behavior, radar colors, multiplayer logic, or gameplay tuning changed. All new sky/colors/light settings are project-authored using Godot primitives/resources. No new asset license or provenance concern; public name and source license remain undecided.
