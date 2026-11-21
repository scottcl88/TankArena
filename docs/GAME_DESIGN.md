# TankArena — Game Design v0.1

## Scope of this document

This defines the first gameplay prototype and establishes design direction. Numerical values are independently selected and deliberately tunable.

The M3 practice prototype is owner-playtest accepted as fun on 2026-09-27. M4 multiplayer foundation is complete at prototype quality; M5's local complete-match prototype led to M6 work at the owner's direction on 2026-09-29. Cross-machine/group testing is deferred. `docs/PROJECT_STATUS.md` records implemented behavior and verification state; the values below describe the prototype baseline, not promises of final balance.

M5's locally validated FFA preview adds server-owned kills/deaths and a three-minute or first-to-five round. A unique kill leader wins; ties and zero-kill rounds draw. An eight-second result break leads to an automatic rematch with reset scores, authored spawn positions, and renewed protection. These values remain tunable. The owner accepted M6 click firing, the changing shot surface in practice and multiplayer, the fixed bank/pass practice comparison, the simpler shot-surface look, and the revised tank-serious exterior as provisional baselines.

## Core loop

> Move → read arena/radar → predict → aim → fire → dodge/jump → exploit geometry → destroy/be destroyed → respawn → repeat.

Matches should feel quick and playful rather than tactical-military or progression-heavy.

## Player tank

### Input

Initial keyboard/mouse scheme:

- `W`: forward
- `S`: reverse
- `A`: optionally rotate chassis left
- `D`: optionally rotate chassis right
- `Mouse X`: steer the entire tank
- `Mouse Y`: unused for aiming in the initial prototype
- `Left Mouse`: fire once per click; holding does not repeat
- `Space`: jump

Future input remapping and controller support are expected, but not required for the earliest combat prototype.

### Movement principles

- No standard left/right strafing.
- Acceleration should be noticeable but quick enough for arcade play.
- Reverse should be useful but slower than forward movement.
- Chassis, turret, barrel, and view share one fixed-forward centerline.
- Turning must be precise enough for deliberate dodging without making the tank feel weightless or twitchy.
- The tank should feel like an arena vehicle, not a simulated multi-ton armored vehicle.

Initial tuning ranges to test rather than hard requirements:

- 0 → full forward speed: approximately `0.6–0.9 s`
- full speed → stop: approximately `0.4–0.7 s`
- reverse maximum: approximately `60–70%` of forward maximum

Expose movement constants centrally so they can be tuned rapidly.

## Jumping

Jumping is a core mechanic, not a novelty.

Goals:

- dodge visible incoming projectiles;
- reach suitable geometry;
- create commitment/risk while airborne;
- preserve horizontal momentum;
- use a consistent, learnable arc.

Initial behavior:

- predictable jump impulse;
- horizontal momentum retained;
- limited/no major in-air directional correction at first;
- normal aiming/firing behavior can be tested while airborne;
- landing should be readable and controllable.

Do not apply realistic tank constraints to jumping.

## Camera and turret

Primary balance target: first-person or near-turret-height tank perspective.

- Mouse yaw steers the entire tank while the turret, barrel, and view remain centered.
- There is no independent horizontal or vertical weapon/view aiming in the initial prototype.
- A player can reverse while keeping aim aligned with the tank's facing direction.
- Camera motion should prioritize readability and comfort over simulated suspension.
- Avoid excessive shake/head-bob.

The owner requested a clearer player view after accepting the lighting overhaul. The local camera now hides its own chassis/turret/barrel meshes using a dedicated visual layer, while external cameras still see the complete tank. Camera transform, FOV, muzzle height/position, and fixed-forward steering remain unchanged. A small outlined dot projects a point 24 units down the muzzle centerline; it is a reference aiming cue, not a guaranteed impact point at every depth. It does not raycast opponents or reveal hidden targets. The owner accepted this presentation on 2026-09-27.

A third-person chase view may be prototyped later. Because seeing around geometry changes combat information, it may ultimately be a server/ruleset option rather than universally enabled.

## Standard projectile

Prototype shell principles:

- visible travel time;
- straight initial trajectory;
- finite lifetime/range;
- readable speed;
- collision with tanks and suitable world geometry;
- ricochet from solid world geometry, with explicitly authored pass-through where needed;
- no normal ballistic gravity in the first prototype;
- server-authoritative when multiplayer arrives.

An original bottom-center firing HUD displays available shot slots, amber lifetime recovery while shells fly, a short cycling bar, and a maximum-wait estimate when full. Impact or expiry returns a slot; an impact may return it earlier than the estimate.

The current player prototype permits four active projectiles with a `0.12 s` cooldown. The practice bot uses two active projectiles with a `0.65 s` cooldown. These original test values intentionally make player shooting frequent and visible; they remain subject to playtesting and must not be justified by another game's exact limits.

Owner-directed M6 input revision on 2026-09-29: each left-click requests one shot in both practice and multiplayer. Mouse recapture does not fire. Cooldown and active-shot limits still decide whether a click succeeds. The multiplayer server receives a reliable click request and remains authoritative for the shot; ordinary movement continues through its separate input channel. The owner accepted this control change in playtesting.

## Ricochet

Ricochet is a core source of mastery.

General implementation can use standard vector reflection math. We are implementing our own behavior/tuning, not reproducing another game's source-level implementation.

Design goals:

- ricochets are predictable enough to learn;
- surfaces clearly communicate whether shots reflect or pass through;
- a player can intentionally set up indirect shots;
- shots should not bounce forever;
- map makers can later use geometry to create intentional trick-shot opportunities.

Owner direction on 2026-09-27: world objects never absorb shots. All ordinary solid world geometry now reflects, including cover, ramps, decks, floor, panels, and outer walls. Decorative objects without collision pass shots through. A `RicochetSurface` can explicitly opt into `ProjectilesPassThrough` while retaining tank collision. Player and bot resources use `MaxRicochets = -1`, allowing reflection until the unchanged three-second lifetime expires. If a future ruleset selects a finite bounce limit, shells pass through world geometry after exhausting it instead of being absorbed. Tank impacts still use the existing one-hit/protection rules and finish the shell. Live ricochets/pass-through retain their shot slots until a tank impact, expiry, or explicit cleanup. The owner accepted this behavior on 2026-09-27.

The first M6 identity test adds one clearly marked phase panel in the east lane. It remains solid for tanks. Shells bank off it for five seconds, then pass through for five seconds; a one-second amber `PASS SOON` or `BANK SOON` warning precedes each transition, and text/color indicate the current rule. The physical shell rule changes at the transition; no shot is absorbed. The owner liked it in practice and multiplayer. The multiplayer server's phase determines physical shots while clients mirror its display. Practice has an F4 alternative in the same lane: permanent mint `BANK` and lavender `PASS` halves, both solid for tanks. The owner likes that comparison too; neither layout is selected as TankArena's signature yet. Both now use the shared rounded tile/band treatment in `M6_STYLE_KIT.md`, replacing the rejected rim/signal design.

The owner subsequently selected a mix of the two rules for the M6 candidate: the east changing panel plus an always-present fixed BANK/PASS pair in the west lane, in both practice and multiplayer. F4 still changes the east panel only for comparison. Practice also offers three original obstacle layouts with F6, retaining those surfaces. The owner accepted this mixed/layout candidate as fun on 2026-10-01; final balance and identity remain open. M7 now supports those layouts through server-selected startup maps; clients load the choice before spawning. Rotation remains separate. The three stationary practice targets can fire occasional ordinary shells, but the owner's correction requires them to keep their placed orientation completely fixed. They do not sense or aim at the player; their shots follow their authored headings. The owner accepted this fixed-heading cadence and visual polish on 2026-10-01.

## Damage and destruction

Initial default:

> One normal projectile hit destroys a normal tank.

Why:

- creates clear tension;
- makes dodging and prediction meaningful;
- keeps rules simple;
- avoids health-bar attrition;
- supports fast arcade rhythm.

Future shields/survival effects should be explicit special mechanics, not a reason to add universal RPG-like health scaling.

## Respawn

The solo bot checks placement against the active arena at startup, after destruction, and when recovering from out-of-bounds movement. If every permitted respawn marker is blocked, it waits until one clears.

Target initial delay: approximately `2 seconds`, subject to playtesting.

Respawn should feel fast enough that death encourages another attempt.

The current prototype adds approximately `2 seconds` of visible spawn protection. A protected tank can move immediately, cannot be destroyed by a projectile, and forfeits protection by firing. The practice bot withholds deliberate fire while the player is protected.

Player and bot respawns select among six authored ground-level markers checked for collision clearance and support. Ranking favors at least 24 units from the opponent, cover, a different marker, and distance from active shells. Initial player/bot separation is about 57 units. Bounds recovery returns to the latest selected safe transform. A recovery guard returns a live tank to its safe transform if it falls below `Y = -10` or moves more than `100` planar world units from that spawn. This is a prototype safety net, not a final spawn-selection algorithm.

The ordering/collision safeguards passed the local regression gate and owner playtesting. Retain the checklist in `docs/PROJECT_STATUS.md` for future behavior changes.

## Radar

Radar is a primary combat instrument rather than a decorative minimap.

Initial information:

- own tank;
- opponents;
- projectiles;
- major arena geometry/walls;
- eventually teams/objectives;
- useful vertical/elevation cues when needed.

Desired mastery progression:

- beginners mostly watch the world;
- experienced players combine world view and radar information.

Radar should be readable at a glance and should not become a giant dashboard of unnecessary information.

The accepted practice radar is now reused in the M5 multiplayer client. It tracks the local tank's heading and shows replicated opponents, bot, shells, and tagged geometry within the existing 36-unit range. The owner accepted the multiplayer radar, visual feedback, protected-hit/sound preview, and the same feedback in practice; elevation/team/objective cues remain future work. Cross-machine and fresh-player match clarity still require group play.

## First arena

The first arena should be intentionally simple and built from original primitives.

Include:

- outer boundaries;
- several boxes/walls;
- ramps;
- a small raised area or central platform;
- open lanes;
- geometry intentionally suitable for testing ricochets and jumping.

Do not spend significant time on art before movement/combat feel is validated.

## Bots

Bots are product-critical because low-concurrency multiplayer games must remain playable.

Prototype bot should use conventional game AI, not machine learning.

Early behavior:

1. locate opponent;
2. move toward/useful position;
3. determine line of sight;
4. aim with imperfect prediction;
5. fire;
6. react imperfectly to obvious incoming projectiles;
7. respawn and continue.

Current implemented subset:

- acquire the player through 28-unit/140-degree forward sight and line of sight;
- wait 0.9 seconds before engaging; sample aim every 0.45 seconds with seeded ±6-degree error;
- search only the last observed position for up to 1.8 seconds after losing sight, then patrol authored points;
- turn and approach/retreat using the same intent and motor contracts as the player;
- raycast for line of sight;
- fire only while visible and within a tunable heading tolerance;
- avoid deliberately firing at a spawn-protected player;
- use the same one-hit destruction, protection, respawn, projectile, and ricochet rules;
- follow collider-aware ground routes around static obstacles, with existing stuck recovery as a fallback;
- jump to dodge visible collision-course shells using shared player motor physics: 0.18-second reaction, 80% notice chance, 1.25-second cooldown, and ground/ceiling/landing checks;
- expose intent/collision/lifecycle/navigation/dodge telemetry in the F3 overlay.

M3 accepted on 2026-09-27; ongoing playtesting may revisit:

- owner playtest and tuning of ground pathfinding, jump dodges, stuck recovery, and overall bot difficulty;
- owner acceptance of the implemented delayed, imperfect jump response to visible incoming projectiles;
- balance and regression playtesting.

Difficulty can later modify:

- reaction delay;
- aim error;
- prediction quality;
- dodge/jump timing;
- map/radar awareness;
- ricochet awareness.

A 0-human or 1-human environment must eventually remain useful/fun.

## Initial modes

### Prototype mode: FFA

The earliest playable mode is simple free-for-all combat.

Requirements later in the prototype:

- kill scoring;
- deaths;
- scoreboard;
- match timer or target score;
- match end/restart.

### First major mode: two-team CTF

After core combat/networking works:

- Red vs Blue initially;
- take enemy flag;
- return it to appropriate capture condition/base;
- clear team colors and objectives;
- simple rules before introducing four-team variants.

### Future rotating/special mode

A third mode can arrive later, inspired by the *concept* of asymmetrical hunted/king-style play, but should receive its own rules, identity, terminology, and implementation.

## Powerup philosophy

Powerups should alter player behavior and tactical possibilities.

Avoid small generic numeric bonuses such as:

- +7% damage;
- +4% critical chance;
- +10% armor.

Working prototype concepts (names are temporary and must receive originality/branding review):

| Working name | Behavior concept |
|---|---|
| Seeker | projectile bends/homes toward a target under constrained rules |
| Beam | very fast/near-instant straight shot |
| Scatter | fires multiple projectiles in a spread |
| Phantom | temporarily changes opponent/radar detection behavior |
| Phase | allows passage through specifically designated geometry |
| Bounce+ | increases ricochet capability |
| Boost | materially changes movement speed/acceleration |
| Skyhop | materially changes jump ability |

These concepts are placeholders, not a launch roster and not final names. Test whether they create interesting decisions.

## Map authoring direction

Maps should eventually be data-driven rather than hard-coded Godot scenes only.

Core building primitives may include:

- box;
- wall;
- ramp;
- pyramid;
- platform;
- arch;
- cylinder;
- teleporter;
- team base;
- spawn;
- objective;
- death/hazard zone;
- physics/rules zone;
- decorative mesh reference.

A future editor should support:

> Create → Test immediately → Invite friends → Publish.

Blender should not be required to make a fun basic map.

## Ruleset direction

Server/game rules should progressively become data-driven and validated.

Conceptual examples:

- jumping on/off;
- jump multiplier;
- projectile count;
- projectile speed;
- ricochet enabled/disabled;
- match mode;
- team count;
- bot settings;
- powerup selection/spawn rates;
- map rotation.

This should allow communities to create experiences without requiring a brand-new hard-coded game mode for every variation.

## Playtest questions

At the first real checkpoint, put the game in front of people without explaining its inspirations and observe:

- Do they understand movement quickly?
- Do they understand why they died?
- Does aiming feel controllable?
- Does radar become useful rather than overwhelming?
- Are ricochets perceived as clever/predictable rather than random?
- Is jumping satisfying and readable?
- Is death annoying or funny/cheap enough?
- Do people immediately want another match?
- Do players begin discovering tricks naturally?
- Does social banter emerge?

Do not build platform complexity to compensate for combat that is not yet fun.

## M9 normal player flow

Solo defaults to open-ended **Practice**. The optional **Bot Duel** uses the same three arena layouts and awards a point when a player or the mobile bot knocks out the other. Bank shots earn one point and receive a distinct cue. Stationary targets stay active as arena hazards. The first to three points wins, and the result screen offers a same-arena rematch with fresh scores or a return to the title. F6 during play moves to the next arena in the same mode with fresh scores.

Launch into the title menu. Play Solo immediately loads the accepted practice arena. Host a Match selects a shipped map/port and starts playing in the same window; one bot fills the match until a second human joins. Join a Match uses an address/port or saved address. Escape releases the mouse and exposes Return to menu; leaving a hosted match also shuts it down. Controls and Quit are available on the title. The next source slice adds Settings (fullscreen, volume, mouse sensitivity) and a dismissible first-run guide; it is unbuilt/unplaytested under the no-build session restriction. Defaults preserve accepted controls, camera and sound. Settings is a player preference, not a server-rule change. See PLAYER_SETTINGS.md; packaged and settings validation remain open. Practice navigation/jump-dodge and the simpler server bot remain distinct.

Settings is now also reachable after Escape in solo and multiplayer as unvalidated source. The arena continues while it is open, with an explicit reminder. Local controls remain suppressed until the overlay closes and the player clicks the arena to resume; existing momentum may coast. A respawn/map change must not recapture the cursor behind Settings. The host's LAN invite separates address and port and allows address-only copying; Join starts empty, explains those fields and offers retry guidance. Local-only matches do not advertise joining from other computers. No automatic firewall change or public matchmaking claim is introduced. These entry/control refinements preserve combat physics and require the deferred regression/owner/package playtests.

When a LAN host has multiple eligible addresses, Address to share appears after Escape so the player can choose an alternative for their friend's network. The first candidate remains the default; the game does not guess which network is reachable. Copy address confirms briefly and keeps the port separate. Choices disappear for local-only/no-address or single-address matches and reset when hosting ends. These presentation refinements do not alter server binding, combat or tuning; owner testing with real adapters and another computer remains open.
