# TankArena prototype

TankArena is the internal codename for an independently implemented, playful arcade tank-arena prototype. Jumping, radar, ricochets and changing BANK/PASS surfaces reward timing, aim and map awareness.

Original TankArena project source is designated GNU GPL version 3 only (GPL-3.0-only); see [LICENSE](LICENSE). Third-party components retain their own licenses. Dependency/notice compatibility and public-release review remain open.

## Start here

1. Read `AGENTS.md` and every Markdown file under `docs/` before changing code.
2. Read `docs/PROJECT_STATUS.md` for the exact current checkpoint and validation state.
3. Follow `docs/WINDOWS_LOCAL_SETUP.md` to open and validate the project locally.
4. Paste `LOCAL_CONTINUATION_PROMPT.md` into the first chat for the local project.

## Development and repository status

Local Git preparation has begun. See [CONTRIBUTING.md](CONTRIBUTING.md), [AI_ASSISTANCE.md](AI_ASSISTANCE.md), and [repository readiness](docs/REPOSITORY_READINESS.md). The owner supplied the [private repository](https://github.com/scottcl88/TankArena); clean-checkout validation passes and the reviewed initial backup is pushed and verified. The source license decision does not authorize public release; remaining gates are in [RELEASE_CHECKLIST.md](docs/RELEASE_CHECKLIST.md).

## Pinned toolchain

- Godot .NET `4.7.2`
- Godot.NET.Sdk `4.7.2`
- .NET SDK `10.0.401`
- target framework `net10.0`
- C# `12.0`

Open `project.godot` with the matching Godot .NET editor. The main scene is `scenes/main_menu.tscn`.

The corrected clean-source private.6 Windows candidate, package checks and exported player/helper flows are documented in [M10 closeout](docs/M10_CLOSEOUT.md) and [Windows packaging](docs/WINDOWS_PACKAGING.md). Open **TankArena.exe** with its complete runtime folder. No public distribution occurred.

[Saved player settings and first-run guidance](docs/PLAYER_SETTINGS.md) include fullscreen confirmation/F11 recovery, volume and shared solo/network sensitivity. Settings is reachable after Escape during play; controls are blocked while the arena continues, and closing leaves capture off until an arena click. Host/Join offers separate address/port, retry guidance and alternative invite addresses where available. The owner accepted the delivered local desktop checkpoint on 2026-10-03; real multi-interface copying/reachability remains unverified.

The title menu offers **Play Solo**, **Host a Match**, **Join a Match**, **Settings**, **Controls**, and **Quit**. Choose Circuit, Causeway, or Switchback under **Solo arena**, then choose **Practice** or **Bot Duel** and select **Play Solo**. Practice keeps a running total of bot knockouts and bank-shot knockouts. In Bot Duel, the first to three knockouts against the other tank wins. Select **Rematch** to play the same arena again. F6 moves to the next arena and resets the score during solo play. Host starts an authoritative match and joins you in the same window, with a filler bot until another human joins. Choose a map and port; local-network access is enabled by default, or uncheck it for this computer only. Join accepts an address/port or an explicitly saved address. Press Escape during play, then **Return to menu** to leave; returning from a hosted match also stops its server. Other players still need their own clients. Packaging/settings are implemented and locally validated; launching from source still uses the pinned editor/runtime.

If the game stays small when you enlarge Godot's run window, open the Game bar's top-right **Game Window Options** menu and choose **Keep Aspect Ratio**. Its default **Fixed Size** keeps the embedded game area unchanged. This editor setting is separate from native window resizing. See [Godot's embedding controls](https://docs.godotengine.org/en/stable/tutorials/editor/game_embedding.html#embedded-window-sizing).

## Current state

M9's delivered local checkpoint is owner accepted. Clean Windows user-profile, conditional other-machine and specific manual coverage remain open; see [closeout evidence](docs/M9_CLOSEOUT.md). M10 engineering/private-candidate review is complete within the owner's scope; [specific native advisory mapping](docs/NATIVE_ADVISORY_REVIEW.md) and privacy packaging pass. The corrected private.6 candidate and its CI evidence are documented in [M10_CLOSEOUT.md](docs/M10_CLOSEOUT.md). The owner designated support@nichecloud.io for security reports; contact verification, public name, broader native review, sharing approval, and real multiplayer gates remain open. See [release checklist](docs/RELEASE_CHECKLIST.md).

Private.6 is the corrected local candidate; [M10 closeout](docs/M10_CLOSEOUT.md) records remaining native/content coverage and exposure holds. It is not cleared for public distribution, and the pinned toolchain has not changed.

The practice arena now spans 64×64 with an open center, a dual-ramp deck, jump pads, spaced cover, and angled ricochet panels. The default window is 1280×720 with a fixed 1600×900 render viewport. The smaller startup size keeps window borders accessible on a typical 1080p desktop; resizing and maximizing remain available. For direct standalone playtesting, run `powershell -ExecutionPolicy Bypass -File .\Play-TankArena.ps1` from this folder. Windows now uses Mobile rendering with Direct3D 12 to avoid the reproduced Intel OpenGL resize hang. Resize and maximize are enabled. Run the bounded regression check with `powershell -ExecutionPolicy Bypass -File .\Play-TankArena.ps1 -SmokeTest`. See `docs/PROJECT_STATUS.md` for current validation and limitations.

M0 movement, M2 radar, the M1 collision/firing/respawn gate, and now the M3 practice combat baseline have been accepted in playtesting. The bot has ground pathfinding around obstacles, delayed imperfect aim, patrol/search, limited sight memory, and jump dodges for visible incoming shells. Safer separated spawns and an always-visible shot HUD remain in place. Four active shells and the 0.12-second firing interval are unchanged; amber bars show flying shells and green bars show ready slots. Continue using the regression checklist in `docs/PROJECT_STATUS.md` after behavior changes; long-term graphics stability and other hardware remain unproven.

The owner accepted M3 practice combat as fun and M4 multiplayer at prototype quality. Run `powershell -ExecutionPolicy Bypass -File .\Network-TankArena.ps1` for the multiplayer screen, or use `-Server` for a headless local server and `-Join 127.0.0.1` in another window for its client. See [multiplayer setup](docs/MULTIPLAYER_SETUP.md). The server owns movement, shots, hits, respawns, score, and three-minute or first-to-five FFA rounds. One bot fills a one-human match and yields when another human joins. M5 adds the radar, match-only player names, readable score/round display, and original combat pulses and sounds. The owner accepted the multiplayer and practice feedback previews and chose to begin M6 while deferring cross-machine/group testing. Click left mouse for one shot; holding no longer repeats. The owner likes the changing bank/pass panel in both modes and the practice comparison. In practice, press F4 to compare it with permanent BANK and PASS halves in the same spot. Multiplayer keeps the server-owned changing panel. The owner accepted the simple rounded tile/band panel style and the revised, more angular tank exterior as provisional visual baselines; see [M6 style kit](docs/M6_STYLE_KIT.md). Restart every network instance together when updating to protocol 14. Accounts, services, matchmaking, and other platform infrastructure remain deferred.

The owner accepted the daylight sky, ambient illumination, and opposing fill after playtesting. Shaded tanks, walls, and the deck underside retain visible color. [Lighting notes](docs/LIGHTING.md) document the controls and validation.

The [roadmap](docs/ROADMAP.md) prioritizes accessible community-server hosting and joining after M6, then repository/contributor readiness, a player-ready Windows build with menus and settings, security/licensing review, and a limited audience test. These are planned milestones; the current PowerShell launchers are development playtest tools, not the finished standalone package.

The owner accepted the M6 mix of the changing east panel, permanent west BANK/PASS pair, and three practice layouts. In practice, F4 compares an east fixed pair and F6 cycles Circuit, Causeway, and Switchback, restarting the scene. The owner also accepted the revised ground/perimeter materials and completely fixed practice tanks that fire occasionally along authored headings. Multiplayer defaults to Circuit and hosts can now select Causeway or Switchback; all share the material treatment; stationary targets remain practice-only.

The latest iteration clears the player's own hull/turret/barrel from the first-person view and adds a small aiming reference without moving the camera or muzzle. Solid objects ricochet shots; decorative/explicitly pass-through objects transmit them. World absorption and the default three-bounce limit are removed; shells still expire after three seconds and tank impacts still end them. The owner accepted this view/shot iteration. See [game design](docs/GAME_DESIGN.md) and [project status](docs/PROJECT_STATUS.md).





M7 has begun with saved dedicated-server settings. Use `-ServerConfig .\config\server.example.json -CheckServerConfig` to validate the example without opening a port, then omit `-CheckServerConfig` to host. Copy the example for your own settings. See [private server hosting](docs/SERVER_HOSTING.md) for options, limits, logs, and join/update steps. Choose the built-in map in the host dropdown or with the `map` settings field; clients load it before spawning. Optional saved map rotation now advances between rounds and is owner accepted. Dedicated server terminals offer owner-accepted help/status/kick controls. The join menu now saves up to eight addresses locally; select one, then press Join. Saved-address workflow review and real cross-machine validation remain open.
