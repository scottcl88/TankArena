# TankArena — Technical Architecture v0.1

## Goals

Build the smallest architecture that can prove the combat loop while preserving a path to authoritative multiplayer, creator content, and community servers.

The architecture should be understandable by a small team/solo maintainer with AI assistance.

## Technology baseline

### Engine

Godot .NET `4.7.2`, pinned by `Godot.NET.Sdk/4.7.2` in `TankArena.csproj` and the `4.7` feature marker in `project.godot`.

### Language

- .NET SDK `10.0.401`, pinned with roll-forward disabled in `global.json`;
- target framework `net10.0` for the game and deterministic tests;
- C# `12.0` explicitly selected in both projects.

Toolchain upgrades are reviewed changes. Do not infer a replacement version from whichever SDK happens to be installed.

### Dedicated server

Godot headless/dedicated-server export is the intended early multiplayer approach.

### 3D content

- original Godot primitives for earliest work;
- Blender for purpose-built original models later;
- third-party assets only with approved provenance/license.

### Repository

One repository initially.

Current project layout:

```text
/
├── AGENTS.md
├── README.md
├── LOCAL_CONTINUATION_PROMPT.md
├── TankArena.csproj
├── global.json
├── project.godot
├── config/                  # centralized Godot Resource tuning
├── docs/
│   ├── PROJECT_STATUS.md     # current implementation/verification handoff
│   └── WINDOWS_LOCAL_SETUP.md
├── scenes/                  # bootstrap, arena, tanks, projectile
├── src/
│   ├── gameplay/            # intent, movement, weapons, combat, bot rules
│   └── presentation/        # radar and debug overlay
└── tests/TankArena.Gameplay.Tests/
```

Generated `.godot`, `bin`, `obj`, and local IDE folders are ignored and should not be included in handoff archives.

## First-prototype component direction

Implemented prototype component direction:

```text
PlayerTank (CharacterBody3D / TankMotor)
 ├── TankInputReader → TankInputIntent
 ├── TankWeapon
 ├── TankDamageReceiver
 ├── PlayerTankLifecycle
 ├── fixed-forward ViewController
 └── primitive visuals/collision

PracticeBot (CharacterBody3D / same TankMotor)
 ├── BotController → TankInputIntent
 ├── same TankWeapon + projectile rules
 ├── same TankDamageReceiver
 └── BotTankLifecycle

StandardProjectile
 ├── finite movement/lifetime
 ├── one-hit damage dispatch
 └── world reflection by default; explicit pass-through via RicochetSurface

Bootstrap
 ├── primitive Arena + obstacle course + safe spawn marker
 ├── ArenaRadar (read-only tagged-node observer)
 └── TankMovementDebugOverlay (F3 diagnostics)
```

There is deliberately no independent turret component: the owner selected a fixed-forward turret/barrel/view with whole-tank steering. The two lifecycle components call a small shared `ArenaSpawnSelector` on respawn. It checks authored markers against scene physics and ranks them with pure `SpawnSelectionRules`. This is deliberately limited to the current arena, not a generalized match spawn framework. `BotAwarenessRules` stores only sampled visible positions; the controller combines it with patrol markers and the existing recovery rules. `WeaponStatusHud` observes weapon slot/lifetime telemetry without changing firing rules.

`ArenaNavigation` samples static collider clearance into a bounded ground grid and delegates original A* decisions to pure `BotPathRules`. Physics sweeps shorten the route; `BotController` follows it through the same movement intent and motor. It never supplies hidden target positions to navigation. `BotThreatRules` estimates imminent shell intersections from relative velocity; `BotDodgeRules` enforces delayed, imperfect, rate-limited jump decisions. A full jump-envelope sweep rejects ceilings/unsafe landing routes before ordinary jump intent is emitted. These are small prototype components, not elevated navigation, crowd avoidance, or future map-format commitments.

### Input and authority seam

`ITankIntentSource` exposes a physics-tick `TankInputIntent`. Both `TankInputReader` and `BotController` produce this same constrained intent, while `TankMotor` and `TankWeapon` consume it. Scene nodes own the current local authoritative state.

This seam keeps later server-authoritative input transport feasible without implementing networking now. It does not guarantee deterministic cross-machine Godot physics; that problem is intentionally deferred to M4 measurement and design.

### Tuning seam

Gameplay values live in typed `Resource` classes and obvious `.tres` instances under `/config`:

- `TankMovementTuning` / `tank_movement_default.tres`;
- `TankAimTuning` / `tank_aim_default.tres`;
- `TankWeaponTuning` / player and bot weapon resources;
- `TankLifecycleTuning` / `tank_lifecycle_default.tres`;
- `BotControllerTuning` / `bot_default.tres`;
- `RadarTuning` / `radar_default.tres`.

Pure rule/math classes cover deterministic calculations worth testing. Godot scene physics and game feel remain playtest responsibilities.

### Lifecycle and collision invariants

`TankDamageReceiver` owns destroyed/protected state and collision visibility. Player/bot lifecycle components own control suspension and safe-transform restoration.

On respawn, collision re-enabling is deferred by Godot. Lifecycle completion is therefore also deferred before movement and firing are restored. The motor validates an enabled collision shape plus non-zero layer/mask during startup. A bounds guard restores tanks that fall outside the prototype arena.

These safeguards passed local regression validation and owner playtesting recorded in `PROJECT_STATUS.md`; retain the checks after future lifecycle changes.

## Simulation vs presentation

The local player meshes use visual layer 20 and its camera excludes that layer. Other cameras retain their normal cull mask. This hides the oversized self silhouette without modifying physical shape, camera placement, or the muzzle. `FixedForwardAimMarker` projects a reference point on the muzzle centerline without physics queries. Multiplayer work must assign this reserved layer only to the owning client's tank, not every remote tank.

Standard shells no longer terminate on world geometry. Generic world impacts reflect; `RicochetSurface.ProjectilesPassThrough` allows tank-blocking but shot-transmitting geometry. Default bounce budget -1 permits reflection until expiry. Finite exhausted budgets pass through, using per-shell collision exceptions. Launch still sweeps chamber-to-muzzle; initial overlaps with world geometry pass out of that body because no impact normal exists. Tank hits finish the shell normally. A fixed 16-collision work budget bounds each movement call; exceptionally dense geometry can discard the remaining motion for that tick but cannot absorb the shell. No collision layer/mask or physical map changes are required.

Arena lighting is presentation-only. `config/arena_environment.tres` contains the reusable procedural daylight sky, explicit color ambient illumination, sky reflections, and exposure. `Bootstrap/Sun` supplies the one shadow-casting key light; `Bootstrap/SkyFill` is an opposing, unshadowed, light-only directional fill. This keeps shaded geometry readable without baked assets, GI infrastructure, camera-mounted lighting, or gameplay visibility changes. Future multiplayer arenas should reuse this environment and light setup. See `docs/LIGHTING.md` for tuning and validation.

Where practical, keep these concepts distinct:

### Simulation / rules

- movement rules and tunable constants;
- projectile state;
- hit/destruction rules;
- scores;
- spawn rules;
- match rules;
- ruleset configuration.

### Presentation

- camera effects;
- particles;
- sound;
- UI;
- animation;
- cosmetic visuals;
- client-only smoothing.

This separation becomes especially important when a headless server is introduced.

## Multiplayer authority direction

When multiplayer begins:

> Client sends intent/input; server determines authoritative game outcomes.

The server should ultimately own or validate:

- player movement/state;
- projectile creation;
- projectile collision/hits;
- destruction;
- respawning;
- powerup acquisition/effects;
- score;
- objectives;
- match results.

Clients may predict/smooth presentation to reduce perceived latency, but clients must not be trusted to declare hits or scores.

Expected pattern:

```text
Client input
    ↓
local prediction where appropriate
    ↓
Server authoritative simulation
    ↓
state/snapshots/events
    ↓
Client reconciliation + interpolation/presentation
```

Do not implement peer-authoritative competitive outcomes as a shortcut.

## Networking implementation sequence

The owner accepted local combat as fun on 2026-09-27 and later accepted each M4 networking step. M4 is complete at prototype quality after local eight-human integration; the sequence below records how its implementation was built.

`scenes/connection_test.tscn` is a separate experiment, leaving `bootstrap.tscn` as the accepted practice default. `ConnectionSession` owns one ENet peer and the SceneMultiplayer compatibility callback. The eight-byte hello contains an original game marker and protocol version 6. Object decoding and peer relaying are disabled; client-declared state, accounts, and new packages are absent. Compatibility is not identity authentication. The server defaults to loopback, caps clients at eight, and limits authentication to five seconds; clients also have a five-second initial connection timeout. Shutdown notifies connected peers before closing the transport. ENet dead-peer detection is bounded to five seconds. `ConnectionScreen` observes status and offers join, local host, disconnect, and return to practice. Command-line startup and separate-process tests use the same session component. The shipped launcher opens `scenes/multiplayer.tscn`. Its `NetworkPlayerRoster` instantiates a separate original static-world snapshot and primitive network tank scene. `PlayerSpawnSlots` maintains bounded peer-to-slot assignments; physics clearance and support are checked on the server. Reliable snapshots carry only peer IDs and authored slot indices. Only remote server 1 may update client mirrors, and client RPCs cannot change server assignments. Server collision remains authoritative; client tanks only present the roster. Disconnect/reset removes entities. The server now runs the accepted `TankMotor` through a `NetworkTankIntent` source. `NetworkMovement` prepares buffered intent before the motor tick and broadcasts the previous completed motor state every third tick. Pure `NetworkIntentBuffer` bounds sequence/rate/axes/yaw and neutralizes stale input. The buffer consumes jump/yaw once and retains axes only until timeout; it cannot advance simulation with a client timestep. Client automatic motor processing stays disabled. `NetworkMovement` manually predicts the own tank using the accepted simulation step, with layer-2/mask-1 static-world collision. Remote colliders stay disabled. Snapshots carry position/yaw/velocity/forward-speed/grounding and applied-sequence acknowledgements. They are validated and queued to the physics tick; the local body restores server state and replays a bounded history of unacknowledged commands. A short translation-only camera correction preserves fixed-forward yaw; large errors/contacts clear it. Remote bodies render from a 100 ms buffered timeline, using short-path yaw and no extrapolation. Buffers and correction state are bounded and cleared on removal/disconnect. Blank-area multiplayer GUI ignores mouse events so the real input reader receives steering. Protocol 6 and three application channels separate reliable roster/combat from ordered unreliable intent/state. Interpolation and prediction/reconciliation are owner-playtest accepted. `NetworkCombat` configures server-only weapons and damage lifecycles, reuses the physical standard projectile, and transmits bounded reliable full combat snapshots at 20 Hz and on transitions. Fire is held intent with the same sequence/rate/timeout checks as movement. Replicas contain meshes/lights only and blend received shell poses over 50 ms; they cannot decide hits. Tank life revisions accompany movement snapshots, clear pending commands/playback/camera correction at death/respawn, and exclude delayed previous-life updates. A prediction sequence floor prevents old commands from re-entering cleared history. Server placement checks marker clearance/support, ranks opponent distance and nearby shell clearance, and waits if every marker is blocked. Out-of-bounds tanks follow the authoritative destruction/respawn lifecycle. Disconnect removes owned shells; reset clears combat mirrors. Practice uses the same weapon/damage components with their original defaults. Actual local delay/jitter/loss and partition checks now pass. A reliable client-ready confirmation gates player admission and gameplay broadcasts after both sides complete authentication; unready peers expire after five seconds. Established ENet peers use a five-second reliable acknowledgement grace; stale movement input still neutralizes after 0.25 seconds. The original bounded diagnostic UDP relay has no role in normal gameplay. A server-only `NetworkBotController` now emits ordinary tank intent for one filler bot when a single human is present. It shares network player motor/weapon/damage and snapshot replication; no client bot simulation or hit authority is added. The roster removes it before admitting a second human and restores it if only one human remains. Its pilot behavior uses direct sight, patrol, and recovery rather than the practice navigation/dodge components; the owner accepted its prototype playtest. Final local eight-human integration and ninth-client rejection pass; M4 is complete at prototype quality. Godot contact/platform state is not fully serialized, cross-machine deterministic physics is not assumed, and dynamic tank contacts remain server-only corrections.

Current M5 extension (protocol 10): `NetworkScoreboard` owns kills/deaths and server-validated match-only display names; `NetworkMatch` owns the short FFA clock, target, winner, and rematch. Client presentation derives fire/ricochet/lifecycle cues from accepted combat snapshots. `StandardProjectile` reports protected tank contact only to the authoritative `NetworkCombat`, which reliably sends a bounded shooter/victim/impact presentation event. Clients reject non-server events and cannot declare hits or scores. `CombatCueView` renders short primitive pulses; `CombatSoundView` plays original PCM generated by the pure `CombatToneSynthesis` component at startup. These views do not feed simulation, and headless servers create no audio streams.

M6 input revision (protocol 11): the local reader emits one fire request on a newly pressed captured click. `NetworkMovement` continues to send movement intent through its sequenced unreliable channel but sends a click separately to `NetworkCombat` over a reliable RPC. The server checks the ready peer, match state, a bounded increasing click sequence, and the existing weapon cooldown/slot/life rules before creating a shell. A recapture click is suppressed. `PhaseRicochetPanel` changes the existing `RicochetSurface.ProjectilesPassThrough` flag on a fixed cycle and updates original in-engine primitive/text visuals. After the owner accepted the practice experiment, protocol 12 added it to the multiplayer arena: `NetworkPhasePanel` advances the server panel only, sends bounded phase snapshots to ready clients, and rejects non-server/stale client updates. Clients display server state; only the server's physical shell collision decides bank or pass.

The practice-only `PracticeSurfaceComparison` swaps the changing panel for two fixed `RicochetSurface` halves via F4. It removes collision and radar membership from inactive geometry and adds no new network state. The fixed pair reuses the existing reflect/pass projectile rule; `ArenaRadar` reads either authored `Collision` or programmatic `PanelCollision` boxes so only active panel geometry is shown. This is an A/B playtest aid rather than a general map editor or multiplayer ruleset switch.

The owner's selected M6 mix adds a second, always-active fixed BANK/PASS pair west of center in both practice and multiplayer while leaving the existing east F4 comparison and server-owned phase panel intact. The shared original course materials are restrained for readability; visuals do not feed collision rules. `PracticeMapSelector` reloads the practice scene on F6 and swaps its course instance for one of two inherited, project-authored layout scenes before the first physics tick. Bot navigation samples the resulting static colliders lazily. The three-layout gallery is practice-only; synchronizing multiplayer map choice and rotation belongs to M7. No protocol change or creator format is implied.

The ground and perimeter share a world-space surface shader in practice and multiplayer. It changes only color/roughness, not geometry or projectile physics. Ground joints were removed after owner feedback; the two long course lane-marking meshes were also removed. The perimeter alone retains subdued panel joints and shaded base/cap. Practice target scenes carry a `StationaryTargetController` and ordinary `TankWeapon`: the controller supplies a neutral movement intent and requests a fixed-heading shot after a randomized interval. It never writes a target transform or reads player position. This remains outside the server-owned multiplayer roster and does not change the network protocol.

`ShotPanelVisual` builds opaque rounded tiles and two-sided labels for both changing and fixed surfaces: a solid bank face or separated pass bands, with no coplanar trim or transparent panel sorting. It reads the panel's state but never sets projectile or collision behavior; the visual gaps add no physical opening. The owner rejected its earlier dark-rim/signal-rail design. Phase updates now use reliable delivery after the graphical warning check repeatedly missed the one-second warning on the previous unreliable stream. This is a provisional M6 style component; see `M6_STYLE_KIT.md` for its readability rules and remaining visual work.

`TankExteriorVisual` is the shared runtime presentation root for practice, bot, target, and network tank scenes. After the owner found its initial rounded exterior too cartoonish and the first angular track blocks glitchy, it now creates an opaque sloped hull, one closed belt and visible road wheels per side, a faceted turret, gun assembly, and hatch under the existing `Visuals` node. The roster applies each server-assigned tank's identity color and local-only render layer through `SetIdentity`; the local first-person camera still excludes that layer, including every wheel. Damage/lifecycle code still toggles `Visuals` as a whole. No collision shape, muzzle transform, movement, weapon, or network state depends on the generated meshes.

When reached:

1. headless server starts and accepts connections;
2. basic player join/spawn;
3. input replication/authoritative movement;
4. remote player interpolation;
5. prediction/reconciliation for local player if needed;
6. authoritative projectile spawn;
7. authoritative projectile collision/destruction;
8. scoring/match state;
9. configurable artificial latency/loss testing;
10. bot/server integration.

Measure before over-engineering prediction algorithms.

## Map data direction

Do not make user-created gameplay depend permanently on hand-authored Godot scenes.

Long-term map format should describe approved map entities/data in a validated schema. Example concept only:

```json
{
  "formatVersion": 1,
  "name": "Prototype Arena",
  "objects": [
    {
      "type": "box",
      "position": [20, 0, 10],
      "size": [10, 6, 10]
    },
    {
      "type": "ramp",
      "position": [-30, 0, 5],
      "rotationDegrees": [0, 90, 0]
    }
  ]
}
```

Do not prematurely finalize this schema. Establish versioning from the beginning once a persistent format is created.

Validation must eventually protect servers/clients from malformed or malicious community content.

## Ruleset direction

Rules should move toward versioned validated data where this reduces hard-coding.

Example concept:

```json
{
  "formatVersion": 1,
  "gameMode": "ctf",
  "maxPlayers": 16,
  "movement": {
    "jumping": true,
    "jumpMultiplier": 1.0
  },
  "weapons": {
    "maxActiveShots": 2,
    "ricochet": true,
    "projectileSpeed": 32.0
  }
}
```

Do not turn every gameplay concept into configuration before it is useful. Data-driven design is valuable when it enables creator/community variation, not as an abstraction contest.

## Future backend direction — not current work

Once the game is fun and platform features are justified, likely central services may include:

- identity/account linking;
- public server directory;
- Quick Play/match discovery;
- friend/group metadata;
- creator content metadata;
- stats/match history;
- moderation;
- hosted server management.

Possible later stack: ASP.NET Core + PostgreSQL, with additional infrastructure only when justified.

Do not add Redis, queues, microservices, Kubernetes, service meshes, etc. without a concrete measured need.

A core open-source/community goal is that a self-hosted game server should not become useless merely because optional central services are unavailable.

## Modding direction — future

Do not expose arbitrary code execution early.

Suggested progression:

1. validated ruleset configuration;
2. map entities and creator tools;
3. constrained first-party extension points;
4. only later evaluate sandboxed scripting such as Lua or WASM.

Security, determinism, server authority, API versioning, and moderation must be considered before general scripting.

## Testing strategy

### Automate where deterministic

Good candidates:

- movement acceleration/deceleration calculations if separated from scene physics;
- projectile reflection math;
- cooldown/rate validation;
- match scoring rules;
- schema/ruleset validation;
- serialization/version migration;
- network validation logic;
- authority/security checks.

### Playtest where experiential

Automation cannot decide:

- whether acceleration feels right;
- whether jump height is fun;
- whether projectile speed creates satisfying dodge/aim tension;
- whether radar is readable;
- whether explosions feel satisfying;
- whether maps produce good fights.

Build tuning tools/debug overlays rather than pretending these are unit-test questions.

## Performance direction

The project should target ordinary gaming/consumer hardware rather than chase photorealism.

Priorities:

- readable frame timing;
- scalable effects;
- efficient simple geometry;
- performant headless server simulation;
- no unnecessary per-frame allocations in critical paths;
- profile before performing invasive optimization.

## Security direction

For community/server features:

- treat network clients as untrusted;
- validate all network-facing input;
- cap ranges/lengths/rates;
- version protocols/data formats;
- never accept client-declared hits/scores;
- sanitize community-provided metadata;
- sandbox future mod execution;
- do not leak secrets into client builds or repository history.





## M7 local server configuration

`ServerSettings` parses a bounded (8192-byte), version-1 local operator JSON file using the .NET standard library. `ConnectionScreen` applies it to the existing roster's filler toggle and `NetworkMatch` before opening `ConnectionSession`; malformed settings quit with exit 1. A check-only mode validates without opening transport. The launcher resolves the file, preserves argument paths containing spaces, and writes a dedicated log. No config file arrives over the network and no new RPC/protocol shape is required: the existing authoritative match snapshots already carry the configured target and clock. Current map remains Circuit. This is separate from future validated creator map/rules formats. See `SERVER_HOSTING.md` for ranges, operation, validation, and remaining gates.
## M7 selected built-in multiplayer maps

`BuiltInMaps` is the closed three-ID/name/path catalog. `ConnectionSession.StartMappedServer` selects the server layout before transport opens; the existing three-argument `StartServer` remains the Circuit convenience entry point for Godot-callable probes. Protocol 14's exact nine-byte hello carries the server's built-in map byte after the original marker/version. Compatibility rejects unknown map IDs and earlier wire shapes. The server ignores the client's map byte. A client applies the server byte synchronously before `CompleteAuth`, preserving the existing reliable ready gate before player admission and gameplay broadcasts.

`NetworkPlayerRoster` replaces only the obstacle-course instance, preserving the world node, shared panels, and the phase component's references. It saves the eight default spawn transforms and applies scene-authored overrides by slot name from multiplayer-only inherited layout scenes. Circuit restore reverses those overrides. Session reset removes tanks, clears the existing movement/combat state, and returns geometry/spawns to Circuit. The HUD reads the selected map name; no arbitrary resource path exists.

The optional version-1 `mapRotation` is a bounded local list (at most eight shipped names, starting with `map`). `NetworkMatch` advances its index only after a completed round's break. It disables combat, calls the roster's server-only `ChangeRoundMap`, resets active tanks and scores through the existing round lifecycle, then resumes play. A repeated adjacent map retains geometry and its map revision while the round still resets. The result text carries a validated next-map ID. Empty servers wait; session reset clears the rotation index/config before new startup settings apply.

Protocol 14 preserves the nine-byte hello and adds `ReceiveMap(revision, mapId)`, accepted only from server peer 1. A reliable current-map message precedes each roster publication to correct an authentication hello that overlapped a transition, including late joins/reconnects. A transition preserves player nodes/slots, swaps geometry synchronously, returns tanks to their new authored transforms, clears delayed snapshots/remote interpolation/local prediction/held controls, and removes shell replicas. The existing `RestartRound` then advances each server life revision and reapplies protection. Movement snapshot/input and reliable fire request messages carry the current map revision; a previous-map packet is rejected before mutating any sequence/tick state. Combat and match messages share the reliable ordered channel with map/roster messages, so old reliable presentation arrives before the transition and new presentation after it. The shared phase panel and its timer continue across layouts. No map-ready timeout or separate loading screen is added for these small local scenes; matching shipped content is assumed. Custom content would require a separate format, validation, identity, and loading design.

## M7 local operator console

`ConnectionScreen` adds `ServerOperatorConsole` only for a listening headless production server, after startup settings are applied. `ServerOperatorCommand` defines a fixed help/status/kick grammar; it accepts no code, resource path, shell command, or client payload. `ServerOperatorInbox` reads bounded lines from local stdin on a background task, preserves only the first 128 characters while discarding oversized lines, accepts one initial UTF-8 BOM, and hands at most 16 queued lines to the main thread. The console consumes at most four per frame and reports rejected input/drop counts. No background code accesses scene state or Godot APIs. EOF or an input exception disables further reading while hosting continues. On exit, cancellation requests reader shutdown; a blocked stdin read belongs to the dedicated process's lifetime.

Status derives bounded player names/IDs/scores and round/map data from existing authoritative components. `ConnectionSession.KickClient` has no RPC annotation and validates server/listening/local-call context plus ready-human membership. It calls SceneMultiplayer.DisconnectPeer and ensures local departure cleanup once; the ready-peer removal guard makes a later peer-disconnected callback harmless. Existing roster/score/movement/combat ownership cleanup and filler behavior remain responsible for leaving players. Client wire format and generic disconnect UI are unchanged (protocol 14). The console provides no identity ban, rejoin cooldown, remote access, arbitrary moderation message, graphical controls, or custom rule execution.
## M7 saved client addresses

`SavedServerList` is pure local persistence, with a fixed version-1 schema, eight normalized endpoint entries, an 8192-byte read bound, depth four, strict fields/duplicate-key validation, and no transport side effects. Hostname validation is ASCII and syntactic only; DNS is deferred to the existing explicit Join call. Writes flush a unique temporary sibling before replacing the target, and failed writes remove their temporary file. Existing invalid files are preserved. The default path is Godot user://saved_servers.json; the graphical fixture injects an isolated workspace path before Ready so owner preferences are never overwritten during verification.

`ConnectionScreen` builds the controls only in the graphical path; headless server settings/console behavior is unchanged. Selecting a saved endpoint fills the shared address/port fields. Saving/removing commits a candidate list before replacing the in-memory UI state; errors keep manual joining available. A load error disables save and displays a recovery notice. No join result, peer roster, or server RPC modifies the file. Open clients do not live-sync; the last successful explicit save wins. A future directory, health/ping system, recent-history policy, IPv6 path, or named favorites format would require a separate reviewable feature.
## M9 unified player entry and same-instance hosting

`main_menu.tscn` is the normal main scene. MainMenu opens the accepted practice scene or configures ConnectionScreen for Host/Join without development arguments. Both modes return to the title; leaving a hosted match disconnects its local client and stops its authority. Controls/Quit are available; persistent settings and exported packaging remain separate work.

HostedMatch runs the existing multiplayer authority inside an unrendered 2×2 SubViewport with its own World3D. SceneTree.SetMultiplayer assigns a separate SceneMultiplayer to that subtree, preserving the existing relative RPC paths. The visible instance joins through loopback ENet as an ordinary client, so server peer 1, protocol 14, admission, prediction, combat, rounds and eight-human capacity stay unchanged. The host consumes one human slot and the existing one-human filler applies. There is no second process or game window. This deliberately retains separate server/client simulation worlds; performance cost remains to be measured for packaging and other hardware.

Network weapons parent physical shells under their roster to keep authoritative physics in the correct world. Radar filters shared SceneTree groups by the bound tank's World3D, preventing duplicate hidden server geometry/tanks/shells. Practice mouse recapture runs after GUI handling so menu clicks work. Dedicated headless launchers/operator configuration remain available and retain loopback defaults. Normal GUI hosting defaults to all IPv4 interfaces, with an explicit LAN-access checkbox and a loopback-only alternative. A suggested local address appears in the HUD; multiple network adapters, firewall reachability and real cross-machine play still need validation. No discovery service, port forwarding or firewall modification is introduced.

Official API references: [SceneTree.SetMultiplayer](https://docs.godotengine.org/en/stable/classes/class_scenetree.html#class-scenetree-method-set-multiplayer) and [SceneMultiplayer root paths](https://docs.godotengine.org/en/stable/classes/class_scenemultiplayer.html#class-scenemultiplayer-property-root-path). Implementation is project-authored with no new dependency or external asset.

## M9 host transport correction and window startup

Owner playtesting exposed severe hosted movement corrections. A graphical 300-tick driving/steering/jump probe measured corrections around three metres and repeated hard snaps. The client ENet send throttle/limit collapsed to 0–1/32, acknowledgements advanced in sparse blocks, and the server rejected no intents. The pinned engine's server-creation path can misplace its channel count in the incoming bandwidth field; querying official engine source and testing the installed runtime supports that diagnosis. ConnectionSession now calls Host.BandwidthLimit(0, 0) immediately after successful server creation, before attaching the peer. This restores the existing intended unlimited transport bandwidth for both GUI and dedicated hosting while retaining ENet adaptive congestion handling and all protocol/input validation/rate/resource limits. No wire change or engine upgrade is required.

Native startup now uses 1280×720 rather than 1920×1080 so window borders remain accessible on a typical 1080p desktop. The fixed 1600×900 render viewport, Mobile/D3D12 backend and resize/maximize support are preserved. Standalone title/practice/host resize checks pass; the owner's exact resize failure has not been reproduced, and editor embedding/manual border dragging remain separate observations.

Official references consulted: [ENetMultiplayerPeer](https://docs.godotengine.org/en/stable/classes/class_enetmultiplayerpeer.html), [ENet bandwidth limit API](https://docs.godotengine.org/en/stable/classes/class_enetconnection.html#class-enetconnection-method-bandwidth-limit), and [Godot engine ENet creation implementation](https://github.com/godotengine/godot/blob/master/modules/enet/enet_multiplayer_peer.cpp). No third-party source is copied or added.

## M9 grounded-camera follow-up (unvalidated)

The owner still reports heavy host jitter after the transport correction. NetworkMovement previously cleared the soft camera translation after any slide collision, so normal floor contact could defeat the existing exponential correction decay. The follow-up clears offsets only at walls or ceilings. The collision body still reconciles immediately, the view keeps zero independent rotation, and the 0.08-second decay/2-metre snap limit are unchanged. No host transport bypass or protocol change is introduced. A graphical regression now induces a small server correction while grounded and verifies camera offset retention, decay and body convergence, plus synthetic input through the normal reader. No build or execution has been performed for this patch by owner instruction; sustained jitter remains an open validation question.

The small static game area inside an enlarged Godot run window was separately reproduced. Its Game Window Options → Keep Aspect Ratio policy controls embedded sizing; project-native sizing and the fixed 1600×900 render viewport remain unchanged. This editor preference is not a shipped gameplay setting.

## M9 per-tick host input follow-up (unvalidated)

The owner confirms resizing and partial movement improvement but still reports severe jitter immediately after hosting. The host retains ENet admission and snapshot/reconciliation, but ConnectionScreen now locally binds its movement to the authoritative NetworkMovement after Join has reset/initialized the visible session. SendInput calls the authority's same private AcceptInput validator directly for host movement; guests still use SubmitIntent RPC. The local sender comes from the admitted client's LocalPeerId, not a network argument. Validation retains ready-human/map checks, finite bounds, sequence/rate caps and one-shot consumption. Fire remains on the existing reliable combat RPC.

Only this in-process authority moves from physics priority -10 to -9, after the visible host's input/prediction and before both motors at 0. Thus render-frame catch-up can supply and consume one command per physics tick rather than acknowledge a coalesced batch of host prediction sequences. BindLocalAuthority is internal with no RPC, requires the same scene tree and a server, and session reset clears the client reference. No client-selected authority, position submission or wire change is introduced. Startup/catch-up and temporarily paused transport polling are added to the host fixture. This change has not been built or executed by the agent under the current session restriction; remaining rendering/frame-pacing and prediction issues require measured validation.

## M9 Windows package boundary — 2026-10-02

The owner accepts the unified GUI, resizing and latest host input correction at prototype quality; earlier unresolved-smoothness notes above are historical. The agent has not run the latest fixtures under the no-build session restriction. The Windows Private x64 preset exports the existing main menu and full .NET/D3D12 runtime using the pinned engine. Developer staging creates a fresh ignored version folder with player instructions and a relative hash/source-state manifest. Package checks verify runtime layout and optional exported C# menu startup; clean-machine and graphical flow checks remain separate. User data stays in the existing Godot TankArena user folder; updates replace the entire game folder. No installer/updater/backend or new runtime dependency. See WINDOWS_PACKAGING.md and D-064. Actual export and distribution-notice review remain pending.

## M9 client preferences — 2026-10-02

PlayerPreferences is a pure bounded immutable JSON model with strict schema/value validation and atomic explicit writes, covered by authored deterministic tests. PlayerSettings is a client-local autoload that owns the user file and applies Master-bus gain and native display choice across scene changes. Headless execution skips player I/O/display/audio; embedded-editor display changes are disabled. A multiplier in the shared TankInputReader scales authored mouse steering before intent reaches either practice simulation or authoritative networking. Debug telemetry shows effective sensitivity. Neither tuning resources nor server validation change.

SettingsPanel keeps a draft, applies display changes with a 15-second absolute deadline, and persists all fields only after confirmation; rejected/expired previews restore mode/border/window geometry. F11 recovery overrides previews, releases capture and works even if storage fails. MainMenu adds Settings and a dismissible first-run guide; the existing player routes and fixed-forward view remain. These changes are source preparation only under the no-build session restriction; runtime/owner/package validation remains open. See PLAYER_SETTINGS.md and D-065.

The next M9 source slice reuses SettingsPanel in layer-30 overlays in practice and multiplayer. Each open panel acquires a client-local input block, releases it on close/teardown, and never pauses the shared scene tree. TankInputReader supplies zero intent while blocked or uncaptured; aim/connection handlers and local roster spawn skip recapture behind the overlay. Practice layout shortcuts also respect the block. Session failure closes the network overlay; display previews retain their existing rollback policy. Host/Join presentation now separates invite address/port, offers explicit address-only copying for LAN hosts and retry guidance, and ignores local preference flags in the separate connection CLI parser. Authority, bots, simulation tuning and protocol remain unchanged. See D-066; runtime checks remain unexecuted.

The follow-up HostInviteAddresses helper filters and deduplicates up to 16 local IPv4 candidates without Godot/transport/DNS side effects. ConnectionScreen collects them once after successful host creation; all-interface hosting offers a session-local alternative selector after Escape when multiple choices exist. A specific bind offers only its eligible address. Selection updates HUD/copy presentation, never the bind, admission or authority. Host stop clears candidates and copy feedback. The copy button briefly confirms its explicit clipboard call; automatic probes leave the clipboard untouched. See D-067 and PLAYER_SETTINGS.md; source/tests remain unbuilt/unrun.

## M9 executable validation and QA boundary — 2026-10-03

The owner lifted the execution restriction; earlier source-preparation notes are historical. Pinned Debug/Release build/tests, editor import/main scene and settings/unified/host/network regressions pass. TankArena.sln is now present with correct Release mapping; staging checks diagnostics in addition to native exit codes.

Normal Windows export keeps the pinned templates' external path/script restrictions and excludes developer test/config resources. Developer QA copies keep production EXE/DLLs byte-identical and original exported resources verified. A copied resource pack adds a QA script-cache entry, fixtures and a packed entry/data-identity override; original project.binary and gameplay resources stay intact. It does not build or re-export game source. Normal launch and automated QA flow are recorded separately. Persistence probes use fresh isolated data, not the owner's files or a claimed clean Windows profile. See WINDOWS_PACKAGING.md and M9_CLOSEOUT.md. No game architecture, authority, protocol, renderer or tuning change.
