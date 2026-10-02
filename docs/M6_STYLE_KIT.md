# M6 provisional style kit — shot surfaces, tank exterior, and arena

## Current direction

The owner rejected the first dark-rim/signal-rail design: its edges showed black lines and flashing, and the design itself felt wrong. That treatment is superseded. The owner accepted the simpler replacement on 2026-10-01. The requested direction is modern, fun, interesting, and simple.

The replacement uses soft rounded geometry, flat pastel color, open space, and plain dark text:

- **BANK:** one solid mint tile.
- **PASS:** three separated lavender bands, showing the arena through the gaps.
- **Warning:** steady amber on the current shape, with PASS SOON or BANK SOON naming the next rule.

Shape and words reinforce color. There is no decorative frame, pulsing, glow, or transparent layered box. Both sides use readable text. The fixed practice pair and changing multiplayer panel share this design.

## Implementation and limits

ShotPanelVisual builds closed rounded extrusions with opaque materials. Each tile has its own non-overlapping surface; labels sit clear of the face. This removes the old coplanar frame faces and translucent front/back sorting path. The original collider stays solid for tanks, including the visual gaps in PASS. All shells pass through the whole panel during that state, including its visible bands.

The 10-second cycle, five-second bank phase, one-second warning, and weapon rules remain unchanged. Small multiplayer phase updates now use reliable delivery after repeated graphical checks showed unreliable updates could skip the warning. Network delay/backlog can still delay display; cross-machine validation remains deferred.

All geometry and colors are project-authored using installed Godot APIs. No external assets, fonts, packages, or competitor material were introduced.

## Tank exterior trial

The first shared exterior was better than the original prototype to the owner, but its round side runners, domed canopy, and pale muzzle tip felt cartoonish and goofy. That visual trial was not accepted. The owner asked for a fun, modern, simple design with more grounded tank features and a tank-serious tone.

The revised shared exterior for practice, bot, target, and multiplayer tanks has a sloped chamfered hull, a faceted turret housing, a gun collar and dark muzzle sleeve, and a small top hatch. The turret carries the identity/radar color; the hull mixes that color with matte slate, while tracks and gun are neutral. This keeps players distinguishable without making the whole vehicle brightly toy-colored. Geometry remains intentionally simple and original. These are visual cues, not a move toward armor simulation, realistic warfare, or military markings.

The owner found the angular direction better but said the first dark track blocks looked glitchy and did not read as tracks. The current iteration replaces each overlapping track/guard pair with one closed dark belt shaped around the front and rear, plus four visible road wheels on the outer side. Wheels intersect the belt in depth rather than sharing its face plane. There are no layered guards or coplanar trim strips. The previous artifacts were reported by the owner; the exact cause was not proven from the still captures.

`TankExteriorVisual` generates opaque primitive meshes at scene startup, with roughness 0.83 and metallic 0.06. The main hull is about 2.16 units wide and 3.10 units long; tracks extend a little beyond the player/bot collision width. The gun sleeve reaches about 2.15 units forward while the existing muzzle remains at 2.35. The static target keeps its smaller collider, so its shared visual may exceed that collider slightly. Collision boxes, first-person camera, muzzle origin, shot rules, movement, and network messages remain unchanged. The local tank remains hidden from its own camera.

Front, side, rear, and six sampled views from a 120-frame camera orbit under the accepted lighting show the belt and wheels from all directions without visible edge flashing in those captures. Pinned build/gameplay checks, graphical practice shot/radar, and a graphical two-client roster check pass. The owner accepted the track iteration as good enough for now on 2026-10-01. Color balance and small-scale opponent readability can still be refined. No external models, textures, fonts, packages, or competitor material were introduced.

## Validation and next review

Build/gameplay checks, graphical practice shot checks, editor import/main startup, and camera-sweep captures support the shot-surface replacement. The prior visual pass was not accepted despite its automated checks; the revised shot surfaces were accepted after owner playtest. Static captures alone cannot establish how the new tank exterior reads during a moving fight.

## Mixed surfaces and arena rhythm candidate

On 2026-10-01 the owner selected a **mix** of changing and fixed BANK/PASS surfaces as the M6 direction. The changing six-unit panel remains in the east lane in practice and multiplayer. A permanent fixed mint BANK/lavender PASS pair now occupies the west lane in both scenes. In practice, F4 still swaps only the east lane into a fixed pair for a direct comparison; the west pair stays active. The same physical shot rules, collision, radar tagging, server-owned east phase, and multiplayer protocol remain in place.

The shared original obstacle course now uses a quiet material order: slate ground, blue-grey perimeter, neutral cover, warm stone ramps/deck, muted clay jump pads, and restrained teal ricochet walls. The bright mint/lavender panel faces remain the strongest arena-rule accents. Roughness is 0.8–0.9 on the course, ground, and boundary, with almost no metallic wall response. Existing lane lines were raised from 0.008 to 0.025 units above ground to keep their thin visual from fighting the ground surface. These are presentation values, not new combat tuning; no colliders or shot behavior changed.

Three original practice layouts are now selectable with F6: **Circuit** (the original obstacle course), **Causeway** (a northern central deck with split side approaches), and **Switchback** (a southern deck and opposing angled banks). The two new layouts reuse project-authored colliders and materials through scene inheritance, then place them at distinct positions. The same changing east panel and fixed west pair span all three. F6 reloads practice, including player/bot state and phase; it is a test gallery, not a menu or persistent map preference. M7 now supports server-selected Circuit, Causeway, and Switchback before client admission. Optional saved server rotation now cycles these layouts between rounds; rotation is now owner accepted at prototype quality.

Pinned restore/build/gameplay checks pass with zero warnings/errors. Headless fixed-surface shots confirm both west rules and the existing F4 east comparison. The three-process network phase regression confirms physical west BANK/PASS shots on the server and the mixed scene on two clients. Matching Godot editor import and 600-frame main-scene run pass. Headless and graphical map-gallery checks confirm all three layouts load, player/bot starts and at least five authored respawn markers remain clear, and the practice bot can route between them; overhead captures were inspected. The existing practice encounter and three-process network-bot regressions pass with the new west pair. The graphical startup/resize regression and first-person capture pass. These checks do not replace driving/aiming playtests from tank height.

At this implementation checkpoint, the mixed placement, material pass, and two new layouts awaited owner playtesting. The owner subsequently accepted them; the later ground/perimeter and completely fixed-target correction below is now owner-playtest accepted. No external asset, model, texture, font, package, or competitor material was introduced. The public name, final brand, and fresh-player identity check remain later release/audience gates.

## Final ground/perimeter and practice-target candidate

The owner subsequently accepted the mixed placement and practice layouts. A new polish pass puts broad soft seams and slight panel variation directly into the ground and perimeter materials, shared by practice and multiplayer. Ground panels are 8×8 units; wall panels are 8×3.2 units. The joints are low contrast and softly edged. This is original procedural shading with no overlay meshes, textures, or third-party material. The perimeter has a quiet upper band, while the bright BANK/PASS faces remain the primary rule cues. A first-person still was inspected; motion readability and absence of flicker need the owner's in-game review.

The first target-fire candidate let the three pink practice targets turn toward a visible player and fire occasional standard shells. The owner rejected that turning behavior; the fixed-heading correction below supersedes it. The project-authored targets use the existing shell visuals, sound cues, radar, and hit rules. No decorative animation, military detail, or external asset was added.

## Owner correction: calm floor and fully fixed targets

The owner saw distracting lines near the map center and clarified that stationary targets must not rotate at all. The two long raised lane-marking meshes were the bright center lines, so they are removed from the shared course and all three layouts. The ground's material grid is also disabled. It now has only smooth, low-frequency procedural color/roughness variation, with no floor joints or tile boundaries. The perimeter retains soft vertical panel divisions and gains subtle mottling, a shaded lower base, and a lighter upper cap. All detail remains in one opaque material on existing meshes; no coplanar overlays or external textures were added.

Targets now keep their complete authored transform fixed throughout a life. They shoot at randomized intervals along their placed heading, without player tracking or aiming. This preserves a little practice-arena activity while leaving the roaming bot as the moving opponent. A focused physics test checks the full transform every tick until a live shell fires. The revised first-person render shows no long bright markings or ground grid; the owner subsequently accepted this visual and fixed-target pass on 2026-10-01.
