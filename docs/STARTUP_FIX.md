# Startup and window hang investigation — 2026-09-26

## Outcome

The Windows project now uses Godot's Mobile renderer with Direct3D 12. This avoids a reproduced native OpenGL resize hang on Intel Arc 140T with driver 32.0.101.6104. Window resize/maximize are enabled again; the 1920×1080 initial window and fixed 1600×900 render viewport are retained.

This is a backend workaround for the observed engine/driver failure path. It does not establish which internal Intel/Godot function is defective. The reported gray screen with a center pixel did not recur in today's short baseline startup runs, so its exact cause is not proven. The old standalone log stopped after OpenGL initialization. Startup and window operations pass on the replacement backend; sustained owner playtesting remains required.

## Evidence and diagnosis

- Inspected the launcher, main scene/resource paths, active camera, radar drawing/layout, movement initialization, player/bot spawn and deferred respawn ordering, project settings, and prior investigation notes. No startup recursion or unbounded loop was found in these paths.
- Confirmed Godot .NET 4.7.2.stable.mono.official.ed1daf0bf and .NET SDK 10.0.401. No engine, SDK, language, driver, or package upgrade was made.
- Restore, build (zero warnings/errors), and deterministic gameplay tests passed. Initial sandbox access to NuGet settings failed; rerunning with approved normal local access passed.
- Headless import and 600-frame main-scene run passed. A fresh copy rendered the real arena with an active camera, correct central spawn, and visible radar. Original-folder OpenGL startup also completed a short 180-frame run; this rules out claiming every startup fails.
- The fresh-copy OpenGL probe rendered successfully, then hung during the first 1920×1080 to 960×540 window transition. The external watchdog stopped only that task-owned process after 30 seconds. No script exception was logged.
- The same scene/probe using command-line Mobile/D3D12 passed all four size changes, maximize/restore, and process shutdown in 5.09 seconds.
- With the proposed project settings (no rendering command-line override), the stronger regression probe passed 12 size transitions and three maximize/minimize/restore cycles in 7.10 seconds, including camera, safe player position, player/bot collision readiness, radar dimensions, and fixed viewport assertions. Startup and post-resize images were inspected and show the arena, tank, and radar.
- The actual Windows PowerShell launcher with `-SmokeTest` rebuilt cleanly, produced `STARTUP_RESIZE_PASS`, and returned exit code 0.
- Graphical editor import exited 0 in 5.46 seconds. A direct 600-frame main-scene run exited 0 in 6.18 seconds; the corresponding headless run exited 0 in 4.85 seconds.

## Changes

- `project.godot`: Mobile renderer, explicit Windows D3D12 driver, Windows fallback to the previously failing OpenGL/Vulkan paths disabled, resize/maximize enabled. The launcher and editor F5 share these project settings.
- `Play-TankArena.ps1`: retain pinned version/build checks, add verbose normal startup logs and a bounded `-SmokeTest` option. The timeout owns only its test engine process; it does not terminate existing editors or games.
- `tests/startup_resize_smoke.gd`: load the real C# scene and verify rendered startup, window transitions, and clean exit. Save startup and resized screenshots under `.godot`.
- README, local setup, project status, roadmap, and this report document the change and remaining acceptance gate.

There are no gameplay tuning changes, external assets/dependencies, competitor source/assets, or license/branding changes. All test code is original project code using installed Godot APIs. Independent-game/IP constraints remain intact.

## Recheck

Restart an already-open Godot editor so it reloads the rendering settings. Run from the project folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\Play-TankArena.ps1 -SmokeTest
powershell -ExecutionPolicy Bypass -File .\Play-TankArena.ps1
```

The automated test has a 45-second timeout. Its log is `.godot/startup-resize-smoke.log`; images are `.godot/startup-smoke.png` and `.godot/resized-smoke.png`. The normal run logs detailed resource/renderer startup to `.godot/standalone-play.log`.

Manually check border dragging, maximize/restore, driving, firing, jumping, radar, and death/respawn during a sustained session. Automated size changes are not a manual drag test or proof of long-term driver stability. Mobile rendering has darker shadows than Compatibility; other GPUs/platforms remain untested. If startup fails again, preserve the log before relaunching.

## Technical reference

The installed engine's `--help` confirms support for D3D12. Official [Godot 4.7 ProjectSettings documentation](https://docs.godotengine.org/en/4.7/classes/class_projectsettings.html#class-projectsettings-property-rendering-rendering-device-driver-windows) documents the Windows driver selection; the Mobile renderer supports RenderingDevice backends. Backend selection was based on local A/B execution, not an assumption that a driver update would help.

## Applied-project verification

The selected files were applied to the original TankArena project after backing up existing affected files. Running the Windows PowerShell launcher with -SmokeTest in that original folder passed again: clean build, D3D12 selection, all 12 size changes, all three maximize/minimize/restore cycles, STARTUP_RESIZE_PASS, and process exit 0. Existing owner editor/game processes were left untouched.

## M9 resizing recheck — 2026-10-02

The native startup window is now 1280×720; the fixed render viewport remains 1600×900. This keeps the borders reachable on typical 1080p desktops rather than opening a client area as large as the whole screen. Resize/maximize and Mobile/D3D12 stay enabled. Test-HostStability.ps1 covers title resizing/maximize/restore and hosted-match resizing; Play-TankArena.ps1 -SmokeTest still covers practice window cycles. Native programmatic resizing passes, but the exact owner-reported failure and a manual border drag are not reproduced by these probes. If running embedded in Godot, test the separate native game window as well; the editor's embedding wrapper has its own window behavior. This is a correction to initial window sizing, not a rendering/backend or gameplay change.

## Godot run-window clarification — 2026-10-02

The owner clarified that the game stays small inside Godot's run window. Maximizing that actual wrapper reproduced a centered game area that kept its size. Godot's default **Fixed Size** embedding policy controls this independently of native resize support. Open the Game bar's rightmost **Game Window Options** menu and select **Keep Aspect Ratio** to let the game area grow while preserving its proportions. [Official embedding sizing documentation](https://docs.godotengine.org/en/stable/tutorials/editor/game_embedding.html#embedded-window-sizing) describes the policies. No editor preference was changed during the interrupted UI test, and no native/project display setting needs another change for this behavior.

The owner then requested continuing without building on their computer this session. No further desktop automation or build/run was performed; the subsequent grounded-camera patch and extended host fixture remain unvalidated. This sizing diagnosis does not establish that the separately reported heavy host jitter is resolved.

The owner subsequently confirmed window resizing works. The remaining report is severe movement jitter immediately after starting a hosted match, with partial improvement over time. A separate same-process per-tick host-input patch is now written; agent executable validation remains excluded for this session. Keep resizing recorded as resolved by owner feedback while host smoothness stays open.

## Owner acceptance — 2026-10-02

The owner reports “That works now. Accepted. Continue with plan.” Resizing and the latest host movement correction are accepted at prototype quality. Earlier unresolved-jitter feedback above is historical. Extended startup/polling/grounded-camera fixtures remain unrun by the agent under the no-build session restriction. See WINDOWS_PACKAGING.md for the prepared Windows export/staging and separate package validation gates.
