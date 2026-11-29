# M7 — Configuring a private TankArena server

This first M7 slice adds saved operator settings to the existing Windows headless server. It is locally validated preparation for self-hosting. Cross-machine/group play and internet exposure remain unverified; complete the deferred M5 session and applicable M10 review before public hosting. No server directory or hosted matchmaking service exists.

## Configure, check, and start

From the project root, copy `config/server.example.json` to your own settings file, for example `config/server.local.json`. Keep the example as a reproducible default. The file is a UTF-8 JSON object (a Windows UTF-8 BOM is accepted). `formatVersion: 1` is required; other fields may be omitted to use the defaults below.

```powershell
Copy-Item .\config\server.example.json .\config\server.local.json
powershell -ExecutionPolicy Bypass -File .\Network-TankArena.ps1 -ServerConfig .\config\server.local.json -CheckServerConfig
powershell -ExecutionPolicy Bypass -File .\Network-TankArena.ps1 -ServerConfig .\config\server.local.json
```

The check command builds with the pinned tools, validates the file, prints `SERVER_CONFIG_VALID`, and exits without opening a network port. It checks syntax/ranges, not whether an address belongs to your machine or a port is available. Start performs the actual bind and reports failure instead of substituting defaults. Do not combine `-ServerConfig` with `-Server`, `-Join`, `-BindAddress`, or `-Port`; all server values come from that file. Existing launcher commands still work.

| Field | Default | Allowed values |
|---|---|---|
| `formatVersion` | Required | `1` |
| `bindAddress` | `127.0.0.1` | Explicit canonical IPv4 address on the host; no wildcard, hostname, IPv6, or multicast |
| `port` | `28740` | Integer `1024–65535`, UDP |
| `roundSeconds` | `180` | Integer `5–1800` |
| `scoreTarget` | `5` | Integer `1–1000` |
| `intermissionSeconds` | `8` | Integer `2–30` |
| `enableBots` | `true` | JSON `true` or `false` |
| `map` | `circuit` | `circuit`, `causeway`, or `switchback` |
| `mapRotation` | `[]` (disabled) | Ordered array of up to eight shipped map names; first entry must equal `map` |

Unknown fields, duplicate keys, unsupported versions, invalid types/ranges, malformed JSON, unreadable files, and files over 8192 bytes fail before hosting. Settings apply once on startup; edit, stop, and restart to change them. Protocol 14 advertises the selected built-in layout during compatibility checking; clients load that layout before admission. Existing match snapshots carry score target and remaining time. Restart all server/client instances on the same build; older builds are rejected. Movement, shells, collision, and respawn tuning remain unchanged.

`enableBots: true` retains the accepted behavior: one bot with exactly one human, none with zero humans, and handoff to a second human. `false` disables that filler. This is a toggle, not a configurable bot count. Capacity remains eight humans. Set `map` to a shipped layout before starting; omitted `map` preserves Circuit in existing version-1 files. Rematches retain that layout unless `mapRotation` is configured. Moderation remains a later M7 slice.

## Join and stop

### Saved addresses in the graphical join menu

Enter an IPv4 address or ASCII hostname and its port, then click **Save address**. The **Saved servers** dropdown keeps up to eight addresses in insertion order across launches. Select one to fill the address and port, then press **Join server**; selecting/saving/removing does not connect, look up DNS, ping, or claim that a server is online. **Remove saved** removes the selected entry from this local list. The shared port field also supplies graphical hosting, as before, so check it before starting a host.

Addresses are trimmed, IPv4 text is normalized, and hostname case plus one trailing DNS dot is normalized. The same normalized address/port is saved once; different ports remain separate entries. Ports remain 1024–65535. Hostnames have a 253-character total and 63-character label limit; URLs, paths, embedded ports, invalid labels, wildcard/multicast addresses, and IPv6 are rejected by the save workflow. Manual Join retains the existing transport input behavior. A long saved label is shortened in the closed dropdown so it cannot expand the menu beyond the viewport. Saving another address when eight are present asks you to remove one first.

The application stores version-1 JSON at `user://saved_servers.json`, normally `%APPDATA%\Godot\app_userdata\TankArena\saved_servers.json` on this Windows project. It contains only addresses/ports; player names and passwords are not saved. Writes use a flushed temporary sibling and atomic replacement; failures keep the prior file/list and show feedback without blocking manual joining. Unsupported, malformed, oversized (>8192 bytes), duplicate, or invalid files are preserved and saving is disabled for that session. To recover, close the game, preserve/rename the broken file, and reopen the multiplayer menu. No automatic repair or deletion occurs. Several open clients do not synchronize live; the last successful explicit save wins.

CLI joins and headless servers do not add addresses automatically. Existing operator settings, protocol 14, gameplay tuning, and server-selected maps stay unchanged. This is a local address list, not a public directory, accounts system, favorites ranking, or hosted matchmaking service.

`tests/Test-SavedServers.ps1` uses isolated workspace files and fresh graphical processes to check save/deduplication, same-host different-port entries, selection/removal, restart persistence, a real non-default-port join on Causeway, bot fill, leaving without losing addresses, maximum-length menu containment, invalid address feedback, and damaged-file preservation while manual joining still works. It does not change the owner's actual saved list. Logs are `.godot/saved-servers-<role>.log`; the menu capture is `.godot/saved-servers-menu.png`. The owner accepted operator controls and saved addresses. Cross-machine/group and public-readiness gates remain open.

With the default loopback address, open another PowerShell window in the project root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Network-TankArena.ps1 -Join 127.0.0.1 -Port 28740
```

For a private LAN session, use the host's actual LAN IPv4 address in the file and on each client. `127.0.0.1` reaches only the current computer. The normal title menu offers Host a Match: choose a map and port, then Start match. You join automatically in the same window. Local-network access defaults on (all IPv4 interfaces); uncheck it for loopback only. The HUD shows a local address and port to share; machines with several adapters may need a different LAN address. Escape exposes Return to menu, which stops the host and disconnects guests. Firewall reachability still needs a real other-machine check. Use the same project build and protocol on every machine. The configured server opens no GUI and is not a player.

Stop the foreground headless server with Ctrl+C. Clients should report the disconnect. To update, stop the server and clients, preserve your local settings, apply the new project files, run the pinned restore/build/gameplay checks, recheck the settings, and restart all instances. Live updates/reloads and packaged server distribution are not implemented.

## Logs and common failures

The configured server writes `.godot/dedicated-server.log`; the check command writes `.godot/server-config-check.log`. Preserve a failing log before rerunning: these paths are reused, without automatic rotation. Logs include local addresses, peer IDs, and connection/gameplay diagnostics; redact private details before sharing them. Settings contain no password or secret, and this slice adds no telemetry service.

- `SERVER_CONFIG_FAILED`: read the following message and correct the file. Values are rejected rather than silently clamped. A missing file is caught by the launcher before starting the engine.
- Could not listen: verify the address is assigned to this host and the UDP port is free. A remote machine's address cannot be a local bind address.
- Connection timed out: confirm the server is running, both sides use the same port, and the join address points to the host. For LAN, check the intended private-network firewall access; this project does not change firewall rules.
- Version mismatch: update and restart both server and clients together.

The router is not involved in same-machine or ordinary same-LAN joins. Internet joins would additionally depend on router/NAT routing and UDP firewall access, or a suitable private network connection. This change makes no router/firewall alterations and does not establish internet readiness. Do not expose a server publicly before the roadmap's review and real network validation gates.

## Local terminal controls

Start the dedicated server using the normal `-Server` or `-ServerConfig` command. Use the Godot **console** executable (the launcher's default), keep that PowerShell window open, type one command, and press Enter:

| Command | Result |
|---|---|
| `help` | Show available commands |
| `status` | Print address/port, map/next map, round/state/time, human/bot counts, and connected human IDs/names/scores |
| `kick 123456` | Disconnect the connected human with that exact ID from `status` |

Use the player ID rather than their name; reconnecting players receive a new ID. Removal clears their roster/score/input/shot ownership through the existing leave flow and lets the filler bot return if one human remains. Other clients keep their connection. A removed client gets the existing “The server disconnected” message and can rejoin; this is a kick, not a persistent ban. No reason or removal-specific client status is delivered in this slice. Run `status` again to see the new roster. Ctrl+C still stops the server.

Commands are lowercase with exactly the shown arguments. Unknown commands, invalid/missing IDs, stale IDs, IDs that are not connected human peers, and extra arguments fail without changing play. Input is bounded to 128 characters per line, 16 pending commands, and four commands per frame. An oversized line is discarded as a whole and reported; a full queue drops new commands with a count. Blank lines do nothing. A UTF-8 BOM at the start of redirected input is accepted. Status is printed as one JSON line after `SERVER_STATUS`, including escaped names, for reproducible diagnostic captures. Only connected humans appear in its player list; bots are counted separately.

The console reads only the host process's local standard input, queues text off the engine thread, and executes changes on the main thread. It adds no network listener, admin RPC, password, account, or hosted service. Protocol 14 and saved settings remain unchanged. Graphical hosts do not expose these controls. With no usable standard input, the server reports `SERVER_CONSOLE_INPUT_CLOSED` or `SERVER_CONSOLE_INPUT_UNAVAILABLE` and continues hosting; relaunch with the console executable and terminal input to use commands. Closing input does not stop the server.

`tests/Test-ServerOperator.ps1 -GraphicalClient` starts the production configured server with redirected input and two clients. It checks help/status, malformed/oversized/stale commands, human removal, remaining-client continuity, bot refill, rejoin, final empty-server cleanup, closed input, and the client's lack of local kick authority. Add `-Launcher` to test the actual Windows launcher forwarding the same input. The runner identifies and cleans up its launcher engine child as well as its parent/client processes. Logs are `.godot/server-operator-<role>.log`; the launcher variant uses `.godot/dedicated-server.log`. The graphical disconnect capture is `.godot/operator-disconnect.png`. These checks pass locally; owner operator-workflow review and cross-machine/group gates remain open.

## Local verification

`tests/Test-ServerSettings.ps1 -GraphicalClient` runs actual configured servers and separate clients with the filler enabled and disabled. It verifies applied settings, client-replicated custom clock/target/break, round finish/rematch, and cleanup. It also checks production dry-run success and rejection of bad settings. Config paths contain spaces. Test-only rules use six-second rounds, a target of 17, and a two-second break; the example retains the accepted 180/5/8 defaults. This is same-machine evidence, not a human playtest or LAN/WAN guarantee.

## Selecting a multiplayer map

Add `"map": "causeway"` or `"map": "switchback"` to your settings file before checking/starting it. The graphical host can choose the same three layouts from the Map dropdown. The map name appears in the match HUD. Clients do not choose a different map: the server sends only a bounded built-in ID during compatibility checking, and the client replaces its local geometry before completing authentication and requesting a tank. No arbitrary paths, downloads, or custom map files are accepted. Compatibility checking remains separate from player identity authentication.

The shared floor, walls, changing east panel, fixed west pair, and shot rules remain in every layout. The eight slot names/order are preserved. Causeway's multiplayer NorthSpawn moves from (-5, 0.05, -27) to (-9, 0.05, -27) to clear its north ramp. Switchback's multiplayer EastSpawn moves from (26, 0.05, 7) to (27, 0.05, 0) to clear east cover. Those adjustments are authored in multiplayer-only inherited scenes; practice remains unchanged. Disconnect clears tanks and prediction state, restores Circuit, and removes map-specific spawn overrides before another session.

`tests/Test-NetworkMaps.ps1 -GraphicalClient` checks each map with a configured real server, an early client, and a late client. It verifies server/client layout and physical collider agreement, eight clear supported markers, join-before-spawn ordering, filler handoff/refill, disconnect/rejoin, and teardown. Screenshots are `.godot/network-map-<id>.png`. This is local automated evidence. Human map balance/readability and real cross-machine/group play remain open.

## Rotating maps between rounds

To cycle all three layouts, add these fields to your local settings:

```json
"map": "circuit",
"mapRotation": ["circuit", "causeway", "switchback"]
```

The server starts on `map`, announces the next layout during the normal round break, then changes geometry and resets tanks/scores when the next round starts. The list wraps at the end. Connections and assigned slot identities remain intact. Late joiners and reconnecting players receive the current layout. An empty list or omitted field keeps the selected map fixed; a single entry does the same. Repeated names are allowed so an operator can weight a rotation. Every entry must name a shipped map, the first must match `map`, and null, paths, unknown names, and more than eight entries fail validation. The example keeps rotation disabled and preserves the accepted 180-second/five-kill/eight-second rules.

Rotation is configured through the saved settings file; the graphical host dropdown still starts a fixed-map session. Stop and restart to change a rotation. Map selection/rotation adds no arbitrary content, map downloads, or hot reload. Local status/kick controls are described below. When nobody is playing, the server waits on its current layout rather than cycling unattended. Disconnect resets local geometry to Circuit; restarting the server begins the configured list again.

Protocol 14 adds a server-owned map revision to movement snapshots, movement inputs, and fire requests. Old-map traffic cannot move or fire a tank in the new layout. Reliable map changes precede the new roster/combat/match messages; clients clear buffered movement and shell presentation when geometry changes. This does not make the connection an account-authenticated or encrypted service.

`tests/Test-NetworkRotation.ps1 -GraphicalClient` checks a full Circuit → Causeway → Switchback → Circuit cycle with a real server and two clients, including one-human filler, slot preservation, a live shell cleared at round finish, next-map text, late join, refill/reconnect, stale movement/fire and forged map rejection, and teardown. Add `-AdverseNetwork` to route each client through the existing original loopback diagnostic relay at 80 ms each-way delay, ±40 ms jitter, and 10% packet loss. Its longer eight-second test rounds allow those staged checks; production tuning is unchanged. Logs are `.godot/network-rotation-<role>.log`; the graphical capture is `.godot/network-rotation.png`. The owner has accepted rotation at prototype quality. Real cross-machine/group play remains pending.
