# M5 multiplayer playtest setup — 2026-09-28

This multiplayer preview supports joining, driving, steering, jumping, firing, ricochets, hits, safe respawn, FFA scoring, timed rounds, automatic rematches, player names, a client radar, visual combat cues, and a small synthesized sound palette. The server controls combat, scores, names, and the clock; clients render the results. Normal launch and editor F5 now open the M9 title menu; Play Solo loads practice. The owner accepted the multiplayer and practice feedback previews. A same-machine test using the host's LAN IPv4 address passed; cross-machine and group play are still open. See `M5_GROUP_PLAYTEST.md` for the session plan.

## Saved headless server settings (M7)

The owner accepted the final M6 polish pass and M7 has begun. The server can now read `config/server.example.json` or an operator copy using `Network-TankArena.ps1 -ServerConfig <file>`; add `-CheckServerConfig` to validate without opening a port. It configures an explicit IPv4 address, UDP port, FFA clock/target/break, and the existing filler toggle. See [SERVER_HOSTING.md](SERVER_HOSTING.md) for exact commands, bounds, logs, failures, and stop/update steps. Default rules remain unchanged; protocol 14 synchronizes the server-selected built-in map before admission. This workflow passes local separate-process checks; it is not cross-machine evidence. Mixed M6 surfaces and final fixed-target/material polish are now owner accepted, and multiplayer hosts can now choose Circuit, Causeway, or Switchback.

## Try the multiplayer screen

From the project root, run:

```powershell
powershell -ExecutionPolicy Bypass -File .\Network-TankArena.ps1
```

Normal editor/runtime launch opens the title menu. Select **Host a Match**, choose a map/port, then **Start match** to host and play in the same window. Local-network access defaults on; uncheck it for this computer only. A second human selects **Join a Match** in their client and enters the host address/port (or a saved entry). The host player has the same server-assigned tank-height view and radar as guests. The script above remains an advanced direct multiplayer entry point and also hosts-and-plays from its GUI. Names appear in the scoreboard and winner message; active duplicate names receive a numeric suffix. Names are temporary match labels. The connected client has a 220×220 heading-up radar in the upper-right; it shows nearby opponents/bots, shells, and major geometry. Explicit dedicated servers remain server-only. Use W/S to drive, A/D or mouse to steer the entire tank, and Space to jump. Escape releases the mouse and stops commands; click the arena to resume. Click left mouse once per shot; holding does not repeat. Four active shots share a 0.12-second firing cooldown. One hit destroys a tank; respawn takes two seconds, or waits longer if all markers are blocked. Spawn protection lasts two seconds and ends immediately when firing. The display shows available shots, death/protection state, FFA score, round clock, and result. A projectile kill, including a bank shot, should add one kill to its shooter and one death to its victim; a bot can also score. The first human starts a three-minute round; five kills ends it early. After the result, a new round starts in eight seconds with reset scores and spawn protection. Your tank predicts input immediately and corrects from server updates; other tanks use buffered smooth playback. Server-controlled tank contacts may still cause visible corrections. Disconnect and rejoin. Stop the server and confirm the client reports disconnection. **Play practice arena** loads the usual playable arena, including the experimental M6 phase panel.

## Headless server and graphical client

A shot against an actively protected tank ends with a violet pulse and `BLOCKED` for the victim or `SHIELDED` for the shooter. It causes no death or score. Short original synthesized tones distinguish fire, ricochet, protection, destruction, and respawn. The owner accepted this first feedback pass; group clarity and varied speakers remain untested.

Use two PowerShell windows from the project root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Network-TankArena.ps1 -Server
powershell -ExecutionPolicy Bypass -File .\Network-TankArena.ps1 -Join 127.0.0.1
```

Stop the headless server with Ctrl+C. Both roles use the pinned Godot .NET 4.7.2 and build the same project. Pass `-GodotPath` if the matching executable is not in the normal installation location. The default UDP port is `28740`; `-Port` changes it for either role.

The server binds to `127.0.0.1` by default. For an intentional LAN playtest, pass `-BindAddress` with the server's LAN IPv4 address, and join that address from another machine running the same build. UDP access depends on local firewall settings; the launcher does not modify them. The full combat check passed with this machine's LAN address but has not crossed to another computer. Public hosting and port forwarding are outside this step.

## Automated checks

After the normal restore/build/tests, run:

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkConnection.ps1
```

The transport runner uses separate headless Godot processes and a random local port. It checks occupied-port failure, mismatched protocol rejection, three connections including two disconnect/reconnect cycles, server peer cleanup, server shutdown notification, and an absent-server timeout. Each process has a bounded wait; cleanup stops only processes created by this runner. Logs are `.godot/network-*.log`. The occupied-port probe intentionally produces Godot's native `Couldn't create an ENet host` error; only that exact expected error is allowed in that probe. All other engine/script errors fail.

Graphical screen verification is available with the matching engine:

```powershell
godot --path . --script res://tests/connection_screen_smoke.gd
```

Use the full executable path if `godot` is not on PATH. This checks local host, visible status, stop, return to practice, and restored practice firing availability; its screenshot is `.godot/connection-screen.png`.

## Explicit limits and settings

- Current protocol version `14`; exact nine-byte game/version/built-in-map marker. This checks build compatibility, not account identity, encryption, or trust. Historical validation sections below mention earlier protocol versions for their original runs.
- Maximum `8` clients; port range `1024–65535`.
- Initial connection and authentication deadline `5 seconds`; ENet dead-peer timeout maximum `5 seconds`, minimum `1 second`, timeout multiplier `8`.
- Built-in Godot ENet only. Object decoding and server peer relaying are disabled.
- Server-authoritative movement/jumping with local prediction and remote interpolation exist; server-owned projectile, damage, respawn, FFA kill/death scoring, timed match flow, and match-only names now exist. Multiplayer radar and a first feedback pass are implemented. The server-owned one-human filler bot is implemented. Accepted movement tuning is reused.
- No new external assets, dependencies, competitor code, or provenance concern. Source license and public name remain undecided.

M4 is complete at prototype quality. Combat, adverse-network checks, and the small-population bot are owner-playtest accepted; eight-human local integration also passes. Follow `ROADMAP.md`; do not implement client-declared positions/hits as a shortcut.

## Player roster validation

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\Test-PlayerRoster.ps1
powershell -ExecutionPolicy Bypass -File .\tests\Test-PlayerRoster.ps1 -GraphicalClient
godot --path . --script res://tests/multiplayer_screen_smoke.gd
```

The roster runner starts an actual server and two clients on a random loopback port. It checks concurrent assignment, all eight authored markers' clearance/support, a temporarily blocked slot, matching peer-to-slot snapshots, server collision authority, local mesh hiding, rejected forged snapshots, leave/reconnect, unrelated tank preservation, and shutdown cleanup. The graphical option runs the second client on the configured renderer and saves `.godot/multiplayer-roster-client.png`. Process waits are bounded; cleanup stops only owned processes. Logs are `.godot/player-roster-*.log`. The screen probe checks hosting status, leave, and return to playable practice, saving `.godot/multiplayer-screen.png`.

GUI hosting now automatically joins the host player in the same instance. Explicit dedicated-server launches remain server-only. The host player counts toward the eight-human capacity. If all spawn locations are blocked, the admitted client waits for a clear location rather than overlapping geometry. Eight-client simultaneous capacity and LAN/internet remain open. Combat is owner accepted; local latency/loss checks are described below. Existing `connection_test.tscn` remains a transport-only regression fixture; the launcher now opens `multiplayer.tscn`.

## Authoritative movement validation

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkMovement.ps1
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkMovement.ps1 -GraphicalClient
```

The runner starts a server and two clients, exercising movement/steering/jump, wall collision, peer isolation, neutral braking, missing-input timeout, rejected stale/malformed commands and forged state, matching stationary server/client poses, applied-sequence acknowledgements, and cleanup. The graphical option also exercises the real keyboard/mouse reader and released-mouse neutral input. Logs are `.godot/network-movement-*.log`; the screenshot is `.godot/network-movement-client.png`. Loopback acknowledgements measured around 35–41 ms median and up to 69 ms maximum; first observable movement includes acceleration and snapshot timing. See PROJECT_STATUS.md for measured limits.

Simulation/input runs at 60 Hz; authoritative state snapshots are 20 Hz. Input timeout is 0.25 seconds, yaw cap is 12 degrees per server tick, and packet budget is 120/second with burst 12. Timeout neutralizes controls and brakes a grounded tank; existing airborne momentum continues until landing. These are explicit prototype networking limits, with unchanged movement/jump tuning. Protocol 6 intentionally excludes earlier builds. Restart the server and every client after updating. Do not mix builds between server and clients.


## Smoothing and prediction validation

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkSmoothing.ps1
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkSmoothing.ps1 -GraphicalClient
```

The runner uses an actual server and two clients. One client applies server snapshots 150 ms late through a bounded diagnostic queue, proving local steering before acknowledgement, pending input replay, delayed jumping, static wall collision, convergence after an authoritative relocation, and camera settling. The observer checks movement between snapshots and holds its last available pose during a temporary receiver stall. Cleanup verifies empty prediction/playback histories. Logs are `.godot/network-smoothing-*.log`, with `.godot/network-smoothing-client.png` in graphical mode. This is a focused delayed-state experiment, not full network emulation.

Remote playback is 100 ms behind its estimated server timeline and retains at most 32 snapshots per tank. Own prediction retains/replays at most 120 physics steps, collides with static geometry, and is corrected by the server. Small camera translation corrections decay over 80 ms; large changes and contacts clear correction offsets. Camera yaw stays coupled to the chassis. Other tank collisions remain exclusively server-authoritative and can cause visible adjustments. Godot contact-state determinism and wider network conditions are still open; see PROJECT_STATUS.md for measurements and limitations.


## Authoritative combat validation

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkCombat.ps1
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkCombat.ps1 -GraphicalClient
```

This runs a real server and two clients, including a reconnect during active shells. It verifies click-shot requests, a graphical held-click producing only one shot, four slots per player, cooldown/cap, timeout/expiry, physical world ricochets, server-only hits and lifecycle, cancelled protection on fire, protected respawns, blocked-marker retry, fresh controls after respawn, delayed movement across death, rejected forged combat/score/fire state, kill/death score replication, late-join shell replication, and owned-shot cleanup. The graphical option exercises the real fire input reader, combat UI, and scoreboard. Logs are `.godot/network-combat-*.log`; the screenshot is `.godot/network-combat-client.png`.

Combat uses reliable complete snapshots at 20 Hz and on shot/lifecycle changes, bounded to eight players and 32 shells. Clients reuse original shell meshes/lights in visual-only nodes; they never run projectile collision or decide hits. Visual shell poses blend over 50 ms and hold when updates stop; there is no shot prediction or lag compensation. Life revisions prevent delayed movement from crossing death/respawn. World solids reflect and authored pass-through remains supported. Shells owned by a destroyed tank continue until impact/expiry; leaving removes its remaining shells.

All server/client processes must run the same current protocol, 14. The owner accepted visual, protected-hit, sound, click-fire, and changing-panel previews. The M6 candidate adds a permanent fixed BANK/PASS pair west of center in the multiplayer arena alongside the accepted server-owned changing east panel; the owner accepted this combination and later polish. Multiplayer hosts choose Circuit, Causeway, or Switchback before starting; clients load the server choice before spawning. Practice offers two additional layouts with F6, and M7 now synchronizes server map choice; saved server settings now support optional rotation between rounds. Rotation awaits owner playtest. Local adverse-network checks pass as described below; traffic between separate machines, broader loss profiles, volume controls, and broader bot capacity remain open. Eight-human local capacity passed in M4, but an eight-human playtest has not occurred. The owner explicitly deferred cross-machine/group work while M6 experiments begin.


## Actual UDP delay, jitter, loss, and outages

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkConditions.ps1
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkConditions.ps1 -GraphicalClient
```

Defaults are 80 ms delay in each direction, ±40 ms jitter, and 10% random packet loss. Two original loopback UDP relays sit between a real server and two real clients, with seeds 1729/31415. The runner verifies impaired controls, firing, replication convergence, a 0.9-second blackout, death/respawn, a prolonged partition, unaffected-client controls, fresh reconnect, and cleanup. It checks actual drops/reordering, bounded histories/queues, and clean logs. It stops only processes it started. Logs are `.godot/network-conditions-*.log`, relay output/error/JSON metadata use `.godot/conditions-<port>-*`, and graphical mode saves `.godot/network-conditions-client.png`. Measured acknowledgement medians were 267–305 ms in the recorded runs. See PROJECT_STATUS.md for precise evidence and limits.

For manual playtesting, start a local server on 28740, then in a separate terminal:

```powershell
powershell -ExecutionPolicy Bypass -File .\Network-Relay.ps1
```

Join `127.0.0.1:28741`. The helper supports `-DelayMilliseconds`, `-JitterMilliseconds`, `-LossPercent`, `-Seed`, `-ListenPort`, and `-ServerPort`. Use a different listen port for each client: one relay supports one client at a time. It is local only and exits after two minutes; Ctrl+C also stops it. Its printed control file accepts `pause`, `resume`, or `stop`. No firewall changes or external network service is involved.

Protocol 6 adds a client-ready acknowledgement before server-owned spawn and gameplay traffic, preventing packets racing authentication completion. Authentication/ready deadlines and established-peer acknowledgement grace are five seconds; stale controls still neutralize after 0.25 seconds. Restart all processes after updating. The relay's fixed profile is not a WAN or maximum-capacity guarantee, and reliable combat can pause under loss. The owner accepted this adverse-network step; the server bot is also owner-playtest accepted; the final local integration review passed. M4 is complete at prototype quality.


## Small-population server bot

By default, a live server adds one warm-red bot when exactly one human has joined. It stays out of an empty server, yields its seat as a second human joins, and returns if that leaves one human. The arena HUD shows separate human and bot counts. The bot uses server-owned movement, physical shots and hits, the same respawn/protection and clearance rules, and the existing bot sight/reaction/steering tuning. The client receives only replicated state. For focused human-only diagnostics, set `Roster.EnableBots` to false before the scene enters the tree.

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkBots.ps1
powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkBots.ps1 -GraphicalClient
```

The separate-process check covers bot movement, real bot shell damage, death/respawn replication, second-human replacement, refill after leaving, and cleanup. Logs are `.godot/network-bots-*.log`; the graphical screenshot is `.godot/network-bots-client.png`. The bot currently uses direct sight and simple patrol/reverse recovery; the practice bot's route grid and jump-dodge are not part of this first network pilot. The owner reports the bot match works well. Eight-human local capacity and rejoin checks now pass. Cross-machine/group play and broader impairment remain open beyond the M4 prototype.


## Final M4 local integration

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\Test-M4Capacity.ps1
```

This uses a real headless server and eight independent clients. It verifies bot handoff to humans, eight distinct roster slots, rejection of a ninth connection, 32 concurrent physical server shells, removal of two clients and their shots, two fresh rejoins, final roster agreement, and full cleanup. Logs are `.godot/m4-capacity-*.log`; stage files use `.godot/m4-capacity-<port>-*`. The runner stops only processes it owns. The final check passed three times; two runs preceded the added ninth-client rejection check, and the last run included it. Eight-person human playtesting and LAN/internet remain outside this local evidence.

M7 map selection: choose a layout in the graphical host dropdown or set `map` in your server settings. Restart every instance together for protocol 14. Late joins and reconnects load the same server layout. Optional saved `mapRotation` cycles layouts between rounds; see [SERVER_HOSTING.md](SERVER_HOSTING.md).
