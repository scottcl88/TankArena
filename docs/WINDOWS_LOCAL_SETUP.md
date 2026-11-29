# TankArena — Windows Local Setup and Handoff

## Goal

Open this archive as a local ChatGPT project and continue development against the same pinned Godot/.NET baseline, with the local machine performing real builds and playtests.

## 1. Extract and preserve the project

Extract the ZIP to a normal writable folder on the Windows filesystem, for example:

```text
C:\Projects\TankArena
```

Avoid developing directly inside the ZIP, a temporary browser-download preview, or a generated `.godot` folder.

The handoff intentionally excludes generated `.godot`, `bin`, `obj`, and IDE state. Godot and .NET will recreate them locally.

## 2. Confirm the pinned development tools

Required project baseline:

- Godot **.NET** editor `4.7.2` (not the standard non-.NET build);
- .NET SDK `10.0.401` exactly, because `global.json` disables roll-forward;
- Visual Studio Build Tools 2026 may remain installed, but it does not replace the required .NET SDK or Godot .NET editor.

In PowerShell from the extracted project root:

```powershell
dotnet --version
dotnet --list-sdks
```

Expected `dotnet --version` result from this folder:

```text
10.0.401
```

If the SDK is missing, install that exact SDK rather than changing `global.json` to match a different machine. The official ChatGPT Windows setup documentation also lists `.NET SDK 10` as a supported developer tool install (`winget install --id Microsoft.DotNet.SDK.10`), but confirm the resulting patch version before building.

Open `project.godot` using Godot .NET `4.7.2`. If `godot` is deliberately added to PATH, `godot --version` can confirm it; otherwise confirm the version in the editor title/About screen.

## 3. Validate from PowerShell

Run each command separately from the repository root:

```powershell
dotnet restore .\TankArena.csproj
dotnet build .\TankArena.csproj
dotnet run --project .\tests\TankArena.Gameplay.Tests\TankArena.Gameplay.Tests.csproj
```

Expected test output:

```text
TankArena gameplay math tests passed.
```

Do not proceed past a compiler error or warning. Copy the complete output into the local chat so the agent works from evidence.

## 4. Import and run in Godot

1. Import/open `project.godot` in Godot .NET `4.7.2`.
2. Let Godot regenerate `.godot` and import C# scripts.
3. Check the Output/Debugger panels for errors or warnings.
4. Run the main project (`F6`/`F5` as appropriate; the configured main scene is `scenes/main_menu.tscn`; select Play Solo, Host a Match, or Join a Match).
5. Press `F3` for diagnostics.
6. Complete the regression checklist in `PROJECT_STATUS.md` before implementing new behavior.

Current controls:

- W/S: forward/reverse
- A/D: supplemental turn
- Mouse X: steer the whole tank
- Left mouse: fire (click once to recapture the mouse if needed)
- Space: jump
- F4 in practice: compare the changing panel with fixed BANK/PASS halves
- F6 in practice: cycle Circuit, Causeway, and Switchback layouts (restarts practice)
- Escape: release mouse
- F3: diagnostic overlay

## 5. Add the folder to ChatGPT for Windows

### Standalone playtest and startup/resize regression

The current default game window is 1920×1080, rendering a fixed 1600×900 viewport. Windows uses Mobile/Direct3D 12; resize/maximize are enabled following automated validation on Intel Arc 140T. Stop any existing game instance, then from this folder run:

```powershell
powershell -ExecutionPolicy Bypass -File .\Play-TankArena.ps1
```

The launcher checks Godot .NET 4.7.2, builds, and starts the project directly without editor embedding. It looks for `godot` on PATH, then the installed Downloads location; pass `-GodotPath` if your executable is elsewhere. Verbose startup output is written to `.godot/standalone-play.log`. Restart an already-open editor to load the changed renderer. For a bounded automated test, add `-SmokeTest`: it checks the active camera, safe player spawn, tank collision readiness, radar layout, 12 size transitions, three maximize/minimize/restore cycles, and clean exit. It writes `.godot/startup-resize-smoke.log` and startup/resized PNGs, and stops its own test process after 45 seconds if hung. Manual border dragging and sustained play still need owner acceptance.

In ChatGPT for Windows, create/open a local coding project and select the extracted TankArena folder as its primary folder. The app should then discover `AGENTS.md` and use the folder files as project context.

Paste the full contents of `LOCAL_CONTINUATION_PROMPT.md` into the first chat. Select the model you intend to use in the app before starting. The prompt is deliberately model-independent so it remains valid across client/model labels.

If by “Astro” you mean the model family currently named **Astra** in OpenAI materials, select the available Astra option shown by your client. Do not rename or retarget project technology merely because the model label differs.

Official references:

- ChatGPT desktop/Windows development setup: https://developers.openai.com/codex/app/windows
- Local projects and `AGENTS.md` discovery: https://developers.openai.com/codex/app/projects

## 6. Establish local version control (recommended)

This handoff contains no `.git` directory. After the initial build/playtest succeeds, you may initialize a new local repository from the project root:

```powershell
git init
git add .
git commit -m "Import TankArena prototype handoff"
```

Review `git status` and the diff before committing. Do not publish it or choose a public license until the project owner explicitly decides those matters.

## 7. First continuation sequence

1. Read `AGENTS.md` and all `docs/*.md`.
2. Confirm exact tool versions.
3. Run restore/build/tests.
4. Run and playtest the current scene against the documented regression gate.
5. Report results before editing code.
6. Fix only a reproduced regression, or continue the next issue-sized step in the current roadmap. M3 was accepted by the owner on 2026-09-27. M4 is now complete at prototype quality; [MULTIPLAYER_SETUP.md](MULTIPLAYER_SETUP.md) records its connection and integration checks. M5's first complete match is next.

## Current M7 hosting continuation

The owner accepted M6 and the saved dedicated-server settings workflow. Hosts now choose Circuit, Causeway, or Switchback through the multiplayer Map dropdown or the `map` field in the settings file. Restart server and every client together on protocol 14. Clients load the server's selected geometry before spawning, including late joins/reconnects. See `SERVER_HOSTING.md` and current `PROJECT_STATUS.md` for commands, local verification, remaining owner review, and the deferred cross-machine/group gate. Optional `mapRotation` in saved server settings cycles these layouts between rounds; graphical hosting retains a fixed map. Rotation is owner accepted. The headless help/status/kick workflow is owner accepted. The saved-address workflow is owner accepted; see SERVER_HOSTING.md. The deferred cross-machine/group gate stays open.
## M9 host smoothness and resize regression check

The native window starts at 1280×720 with resizing/maximizing available; render resolution stays 1600×900. The owner confirms resizing works and reports partial movement improvement after grounded-camera smoothing, but immediate hosted movement still jitters heavily. A new patch delivers same-process host movement directly to the existing validated server input handler, once per physics tick before motor simulation. Admission, snapshots/reconciliation and combat still use ENet; guests retain network input. Extended tests/Test-HostStability.ps1 covers held movement from startup at 15 test-only render FPS, local input during briefly paused transport polling, disconnect binding cleanup, grounded camera behavior and synthetic normal-reader input, alongside existing checks. Unified-menu guest/rehost checks cover the binding boundary. The agent has not built/run this new patch or its tests; the owner requested no local execution this session. All input/resource caps remain; no toolchain upgrade.

For the editor's embedded/floating run window, open **Game Window Options** (the rightmost three-dot menu on its Game bar) and select **Keep Aspect Ratio**. The default **Fixed Size** leaves the game small even when the wrapper is maximized, which was reproduced locally. This choice allows the game area to grow while retaining its proportions; it does not change the fixed render resolution. Editor preferences have not been changed automatically. See [official embedding sizing documentation](https://docs.godotengine.org/en/stable/tutorials/editor/game_embedding.html#embedded-window-sizing). Resizing is now owner confirmed; startup and sustained host smoothness still require validation and acceptance.

## Accepted GUI and package preparation — 2026-10-02

The owner now accepts resizing and the latest host movement correction with “That works now. Accepted. Continue with plan.” This supersedes the unresolved-jitter note above. The agent has not executed the extended regression fixtures; no local builds or desktop automation this session. Private Windows export/staging and package checks are prepared in [WINDOWS_PACKAGING.md](WINDOWS_PACKAGING.md); actual export, graphical flow, notices and clean-machine validation remain open. Players will open TankArena.exe directly with its complete runtime folder. Settings/onboarding follow packaging.

## Player settings preparation — 2026-10-02

An external graphical exported player-flow fixture is also prepared: after staging, `Test-WindowsPackage.ps1 -PackagePath <folder> -PlayerFlow` tests shipped menu/solo/host/join/settings/quit routing with a loopback exported helper and in-memory preferences. It invokes no editor/.NET tool. It remains unexecuted under the session restriction; see [WINDOWS_PACKAGING.md](WINDOWS_PACKAGING.md) for bounds, cleanup, coverage and separate manual/clean-machine gates.

The next source slice adds Settings and a first-run guide to the title, with saved fullscreen, master volume and mouse sensitivity shared by solo/multiplayer. Display changes require confirmation within 15 seconds; F11 recovers a decorated window and releases mouse capture. Embedded-editor fullscreen is disabled, preserving Keep Aspect Ratio guidance. See [PLAYER_SETTINGS.md](PLAYER_SETTINGS.md) for persistence, recovery, tuning and deferred tests. The new C# and UI are unbuilt/unplaytested; no local build/run or desktop automation this session. Package and settings validation both remain open.

Settings is now also reachable after Escape during play. The arena continues while the shared overlay blocks local controls; close it and click the arena to resume. Host/Join separates LAN address/port, offers explicit address-only copying and clearer failure/retry guidance; loopback matches cannot invite other computers. Extended probes cover modal cleanup and session failures, but remain unrun. Build, real input/focus/copying, map-transition and package validation remain open under the same session restriction.

Selectable host invite addresses are now also prepared: after Escape, multiple eligible IPv4 candidates offer Address to share; copying gives brief feedback and still copies no port. Selection affects invitation text only, clears on host shutdown, and requires real adapter/other-machine review. Pure and conditional GUI checks are authored/unrun. The current no-build/no-desktop-automation restriction remains active; see PLAYER_SETTINGS.md and D-067.

## Local validation update — 2026-10-03

The owner explicitly lifted the earlier execution restriction. Pinned restore/Debug/Release builds (zero warnings/errors), gameplay tests, graphical editor/main scene, Settings/unified/host and graphical network smoothing/combat pass. The older dated unbuilt/unrun notes above are historical.

Final normal package: dist/TankArena-0.1.0-private.3-windows-x64. Open its TankArena.exe with the complete folder. Normal graphical launch from a folder with spaces and exported QA startup/flow/persistence pass; see M9_CLOSEOUT.md and WINDOWS_PACKAGING.md for exact evidence and QA modifications. Normal security defaults remain; QA creation needs the pinned editor solely as developer test preparation. The owner accepted the delivered local desktop checkpoint on 2026-10-03; no repeat general review is required. A clean Windows user-profile launch remains required. Next: preserve accepted source/CI, then M10 notices and release review. Copied folders/fresh QA data on this account do not establish clean-profile/machine coverage. Conditional other-machine/group and M10 notices/distribution gates remain open.
