# TankArena — Project Status and Handoff

## Snapshot

- **Handoff date:** 2026-10-02
- **Active milestone:** M9 — Standalone Desktop Experience; M6 revised polish is owner accepted; server settings are owner accepted; server-selected maps are owner accepted; round-boundary rotation is owner accepted; local terminal controls are owner accepted; saved server addresses are owner accepted; local M7 integration passes; M8 foundation and hosted main review/test follow-up verified; M9 unified Solo/Host/Join GUI implemented; owner-reported host jitter corrected locally and smaller window startup validated; owner retest pending
- **Repository state:** local Git on main; private origin https://github.com/scottcl88/TankArena; initial reviewed backup pushed and verified
- **Acceptance:** Owner reports the last playtest is "acceptable and fun" and instructs continuation with the plan. M3 is accepted at prototype quality; this supersedes earlier pending M3 gates below. The owner also accepted M4 join/spawn/leave with "Works, continue"; authoritative movement is now owner-playtest accepted. The owner now accepted smoothing/prediction with "Works, continue". The owner also accepted authoritative combat with "Works, continue". The owner accepted issue 6a network resilience with "This works, continue". The owner accepted issue 6b server bots with "That works well". The final local integrated M4 review passed. M4 is complete at prototype quality; cross-machine and group play remain unverified. Acceptance does not imply every historical checklist item was separately tested or prove long-term driver stability.
- **Local executable validation:** Pinned restore/build/tests and graphical editor import pass. Separate-process connection, reconnect, version rejection, occupied-port handling, server shutdown, and timeout probes pass. Graphical connection screen and return-to-practice checks pass. Practice startup/resize and main-scene checks pass. Two-client roster and authoritative driving/steering/jump/collision/input-timeout checks pass, including real graphical keyboard/mouse controls. The owner accepted join/spawn/leave and movement; smoothing and combat are owner-playtest accepted. Real UDP delay/jitter/loss and outage/reconnect checks pass headless and graphical validation. Server bot integration also passes headless and graphical two-client probes. The final eight-human local capacity/leave/rejoin check passes. The new two-client authoritative combat probes pass in headless and graphical modes, including the actual combat screen. See the dated M4 records below for details.

This is the authoritative short-term status document. It distinguishes implemented code from behavior the project owner has actually accepted in playtesting.

## Toolchain contract

| Item | Selected value | Source |
|---|---:|---|
| Godot editor | Godot .NET `4.7.2` | `project.godot`, `TankArena.csproj` |
| Godot SDK | `Godot.NET.Sdk/4.7.2` | `TankArena.csproj` |
| .NET SDK | `10.0.401` | `global.json` (`rollForward: disable`) |
| Game target | `net10.0` | `TankArena.csproj` |
| Test target | `net10.0` | test `.csproj` |
| C# | `12.0` | both `.csproj` files |
| Physics tick | `60 Hz` | `project.godot` |
| Renderer | Mobile; Direct3D 12 on Windows | `project.godot` |

Do not silently retarget or upgrade these values. Confirm the installed versions first and treat a mismatch as an explicit toolchain task.

## Milestone state

| Milestone | State | Notes |
|---|---|---|
| M0 — Driving Around | Playtest accepted | Fixed-forward whole-tank steering, W/S throttle, A/D supplemental turn, jumping, collision course, and centralized movement tuning. |
| M1 — Pew Pew | Implemented; current regression gate passed | Owner confirmed startup/post-respawn firing, protection cancellation, collision, and safe respawn checks. |
| M2 — Awareness | Playtest accepted | Heading-up radar shows own tank, targets, projectiles, and major box geometry. |
| M3 — Something Shoots Back | Playtest accepted | Owner accepted the current practice combat as fun on 2026-09-27, including the latest navigation/dodge and projectile/radar iteration as a whole. Further tuning can follow later feedback. |
| M4 — Multiplayer Foundation | Complete at prototype quality | All issue-sized playtests were owner accepted. Eight-human local integration, rejected ninth connection, 32 concurrent server shells, leave/rejoin, and cleanup pass. Cross-machine and group play are not established. |
| M5 — First Complete Game | Local prototype accepted for continuation; group validation deferred | Server-owned score/round flow, radar, named scoreboard/result, visual cues, protected-hit feedback, and synthesized audio pass local checks. The owner finds the game fun and directs M6 work. Same-machine local-IP combat passes; cross-machine and fresh-player group play remain unverified. |
| M6 — Distinctive Identity / Early Content | Owner-playtest accepted at prototype quality | The owner accepted the revised calm floor, perimeter materials, and entirely fixed periodic-firing targets with “Last change was accepted, continue with TankArena roadmap.” Fresh-player identity evidence remains deferred. |
| M7 — Community Server Foundation | Local feature slices owner accepted; integration checkpoint passes | Saved settings, server-selected maps, and optional round-boundary rotation are implemented. Local terminal controls are accepted; saved server addresses are implemented. Saved-address workflow is owner accepted. Broader moderation as justified and real cross-machine/group validation remain open. |
| M8 — Repository and Contribution Readiness | Foundation checkpoint complete | Private backup, contributor guidance, clean-checkout validation and first pinned Windows CI run pass. PR/main guardrails, change-aware tests, analyzers and audits implemented; full hosted main validation passes. Actual PR event/optional AI review remain unexercised; M9 unified GUI is locally validated. |
| M9 — Standalone Desktop Experience | First GUI slice locally validated; owner review pending | Normal Solo/Host/Join menu and same-instance hosting implemented; host transport/window correction locally validated, owner retest pending. Windows package, settings/onboarding and clean-profile validation remain open. |
| M10 — Security, Licensing, and Release Review | Planned; start early | License/name decisions, provenance and notices, security and privacy review gate public source/downloads/servers. |
| M11 — Limited Marketing and Audience Test | Planned | Limited opt-in feedback after accessible multiplayer, a usable build, and public-sharing review; no outreach has begun. |
| M12–M14 — Creator, Social, Extensibility | Later | Their conditional gates remain. |

## 2026-10-02 — Owner-reported host jitter and resize correction

The owner likes the unified flow but reports window resizing trouble and severe host-player jitter/glitches. This is corrective M9 work; owner acceptance of the correction remains pending. A new graphical host reproduction measured corrections around 3.06 metres with repeated hard snaps over 300 physics ticks. ENet input throttle/limit fell to 0–1/32 even on loopback, acknowledgements advanced in sparse blocks, and the server rejected no intents. The installed engine's server creation can impose a tiny incoming bandwidth based on channel count. ConnectionSession now reasserts intended unlimited transport bandwidth immediately after successful CreateServer. ENet congestion handling, server authority, prediction, input/rate/resource caps, protocol 14 and toolchain pins remain intact.

Native resizing was enabled and programmatic size changes worked before this correction; the exact owner failure has not been reproduced. The 1920×1080 initial client area can put borders beyond a typical 1080p working area. Native startup is now 1280×720, retaining the fixed 1600×900 render viewport and Mobile/D3D12. No display-backend upgrade or gameplay retuning is introduced. Editor embedding and manual border dragging remain separate observations, pending clarification/retest.

Files: ConnectionSession.cs, project.godot, new Test-HostStability.ps1/host_stability_smoke.gd and UID, network_movement_smoke.gd's player-only pose helper and network_conditions_smoke.gd's failure diagnostics; README, architecture/setup/startup-fix, roadmap/status/decision and continuation docs. Tests previously included physical StandardProjectile bodies as tanks after M9 moved shells under the roster; pose comparison now explicitly selects Player_ bodies, preserving all player convergence checks. Transport values are 0/0 (the already intended unlimited bandwidth); native startup dimensions are the only display tuning change. No runtime dependency, third-party source/asset, protocol or license/name choice is added. Official Godot API/engine source was consulted, with no copied implementation.

Pinned restore/build/gameplay tests pass with zero build warnings/errors. Matching graphical editor import and normal main scene pass. New graphical host stability and unified GUI probes pass, including title resize/maximize/restore, host resize, real driving/steering/jump intents, distinct physics spaces, current acknowledgements, bot handoff, failed-host retry and cleanup. The formal 300-tick host run measured largest correction 0.420 metres, zero hard corrections and jump peak 1.81 metres; another diagnostic run measured 0.157 metres. These are bounded probes, not a guarantee of jitter-free sustained play.

Practice's 12-resize/three maximize-minimize-restore cycles pass; separate-process occupied/version/reconnect/shutdown/timeout and graphical authoritative combat pass. Graphical rotation through the 80 ms each-way/40 ms jitter/10% loss relay now passes, with no queue overflow, superseding the prior M9 rotation failure below. The broader outage check first exposed the corrected player-versus-shell fixture bug, then one impaired reconnect attempt timed out. Rerun passes driving/fire, blackout recovery, death/respawn, isolated-client continuity, prolonged partition/reconnect and cleanup; median acknowledgement 237 ms, maximum replay 78, no history/relay overflow. The unchanged M8 clone also passes that broader check on this run. A single passing rerun does not establish that impaired reconnect timing is reliable in every run; retain the observed timeout as a limitation.

Commit 06fc4dc is pushed to private origin/main. Local source-review/guardrail fixtures pass; hosted run https://github.com/scottcl88/TankArena/actions/runs/37052340270 passes source review (15 seconds) and the pinned Windows audit/analyzer/build/gameplay-test/relay job (62 seconds). Graphical/network probes remain local.

Smallest next step: owner retests border resizing and host driving/steering/jumping before private packaging. Other-machine/group evidence and M10 release gates remain open.
## 2026-10-02 — M9 unified title menu and same-instance hosting

Implemented normal main_menu entry with Play Solo, Host a Match, Join a Match, Controls and Quit. Solo retains the accepted practice scene. Host starts the existing authority in an isolated, unrendered SubViewport and joins the visible player through loopback in the same process/window. The host occupies one of eight human slots; the existing filler bot yields/refills for guests. Host and Join use focused GUI forms; saved addresses remain available on Join. Escape exposes Return to menu; return closes both host/client transport and frees the custom multiplayer subtree. Rehosting the same port starts fresh. LAN access defaults on (all IPv4 interfaces), with a loopback-only checkbox alternative and a suggested share address in the HUD. Dedicated scripts/config/operator console remain advanced tools.

Files: main_menu.tscn, MainMenu.cs, HostedMatch.cs and generated source UIDs; project.godot, ConnectionScreen.cs, PracticeMapSelector.cs, TankAimController.cs, TankWeapon.cs, NetworkCombat.cs, ArenaRadar.cs; unified_menu_smoke.gd/Test-UnifiedMenu.ps1, updated multiplayer_screen_smoke.gd and affected README/setup/design/architecture/decision/roadmap/handoff docs. Network physical shells now stay under their roster's physics world; radar excludes the hidden authoritative world. Practice mouse recapture follows GUI handling so Return to menu clicks work. No gameplay tuning, protocol (14), toolchain, runtime dependency or external asset changes. Menu width 520, button height 54 and host viewport 2×2 are presentation/hosting values. Implementation/probes are original; no new provenance concern.

Pinned restore/build/gameplay tests and matching graphical editor import/normal main scene pass, with zero build warnings/errors. The graphical unified probe passes Solo→menu via real mouse input, LAN-enabled hosting, local authority driving/fire, isolated physics and physical shell parenting, guest join/bot replacement/refill, menu cleanup, loopback-only rehosting on the same port, occupied-host feedback/cleanup followed by successful retry, failed join feedback and port release. Updated graphical connection-screen, practice click-fire, startup/resize/maximize and separate-process occupied/version/reconnect/shutdown/timeout checks pass. Saved-address and graphical authoritative combat regressions pass. Ordinary graphical rotation passes. Initial title-child naming/startup-argument fixture failures and an updated screen fixture's frame-order race were corrected and rerun successfully. Screenshots reviewed for title, host/join forms and host HUD; stray labels and HUD background sizing were corrected.

The optional adverse-network rotation probe failed at staged round/reconnect waits in both graphical and headless runs. The same failure reproduces in the unchanged M8 validation clone, so it is a pre-existing diagnostic/transport limitation rather than evidence of a GUI regression. Historical failure: the later host-bandwidth correction and graphical adverse-rotation rerun above supersede this limitation; retain this entry as the evidence observed at that checkpoint.

Local source-review and guardrail fixtures pass. Commit c9d999f is pushed to private origin/main; hosted run https://github.com/scottcl88/TankArena/actions/runs/37049545738 passes source review (18 seconds) and the full pinned Windows audit/analyzer/build/gameplay-test/relay job (56 seconds). CI does not replace the graphical/network probes above.

Owner acceptance remains pending. No Windows export/package or persistent settings are included yet. Embedded hosting runs both authority and client worlds; performance on other hardware is unmeasured. The suggested address may not be the desired adapter; no firewall changes, real other-machine/group test or public exposure validation occurred. M10 license/name/release gates remain open. Smallest next step: owner checks Solo/Host/Join and menu return, then private Windows package/runtime validation.
## 2026-10-02 — M8 source review and change-aware test coverage

Implemented project-authored Review-Source.ps1 and Test-CiReview.ps1, expanded build.yml, and added a PR human-review checklist. Source review validates changed whitespace, tracked private/generated paths, common credential patterns (file names only on failure), JSON/project XML, PowerShell syntax and remote action commit pins. All-Markdown diffs run review/fixtures plus a lightweight stable build-status step; unknown/code/config changes build/test, and manual dispatch forces a full run. Missing base history fails rather than weakening checks. No top-level path filter silently omits required status names.

Full builds audit all three projects including transitive packages at high/critical level with restore warnings/errors failing, and run built-in pinned .NET 10 analyzers with build warnings as errors. Local audit/Release game build/gameplay tests/relay build pass with zero build warnings/errors. Isolated ignored Git fixtures prove docs/code/forced classification and rejection of malformed JSON/XML/PowerShell, credentials, generated files, mutable actions and missing history. The deliberate missing-history failure is caught and its native exit status cleared before the successful test result.

Hosted main run for 6413528 passed both source-review (20 seconds) and full Windows audit/analyzer/build/test jobs (60 seconds): https://github.com/scottcl88/TankArena/actions/runs/37045048870. Documentation-only main run 37045377956 passed on 04ad456 (source review/fixtures plus lightweight stable build check); manual run 37045486493 passed on the same head and forced the full audit/analyzer/build/test path. All three workflow paths are observed on GitHub. PR triggers/base handling are configured and locally covered; a real PR event has not been exercised. No AI semantic review service or branch protection is configured. Checks are bounded, not full secret scanning, YAML linting, license validation or security clearance; human review and actual owner playtesting remain necessary.

Files: .github/scripts/Review-Source.ps1, tests/Test-CiReview.ps1, build.yml, PR template, CONTRIBUTING.md, CI/readiness/roadmap/status docs and continuation prompt. No gameplay/C# source, tuning, protocol, runtime dependency, external asset or toolchain pin changed; new checks use PowerShell/Git and the already pinned SDK/actions. Local graphical/network behavior is unaffected and no new playtest acceptance is claimed. Next is M9's unified GUI; cross-machine/group and M10 release gates remain open.

## 2026-10-02 — Owner expands M8 review coverage and M9 unified UX

The owner requests meaningful tests and review checks on PRs and main workflows, without requiring full runs for every change. Existing CI remains verified; broader analyzer/configuration/provenance/security checks and supplemental automated review are planned where supported, with heavier probes selected by affected behavior or dispatch. No review integration, dependency or branch-protection change is implemented or assumed here.

M9 now explicitly combines solo and multiplayer in one normal launch and GUI: Play Solo, Host a Match and Join a Match. The host plays in the same instance; normal players need no PowerShell, separate server launch or second local window. Dedicated server/test tooling remains available. Share lifecycle/UI/components where practical without silently changing accepted practice behavior or server authority. Unified GUI entry comes before packaged-flow validation and later settings/onboarding polish. Actual other-machine/group evidence remains open.

Planning-only update to roadmap, CI scope, repository readiness, decisions, handoff and continuation prompt. No gameplay, tests, workflow, tuning, dependency, asset or protocol changed; no new executable validation is claimed. Next slice is M8 review/test coverage, followed by M9 unified GUI.

## 2026-10-02 — M8 pinned Windows CI verified

Added .github/workflows/build.yml for main pushes, pull requests and manual runs. Windows 2025 installs the exact SDK from global.json and verifies 10.0.401, restores/builds the Godot.NET.Sdk 4.7.2 game in Release with warnings as errors, runs gameplay tests and builds the diagnostic relay. Read-only permissions, no retained checkout credentials or project secrets, a 15-minute timeout and per-ref cancellation keep scope bounded. No runtime dependency, external asset, game tuning, protocol or toolchain pin changed.

Local matching Release commands pass with zero build warnings/errors. Actual GitHub-hosted run for 996a818 passes all steps in a 54-second job: https://github.com/scottcl88/TankArena/actions/runs/37042543444. Official checkout v7/setup-dotnet v6 MIT licenses and immutable commits were verified and recorded in docs/CI.md before inclusion. No third-party action implementation is copied or bundled in the game; project license remains undecided.

Updated CONTRIBUTING.md, docs/CI.md, repository readiness, roadmap/status and continuation prompt. M8's foundation checkpoint is complete; optional cleanup stays separate. Next is M9's minimal private Windows export/package and launch/practice/host/join validation before UI polish. CI does not execute the Godot editor or network probes and does not export/publish builds. Existing local graphical evidence remains unchanged; actual separate-machine/group play and M10 public-release gates remain open. This CI validation is not a new owner gameplay acceptance.

## 2026-10-02 — M8 clean checkout and private repository backup

The owner supplied https://github.com/scottcl88/TankArena and authorized continuation. GitHub reports private visibility, ADMIN access and an initially empty remote. Origin is configured to that URL; the reviewed baseline and updated handoff documents are pushed to main; remote/local commit equality and continued private visibility are verified. Source/history scans found no common credential/personal-path patterns or tracked generated/private output. This bounded scan is not security/legal clearance.

A separate Git clone of 8e04a82 began without inherited .godot/bin/obj. Pinned restore/build (zero warnings/errors), gameplay tests, graphical editor import/main scene, occupied-port/version/reconnect/server-stop/timeout checks, graphical settings with bots enabled/disabled plus config validation/rejection, and graphical saved-address save/join/corrupt-file checks all pass. Its tracked tree stayed clean. This uses existing pinned tools and the machine-wide package cache; fresh Windows/tool installation and separate-machine play are not established.

Updated README, continuation prompt, repository readiness, roadmap and status. No gameplay code/tuning, protocol, dependency, external asset or license decision changed. Remote main matches local and visibility remains private; the next slice is pinned CI. M8 remains in progress until that runner is exercised; M7 real cross-machine/group evidence and M10 public-release decisions remain open.

## 2026-10-02 — Local M7 integration and M8 repository preparation

Plan update: baseline commit `8e04a82` is complete. Next is M8 clean-checkout validation without inherited generated files, then private GitHub backup once the owner specifies the destination, then CI on a verified pinned runner. M9 starts with a minimal private Windows package before menus/settings polish. Actual separate-machine/group testing remains deferred and open; M10 gates public sharing. See ROADMAP.md's “Next work sequence.” This planning update adds no executable-validation or owner-acceptance claim.

The owner accepted saved server addresses with “Looks good, accepted. Continue.” This completes owner acceptance of the five local M7 feature slices. Fresh combined graphical checks pass for saved settings with bots enabled/disabled, production config validation/rejection, saved-address save/restart/join/corrupt-file preservation, launcher-backed operator status/kick/rejoin/refill/EOF, and Circuit/Causeway/Switchback rotation with actual 80 ms each-way delay, ±40 ms jitter and 10% loss (zero relay overflow). These are local tests; M7 remains open for separate-machine/group evidence.

M8 begins with local Git on main, source/secret/path/generated-output inventory, stronger ignore rules, explicit line-ending rules, CONTRIBUTING.md, AI_ASSISTANCE.md, private bug/PR templates, and docs/REPOSITORY_READINESS.md. README, roadmap/status and D-058 acceptance are updated. Initial staging also removed surplus trailing blank lines in eleven existing files; no gameplay behavior, tuning, toolchain pin, protocol, dependency, or asset changed. No common credential or personal absolute user-path pattern was found in source candidates; generated outputs/local data are excluded. This is a bounded source review, not security or legal clearance. No license is selected and no external upload/remote is created. The private destination is unspecified. Pinned restore/build (zero warnings/errors), gameplay tests, occupied-port/version/reconnect/server-stop/timeout regressions, graphical editor import and main-scene run also pass. The reviewed source baseline is recorded in the first local Git commit using the existing configured author identity. A clean-checkout test and CI remain next M8 work after the initial local baseline; actual cross-machine testing and M10 release gates remain open.

## 2026-10-02 — M7 saved server addresses (owner accepted)

The owner says “Looks good, accepted. Continue.” This accepts local operator controls at prototype quality and authorizes the next M7 slice. The graphical join menu now explicitly saves up to eight addresses, offers a dropdown to fill address/port, and removes the selected saved entry. Selecting/saving does not start a connection; Join remains explicit. Hostnames are normalized for case/one trailing dot, IPv4 forms are normalized, exact endpoint duplicates are suppressed, and different ports remain distinct. No discovery, DNS lookup, ping, or online/population claim is triggered by managing addresses.

`SavedServerList` stores bounded version-1 JSON at `user://saved_servers.json` (normally the TankArena Godot user-data folder under Windows AppData). Limits: eight entries, 8192 file bytes, address 253 characters, DNS labels 63, and the existing 1024–65535 port range. Only valid IPv4/ASCII hostnames are saved; URLs, paths, embedded ports, invalid labels, wildcard/multicast, and IPv6 are rejected. Writes flush a unique temporary sibling and atomically replace the target. Failed writes preserve the prior data/list; unreadable/invalid/unsupported files remain intact, with saving disabled and manual joining available. Duplicate keys/unknown fields/normalized duplicate endpoints are rejected. A long dropdown label cannot expand the menu beyond the viewport. The player name is not persisted; several open clients use independent snapshots and last successful explicit save wins.

Files: added `src/networking/SavedServerList.cs`, `tests/TankArena.Gameplay.Tests/SavedServerListTests.cs`, `tests/saved_servers_smoke.gd`, and `tests/Test-SavedServers.ps1`; updated `src/presentation/ConnectionScreen.cs`, gameplay test project/Program, and README plus hosting/setup/architecture/decisions/roadmap/status docs. Godot generated companion UIDs. The graphical fixture overrides the save path to an isolated `.godot` file; no owner bookmark file was written. No external asset, dependency, competitor material, license choice, or provenance concern was introduced. Gameplay tuning, operator settings, and protocol 14 remain unchanged.

Final validation on pinned .NET 10.0.401/Godot .NET 4.7.2: restore, game build (zero warnings/errors), and gameplay tests pass. Pure checks cover normalization, duplicates and port distinction, full list/removal/order, invalid endpoints/ports/schema/types/duplicate keys, bounded persistence, atomic replacement, damaged-file preservation, and failed replacement with temporary-file cleanup. Graphical editor import and 600-frame main scene pass with clean logs. Fresh graphical save/join/corrupt-file processes pass: restart persistence, explicit selection, a real configured Causeway server on a non-default port, bot fill, disconnect persistence, 253-character address containment, malformed-address feedback, and manual joining while a corrupt saved file stays untouched. The menu capture was inspected. The existing graphical host selector/stop/return-to-practice regression passes. Initial validation exposed a nullable warning, an overload typo, and the Windows-specific UnauthorizedAccessException for the intentional failed-save test; all were corrected before final passing validation.

Known limits: local explicit addresses only, eight entries, ASCII hostnames/IPv4, no nickname or automatic recent-history feature, no live synchronization between clients, and no server-health/discovery claims. Corrupt-file recovery requires preserving/renaming the file and reopening the menu. The shared graphical port field also supplies hosting. Owner saved-address workflow review and the deferred actual cross-machine/group gate remain open. Smallest next step after owner review: a local M7 integration checkpoint, then M8 private repository preparation without claiming community/public readiness.

## 2026-10-01 — M7 local operator terminal controls (owner accepted on 2026-10-02)

The owner says “Looks good, accepted. Continue.” This accepts round-boundary rotation at prototype quality and authorizes the next M7 slice. Dedicated servers started through `-Server` or `-ServerConfig` now offer local stdin `help`, `status`, and `kick <player-id>`. Status prints address/port, current/next map, round/state/time, connected human IDs/names/kills/deaths, and bot count as one escaped JSON diagnostic line. Commands execute on the Godot main thread; a background reader hands off bounded text. Limits are 128 characters per line, 16 queued commands, and four commands per frame. Oversized input is rejected as a whole, queue overflow reports dropped commands, blank lines do nothing, and an initial redirected UTF-8 BOM is accepted. Closed/unavailable stdin is reported without stopping play.

Only connected human IDs can be removed. `ConnectionSession.KickClient` is local and has no RPC attribute; it guards server/listening/local-call context and uses the existing disconnect path. Peer-left cleanup is idempotent, preserving the normal roster/score/input/shell cleanup and one-human filler. Other clients stay connected, removed peers can rejoin with a new ID, and the final removal leaves an empty waiting server. The client retains the existing generic disconnect message. No persistent ban, reason delivery, graphical admin screen, remote listener, account/password, setting/schema/protocol change, or gameplay tuning change is introduced. Protocol remains 14.

Files: added `src/networking/ServerOperatorCommand.cs`, `ServerOperatorInbox.cs`, and `ServerOperatorConsole.cs`; updated `ConnectionSession.cs` and `src/presentation/ConnectionScreen.cs`; added `tests/TankArena.Gameplay.Tests/ServerOperatorTests.cs`, `tests/server_operator_smoke.gd`, and `tests/Test-ServerOperator.ps1`; updated test project/Program and README, hosting/setup/architecture/decisions/roadmap/status documents. Godot generated script UIDs. All code is independently authored; no third-party asset, dependency, competitor material, license decision, or provenance concern was introduced.

Validation: required .NET 10.0.401 restore/build (zero warnings/errors)/gameplay tests pass. Pure checks cover command grammar/IDs, invalid/control/oversized input, whole-line discard and recovery, EOF final line, cancellation, bounded queue/drop reporting, and initial versus embedded BOM. Godot .NET 4.7.2 graphical editor import and 600-frame main scene pass with clean logs. Production headless stdin accepts commands. Graphical two-client operator checks pass directly and through the actual Windows launcher: empty/populated status, names/scores, invalid/stale IDs, 10,000-character rejected line followed by valid input, targeted removal, remaining-client continuity, filler return, rejoin, final human removal, world/roster reset, empty waiting server, and closed stdin without server exit. The disconnect screen was inspected. The runner retains and cleans up its actual launcher engine child as well as the parent/client processes.

A repeated launcher check after graphical startup caught an initial UTF-8 BOM corrupting `status`; a safe character-code diagnostic identified U+FEFF, the reader was fixed, and the exact formerly failing sequence was rerun before final validation. Temporary diagnostics were removed. The initial launcher test left an owned engine child running; it was identified by exact workspace/test arguments and stopped, and the runner now owns that child explicitly. No user's existing editor/game was stopped. Final connection regressions pass for occupied port, mismatch, reconnect, server stop, and timeout. The accepted full graphical rotation regression passes through actual UDP relays at 80 ms each-way delay, ±40 ms jitter, 10% loss, and zero overflow, including late join/rejoin and cleanup. Final process inspection found no remaining owned Godot console engine.

Known limits: headless local terminal only; removed clients see generic disconnect and may reconnect immediately; no persistent moderation or public-readiness claim. Owner operator-workflow review and the deferred real cross-machine/group gate remain open. Smallest next step: owner tries status and kicking, then a small local saved server-address list for easier joining without hosted discovery or accounts.

## 2026-10-01 — M7 optional round-boundary map rotation (now owner accepted)

The owner says “Looks good, accepted. Continue.” This accepts the server-selected map pass at prototype quality and authorizes the next M7 slice. Optional `mapRotation` in version-1 settings now cycles shipped layouts after completed round breaks. It defaults to an empty list (fixed map), accepts up to eight shipped names, requires the first to match `map`, permits repeats, and wraps in order. The graphical host remains a fixed-map host. No accepted gameplay tuning changes: production still uses 180-second rounds, five kills, eight-second breaks, existing bot handoff, and existing protection/respawn/movement/shot values.

The result text names the next map. At restart the server preserves connections and slot identities, replaces only course geometry, clears held movement and buffered prediction/interpolation, returns tanks to the new authored spawns, and resets scores/lives/protection through the existing round flow. Shared floor/walls and mixed shot panels remain; the phase timer continues. Empty servers wait instead of cycling. Protocol 14 retains the nine-byte current-map hello, adds a validated server-only reliable map transition, and gates movement snapshots/inputs and fire requests by map revision. Stale traffic is rejected before changing sequence/tick state. Reliable map state precedes roster/combat/match updates, including correcting a hello that overlaps a transition. Disconnect clears revision/rotation state and restores Circuit; startup applies the configured first map/list again.

Files changed: `src/networking/ServerSettings.cs`, `ConnectionProtocol.cs`, `ConnectionSession.cs`, `NetworkPlayerRoster.cs`, `NetworkMovement.cs`, `NetworkCombat.cs`, and `NetworkMatch.cs`; `src/presentation/ConnectionScreen.cs`; `config/server.example.json`; `tests/TankArena.Gameplay.Tests/ServerSettingsTests.cs`; the networking smoke fixtures' current protocol/RPC signatures. Added `tests/network_rotation_smoke.gd` and `tests/Test-NetworkRotation.ps1`. Updated README, hosting/setup/group/style/architecture/decision/roadmap/status documents. No third-party dependency, asset, competitor material, license decision, or provenance concern was introduced.

Validation: required pinned restore, game build (zero warnings/errors), and gameplay math/settings tests pass. Settings tests cover default-off, order, repeats/single-entry, null, wrong types, unknown/path names, mismatched first entry, and overlong lists. Matching Godot .NET 4.7.2 graphical editor import and 600-frame graphical main-scene run pass with clean logs. A complete graphical Circuit → Causeway → Switchback → Circuit cycle passes with a real configured server plus early/late/rejoining clients, physical layout/collider agreement, preserved slots, round spawn reset, a live shell cleared at finish, named next-map text, filler handoff/refill, stale movement/fire and forged map rejection, buffered-state cleanup, and teardown. The final strengthened rotation fixture also passes with actual UDP relays at 80 ms each-way delay, ±40 ms jitter, 10% loss, observed drops/reordering, and zero relay overflow. The final graphical round-four HUD/radar capture was inspected. The initial rotation fixture used an unsupported GDScript read of a C# collection; it was corrected to the Godot peer API before the final passing runs.

Regression checks pass: graphical two-client combat/scoring/round restart; graphical saved settings with bots enabled/disabled plus production config dry-run/bad-file rejection; graphical all-three-map startup/late-join/rejoin checks; authoritative movement; phase-panel authority; occupied port, protocol mismatch, reconnect, server stop, and timeout. These are same-machine checks, not owner rotation acceptance or separate-device evidence.

Known limits: saved-config rotation only; no graphical rotation editor, voting, custom content, downloads, hot reload, separate loading/ready barrier for shipped scene changes, improved bot pilot, moderation, or community-ready claim. Local shipped geometry is loaded synchronously, with map-revision input gating; larger or custom maps would need a separate loading/identity design. Human map flow/readability and bot usefulness across rounds still need owner review. The deferred cross-machine/group gate remains open. Smallest next step: owner plays the configured rotation, then add a narrow local operator-control slice for status and removing a disruptive peer without adding accounts or hosted services.

## 2026-10-01 — M7 server-selected built-in maps (now owner accepted; startup-only scope extended above)

The owner says “Looks good, continue.” This accepts the saved server-settings workflow at prototype quality and authorizes the next M7 slice. Hosts can now select Circuit, Causeway, or Switchback in the graphical host dropdown or the version-1 JSON `map` field. Omitted map preserves Circuit. The match HUD names the selected layout. Selection stays fixed for the server session, including rematches; live rotation remains the next slice.

Protocol 13 adds one built-in map ID to the exact nine-byte compatibility hello. The server selects the layout and ignores the client's map preference. Clients load their static geometry and map-specific spawn positions before completing compatibility/authentication and sending the existing ready acknowledgement. Late joins and reconnects receive the same layout before spawning. Clients cannot send a map-change RPC, arbitrary scene path, or custom content. World floor/perimeter, fixed west panels, changing east panel, authoritative shot/phase rules, and eight slot identities are shared. Disconnect clears the existing movement/combat state and restores Circuit plus original spawn transforms.

The eight-slot clearance test found two incompatible inherited positions: Causeway's NorthSpawn touched the north ramp and Switchback's EastSpawn overlapped east cover. Multiplayer-only inherited layout scenes move those markers to (-9, 0.05, -27) and (27, 0.05, 0), respectively, retaining their headings. Practice layouts/spawns and all combat/movement/round tuning remain unchanged.

Files: new `src/networking/BuiltInMaps.cs`, `scenes/arena/multiplayer_causeway.tscn`, `scenes/arena/multiplayer_switchback.tscn`, `tests/network_maps_smoke.gd`, and `tests/Test-NetworkMaps.ps1`; updated `ConnectionProtocol.cs`, `ConnectionSession.cs`, `NetworkPlayerRoster.cs`, `ServerSettings.cs`, `src/presentation/ConnectionScreen.cs`, `config/server.example.json`, pure protocol/settings tests and their project, multiplayer-screen smoke, and the roster/movement/smoothing/combat/bot/conditions/phase/capacity smoke fixtures' explicit versions. README and current hosting/setup/architecture/design/style/roadmap/decision/status documents were updated. Godot generated script UIDs. All additions are independently authored project code/scenes; no asset, dependency, competitor material, license choice, or provenance concern was introduced.

Validation on pinned .NET 10.0.401 and Godot .NET 4.7.2: required restore/build (zero warnings/errors)/gameplay tests pass, including unknown map names/paths/null, default backward-compatible settings, supported map IDs, invalid map byte, and old/truncated/oversized hello rejection. Matching graphical editor import and 600-frame graphical main scene pass after final C# edits. Final graphical three-map tests pass with a real configured server plus early/late clients, eight clear supported markers per layout, physical deck collider agreement, map application before connected state, bot handoff/refill, same-client disconnect/rejoin, and Circuit/slot cleanup. Each map's first-person HUD/radar capture and the graphical host selector were inspected. The graphical host selects Switchback and returns to practice successfully. Existing graphical two-client combat, headless phase-panel, settings/dry-run/bad-file, occupied-port/version/timeout/reconnect/server-stop regressions pass. The actual adverse-UDP check also passes at 80 ms each-way delay, ±40 ms jitter, 10% loss, outage/reconnect, and zero relay overflow (215 ms median acknowledgement, maximum replay 83). These are local samples, not LAN/WAN or human playtests.

Validation caught the two blocked spawn slots above, which were corrected before the final passing map runs. A combat regression also caught Godot's exact-argument binding when the original StartServer signature was expanded; restoring its three-argument Circuit wrapper and adding the separate StartMappedServer method fixed that regression. No failure remains blocked or counted as a pass.

Known limits: map selection is startup-only; no live rotation, custom maps, map hashes/content transfer, new bot navigation/difficulty, moderation, or public readiness is claimed. Server bot navigation remains the simple direct-sight/patrol pilot and needs human assessment on these layouts. Owner map-playtest and the deferred real cross-machine/group gate remain open. Smallest next step after owner review: a bounded server-owned map rotation at round boundaries, with an explicit client world transition before gameplay resumes.

## 2026-10-01 — M6 accepted; first M7 dedicated-server settings slice

The owner says “Last change was accepted, continue with TankArena roadmap.” This accepts the last ground/perimeter and entirely fixed practice-target revision at prototype quality and authorizes M7. No claim is made that every historical checklist item was separately exercised. Fresh-player identity, real cross-machine/group play, and public-hosting/release review remain open.

The existing headless multiplayer server now accepts a versioned local JSON settings file for its explicit IPv4 bind, UDP port, round duration, kill target, rematch delay, and existing one-human filler toggle. `Network-TankArena.ps1 -ServerConfig <file>` hosts with it; adding `-CheckServerConfig` validates and exits without opening a port. Unknown/duplicate fields, invalid types/ranges, unsupported versions, oversized files, and unreadable settings fail instead of silently replacing values. UTF-8 BOMs and paths containing spaces are supported. The default example preserves 127.0.0.1:28740, 180-second rounds, five kills, eight-second breaks, and the enabled filler. Capacity remains eight humans and the map remains Circuit. Protocol 12, movement, shells, collision, and lifecycle rules are unchanged. Settings apply at startup rather than live reload.

Files: added `src/networking/ServerSettings.cs`, `config/server.example.json`, `tests/TankArena.Gameplay.Tests/ServerSettingsTests.cs`, `tests/server_settings_smoke.gd`, `tests/Test-ServerSettings.ps1`, and `docs/SERVER_HOSTING.md`; updated `src/presentation/ConnectionScreen.cs`, `Network-TankArena.ps1`, test project/runner, `.gitignore`, README, and current status/roadmap/decision/architecture/setup/style/product/design documents. Godot generated companion script UIDs. The conventional `config/server.local.json` operator copy is ignored for eventual version control.

Validation: exact .NET 10.0.401 and Godot .NET 4.7.2 confirmed. Required restore, build (zero warnings/errors), and deterministic gameplay tests pass. Tests cover defaults, supported bounds, malformed/unknown/duplicate/null/wrong-type settings, invalid addresses, file-size limit, and BOM handling. Matching graphical editor import and a 600-frame graphical main-scene run pass. The real configured-server/separate-client checks pass with graphical clients, both filler modes, six-second rounds, target 17, two-second breaks, client-replicated finish/rematch, and entity cleanup; the custom-clock HUD screenshot was inspected. Production dry-run succeeds, bad range/unknown fields return exit 1 before hosting, and the shipped launcher check command passes. Existing graphical real-server/two-client combat, headless bot/handoff, and graphical startup/12-resize/three-window-cycle regressions pass. The first new integration run caught a test-script syntax error; it was fixed before the passing runs. Initial sandbox restore could not read user NuGet settings; authorized normal local access passed. No validation block remains.

No default tuning changed and no external dependency, asset, competitor material, public service, license selection, or provenance concern was introduced. Operator ranges mirror existing match/client limits: round 5–1800 seconds, target 1–1000, break 2–30 seconds, port 1024–65535. Known limits: config checking does not prove local address ownership or port availability; actual startup does the bind. No map choice/rotation, configurable multi-bot population, moderation, log rotation, packaged server, LAN/WAN proof, or new host UI settings are provided in this slice. The owner subsequently accepted this hosting workflow with “Looks good, continue.” M7 is not complete or community-ready. Smallest next implementation slice after review: synchronize a server-selected built-in layout across clients, preserving authoritative collision and late join, then add rotation and narrow operator controls.

## 2026-10-01 — M6 floor/wall revision and strictly fixed practice targets

The owner found the first ground/wall pass improved but still insufficiently polished, noticed odd lines in the center of the floor, and clarified that stationary tanks must never move or rotate. This revision supersedes the target tracking and floor-seam behavior described in the historical entry below; it was subsequently owner-playtest accepted on 2026-10-01.

The center lines came from two long raised lane-marking meshes in the shared obstacle course. They were removed from Circuit and both inherited practice layouts, as well as multiplayer Circuit. Ground material joints and tile-to-tile steps are now disabled, leaving smooth two-scale procedural color variation with no drawn floor lines. The perimeter keeps low-contrast panel joints, smooth surface variation, a slightly darker base, and a lighter upper cap, all in one opaque material. No collision, light, shot-surface rule, or network protocol changed.

The practice target controller no longer reads player position or sight, aims, or changes any transform. Each target fires a normal shell along its authored fixed heading after a randomized 4–6-second interval; destroyed/protected targets do not fire. All three can be shot and respawn as before. Their ordinary shell speed/lifetime/cooldown/one-slot cap remain 27 units/second, 2.8 seconds, 0.8 seconds, and one. Target fire remains practice-only and enters normal combat feedback.

Changed `config/arena_surface.gdshader`, `src/gameplay/bots/StationaryTargetController.cs`, both arena scenes, the shared obstacle course and inherited layout scenes, `tests/stationary_target_fire_smoke.gd`, and `tests/m6_map_gallery_smoke.gd`. Ground material: joint strength and panel variation zero, smooth texture strength 0.22. Perimeter: 8×3.2-unit soft panels, joint strength 0.09, panel variation 0.045, smooth texture strength 0.12. The procedural variation is color/roughness only; no external texture, model, dependency, or provenance issue was introduced.

Pinned restore/build (zero warnings/errors)/gameplay tests pass. Godot .NET editor import, 600-frame main-scene run, and graphical startup/resize pass. The focused target test verifies a live shot and unchanged full target transform on every physics tick. Circuit/Causeway/Switchback gallery, phase-panel, fixed-surface, encounter, shot/radar, world-shot, and bot navigation regressions pass. A local server/two-client phase-panel regression also passes with the shared arena. First-person and overhead renders show no long bright markings or floor grid. Limits: still renders cannot prove motion comfort on the owner's display; the fixed shot headings and 4–6-second cadence need owner feel testing. The next step is an in-game review, then M7 if accepted.

## 2026-10-01 — M6 first arena surface and practice-target polish (superseded)

The owner played the prior mixed BANK/PASS surfaces and Circuit/Causeway/Switchback layouts and said, “Looks good.” That accepts the earlier M6 candidate at prototype quality. This follow-up is a new playtest candidate, not yet owner accepted.

Ground and perimeter walls now use one original world-space material shader with broad, soft joints and slight panel-to-panel color variation. The perimeter also has a subdued upper band. The pattern is part of the surface material, avoiding overlapping line meshes. The same ground/wall treatment appears in practice and multiplayer; collision, lighting, and shot rules are unchanged. The existing lane lines remain separate and raised.

The three stationary practice tanks now turn in place toward a visible, vulnerable player and fire standard physical shells at varied intervals. They do not translate or chase. A wall or cover must leave a clear ray to the player before aiming/firing. Their shells use the existing ricochet/pass, one-hit, protection, radar, and combat-cue systems. This is practice-only and changes no multiplayer authority or protocol. The targets keep a distinct identity color from the mobile bot.

Files: new `config/arena_surface.gdshader`, `config/target_weapon_default.tres`, `src/gameplay/bots/StationaryTargetController.cs`, and `tests/stationary_target_fire_smoke.gd`; changed `scenes/bootstrap.tscn`, `scenes/arena/multiplayer_world.tscn`, `scenes/tanks/prototype_target_tank.tscn`, `src/presentation/PracticeCombatFeedback.cs`, and the click/phase practice test fixtures. Roadmap, design, architecture, decisions, style kit, and README now record this pass.

Tuning: ground 8×8-unit panels with 0.055-unit soft joints, strength 0.08, and 0.035 panel variation; perimeter 8×3.2-unit panels with 0.045-unit joints, strength 0.09, and 0.045 variation. Target sight 30 units, turn 75°/second, random interval 4–6 seconds (first delay 60% of that after setup/respawn), ±5° aim error, 27-unit/second shell speed, 2.8-second shell life, 0.8-second weapon cooldown, and one live shell per target. These are prototype values for owner feel testing.

Pinned restore, C# build (zero warnings/errors), and gameplay math tests pass. Godot editor import, graphical main-scene startup/resize, focused stationary LOS/cadence/immobility/cue check, practice encounter/radar/world-shot/fixed-surface/map-gallery/bot-navigation regressions, and phase-panel regression pass. The graphical click-fire check passes; its headless run cannot capture the mouse and is not a valid control check. The first-person still capture was inspected for surface seams. No new external asset, dependency, or provenance concern. Known limits: stationary target timing/aim and surface detail have not had an owner in-motion playtest; a still cannot prove freedom from flicker while driving. No new cross-machine or public-server evidence is implied. Next: owner tests the practice targets and ground/wall look during movement, then begin M7 if accepted.

## 2026-10-01 — M6 mixed surfaces, arena materials, and three practice layouts

The owner selected a mix of changing and fixed BANK/PASS surfaces as M6's direction and asked to finish the milestone. The existing changing east panel stays server-owned in multiplayer. A permanent west BANK/PASS pair now appears in practice and multiplayer; F4 continues to swap only the east panel for a fixed comparison in practice. Shared ground, wall, cover, ramps/deck, jump pads, ricochet walls, and lane-line materials use a more restrained palette that lets rule panels stand out. No physical surface, collision shape, shot timing, damage rule, or network protocol changed. Lane-line mesh height moved from 0.008 to 0.025 units for cleaner separation from the ground.

Practice now has three original obstacle layouts: Circuit (prior course), Causeway, and Switchback. F6 cycles them by reloading practice, resetting tank/bot/phase state. The two new `.tscn` layouts inherit and reposition the project's own course pieces; the changing east panel and fixed west pair stay common. The gallery check also confirms at least five clear authored practice respawn markers in each layout. Multiplayer still uses Circuit. Synchronized server-selected map rotation is M7 work, not implied by these local practice layouts. CTF and powerups are deferred pending evidence that the core mix needs them.

Changed `scenes/bootstrap.tscn`, `scenes/arena/multiplayer_world.tscn`, `scenes/arena/m0_obstacle_course.tscn`, added `scenes/arena/m6_causeway.tscn` and `m6_switchback.tscn`, added `src/presentation/PracticeMapSelector.cs`, updated `src/presentation/PracticeSurfaceComparison.cs`, and extended `tests/fixed_surface_comparison_smoke.gd` and `network_phase_panel_smoke.gd`. Added `tests/m6_map_gallery_smoke.gd` to check all three layouts' scene loading, initial player/bot clearance, bot routing, and mixed panel presence. The style/design/roadmap/setup records were updated with controls and limits.

Pinned .NET SDK 10.0.401 and Godot .NET 4.7.2 were confirmed. Restore, build (zero warnings/errors), and gameplay math tests pass. Matching editor import and a 600-frame main-scene run pass. Headless fixed-panel shot and map-gallery checks pass. The graphical map-gallery check passes on the Mobile/D3D12 renderer; three overhead captures were inspected. The existing practice encounter and three-process network-bot regressions also pass with the new west panels. The three-process network phase/panel regression passes on server and two clients, including physical west BANK/PASS shots. The graphical startup test passes 12 size changes, three maximize/minimize/restore cycles, and clean exit; its first-person capture was inspected. A first sandboxed run could not read the user NuGet configuration and Godot certificate store; reruns with local NuGet settings or normal Windows app access passed. These checks do not establish tank-height readability during play, fun, or cross-machine network behavior.

New presentation values: ground `(0.26, 0.31, 0.35)`, perimeter `(0.26, 0.39, 0.45)`, warm climb `(0.58, 0.55, 0.47)`, clay jump `(0.55, 0.48, 0.42)`, neutral cover `(0.35, 0.42, 0.47)`, teal ricochet walls `(0.29, 0.58, 0.62)`, and lane markings `(0.48, 0.59, 0.59)`. Existing lighting and weapon tuning remain unchanged. No external asset, dependency, copied design, or new provenance concern was introduced. The public name and license remain undecided.

M6 is now an **implementation candidate**, not playtest accepted. The smallest next step is the owner's in-game review of all three layouts and the mixed multiplayer arena, focusing on bank/pass choices and readability during movement. If accepted, record M6 as owner-playtest accepted and begin M7. The fresh-player identity/group gate remains deferred to M11, with cross-machine validation required before M7 can claim public multiplayer readiness.

## 2026-10-01 — Put server accessibility before public-playtest preparation

The owner prioritizes accessible multiplayer before the standalone UX milestone and possibly before repository preparation. `ROADMAP.md` now places Community Server Foundation at M7, directly after M6; repository readiness is M8, desktop experience M9, security/licensing review M10, and limited outreach M11. M8 private repository preparation and M10 risk/provenance inventory may overlap M7. Public source, downloads, or internet-reachable servers still depend on the applicable M10 release review. M7 implementation can proceed using local multi-client evidence, but completion and public multiplayer claims require the deferred real cross-machine/group checks. This plan does not presume a hosting provider, matchmaking service, or completed public server.

This is a planning-only change. No server, GitHub repository, executable package, code, asset, dependency, tuning, or public release was changed; no build or playtest was run. The smallest next step remains the M6 arena material rhythm, followed by a narrow M7 hosting/joining design and validation plan.

## 2026-10-01 — Roadmap expanded for public readiness

The owner requests explicit milestones for GitHub and contributor readiness, a polished standalone desktop experience, a small free/limited audience test, and security/legal review. At this checkpoint, `ROADMAP.md` tracked these as M7–M10 and moved the former platform M7–M10 to M11–M14. This numbering was later revised by the 2026-10-01 server-accessibility decision above. The original plan allowed private repository preparation and early security/provenance review to begin while M6 continued; public source or builds required release review. It did not authorize publication, select a public name or license, or imply the game was ready for unknown machines or internet hosting. The deferred M5 cross-machine/group test remained a gate before community-server or public multiplayer-readiness claims.

This entry recorded planning only. No GitHub repository, executable package, outreach, security audit, code, gameplay tuning, or asset change was made for that update. No build or playtest was run for those documentation edits. The next implementation slice was the M6 arena material rhythm.

## 2026-09-27 — Forward plan after M4

The owner finds the current game fun and asks that the next milestones address resemblance to its inspirations and overall look/feel. `ROADMAP.md` then sequenced M5 as a complete server-owned FFA match with its first feedback/readability pass and a mixed-experience group playtest. M6 is an original identity experiment and style kit before CTF, powerups, or map expansion. Hosting/discovery and creator tools (then numbered M7/M8; currently M7/M12 after later revisions) remain conditional. The proposed reactive arena is a hypothesis for playtesting, not an approved or implemented mechanic; no public name or final visual direction has been selected. Existing originality and asset-provenance constraints remain in force.

This update changes planning documents only. No C# code, assets, tuning, packages, or scenes changed, and no build or playtest was run for this documentation change. M5 remains unstarted. The smallest next implementation slice is server-owned FFA scoring and a simple scoreboard, with focused rule/network validation before the following match-clock slice.

## 2026-09-27 — M5 first slice: server-owned FFA scoring

The multiplayer server now counts tank deaths and credits a shooter's projectile kill only after the authoritative projectile actually destroys a vulnerable tank. This includes a ricochet or chamber-to-muzzle hit. Self-hits and unattributed destruction do not award a kill. A bounded, server-only score snapshot replicates kills/deaths to clients; clients reject local/forged updates. The existing multiplayer panel shows a simple FFA scoreboard ordered by kills, deaths, then peer ID. Bot kills use the same rules. Scores are currently per active peer and are removed on disconnect; reconnect begins at zero. There is no match timer, target score, end/restart state, persistent identity, or readable player name yet. Protocol 7 excludes older builds.

Changed code: `src/gameplay/weapons/StandardProjectile.cs`, `src/networking/NetworkCombat.cs`, `src/networking/NetworkScoreboard.cs`, `src/networking/NetworkPlayerRoster.cs`, `src/networking/ConnectionProtocol.cs`, and `src/presentation/ConnectionScreen.cs`. Updated relevant network smoke scripts to protocol 7 and added score checks in the combat and bot runners. No new asset, package, service, gameplay physics value, or external material was introduced; no provenance concern identified.

Pinned .NET 10.0.401 restore/build and gameplay tests pass with zero warnings/errors when run with normal access to the installed NuGet configuration. The first sandboxed attempt could not read the user NuGet configuration; the local-config workaround also failed SDK resolution, so the authorized normal-access run was used. Matching Godot .NET 4.7.2 graphical editor import and a 600-frame headless main-scene run exit cleanly. The revised graphical two-client combat runner passes server and both clients, including direct projectile kill/death replication, forged-score rejection, reconnect, and visible scoreboard; its screenshot was inspected. The revised bot runner passes, including bot kill credit and an unattributed bot death. Protocol-7 connection, mismatch, reconnect, occupied-port, and timeout checks pass. The same hit event covers ricochet kills, but a ricochet kill was not separately exercised end-to-end; self-hit score and tie display also await focused checks. A sandboxed Godot probe emitted a Windows root-certificate-store error; the normal-access graphical rerun passed. These are local automated checks, not owner playtest or LAN/WAN proof.

Smallest next step after owner review: add server-owned match clock/score target/start/end/restart, then replace peer-number labels with validated player names and improve scoreboard presentation. M5 remains open.

## 2026-09-27 — M5 second slice: complete FFA round flow

The server now starts a round when at least one human is present. Default rules are 180 seconds or first to five kills, whichever comes first; after a result, an eight-second break leads to an automatic rematch. The winner is the unique top kill scorer; equal leaders or no kills draw. Scoring and shooting stop during the break, and old shells are removed. Restart clears kills/deaths, returns current tanks to their unique authored spawn slots, restores their life/protection state, and reenables server weapons. Late joiners enter the current round with zero score; leaving removes their score. With no humans the match returns to waiting. Clients display only server-replicated round, clock, result, and target, and cannot declare match outcomes. Protocol 8 excludes older clients.

Implementation: new `src/networking/FfaMatchRules.cs` and `src/networking/NetworkMatch.cs`; coordinated changes in `NetworkScoreboard`, `NetworkCombat`, `NetworkPlayerRoster`, `TankDamageReceiver`, `ConnectionScreen`, and `ConnectionProtocol`. `tests/TankArena.Gameplay.Tests/FfaMatchRulesTests.cs` covers leader/tie/zero-score/target/clock rules. Existing Godot network smoke tests use protocol 8; the combat runner now covers target-score finish, client result replication, automatic rematch, cleared shells/scores, renewed protection, timeout draw, late join, and forged match-state rejection. No new asset, dependency, external source, or changed movement/weapon tuning was introduced; no provenance concern identified.

Pinned restore/build/gameplay tests pass with zero warnings/errors. Matching Godot .NET 4.7.2 graphical editor import and 600-frame headless main-scene run pass without logged errors or warnings. Headless and graphical two-client combat checks pass after the final changes; the graphical HUD screenshot was inspected. Server-owned bot regression, protocol-8 connection/version/timeout checks, and the eight-client local capacity/leave/rejoin check pass. An impaired-network run initially failed because its UDP relay did not acknowledge the test's resume control command; a second run passed the full delay/jitter/loss/outage scenario with zero queue overflow (306 ms median acknowledgement, maximum replay 96). The relay-control failure remains intermittent and is not erased by the pass. These are local automated results, not owner acceptance, LAN/WAN validation, or a group playtest.

Known limitations: the match HUD is still a simple text overlay with numeric peer IDs; no chosen player names, polished results screen, audio/impact feedback, or multiplayer radar. The default 180/5/8 values are starting points awaiting owner playtest. A late joiner can enter an in-progress round, but no handicap or participation threshold is implemented. Bot movement continues during the result break although it cannot fire. M5 remains open; the smallest next slice is validated player names and a clearer match/score HUD, followed by feedback polish and group play.

## 2026-09-27 — M5 multiplayer radar after owner feedback

The owner reports the current multiplayer match looks good but notices it lacks radar. Connected clients now get the existing 220×220 heading-up radar in an upper-right clipped panel. It follows the local tank and reads already replicated opponents (including the server bot), shell replicas, and tagged major arena geometry. It excludes the local tank from the opponent dots and uses the tank's original material color for each opponent. The host spectator and disconnected screen show no player radar; reconnect binds it to the new local tank. The accepted practice radar remains unchanged in behavior. This is presentation only, with no new gameplay authority, network message, asset, or dependency. It reuses 36-unit range and 0.05-second refresh tuning; distant opponents outside that range do not appear.

Changed `src/presentation/radar/ArenaRadar.cs`, `src/presentation/ConnectionScreen.cs`, and `src/networking/NetworkPlayerRoster.cs`, plus focused graphical network smoke checks. Pinned restore/build/gameplay tests pass with zero warnings/errors. Matching Godot .NET 4.7.2 graphical editor import and 600-frame main-scene run pass. Practice shot/radar regression passes. The graphical two-client combat runner passes and its close-range screenshot confirms local marker, opponent dot, shells, and geometry; the separate bot runner passes with its radar bound to the local client. Reconnect binding is covered. A final lifecycle check initially found the radar could remain visible for one screen update after disconnect; immediate session-reset cleanup fixes it, and the graphical check passes after the fix. No new external material or provenance issue.

At this implementation checkpoint the radar still had no elevation cue, team semantics, or special objective markers; those are later design decisions. The following owner feedback accepted its preview, as recorded below.

## 2026-09-28 — M5 player names and match panel

The owner said the multiplayer radar looks good and asked to continue M5; that accepts the radar preview. The join screen now accepts a display name. At readiness, the server trims/collapses whitespace, permits ASCII letters/digits/underscore/hyphen, limits the display to 16 characters, falls back to `Pilot` for blank or over-32-character requests, and adds a case-insensitive numeric suffix for active duplicates. `Bot` is reserved. Names are match-only labels, not accounts; disconnect clears them and reconnect requests the name again. Reliable bounded score snapshots carry the server's names, and the result keeps the winner's name even if that peer leaves. Protocol 9 excludes older peers. The match/score/controls overlay has a dark contrast panel. No movement, combat, round, or radar tuning changed.

Changed `src/networking/PlayerNameRules.cs`, `ConnectionSession.cs`, `NetworkScoreboard.cs`, `NetworkMatch.cs`, `ConnectionProtocol.cs`, `src/presentation/ConnectionScreen.cs`, name unit tests, network/screen smoke tests, and setup/roadmap/decision/status documents. Pinned .NET 10.0.401 restore/build/gameplay tests pass with zero warnings/errors. Matching Godot .NET 4.7.2 editor import, 600-frame main-scene run, and graphical connection/multiplayer screen checks pass. The graphical real-server/two-client combat runner passes name replication, duplicate suffix, reconnect, named winner, and the prior combat/round checks; its screenshot was inspected. Protocol mismatch/connect/reconnect/timeout checks pass, as does the graphical bot regression. No external asset, dependency, source material, or provenance concern was introduced.

Known limits: names are ASCII-only and are neither persistent nor authenticated; two users can choose the same base name and receive suffixes. This overlay is a readability step, not the final visual language or an audio/impact feedback pass. LAN/WAN and fresh-player group play remain unverified. M5 is open; the next slice is original, readable combat feedback for firing/ricochet/hit/death/respawn, followed by owner and group playtests.

## 2026-09-28 — M5 first visual combat-feedback pass

Connected graphical clients now derive short visual cues from already validated server combat snapshots: an amber remote shot pulse, cyan ricochet pulse when a sampled shell reverses course, coral destruction pulse, and green respawn pulse. The local player instead receives compact `SHOT`, `BANK`, `DESTROYED`, and `BACK IN` text just below the sight line. A first graphical capture showed a near-camera shot pulse obscuring the view; local 3D firing pulses were removed, and the revised capture was inspected. Pulse duration is 0.42 seconds, with at most 40 visible pulses per client; local fire text lasts 0.18 seconds and other local text 0.75 seconds. These are presentation-only values. No combat rule, weapon/movement tuning, protocol, external asset, or dependency changed.

Changed `src/networking/NetworkCombat.cs`, `src/networking/NetworkPlayerRoster.cs`, `src/presentation/ConnectionScreen.cs`, new `src/presentation/CombatCueView.cs`, `tests/network_combat_smoke.gd`, and milestone/setup/decision/status documents. Pinned restore/build/gameplay tests pass with zero warnings/errors. Godot .NET 4.7.2 graphical editor import, 600-frame main scene, and graphical multiplayer screen pass. The real server/two-client graphical combat runner verifies observed shot and ricochet cues, destruction/respawn transitions, round flow, and reconnect; the final sight-line capture was inspected. The graphical bot runner also passes. Logs show no Godot warnings or errors in these runs. This is local automated validation, not owner acceptance or a mixed-experience playtest.

Known limits: the cue system can miss multiple rapid ricochets between snapshots, and protected tank contacts without destruction do not yet produce a distinct hit cue. No sound palette has been added. Pulse colors use text/shape context but have not been assessed for common color-vision needs or lower-end hardware. LAN/WAN and group play remain unverified. The smallest next slice is a small original sound/impact-feedback pass, then owner and group playtesting before closing M5.

## 2026-09-28 — M5 protected-hit and original sound pass

The owner accepted the previous visual-cue preview and asked to continue M5. A projectile that contacts an actively protected tank now reports a server-confirmed protected hit while preserving the existing rule: the shell ends, the tank survives, and score does not change. The server reliably sends only the impact sequence, shooter, victim, and finite location; clients reject local/forged impact updates. The victim sees `BLOCKED`, the shooter sees `SHIELDED`, and other clients see a violet pulse. Protocol 10 excludes old peers. This is presentation information, not a client hit decision. Ordinary solid world objects still ricochet or pass shots through and never absorb them.

Five short original PCM tones are synthesized at startup for fire, ricochet, protected hit, destruction, and respawn. Local cues play quietly without spatial attenuation; remote cues are positioned in 3D and stop beyond 32 world units. The palette uses 22,050 Hz mono 16-bit PCM; lengths are 0.09–0.23 seconds. Local fire volume is -19 dB, other local cues -14 dB, remote cues -10 dB before positional attenuation. At most 12 voices play at once. These are initial presentation values and need human volume/character review; no external sound file or dependency was introduced.

Changed `StandardProjectile.cs`, `NetworkCombat.cs`, `NetworkPlayerRoster.cs`, `ConnectionScreen.cs`, `CombatCueView.cs`, `ConnectionProtocol.cs`; added `CombatToneSynthesis.cs`, `CombatSoundView.cs`, and focused PCM tests; updated network smoke scripts, combat runner, and docs. Pinned .NET 10.0.401 restore/build/gameplay tests pass with zero warnings/errors. Matching Godot .NET 4.7.2 graphical editor import and 600-frame main scene pass. Graphical and headless real-server/two-client combat runners pass a protected projectile hit without destruction or extra death, confirmed shooter attribution, replicated victim cue, new audio playback, rejected forged impact state, and the existing match lifecycle. The shield-hit screenshot was inspected. Protocol-mismatch/connection and graphical bot regressions pass. A graphical impaired-network run first failed at the previously recorded relay control-file race; a second full run passed 80 ms each-way delay, ±40 ms jitter, 10% loss, partition/reconnect, and zero queue overflow (256 ms median acknowledgement, maximum replay 79). No Godot warnings/errors were logged in the final passing runs. The first staged protected-hit integration checks failed because the diagnostic shooter was restored by normal movement before firing; the test now launches from its controlled pose, with subsequent full runs passing. These checks prove event delivery and generated audio playback calls, not how the sounds feel to a human or behave across other speakers.

Known limits: audio has no in-game volume control yet, rapid bounces between snapshots can still lack a separate ricochet cue, and visual/audio legibility on other hardware remains unmeasured. Cross-machine and mixed-experience group play remain unverified. M5 stays open; the smallest next step is owner sound/impact playtest, then a cross-machine/group clarity check before closing the milestone.

Shared-projectile regression after the final change: headless `shot_radar_smoke.gd` and `encounter_smoke.gd` both pass, covering close ricochets, muzzle sweeps, tank-hit slot release, cooldown/cap/expiry, bot encounter rules, and respawn. The protected-hit event did not change those practice outcomes.

## 2026-09-28 — M5 feedback shared with practice

The owner accepted the multiplayer sound/protected-impact pass and requested its inclusion in single-player practice. The practice scene now routes player and bot fire, physical ricochets, protected contacts, destruction, and respawn through the same original pulse and synthesized-tone renderers used by multiplayer. Local `SHOT`, `BANK`, `BLOCKED`, `SHIELDED`, `DESTROYED`, and `BACK IN` text is shown for relevant player events. Target and bot events remain spatial. Cue text in both modes sits above the sight line with a dark outline after a graphical capture revealed poor contrast against a nearby violet impact. The shared projectile now reports each valid ricochet for presentation; damage, shot lifetime/slots, AI, scoring, and network authority are unchanged. Protocol remains 10.

Changed `src/gameplay/weapons/StandardProjectile.cs`, `src/presentation/CombatCueView.cs`, `CombatSoundView.cs`, `ConnectionScreen.cs`, new `PracticeCombatFeedback.cs`, `scenes/bootstrap.tscn`, focused practice smoke scripts, and milestone/design/decision/status documents. Pinned restore/build/gameplay tests pass with zero warnings/errors. Matching Godot .NET 4.7.2 editor import and 600-frame main-scene startup pass. Headless and graphical practice shot/radar checks cover ricochet feedback, protected contact without damage, shielded shooter text, and released shot slots; encounter checks cover player death/respawn text and bot firing. A graphical protected-hit capture was inspected after the readability adjustment. Real-server/two-client graphical combat regression passes after the shared-renderer refactor. No errors or warnings appeared in the new practice Godot logs. These are local checks, not an owner playtest of practice feedback or a fresh group test.

The existing 0.42-second/40-pulse, 12-voice, 22,050 Hz PCM, attenuation, and cue timing/volume values are reused; no combat or match tuning value changed. No new asset, package, external source, or provenance concern was introduced. Known limits remain: no practice volume setting, presentation colors need accessibility review, multiplayer can miss rapid bounces between snapshots, and cross-machine/group play is unverified. Smallest next step is an owner practice feedback playtest, followed by M5 group clarity and connection checks.

## 2026-09-28 — M5 LAN-address preflight and group-play readiness

The owner accepted the new practice feedback and requested continuation. The full real-server/two-client combat smoke runner now accepts an explicit IPv4 bind/join address, defaulting to its prior loopback behavior. On this Windows host, headless and graphical runs passed against its active Wi-Fi IPv4 address (`192.168.0.43` at test time), including join/rejoin, scoring, protected contact, result, rematch, and cleanup. The default loopback regression also passed. Both clients and server logged `NETWORK_COMBAT_PASS`; the runner's error/warning checks remained clear. Pinned restore, build, and gameplay tests pass with zero warnings/errors. This proves the non-loopback bind/join path on one machine only. It is not evidence of a second computer traversing the network or firewall. No game code or protocol changed; no new gameplay or audio tuning was introduced.

`docs/M5_GROUP_PLAYTEST.md` now gives the owner a short private-LAN setup, match sequence, and fresh-player observation questions. `docs/MULTIPLAYER_SETUP.md` reflects protocol 10 and the accepted feedback state. The small-group M5 gate remains open until people actually play across machines. No external asset, dependency, or provenance concern was introduced. The smallest next step is that cross-machine session, followed by fixes driven by its findings before M5 closeout.

## 2026-09-29 — Owner-directed M6 start: click firing and phase panel

The owner cannot currently run a multi-machine or group playtest, finds the existing game fairly fun, and explicitly directs work to M6. This is authorization to continue developing, not evidence that cross-machine behavior or fresh-player clarity passed. Preserve the M5 group checklist for later and require real cross-machine validation before community-server readiness claims. The owner also requests one shot per click rather than repeated shots while holding the mouse.

`TankInputReader` now emits one fire request for a newly pressed captured click and suppresses the mouse-recapture click. Practice `TankWeapon` retains its 0.12-second player cooldown and four active slots. Multiplayer click requests now travel through a reliable `NetworkCombat.RequestFire` RPC; the server validates the ready sender, active match, increasing bounded click sequence, and weapon rules before firing. Movement remains on its existing sequenced unreliable channel, and movement packets carrying the old held-fire bit are rejected. The server bot still uses its own authoritative weapon/intent. Protocol 11 excludes earlier clients. HUD and setup text say to click. No shell speed, lifetime, hit, score, or movement tuning changed.

The first M6 identity hypothesis is a practice-only `PhaseRicochetPanel` in the east lane. It remains a solid tank obstacle while shots reflect for five seconds and pass through for five seconds, with a one-second `PASS SOON` or `BANK SOON` warning before each boundary. Words and color indicate the rule on both sides. It uses only original Godot primitives/materials and the existing pass-through rule. The screenshot review found mirrored/overlapping text through its translucent phase; side-aware labels fix that, and the final warning/pass captures were inspected. The panel has no network synchronization or multiplayer placement yet. Compare it with simpler fixed bank/pass surfaces before deciding whether a changing surface improves the game or belongs in its identity.

Changed `TankInputReader.cs`, `TankInputIntent.cs`, `NetworkMovement.cs`, `NetworkIntentBuffer.cs`, `NetworkCombat.cs`, `ConnectionProtocol.cs`, `ConnectionScreen.cs`, `WeaponStatusHud.cs`, debug overlay, new `PhaseRicochetPanel.cs`, `scenes/bootstrap.tscn`, click/panel smoke scripts, revised multiplayer smoke scripts, and current planning/setup/design/decision documents. Pinned restore/build/gameplay tests pass with zero warnings/errors. Godot .NET 4.7.2 editor import and 600-frame main-scene startup pass. Graphical practice click checks verify hold produces one shot, a second click produces a second shot, and mouse recapture does not fire. Graphical phase checks verify a physical shell reflects, the warning appears, and a later shell passes through while tank collision remains. Practice shot/radar and bot encounter regressions pass. Graphical real-server combat and bot checks pass with protocol 11, including four-shot cap, forged-click rejection, match lifecycle, and reconnect. The eight-human/32-shell local capacity check passes. The impaired-network check failed once when one client disconnected before receiving the death revision; a separate rerun passed the full delay/jitter/loss/outage scenario with no relay overflow (297 ms median acknowledgement, maximum replay 87). This timing-sensitive failure is not erased by the pass and does not establish LAN/WAN reliability.

New tuning is confined to the practice panel's 10-second cycle, five-second reflective phase, and one-second warning. No external asset, dependency, source material, or provenance concern was introduced. Known limits: the phase panel is only a test fixture for practice, no original style kit or second design alternative is implemented yet, a click rejected during cooldown is not queued, and the separate reliable shot request may be processed before the server receives the latest movement/yaw packet under latency. Cross-machine/group play remains unverified. Smallest next step is an owner playtest of click firing and whether the phase panel adds useful tactical choices, then compare against fixed clearly marked surfaces before expanding M6.

## 2026-09-29 — M6 multiplayer phase-panel pilot

The owner tested and liked the first M6 click-to-fire and practice-panel slice. That accepts those practice/control changes at prototype quality, not the panel as the final signature mechanic. The east-lane panel now appears in the multiplayer arena at the same position and uses the same 10-second bank/pass cycle with a one-second warning. The server alone advances its phase and decides physical shell reflections/pass-through; clients receive bounded phase snapshots, show the corresponding color/text, and cannot change the server rule. Newly ready clients receive the current phase, periodic updates keep connected clients current, and disconnect resets the local display. Protocol 12 excludes older clients.

Changed `PhaseRicochetPanel.cs`, new `NetworkPhasePanel.cs`, `NetworkPlayerRoster.cs`, `ConnectionProtocol.cs`, and `scenes/arena/multiplayer_world.tscn`; revised protocol fixtures and added `network_phase_panel_smoke.gd` / `Test-NetworkPhasePanel.ps1`. Pinned restore/build/gameplay tests pass with zero warnings/errors. Godot .NET 4.7.2 editor import and main-scene startup logs are clear. The existing practice panel regression passes. A real server, two clients, and a graphical client pass the new check: server physical shells reflect and pass in their respective phases, the first client follows both states and the warning, a later client joins during pass, tank collision remains, and the server rejects a non-server phase update invocation. The graphical pass-state capture was inspected. The existing two-client network combat regression passes with protocol 12. The first graphical warning assertion missed its one-second window while the client was starting; the test now restarts the server phase after client readiness and the complete graphical check passes.

No new gameplay timing, weapon tuning, external asset, dependency, or borrowed material was introduced; the panel uses the existing original primitive presentation. Client display may trail the server by network delay near a switch, while the server's physical rule remains definitive. The local smoke uses loopback and is not cross-machine evidence; group testing remains deferred at the owner's request. The multiplayer panel and its readability in live combat await owner playtesting. The next M6 step is to gather that feedback, then compare the changing surface with a clearly marked fixed bank/pass layout before deciding what deserves further polish.

## 2026-09-29 — M6 fixed-surface comparison in practice

The owner played the server-owned multiplayer phase panel and reported that it works and seems like a neat idea. Mark that pilot owner-playtest accepted, without choosing it as the final signature interaction. The next planned experiment is now playable in practice: F4 swaps the east-lane changing panel for two permanent halves in the same footprint. Cyan `BANK` always reflects shells; violet `PASS` always transmits them. Both stay solid for tanks. The inactive layout is hidden, has no collision layer, and is absent from radar; returning to the changing layout restarts its cycle at bank. Multiplayer retains only the accepted changing panel and protocol 12.

Added `FixedShotPanel.cs`, `PracticeSurfaceComparison.cs`, and `fixed_surface_comparison_smoke.gd`; updated `scenes/bootstrap.tscn` and `ArenaRadar.cs` so active panels appear as geometry. Pinned restore/build/gameplay tests pass with zero warnings/errors. Matching Godot .NET 4.7.2 editor import and 600-frame graphical main-scene startup pass without logged errors/warnings. The focused comparison check passes headless and graphically: F4 swaps collision/radar state, real shells reflect from `BANK` and pass through `PASS`, and switching back restores the changing panel. Its graphical capture was inspected. Existing phase-panel, shot/radar, and bot encounter practice regressions pass, as does the real-server/two-client multiplayer phase-panel check.

The fixed halves are 2.8 units wide with a 0.4-unit gap, together matching the changing panel's six-unit span. The changing 10-second/5-second/one-second cycle, shells, movement, bot, and multiplayer rules were not retuned. No external asset, dependency, competitor material, or provenance concern was introduced; all new graphics are original Godot primitives/text. The fixed pair's feel and clarity are not yet owner-playtest accepted. Compare whether always having both choices makes aiming more deliberate or whether the changing warning creates better moments; use that feedback before selecting a mechanic and building the original style kit. Cross-machine/group play remains deferred by the owner.

## 2026-09-29 — M6 shot-surface style component

The owner played the F4 fixed bank/pass comparison, said it looks good, and requested continuation. This accepts the comparison as a useful prototype, not a choice between fixed and changing surfaces. The first small visual style pass now gives both kinds of panel a dark structural rim, narrow state-colored signal rails, and consistent two-sided labels. Cyan bank, violet pass, and amber warning retain their established words and face transparency. The visual geometry stays within the unchanged physical box; it adds no collision, shot effect, network message, protocol change, or new gameplay timing. Practice and multiplayer share the same presentation helper, while the fixed pair remains practice-only.

Added `src/presentation/ShotPanelVisual.cs` and `docs/M6_STYLE_KIT.md`; refactored `PhaseRicochetPanel.cs` and `FixedShotPanel.cs` to use the shared visual. Pinned restore/build/gameplay tests pass with zero warnings/errors. Godot .NET 4.7.2 editor import and 600-frame graphical main-scene run pass without logged errors/warnings. Graphical fixed-comparison and changing-panel smoke tests pass with real bank/pass shots and warning state; fixed, amber warning, and violet pass captures were inspected. A real server/two-client graphical multiplayer panel check passes and its capture was inspected. The existing panels' shot timing, labels, collision shapes, and network behavior remain covered by those checks.

No external asset, font, image, mesh, shader, dependency, competitor material, or provenance concern was introduced. Colors/proportions are presentation starting values, not balance changes or final brand decisions. This new visual treatment awaits owner playtesting at normal movement speed and distance. The next M6 style slice should test an original external tank silhouette and arena material rhythm while preserving the accepted lighting and combat readability. Cross-machine/group testing remains deferred at the owner's direction.

## 2026-10-01 — Replace rejected panel framing

The owner rejected the dark rim and signal rails, reporting black edge lines/flashing and asking for something modern, fun, interesting, and simple. The old screenshots and passing tests did not establish visual acceptance. Inspection found coplanar frame/box faces and a layered transparent box. ShotPanelVisual now uses opaque closed rounded extrusions: one mint tile for bank shots, three separated lavender bands for pass-through, steady amber warnings, and smaller plain dark text. No frame, intersecting trim, transparent panel faces, or animated flashing remains.

Changed ShotPanelVisual.cs, NetworkPhasePanel.cs, diagnostic warning logging in network_phase_panel_smoke.gd, and the style/roadmap/status/design records. The collider and 10/5/1-second cycle are unchanged. PASS gaps are visual only: tanks are still blocked by the whole panel and shells pass through the whole panel.

Pinned restore/build/gameplay tests passed with zero build warnings/errors. Graphical fixed-pair and phase-panel tests passed, including actual reflected/transmitted shells. Matching editor import and 600-frame main-scene startup passed after the final network change. Camera sweeps around front/back/oblique views of the changing panel and both sides of the fixed pair completed; captured edges were inspected and looked clean. The graphical multiplayer warning check failed repeatedly with sparse unreliable phase updates. Switching these small existing updates to reliable delivery fixed that observed failure; two successive graphical two-client runs then passed. There is no packet-shape or gameplay-timing change; protocol remains 12. Reliable delivery can still lag under congestion and does not prove cross-machine behavior.

No external asset, dependency, competitor source, or provenance concern was introduced. At this checkpoint the redesign awaited owner playtesting; the subsequent acceptance is recorded below.

## 2026-10-01 — Accepted panel look and shared tank exterior trial

The owner accepted the simple rounded bank/pass redesign after playing it and asked to continue. That closes the visual acceptance gate for the panel treatment, not the choice between fixed and changing rules. The next small M6 style trial replaces the box/cylinder exterior across practice player, bot, target, and multiplayer tank scenes with one low arcade shape: chamfered hull, rounded side runners, shallow canopy, and compact front emitter. Hull color remains the identity/radar color; canopy and runners derive lighter/darker shades. The player still sees the accepted clear first-person view because all generated local meshes use its excluded render layer.

Added `src/presentation/TankExteriorVisual.cs`; updated `scenes/bootstrap.tscn`, `scenes/tanks/prototype_bot_tank.tscn`, `prototype_target_tank.tscn`, and `network_player.tscn`; changed `NetworkPlayerRoster.cs` to apply color/layer through the shared visual and updated the practice radar regression to inspect the new hull material. Obsolete placeholder mesh resources were removed from those scenes. Existing collision boxes, muzzle origins, movement, shot timing, camera, radar behavior, and protocol 12 are unchanged. The target's smaller collider can sit just inside the shared visual outline.

Pinned restore/build/gameplay tests pass with zero warnings/errors. Matching Godot .NET 4.7.2 editor import and 600-frame main-scene startup pass. Graphical practice shot/radar and two-client roster checks pass; front/side/rear exterior captures were inspected under the accepted daylight. Final logs have no Godot warning or error. This is local executable and visual validation, not owner acceptance of the new silhouette. The next step is a playtest of opponent readability while driving and jumping, then an arena material pass if this tank direction feels right. No external asset, package, competitor material, or provenance concern was introduced.

## 2026-10-01 — Tank-serious exterior revision after owner feedback

The owner said the first shared exterior was better than the original but too cartoonish and goofy, and requested a fun, modern, simple, more grounded tank appearance. That first exterior trial is not accepted. `TankExteriorVisual.cs` now uses an angular sloped hull, dark track bodies with upper guards, a faceted turret, gun collar, dark muzzle sleeve, and small top hatch. It removes the domed canopy, rounded runners, and pale tip. The identity color remains visible on the turret and radar; the main hull blends it into matte slate. No external model or copied vehicle design is involved.

Updated `TankExteriorVisual.cs` and the bot/target tank scene identity properties; the practice radar regression now checks the turret's visible identity paint against the radar marker. Pinned restore/build/gameplay tests pass with zero warnings/errors. Matching Godot .NET 4.7.2 editor import, 600-frame main startup, graphical practice shot/radar, and graphical two-client roster checks pass. Front/side/rear captures were inspected under the accepted daylight; logs show no Godot warnings or errors. Collision, camera, muzzle, movement, shot rules, radar behavior, and protocol 12 are unchanged. The visual hull remains about 2.16 by 3.10 units, with tracks extending slightly beyond the collider. Matte material roughness is 0.83 and metallic is 0.06; these are appearance settings only. The owner's in-motion judgment of this revision remains open before expanding its materials across the arena. No new dependency, external asset, or provenance concern was introduced.

## 2026-10-01 — Rebuild the tracks as continuous belts

The owner said the angular tank is in the right direction but the first track blocks look glitchy and not much like tracks. This does not accept the exterior. The possible visual problem was the overlapping track/guard surfaces; the exact cause was not isolated from the earlier stills. `TankExteriorVisual.cs` now gives each side one closed, shaped dark belt and four visible road wheels. There are no overlapping guard slabs or coplanar decorative strips. The new wheels use the same team visibility layer as the rest of the local/remote tank, and the turret remains the identity-color cue.

Pinned restore/build/gameplay tests pass with zero warnings/errors. Matching Godot .NET 4.7.2 editor import and 600-frame main-scene startup pass. Graphical practice shot/radar and graphical two-client roster checks pass. Front/side/rear captures and six sampled views from a 120-frame camera orbit were inspected with no visible line flashing in those captures; this is not a full playtest or proof against every temporal artifact. Collision, muzzle, camera, movement, weapon, radar, and protocol 12 remain unchanged. No new external material, dependency, or provenance concern was introduced. Next: owner reviews the track and overall silhouette while opponents drive and jump; only then continue the wider arena material pass.

## 2026-10-01 — Provisional acceptance of tank track iteration

The owner says the continuous-belt tank exterior looks good and is acceptable for now. Treat this as playtest acceptance of the current visual baseline, not a final tank model, final art direction, or a decision about the signature shot-surface rule. The owner may still want refinement. No code or tuning changed at this acceptance checkpoint; the next small M6 style slice can test a restrained arena material rhythm around the accepted tank and panel readability. Cross-machine/group play remains deferred.

## Implemented gameplay

- First-person/tank-height camera fixed to the chassis centerline.
- Local meshes are hidden from their own camera; a small muzzle-aligned reference dot replaces the oversized hull/barrel silhouette. External cameras retain the complete model. The owner accepted the new view/shot behavior and lighting on 2026-09-27.
- Mouse X steers the whole tank; there is no independently controlled turret or pitch aim.
- W/S forward and reverse, A/D supplemental turn, Space jump, one shot per left click.
- Horizontal momentum is retained while airborne.
- Original 64×64 primitive arena with an open center, two-access raised deck, spaced jump pads, cover, and two angled ricochet panels.
- Visible finite-lifetime projectiles; solid world geometry ricochets by default, with optional authored pass-through and no world absorption. A chamber-to-muzzle sweep prevents close shots spawning beyond reflectors; tank impact/expiry/cleanup immediately releases the slot. Live bounces retain slots.
- One projectile hit destroys a vulnerable tank.
- Destruction flash, two-second respawn, two-second visible spawn protection.
- Firing cancels the shooter's spawn protection before launch.
- Player and bot use `CharacterBody3D`, explicit collision layer/mask `1`, and `safe_margin = 0.05`.
- Lifecycle recovery restores a tank below `Y = -10` or more than `100` planar units from its safe spawn; the increased radius covers every legitimate corner for both tanks.
- Heading-up radar in a fixed 220×220 overlay. The moving bot uses its red body color; stationary practice targets remain pink.
- F3 overlay exposes player firing/collision and bot behavior state, reaction timer, intent, movement, range, heading error, line of sight, and active tuning.
- Always-visible shot HUD shows available slots, per-shell lifetime recovery, the short firing cycle, protection, and respawning.
- Bot patrols authored points using collider-aware ground routes, observes only within range/FOV/line of sight, pauses before engaging, and forgets hidden targets.
- Bot predicts visible incoming shell threats and can jump through the same motor as the player, with reaction delay, missed observations, cooldown, and clearance checks.
- Initial spawns are separated by roughly 57 units; both respawns rank six authored clear markers by distance, cover, previous location, and nearby shells.

## Current tuning

All gameplay values are editable typed Godot resources under `config/`.

### Movement and camera

| Value | Current setting |
|---|---:|
| Max forward / reverse speed | `14.0` / `9.0` |
| Acceleration / ground deceleration | `20.0` / `24.0` |
| Keyboard turn speed | `120°/s` |
| Jump velocity / gravity | `9.0` / `24.0` |
| Mouse steering | `0.12°/pixel` |
| Camera FOV | `75°` |

### Player weapon and lifecycle

| Value | Current setting |
|---|---:|
| Projectile speed / lifetime | `30.0` / `3.0 s` |
| Fire cooldown | `0.12 s` |
| Maximum active projectiles | `4` |
| Maximum ricochets | `-1` (unlimited within the three-second lifetime) |
| Respawn / spawn protection | `2.0 s` / `2.0 s` |
| Destruction flash | `0.25 s` |
| Recovery minimum Y / maximum distance from spawn | `-10` / `100.0` |

### Practice bot

| Value | Current setting |
|---|---:|
| Full-turn heading error | `30°` |
| Fire tolerance / sampled aim error | `2°` / up to `±6°` |
| Retreat / approach distances | `12.0` / `20.0` |
| Approach / retreat throttle | `0.45` / `0.55` |
| Sight range / field of view | `28` / `140°` |
| Reaction / observation interval / lost-sight memory | `0.9 s` / `0.45 s` / `1.8 s` |
| Aim random seed | `37` |
| Patrol throttle / arrival radius / leg timeout | `0.4` / `3.0` / `18.0 s` |
| Route refresh / waypoint radius / goal change | `0.65 s` / `1.1` / `2.5` |
| Dodge sensing range / field of view | `22` / `220 degrees` |
| Dodge prediction horizon / reaction / jump window | `0.8 s` / `0.18 s` / `0.45 s` |
| Dodge cooldown / notice chance / seed | `1.25 s` / `80%` / `91` |
| Threat radius / vertical half-height | `2.2` / `0.85` |
| Fire cooldown / active shots | `0.65 s` / `2` |
| Projectile speed / lifetime / ricochets | `30.0` / `3.0 s` / unlimited |
| Stuck progress threshold / detection interval | `0.25` planar units / `1.0 s` |
| Recovery duration / throttle magnitude | `0.75 s` / `0.55` |

### Radar

| Value | Current setting |
|---|---:|
| World range | `36.0` |
| Refresh interval | `0.05 s` (`20 Hz`) |
| Target / projectile marker radius | `5.0` / `2.5` |
| Geometry line width | `1.5` |

## Architecture summary

- `TankInputReader` and `BotController` both implement `ITankIntentSource` and produce `TankInputIntent`.
- `TankMotor` consumes intent and owns local authoritative movement through Godot physics.
- `TankWeapon` consumes fire intent and creates `StandardProjectile` instances under explicit cooldown/active-shot rules.
- `TankDamageReceiver` owns vulnerable/destroyed/protected state and collision/visual state.
- `PlayerTankLifecycle` and `BotTankLifecycle` suspend actions and restore safe transforms.
- Deterministic math/rule classes are linked into the standalone console test project.
- Radar/debug code observes gameplay state and does not determine outcomes.

This separation provides a practical later seam for server-authoritative input without implementing networking prematurely.

## Validation state

Local validation on 2026-09-24 (America/New_York):

- Selected and installed .NET SDK: `10.0.401`; both projects select `net10.0` and C# `12.0`.
- Installed editor reports `4.7.2.stable.mono.official.ed1daf0bf`; the game resolves `Godot.NET.Sdk/4.7.2`.
- `dotnet restore .\TankArena.csproj`: passed.
- `dotnet build .\TankArena.csproj`: passed, zero warnings and zero errors.
- `dotnet run --project .\tests\TankArena.Gameplay.Tests\TankArena.Gameplay.Tests.csproj`: passed (`TankArena gameplay math tests passed.`).
- Matching Godot console executable with `--headless --path . --editor --import`: passed without logged warnings/errors.
- Matching Godot console executable with `--headless --path . --quit-after 600`: main-scene smoke run passed without logged warnings/errors. This does not validate interactive gameplay or rendering.
- Matching graphical editor launched with `--path . --editor --log-file .godot/validation-editor.log`; startup log reports GL Compatibility on Intel Arc 140T, with no logged warnings/errors at inspection. The owner subsequently confirmed the interactive regression checks passed.

Initial sandboxed attempts could not read NuGet settings or access Godot editor settings/cache and the certificate store. Repeating with approved normal local access resolved those errors; no toolchain files were changed.

All nine Markdown documents under `docs`, `AGENTS.md`, README, project/config files, all five scenes, gameplay/presentation source, and deterministic tests were inspected. Scene/config external resource paths exist. The folder has no Git metadata, as expected for this handoff; generated `.godot` state is present.

Earlier owner playtesting accepted movement and radar and confirmed a previous spawn-loop fix. After that, the owner reported three regressions:

1. bot could pass through objects;
2. player could no longer shoot;
3. player could spawn outside the world and fall indefinitely.

The owner subsequently reported: "I ran and confirmed those checks were successful." The current snapshot's regression gate is therefore **passed by owner playtest**, including startup/post-respawn firing and protection cancellation, player/bot collision, safe respawns, F3 telemetry, and radar/window responsiveness. This accepts the regression patch, not the remaining M3 behaviors.

## First local regression gate

Status: passed by owner confirmation following local executable validation. Retain this checklist for subsequent behavior changes:

1. No C# compile errors or warnings; deterministic console tests pass.
2. Player fires immediately after startup while the mouse is captured.
3. Player fires after destruction/respawn; that first shot removes the cyan protection visual.
4. Bot visibly collides with each outer boundary and representative obstacles instead of passing through.
5. Player collides with the same geometry.
6. Player death selects a clear arena spawn, preferably at least 24 units from the bot, and never falls indefinitely.
7. Bot death uses the same spawn selection and restores collision before movement.
8. F3 reports `Fire enabled: Yes` and `Collision: Ready` for the player, and `Collision: Ready` for the bot.
9. Radar remains visible; the window remains responsive through resizing and maximize/minimize/restore.

Record exact failures before changing architecture.

Collision playtest notes: the orange `Arena/TestMarker` in the northwest corner is decorative and has no collision body. Test the actual obstacle-course bodies and outer walls. F3 `Collision: Ready` is cached startup validation, not a live check of deferred collision restoration; observe actual blocking after respawn as well. F3 speed is the motor's forward-speed state, not measured planar progress against an obstacle.

## Known limitations

- Default native window is 1920×1080 with a fixed 1600×900 render viewport and aspect-preserving stretch. Mobile/Direct3D 12 avoids the reproduced local OpenGL resize hang; resizing/maximize are enabled. This is a tested backend workaround, not a repair to the Intel driver. Manual border dragging and sustained gameplay still need owner acceptance. The daylight overhaul is owner accepted; current clear-view/no-world-absorption changes await playtest. Other graphics hardware/platforms have not been validated.
- Bot navigation covers static ground routes only. It does not plan climbs, platform jumps, dynamic geometry changes, or multiplayer traffic avoidance. Local recovery remains a fallback and can still repeat attempts in difficult corners. Dodge checks are conservative; moving tanks and future ricochet trajectories are not predicted, and sustained shell bursts can defeat the cooldown.
- Bot and player share movement tuning; bot weapon timing has its own resource.
- Target tanks are simple stationary prototypes, not match entities.
- There is no scoring, match state, sound, polished VFX, controller remapping, networked gameplay, or persistence. M4 currently tests transport connections only.
- The current recovery behavior teleports a badly out-of-bounds tank to its safe transform; it is a prototype failsafe.
- Godot scene physics is not claimed to be deterministic across machines.

## Provenance and licensing

- Source/scenes/materials are project-created and use Godot primitives.
- No BZFlag/Rezarus/competitor source, assets, maps, UI, text, or exact tuning is included.
- No third-party art/audio/fonts/models or unknown code snippets are included.
- Final repository license and public name are not selected.

Stop and ask the owner before adding any external dependency or asset with uncertain provenance.

## M3 issue 2 — historical implementation record (accepted as part of M3 on 2026-09-27)

Owner approved the concrete recovery proposal after accepting issue 1. `BotRecoveryRules` measures planar displacement from an observation anchor while grounded and commanded to move. Moving at least 0.25 units resets the timer; remaining below that threshold for 1.0 second triggers recovery. Idle, throttle reversal, and airborne state reset detection. Observation begins with a baseline sample, so activation can be one physics tick after the nominal interval from the initial command.

Recovery commands the opposite throttle at magnitude 0.55 and full turn for 0.75 seconds, then resumes pursuit. Turns alternate right/left between attempts. The maneuver completes even if normal pursuit would hold range; leaving the ground cancels it. Death, respawn, out-of-bounds restoration, and an unavailable target clear navigation state. All movement still goes through `TankInputIntent` and the existing motor; no recovery teleport or collision bypass was added. Existing firing/visibility/protection rules remain in use. F3 adds recovery state, remaining duration, and stuck timer.

Files changed:

- `src/gameplay/bots/BotRecoveryRules.cs` (new pure state/rules component) and generated `.uid`;
- `src/gameplay/bots/BotController.cs`, `BotTankLifecycle.cs`, `BotControllerTuning.cs`;
- `config/bot_default.tres`;
- `src/presentation/debug/TankMovementDebugOverlay.cs`;
- `tests/TankArena.Gameplay.Tests/BotRecoveryTests.cs` (new focused tests) and generated `.uid`, `Program.cs`, and test `.csproj`;
- `docs/PROJECT_STATUS.md` and `docs/ROADMAP.md`.

Validation performed after implementation:

- `dotnet restore .\TankArena.csproj`: passed.
- `dotnet build .\TankArena.csproj`: passed, zero warnings/errors.
- `dotnet run --project .\tests\TankArena.Gameplay.Tests\TankArena.Gameplay.Tests.csproj`: passed. Recovery tests cover threshold boundaries, 60 Hz timing, bounded duration, progress/idle exclusions, reversal/airborne resets, alternating turns, opposite throttle, lifecycle reset, and invalid input.
- Godot .NET `4.7.2.stable.mono.official.ed1daf0bf` with `--headless --path . --editor --import`: passed, no logged warnings/errors.
- Same executable with `--headless --path . --quit-after 600`, then `--path . --quit-after 600`: both main-scene smoke runs passed, no logged warnings/errors. Graphical run used GL Compatibility on Intel Arc 140T. These runs do not establish obstacle-escape quality or owner acceptance.

Focused owner playtest:

1. Restart the main scene with F5 and enable F3. Lure the bot against an actual box or cyan panel by placing it between you and the bot; watch for approximately one second without progress, then a 0.75-second reverse/turn maneuver and resumed pursuit.
2. Repeat near walls and corners. Confirm geometry still blocks the tank and consecutive attempts alternate turn direction. Record positions/telemetry for persistent traps.
3. In an open lane, confirm ordinary approach and intentional range holding do not cause unnecessary recovery.
4. Destroy the bot during recovery; confirm normal safe respawn with cleared recovery state. Recheck player startup/post-respawn firing, cyan-protection cancellation, collision, safe respawn, and radar responsiveness.

No external dependencies, assets, competitor material, or toolchain changes were introduced. New rules and tests are original project code.

## Expanded arena and window investigation — 2026-09-26

Owner requested a less crowded, more interesting map, a much larger default window, and diagnosis of renewed resize lag/crashes in a separate game window.

Changes:

- Floor expanded from 32×32 to 64×64 (four times the area). Reflecting perimeter walls moved to ±31.6, with matching meshes/colliders, 0.8 thickness and 3.2 height.
- Original geometry redistributed into nine bodies: west raised deck (top Y=2.0) with two 11° access ramps, southeast jump pads (0.9/1.3 high), two spaced cover boxes, and two angled cyan reflectors. The center and perimeter routes have generous open space. Ground stripes orient the central lane. Existing scene paths were preserved.
- Stationary targets spread toward outer sectors; practice bot starts at (14, 0.05, -12). Initial player body now matches the central safe marker at (0, 0.05, 0).
- Radar range 24→36; recovery radius 40→100 to avoid recovering a tank just for crossing the larger legal map. Movement, weapons, lifecycle timing, and bot recovery maneuver tuning were not changed.
- Default physical window 1280×720→1920×1080; fixed render viewport 1600×900, `viewport` stretch, aspect `keep`. Resize/maximize guards retained after stress failures.
- Added `Play-TankArena.ps1`: validates the pinned Godot .NET version, builds, launches directly outside editor embedding, and writes `.godot/standalone-play.log`.

Validation and diagnosis:

- `dotnet restore .\TankArena.csproj`: passed.
- `dotnet build .\TankArena.csproj`: passed, zero warnings/errors.
- `dotnet run --project .\tests\TankArena.Gameplay.Tests\TankArena.Gameplay.Tests.csproj`: passed.
- Matching Godot with `--headless --path . --editor --import`: passed, no logged warnings/errors.
- Matching Godot with `--headless --path . --quit-after 600`: passed.
- Temporary `.godot/arena_probe.gd` checked nine obstacle ray hits, eight actual player/bot wall sweeps, both clear initial spawns, and eight legal-corner recovery distances: all assertions passed. A top-down rendering was captured and visually inspected. An earlier probe incorrectly disabled physics bodies while freezing simulation; the harness was corrected before these results. The completed graphical probe later hung on shutdown and was terminated, so it is not a clean graphical process pass.
- Temporary `.godot/resize_probe.gd` exercised 18 programmatic window size transitions. Native OpenGL/canvas control reproduced stalls up to ~2.46 seconds across two frame signals. Fixed viewport runs reduced those measured stalls (one warmed run max ~32 ms, another ~210 ms), but maximize/minimize/restore and shutdown could still hang. Early cold runs also had ~2-second stalls. This is limited diagnostic evidence, not a manual border-drag acceptance test or frame-rate benchmark.
- ANGLE diagnostic (`--rendering-driver opengl3_angle`) failed SceneShaderGLES3 program linking and crashed with signal 11. Mobile/Vulkan diagnostic (`--rendering-method mobile --quit-after 120`) reported Vulkan device lost and crashed with signal 4. Both were command-line experiments only; project stays GL Compatibility with the pinned engine and SDK.
- Final graphical `--path . --quit-after 600` produced no logged script errors but did not exit promptly; graphical stability remains unresolved. Only task-owned hung validation processes were terminated; the owner's editor was preserved.
- Launcher PowerShell parser check passed; a full owner-driven standalone session remains required.

Files changed: `scenes/bootstrap.tscn`, `scenes/arena/m0_obstacle_course.tscn`, `project.godot`, `config/radar_default.tres`, `config/tank_lifecycle_default.tres`, `src/presentation/radar/RadarTuning.cs`, `src/gameplay/combat/TankLifecycleTuning.cs`, `Play-TankArena.ps1`, `README.md`, `docs/WINDOWS_LOCAL_SETUP.md`, `docs/PROJECT_STATUS.md`, and `docs/ROADMAP.md`. Diagnostic scripts/images are generated local `.godot` artifacts.

Provenance: geometry/materials/markings are original project-authored Godot primitives. No external assets, dependencies, competitor layouts, or toolchain upgrades were introduced. Official Godot documentation was consulted for viewport stretch and supported rendering drivers.

Focused playtest: restart the editor/project or run `powershell -ExecutionPolicy Bypass -File .\Play-TankArena.ps1` from the project folder. Verify larger window startup, responsive driving/firing, deck access from both ramps, pad jumps, cyan-panel ricochets, radar, safe respawns, and travel to all corners without unwanted recovery. Do not accept native resizing as fixed; report whether the large fixed window itself still stalls/crashes and preserve the standalone log.

## Next smallest step

M4 issue 2: add server-owned player join/spawn/leave to a separate multiplayer arena, preserving the accepted local practice game. Then add bounded client intent transport and authoritative movement before replicating weapons. Continue watching for sustained window/driver problems.

## Startup/resize backend fix — 2026-09-26

Supersedes the historical OpenGL window workaround above. Mobile/Direct3D 12 passes startup, 12 resize transitions, three maximize/minimize/restore cycles, and clean exit on the local Intel Arc 140T. The OpenGL first-resize hang was reproduced; the intermittent gray-screen startup was not reproduced today. See [STARTUP_FIX.md](STARTUP_FIX.md) for diagnosis, exact checks, changed files, and remaining owner acceptance. No gameplay tuning, toolchain versions, dependencies, or originality constraints changed.


## M3 encounter and firing-feedback iteration — 2026-09-26

Owner reported an overly persistent bot, close spawns, and unexplained firing delays, and explicitly requested continuing the plan. This authorizes the next M3 reaction/aim step plus related spawn/HUD improvements; earlier iteration-specific instructions to stop before imperfect aim are superseded.

Behavior:

- Initial player position is (-5, 0.05, 26), facing north; bot begins at (23, 0.05, -24), facing west. Six ground-level spawn markers are shared for subsequent respawns. The selector checks a conservative 4×1.3×4 clearance box plus ground support, excludes the respawning body, favors separation of at least 24 units, adds 12 points for static cover, subtracts 8 for repeating a spawn, and penalizes projectiles within 8 units. Separation is a ranking preference, not invulnerability or a guarantee on arbitrary future maps. If no marker passes clearance, the prior safe transform remains the prototype fallback. Bounds recovery still returns to the most recently selected safe transform.
- Bot has 28-unit sight range and a 140-degree forward field of view. It waits 0.9 seconds of uninterrupted visibility to engage, samples aim positions every 0.45 seconds with seeded error up to ±6 degrees, and holds 12–20 units of range. Breaking sight immediately suppresses deliberate fire, then it searches only the stored last-seen position for up to 1.8 seconds before patrolling. Reacquisition requires a fresh reaction delay. Protected or destroyed players are not tracked; the bot patrols instead. The bot also waits out its own protection before engaging. Projectiles already in flight remain dangerous.
- Four authored patrol destinations use throttle 0.4, arrival radius 3, and a seven-second leg timeout. Existing bounded recovery still handles obstacles; this is not pathfinding and may still get stuck. The bot turns toward routes before driving when heading error exceeds 65 degrees. No deliberate firing during recovery.
- Player firing remains four active shells, 0.12-second interval, three-second maximum lifetime. Each shell occupies a slot until impact/expiry. The original bottom-center HUD shows green ready slots, amber lifetime recovery, a thin firing-cycle bar, available count, protection/respawn messages, and a maximum-wait countdown when full. Impacts can free slots earlier than the estimate. No reload button or ammunition grind is introduced.

Validation:

- Pinned .NET SDK 10.0.401 and Godot .NET 4.7.2 confirmed; no toolchain or renderer changes.
- Required restore, build (zero warnings/errors), and deterministic console tests pass. New tests cover delayed engagement, periodic observations, hidden-position isolation, bounded memory, reacquisition/reset, and spawn scoring priorities.
- Matching graphical editor import passes without logged script errors. Headless and graphical real-scene tests pass (`ENCOUNTER_PASS`): six clear markers, initial separation, actual shot cooldown/cap/expiry/impact recovery, visibility/reaction/forgetting, both respawns, restored collision/firing, and protection forfeiture.
- Graphical startup/resize regression passes all 12 size changes and three maximize/minimize/restore cycles (`STARTUP_RESIZE_PASS`). HUD captures were inspected at the fixed 1600×900 viewport. Test logs and images are generated under `.godot/encounter-*` and `.godot/startup-*`.
- Sandbox NuGet access failed initially; approved normal local access allowed all required builds. No validation remains blocked. These automated checks do not claim human playtest acceptance or sustained driver stability.

Files changed: bot controller/tuning and new `BotAwarenessRules`; `config/bot_default.tres`; player/bot lifecycle and new `ArenaSpawnSelector`/`SpawnSelectionRules`; weapon/projectile telemetry; new `src/presentation/WeaponStatusHud.cs`; F3 overlay; `scenes/bootstrap.tscn`; new `EncounterTests.cs` and `tests/encounter_smoke.gd`, test project/runner, and spawn-aware startup smoke assertion; README and architecture/design/status/roadmap documentation. Godot generates companion `.uid` files for new scripts.

Owner playtest (not yet accepted):

1. Start a fresh standalone run. Confirm there is breathing room before meeting the bot.
2. Approach from behind or use cover. Confirm a visible encounter gives reaction time and hiding lets you break pursuit; inspect F3 Patrol/Spotting/Engage/Search if needed.
3. Fire four shots down an open lane. Watch availability decrease, amber bars recover, and a slot turn green on impact or expiry. Judge whether the unchanged firing rhythm is still frustrating now that the wait is visible.
4. Repeat player and bot deaths near different sectors; confirm separated respawns, immediate control/firing, protection cancellation, and solid collision.
5. Continue driving, jumping, ricocheting, radar use, and window resizing. Report persistent bot traps or overly passive behavior.

Provenance: all code, HUD layout, and marker placement were independently authored from TankArena requirements. No competitor implementation, screenshots, layouts, assets, tuning, new dependencies, or external art were used. Source license remains undecided. Next smallest step is owner encounter-feedback tuning; incoming-projectile reaction remains the following M3 issue.

## M3 ground navigation and jump dodges - 2026-09-26

The owner played the preceding encounter pass, reported "That's much better," but found the bot too weak and explicitly requested pathfinding, projectile dodging, and dodge jumps. This accepts the earlier direction, not the newly implemented behavior or the overall M3 balance gate.

Implementation:

- `ArenaNavigation` builds a bounded 39-by-39 grid from actual collision queries at 1.5-unit spacing. The world minimum is (-28.5, -28.5), ground Y is 0, and the tank clearance radius is 2.0. Sampling adds half a cell diagonal to conservatively clear neighboring edges. An original pure A* routine avoids blocked cells and diagonal corner cuts. Routes are shortened only through clear cylinder sweeps, then followed through normal tank intent and collision. No teleports, strafing, movement bonuses, or dependencies.
- The grid is sampled once for the static prototype arena, excluding the two moving tanks and retaining stationary targets as obstacles. Ground support is checked. Tall grid probes block raised geometry; smoothing can use an actual clear ground underpass. Planned ramp climbs and elevated routes are intentionally not supported. Endpoints can project up to 4.5 units to a clear cell; unreachable routes fail cleanly, with existing recovery retained for a tank that cannot reconnect to a route.
- Patrol/search/approach routes refresh every 0.65 seconds or after a 2.5-unit destination change. Waypoint arrival is 1.1 units; the 18-second patrol leg timeout gives detours time to finish. Route planning receives only patrol destinations or the last observed player position. The previous limited sight, 0.9-second engagement delay, aim error, and 1.8-second memory remain unchanged.
- Projectile sensing uses actual current shell travel velocity, including its new direction after a bounce. It checks a 22-unit range, a 220-degree forward view, unobstructed sight, remaining shell lifetime, and relative motion toward the tank's collision region within 0.8 seconds. Receding, overhead, safe-miss, expired, and covered shells are excluded.
- A noticed threat incurs 0.18 seconds of reaction delay. Jumping waits until the predicted impact is within 0.45 seconds, requires grounded/vulnerable state and a clear jump envelope/landing route, and uses the ordinary jump input. Notice probability is 80% with a separate seeded sequence (91); jump cooldown is 1.25 seconds. These are intentionally imperfect responses, not a promise to dodge every shot. No separate ground evasion maneuver is added in this pass.
- Takeoff preserves the velocity used by the clearance check. The normal motor preserves airborne momentum. Firing is suppressed on a dodge jump and while airborne. Death/respawn/bounds recovery clear route and dodge state. F3 adds route status/remaining waypoints and cumulative dodge jumps/cooldown.

Validation:

- Confirmed pinned .NET SDK 10.0.401; matching Godot .NET 4.7.2 used throughout. Required restore, build (zero warnings/errors), and console tests pass.
- New deterministic tests cover detours, disconnected goals, diagonal corners, route edge validity, arrival/invalid endpoints, shell collision timing, receding/missing/overhead/distant/invalid threats, reaction delay, cooldown, missed observations, unsafe/airborne/early jumps, and lifecycle reset.
- Matching graphical editor import passes with no logged errors. Headless and graphical `tests/bot_navigation_dodge_smoke.gd` runs pass (`BOT_NAVIGATION_DODGE_PASS`). The real tank drives around north cover; routes around the deck and angled reflector have clear swept segments; shots behind cover do not trigger dodges; low ceilings and unsafe boundary landings reject jumps; a real incoming shell is cleared by an actual motor jump (observed peak about 1.81 units); death clears route/cooldown and normal respawn follows.
- The physical jump test fixes notice chance to 100% locally for repeatability; shipped tuning remains 80%. Missed reactions are tested separately in deterministic tests. A test starting point originally overlapped a stationary target and was corrected. The low-ceiling test exposed CastMotion ignoring an initial overlap; checking and sweeping the full jump envelope fixed it before the final passing runs.
- Existing encounter smoke passes again: slot cooldown/cap/impact/expiry, bot reaction/cover/memory, separated respawns, collision, and firing after respawn. Startup/resize smoke passes again, with 12 resizes and three maximize/minimize/restore cycles. The graphical dodge capture was inspected. Logs/images are under `.godot/bot-*` and `.godot/startup-*`.
- These checks establish implemented behavior, not owner acceptance of the new difficulty or sustained driver stability.

Changed files: new `src/gameplay/bots/ArenaNavigation.cs`, `BotPathRules.cs`, and `BotDodgeRules.cs`; `BotController.cs`, `BotControllerTuning.cs`, `config/bot_default.tres`; `StandardProjectile.cs` velocity telemetry; F3 overlay; `scenes/bootstrap.tscn` navigation node; new `BotNavigationDodgeTests.cs` and `tests/bot_navigation_dodge_smoke.gd`, test runner/project; README, architecture, game design, roadmap, and this status file. New scripts have Godot-generated companion `.uid` files.

Owner playtest next:

1. Restart the game and watch patrol routes pass around cover and reflectors. Lure the bot near obstacles; report persistent traps with F3 route/recovery state and location.
2. Fire individual shots at the bot from roughly 15-22 units in a clear lane. Expect some delayed jumps and some missed reactions; it should not jump at every nearby shell.
3. Fire a burst, approach from behind, or shoot behind cover. Confirm the bot stays beatable and does not sense through obstacles. Watch its landings and confirm ordinary collision.
4. Repeat deaths and respawns, then judge whether this is the right difficulty or whether reaction/notice/cooldown values need adjustment.

Known limits: ground navigation is specific to the current static arena bounds; conservative routes may skip tight spaces, and there is no climb/jump-link planning or crowd avoidance. Jump prediction assumes the current shell direction and current tank velocity; later ricochets and other moving tanks can still cause hits. The first evasion action is jumping, not a broader tactical dodge system. M4 remains deferred until the owner authorizes it.

Provenance: all navigation, threat rules, tests, and integration are original project code using installed Godot/.NET APIs. No external assets, competitor implementation, new packages, or toolchain changes were introduced. No new legal/provenance concern identified; public name and source license remain undecided.

## Radar identity and close-range shot release fixes - 2026-09-26

Owner reported that navigation/dodging was better, then identified a red bot shown pink on radar and shots that appeared absorbed but kept their slot occupied, including with a single click. M3 remains in balance/regression work; this is not authorization to start M4.

Findings and changes:

- Radar previously assigned the same pink color to every `radar_targets` node. It now reads an optional per-target `radar_color` metadata value, retaining pink as the fallback. The bot scene specifies the same original red color as its body material, Color(0.91, 0.22, 0.34, 1). Stationary targets retain their pink markers.
- Ordinary front-face absorption and the sampled valid angled cover shots already released their slots. A separate close-range tunneling case was reproduced at the thin north reflector: the tank body was blocked, but its barrel protruded beyond the panel and the projectile was instantiated on the far side. The projectile continued forward with its original velocity and held a slot while flying out of sight. This is a reproduced cause of the apparent absorbed-shot wait, not a claim that every reported surface/angle has been exhaustively reproduced.
- `StandardProjectile.Launch` now checks the chamber for overlap and sweeps the real shell collision shape from tank center at muzzle height to the muzzle. Only the shooter is excluded during this initial sweep; the exception is removed immediately afterward. Absorbers end the shot, tanks receive their ordinary hit check, and reflecting surfaces reflect at the near-side impact. Clear launches still reach the same muzzle point. Close ricochets can still hit the shooter under the existing rules.
- Projectile absorption, hit, invalid launch, and expiry use one idempotent completion path. This hides the shell, removes its radar/threat membership, and directly releases the owning weapon slot before deferred node deletion. Tree exit remains a cleanup fallback. Slot release checks projectile identity so an old deferred exit cannot clear a newly reused slot.
- No fire-rate, shot-cap, projectile-speed/lifetime, respawn, or bot-difficulty tuning changed. The existing 0.12-second firing interval still applies after an absorbed shot; active or reflected shells legitimately retain their slots until impact/expiry.

Validation:

- Required restore, build (zero warnings/errors), and deterministic gameplay tests pass on the pinned toolchain.
- Matching graphical Godot editor import passes. Headless and graphical `tests/shot_radar_smoke.gd` pass (`SHOT_RADAR_FIX_PASS`): repeated close-range absorption for 0.3-, 1-, and 6-unit-thick test blocks; immediate slot/count/HUD recovery; reuse before deferred exit; external cleanup; correct near-side ricochet position/direction; matching bot material/marker colors. The graphical run also samples actual radar pixels, verifying red bot and pink stationary markers. The captured frame was visually inspected.
- Existing encounter and navigation/dodge scene regressions pass after the projectile change, including firing interval/cap/expiry, real impacts, safe respawns, sight memory, obstacle navigation, actual jump clearance, and lifecycle reset.
- Diagnostic evidence is generated under `.godot/absorption-*`, `.godot/shot-radar-*`, and `.godot/shot-fix-*`. A new owner playtest remains required for the particular surfaces and angles originally reported.

Files changed: `src/presentation/radar/ArenaRadar.cs`, `scenes/tanks/prototype_bot_tank.tscn`, `src/gameplay/weapons/StandardProjectile.cs`, `src/gameplay/weapons/TankWeapon.cs`, new `tests/shot_radar_smoke.gd` and its generated UID, and status/roadmap documentation.

Next smallest step: restart the game, check red-bot/pink-target radar identification, and fire single shots and bursts at close absorbing blocks and cyan reflectors. Absorbed shots should return their slots immediately; ricochets should remain visible/on radar until their actual end. If a stuck slot remains, record the specific obstacle, distance, and heading so that case can be reproduced. Then resume M3 balance feedback.

Provenance: project-authored fixes/tests only. No external source, assets, dependencies, renderer/toolchain changes, or new legal/provenance concerns. Source license and public name remain undecided.

## M3 acceptance and M4 issue 1 — 2026-09-27

Owner instruction: "The last playtest is acceptable and fun. Continue with the plan." This accepts the current M3 prototype as a whole and authorizes the next roadmap step. Earlier dated pending M3 statements above are historical. No claim is made that the owner separately exercised every checklist item, and this acceptance does not establish long-term graphics stability.

Implemented the first M4 networking-sequence item: a separate connection-only scene with built-in Godot ENet. The accepted practice main scene and gameplay resources remain unchanged. The headless server admits compatible peers, tracks join/leave count, and caps transport clients at eight. Both sides exchange an exact eight-byte project marker/protocol version through SceneMultiplayer's compatibility callback before admission. Object decoding and peer relay are disabled; no gameplay RPCs or client-authoritative outcomes exist. This is compatibility checking, not identity authentication.

New explicit networking settings: protocol 1; UDP port 28740; default bind 127.0.0.1; allowed port range 1024–65535; maximum eight clients; initial connection/authentication timeout five seconds; ENet dead-peer timeout minimum one second, maximum five seconds, multiplier eight. No movement, weapon, bot, lifecycle, radar, renderer, or toolchain tuning changed. Disconnect sends a peer notification before transport teardown and clears the peer roster; retry uses a fresh transport.

The connection screen provides join, local host, disconnect/stop, status/client count, and return to the playable practice arena. Network-TankArena.ps1 builds the pinned project and starts either that screen, a headless server, or an addressed client. MULTIPLAYER_SETUP.md gives exact instructions and limitations.

Validation on the pinned Windows environment:

- dotnet restore .\TankArena.csproj: passed.
- dotnet build .\TankArena.csproj: passed, zero warnings/errors.
- dotnet run --project .\tests\TankArena.Gameplay.Tests\TankArena.Gameplay.Tests.csproj: passed, including matching/mismatched game/version markers, empty/truncated/oversized data, and port boundaries.
- Matching graphical Godot .NET editor import: passed without script errors. New scripts received generated UIDs.
- powershell -ExecutionPolicy Bypass -File .\tests\Test-NetworkConnection.ps1: passed all five separate-process roles. Occupied port fails visibly; protocol 99 is rejected; protocol 1 connects three times with two disconnect/reconnect cycles; server roster returns to zero between cycles; stopped server reports disconnection; absent server times out. Logs: .godot/network-*.log. The deliberately occupied-port case emits Godot's expected native "Couldn't create an ENet host" error, matched exactly by the harness; all other engine/script errors fail.
- Graphical tests/connection_screen_smoke.gd: CONNECTION_SCREEN_PASS. Host/status/stop buttons work, return loads Bootstrap, and practice firing remains enabled. .godot/connection-screen.png was visually inspected; controls/status are readable and unclipped.
- Headless shipped connection scene with --server 127.0.0.1 28741 and bounded exit: listening startup and clean shutdown pass. Network launcher PowerShell parser check passes.
- Play-TankArena.ps1 -SmokeTest: STARTUP_RESIZE_PASS; all 12 size transitions and three maximize/minimize/restore cycles pass.
- Matching graphical main scene with --quit-after 600: clean exit, no logged script errors. Initial headless main scene also passed 600 frames.
- Headless tests/shot_radar_smoke.gd: SHOT_RADAR_FIX_PASS, retaining repeated close absorption, muzzle sweep, slot reuse/cleanup, and radar metadata checks.

Initial sandbox validation could not access installed NuGet settings; approved normal local access resolved it. Early reconnect checks found the client's connection event can precede the server's final admission event, and immediate Close alone did not notify remote peers. The harness now allows admission to complete; the session notifies peers before closing. Final checks pass. No tool version files were changed.

Files added: src/networking/ConnectionProtocol.cs, ConnectionSession.cs; src/presentation/ConnectionScreen.cs; scenes/connection_test.tscn; Network-TankArena.ps1; tests/network_connection_smoke.gd, connection_screen_smoke.gd, Test-NetworkConnection.ps1, TankArena.Gameplay.Tests/ConnectionProtocolTests.cs; docs/MULTIPLAYER_SETUP.md; generated script UIDs. Files updated: console test project/runner; README and continuation prompts; PROJECT_STATUS, ROADMAP, DECISIONS, ARCHITECTURE, GAME_DESIGN, PRODUCT_VISION, RESEARCH_CONTEXT, and WINDOWS_LOCAL_SETUP documents.

Known limits: no networked tanks, input, movement, prediction, projectiles, hits, death/respawn, scores, or bots yet. Tests used one real local client at a time; eight-client capacity, concurrent clients, LAN/internet, packet loss/latency, abrupt process failure, and owner acceptance of this new connection UI remain unverified. ENet timeout values are configured, but abrupt process failure was not separately exercised. This is an issue-sized transport foundation, not completed M4 or multiplayer combat.

Provenance: original project code/tests, using installed Godot/.NET APIs and their local API documentation. No competitor material, external assets, copied snippets, new packages, license selection, or branding changes. No new legal/provenance concern identified.

Next smallest step: M4 issue 2, server-owned player join/spawn/leave in a separate multiplayer arena, validated with two clients observing the same roster. Follow with bounded sequenced intent and authoritative movement. A human multiplayer combat playtest is required once there is networked combat to play.

## Owner-requested lighting overhaul — 2026-09-27

The owner reported that shadows were too dark and geometry became difficult to see when looking away from the light. This presentation priority was completed before M4 player spawning; the networking milestone and prior M3 gameplay acceptance remain intact. The new lighting is implemented and visually validated, not owner-playtest accepted yet.

Diagnosis: Bootstrap selected Sky ambient (value 3) without any Sky resource. The color/energy fields did not provide the intended ambient illumination. Before captures show black shaded walls, cover, ramp sides, and tank faces on Mobile/D3D12.

Changes: new reusable config/arena_environment.tres with an original procedural blue daylight sky and sky reflections; explicit Color ambient source with sky contribution zero, color (0.82, 0.88, 1), energy 0.65. Bootstrap's key light is warm (1, 0.95, 0.86), energy 0.9 instead of 1.15, shadow opacity 0.8, blur 1.5, distance 100. Opposing SkyFill at rotation (-35, 148, 0) uses color (0.78, 0.87, 1), energy 0.3, specular 0.25, no shadows, and Light Only sky mode. Sun direction remains (-52, -32, 0). Ground albedo is (0.23, 0.28, 0.34); boundary metallic/roughness are 0.08/0.68. Exposure stays fixed at 1.0 with linear tonemapping. No camera light, automatic exposure, baked/GI infrastructure, or renderer change.

Validation: exact pinned engine/SDK confirmed; graphical editor import passed; graphical captures from four cardinal directions, under the raised deck, and near an unprotected bot passed and were inspected. Previously black faces retain readable color; contact shadows and the large deck shadow still communicate shape/depth. The actual main-camera startup capture was inspected. Play-TankArena.ps1 -SmokeTest built with zero warnings/errors and passed all 12 resizes, three window-state cycles, camera/spawn/collision/radar assertions, and shutdown. Matching graphical main scene --quit-after 600 passed with clean exit. Lighting import/review/main logs contain no logged warnings/errors. No C# changed; deterministic gameplay tests were not rerun for this scene/resource-only pass.

Files changed: scenes/bootstrap.tscn; new config/arena_environment.tres and docs/LIGHTING.md; README, docs/ARCHITECTURE.md, docs/ROADMAP.md, and this status file. Full editable values and focused playtest are in LIGHTING.md. Before/after captures and temporary review script are generated local .godot/lighting-* diagnostics. All gameplay resources, map geometry/collision, bot behavior, radar identity, and multiplayer code are unchanged.

Limits: owner review of brightness/shadow readability is pending. Other displays/GPUs, long-term renderer stability, and performance cost are unmeasured. One additional unshadowed directional light and a procedural sky/reflection source are used; only the original key casts shadows. Provenance: original project colors, Godot procedural sky/resources, and light setup; no competitor assets/source, external textures/packages, toolchain changes, or new legal concern.

Smallest next step: restart the practice scene and judge brightness while turning, driving under the deck, fighting the bot, and watching shells/protection. Tune this visual baseline from owner feedback, then resume M4 server-owned player join/spawn/leave.

## Lighting accepted; clear player view and no world absorption — 2026-09-27

Owner accepted the lighting playtest, requested a less awkward player perspective, and specified that objects must never absorb shots. Lighting is now playtest accepted. The new view/shot iteration is implemented and locally validated but not yet owner-playtest accepted. This supersedes the former designated-reflector/absorber and three-bounce baseline; historical shot-absorption reports above describe earlier behavior.

Presentation: keep the same tank-height camera transform, 75-degree FOV, steering, turret/barrel model, collision shape, and muzzle origin. The player Body/Turret/Barrel meshes use reserved visual layer 20 (524288); the player camera mask excludes only that layer (524287). Their large wedge-shaped self silhouette no longer obscures the world. External cameras still render the complete model, as verified in a captured external view. FixedForwardAimMarker draws a small outlined dot at the screen projection of a point 24 units down the muzzle centerline. It does not query hidden targets or change aim; very close targets can differ due to the camera/muzzle height offset. The marker disappears while destroyed or when an external camera is current. Future multiplayer must apply this layer only to the local owned tank, not remote players.

World-shot rules: all ordinary solid geometry reflects by default, including gray cover, orange ramps/deck, purple jump pads, cyan panels, floor, and perimeter. Decorative objects with no collision pass shots through. RicochetSurface now exposes ProjectilesPassThrough for explicit shot-transmitting, tank-blocking geometry; no current solid object is opted in. MaxRicochets is -1 in both player/bot resources, meaning unlimited bounces within the unchanged three-second lifetime. Optional finite budgets pass through world geometry after exhaustion. World collisions cannot finish a shell. Tank impacts still apply vulnerability/protection and finish it, releasing the shot slot. Invalid launches, expiry, and explicit cleanup also retain their normal completion path. Live ricochets/pass-through legitimately occupy slots until their end.

Launch uses the same bounded chamber-to-muzzle movement path as flight, so close unmarked reflectors cannot spawn shells beyond the surface. Initial world overlap has no valid normal; the shell receives a per-body exception and passes out rather than being absorbed. Reflection pushes the shell outward by 0.002 units to avoid repeated contact. Movement is bounded to 16 collision responses per call; unusually dense geometry can discard residual distance for that tick without destroying the shot. Player self-hits after a bounce remain possible. Default shot cap (4 player / 2 bot), cooldown (0.12 / 0.65 seconds), speed 30, lifetime 3 seconds, and all movement/lifecycle/lighting tuning remain unchanged.

Validation on the pinned Godot .NET 4.7.2 / .NET SDK 10.0.401 environment:

- Required dotnet restore, build, and gameplay console tests pass; build has zero warnings/errors. Pure tests cover unlimited bounce sentinel, finite exhaustion, invalid budgets, and reflection math.
- Matching graphical editor import passes with no script errors; new scripts received UIDs.
- Headless and graphical world_shot_rules_smoke.gd: WORLD_SHOT_RULES_PASS. Real shells survive more than three bounces between ordinary unmarked walls, remain inside the corridor, and expire on schedule. Explicit pass-through works through a six-unit block. A zero-bounce finite budget passes rather than absorbs; a chamber initially inside world geometry escapes alive. Normal first-person and external-tank screenshots were inspected.
- Headless and graphical shot_radar_smoke.gd: SHOT_RADAR_FIX_PASS. Repeated close launches against unmarked 0.3-, 1-, and 6-unit blocks ricochet on the near side and keep live slots. A real tank impact returns its slot; reuse and external cleanup preserve the live replacement. Cyan reflector launch sweep and rendered red-bot/pink-target markers pass.
- Headless encounter_smoke.gd: ENCOUNTER_PASS. Firing cap/cooldown/expiry, live world-ricochet slots, visibility/reaction/memory, player/bot separated respawns, restored collision/firing, and protection cancellation pass.
- Headless bot_navigation_dodge_smoke.gd: BOT_NAVIGATION_DODGE_PASS. Actual cover detour, hidden-shell sensing exclusions, safe jump envelopes, motor dodge (peak about 1.81), lifecycle state reset, and respawn pass.
- Play-TankArena.ps1 -SmokeTest: clean build and STARTUP_RESIZE_PASS for 12 resizes, three window-state cycles, main camera/spawn/collision/radar checks, and shutdown.
- Matching graphical main scene --quit-after 600: clean exit. Final import/world/shot/encounter/bot/main logs are .godot/view-shot-* and .godot/world-shot-*.

The old tests expected cover absorption. Their assertions now check live ricochets or real tank-impact completion. A cover-sensing fixture initially killed its frozen shooter with the new return bounce; moving that diagnostic shooter farther away and clearing its shell before the next independent case fixed the harness without changing gameplay. A marker-color fixture initially sampled a destroyed tank after the new hit test; waiting for its ordinary respawn fixed the fixture. Final runs pass; neither failed test was treated as success.

Files changed: scenes/bootstrap.tscn; new src/presentation/FixedForwardAimMarker.cs and UID; StandardProjectile.cs, RicochetSurface.cs, ProjectileRicochetMath.cs, TankWeaponTuning.cs; player/bot weapon resources; debug overlay; console test runner; new tests/world_shot_rules_smoke.gd and UID; shot_radar_smoke.gd, encounter_smoke.gd, bot_navigation_dodge_smoke.gd; README/continuation and GAME_DESIGN, ARCHITECTURE, DECISIONS, ROADMAP, LIGHTING, PROJECT_STATUS documents.

Limits: new camera presentation and more ricochets need owner playtesting for preference/balance. Cover remains physical/visual cover but now returns shots instead of absorbing them; returns can destroy the shooter. The marker is a fixed-range reference, not a close-range impact prediction. Initial overlap exceptions and per-move collision cap are prototype safeguards. Internet/multiplayer behavior and other GPUs remain unvalidated. Provenance: original project code, primitives, and UI; no external packages/assets, competitor material, toolchain changes, or new legal concern.

Smallest next step: restart and compare the clear view while driving, jumping, firing at cover/ramps, and respawning. Judge whether the aiming reference is comfortable and ricochets are readable. Then resume M4 server-owned join/spawn/leave.


## M4 issue 2 — server-owned player join/spawn/leave, 2026-09-27

The owner accepted the improved local view and non-absorbing world shots ("That's much better") and requested continuation on M4. The separate multiplayer preview now gives every admitted client one stationary tank at a server-selected clear spawn. Leaving removes only that peer's tank; reconnect creates a fresh assignment. The graphical host is a spectator, not an additional player. Practice remains the default scene and retains accepted tuning.

`NetworkPlayerRoster` owns assignments on the server and sends reliable bounded roster snapshots. Clients accept snapshots only from remote server 1; the server rejects client roster messages. Identity is derived from the admitted transport peer, never a client-selected tank name or transform. Client tanks have physics collision disabled; server tanks retain collision authority. Local tank meshes use reserved visual layer 20, remote meshes remain visible. The preview shares the accepted daylight environment and original obstacle course; its static world is a separate scene snapshot, not a committed creator-map format.

Changed files: networking session/protocol plus new `PlayerSpawnSlots` and `NetworkPlayerRoster`; `ConnectionScreen`; `Network-TankArena.ps1`; new multiplayer, multiplayer-world, and stationary tank scenes; deterministic spawn-slot/protocol tests; separate-process roster and graphical screen probes; setup/architecture/roadmap/handoff documents. Protocol is now 2, intentionally excluding older connection-only builds. Existing transport probes still test compatibility with their explicit matching/mismatching versions.

Validation: required restore, build (zero warnings/errors), and deterministic tests pass. Two separate clients and a headless server pass concurrent join, identical roster/transform, blocked-slot exclusion, forged local and client-to-server roster rejection, leave, reconnect, preservation of the other tank, and server-stop cleanup checks. All eight authored spawn markers pass physical clearance and ground support checks. The same scenario passes with a graphical client on Mobile/D3D12; captures were visually reviewed. Matching graphical Godot editor import and multiplayer host/status/leave/return-to-practice checks pass. Transport and practice regression outcomes are recorded after final checks below.

Explicit settings: eight authored spawn slots, 4×1.3×4 clearance box centered 0.8 units above each marker, support ray from +0.2 to -0.4 units, existing eight-client cap and five-second connection timeouts. Stationary tanks retain server authority 1. No movement or combat tuning changed; no new assets/dependencies or legal/provenance concern.

Limits: tanks do not move, aim, fire, die, respawn, or score in the multiplayer preview. If every spawn is obstructed, an admitted client waits until a slot clears or disconnects; no forced overlapping spawn is allowed. Eight simultaneous clients, LAN/internet, latency/loss, and owner multiplayer playtest acceptance remain unproven. Next: bounded sequenced intent transport and authoritative movement through the existing motor, including stale/malformed input rejection and input timeout.

Final M4 issue 2 regressions: transport occupied-port/mismatch/reconnect/server-stop/timeout probes pass; accepted practice graphical startup, 12 resizes, three maximize/minimize/restore cycles, and a 600-frame main-scene run pass without engine/script errors. Required restore/build/tests were rerun after final code changes and pass with zero warnings/errors. New multiplayer behavior remains locally validated, awaiting owner playtest.


## M4 issue 3 — authoritative movement, 2026-09-27

Owner feedback "Works, continue" accepts the join/spawn/leave preview and authorizes the next M4 issue. The multiplayer preview now supports W/S driving, A/D supplemental turning, mouse whole-tank yaw, and Space jump through the existing accepted `TankMotor` and movement resource. Only the server simulates collisions and movement. Clients send commands for their admitted peer; they cannot select another tank or submit authoritative positions. Client physics stays disabled and both views apply server snapshots directly. Own meshes remain hidden and the accepted muzzle-aligned reference dot is reused through configurable scene paths. Escape releases the mouse and sends neutral input; clicking the arena resumes, and losing application focus releases input capture. Disconnect restores the connection controls.

Implementation/files: new pure `NetworkIntentBuffer`, `NetworkTankIntent` motor source, and `NetworkMovement` transport/snapshot component; roster exposes its server-owned bodies and configures client motor suspension; network tank uses the existing motor/tuning; ENet opens three application channels and protocol advances to 3. `ConnectionScreen` updates controls/status; multiplayer root ignores blank-area GUI mouse events so steering and recapture reach input handlers. `FixedForwardAimMarker` now accepts node paths while preserving practice defaults. New deterministic buffer tests and separate-process `network_movement_smoke.gd`/`Test-NetworkMovement.ps1`; spawn regression accepts normal vertical ground settling and suppresses scripted local input. README, setup, architecture, decisions, roadmap, and continuation/status documents updated. No new assets/packages or provenance concern.

Explicit networking values: intent send/simulation 60 Hz, state snapshots every 3 ticks (20 Hz), neutral input after 0.25 seconds without an accepted packet. Finite axes in [-1,1]; yaw up to 12 degrees per packet and in total per server tick; sequence must advance by at most 4096 and never repeat/go backwards. Per-peer token bucket allows 120 packets/second with burst 12. Jump and yaw accumulate within these bounds and are consumed once, while throttle/keyboard turn hold only until timeout. Arrival time is server-owned; no client timestep is accepted. Airborne momentum follows the accepted motor and continues until landing even if input times out. Ground braking uses unchanged deceleration 24. Reliable roster, ordered unreliable intent channel 1, and ordered unreliable state channel 2 are separate. Snapshots include bounded peer/position/yaw/velocity/applied-sequence arrays; only server 1 can update client state. Pending acknowledgement timestamps retain at most 181 entries. Peer/reset cleanup discards input, snapshots, and acknowledgement history.

Validation: pinned .NET SDK 10.0.401/Godot .NET 4.7.2 confirmed. Required restore/build (zero warnings/errors)/deterministic tests pass, including malformed/nonfinite/out-of-range/stale/future commands, token refill/flood limits, tick yaw budget, timeout boundary, and one-shot consumption. Separate headless server plus two clients pass real forward movement, heading, grounded jump with retained momentum (server peak about 1.81 units), arena wall collision, unrelated player isolation, neutral braking, lost-input stopping, direct server/client pose agreement, state acknowledgements, rejected forged client state and stale/malformed intents, and disconnect cleanup. The same scenario passes with a graphical observer that also exercises the actual input reader: keyboard drive, mouse steering, and mouse-release neutral input. Captures are `.godot/network-movement-client.png`; logs `.godot/network-movement-*.log`.

Measured baseline: headless loopback run acknowledged inputs at median 35 ms/max 69 ms; graphical observer run also measured about 35 ms/69 ms. First visible movement above a 0.02-unit threshold measured 82 ms and 117 ms respectively; this includes acceleration and 20 Hz snapshot timing, not just network transit. These values are local process diagnostics, not WAN latency or a performance guarantee. No interpolation, prediction, or reconciliation is implemented yet; direct updates can feel stepped and delayed.

Failures resolved during validation: dedicated snapshot channels initially exceeded the connection-only ENet allocation; three application channels now work. The test initially teleported an observer into another body's previous physics location; it now preserves the observer's authored clear spawn. Jump testing now accelerates before jumping, correctly respecting the accepted no-air-acceleration motor. Graphical mouse testing exposed full-screen Control interception; ignoring blank-area mouse events fixes real steering without bypassing the reader. Failed checks were not counted as passes. Final regression results follow below.

Limits/next: new movement awaits owner playtest. Firing/projectiles/hits/destruction/respawn/radar/bots/scoring are not networked yet. Eight simultaneous clients, LAN/internet, latency/loss/reordering, abrupt peer failure, and other hardware remain unvalidated. Next is remote interpolation and measured local prediction/reconciliation, preserving server authority and documenting Godot physics limits before networked combat.

Final M4 issue 3 regressions: required restore/build/tests pass (zero warnings/errors); matching graphical editor import and host/status/leave/return-to-practice check pass. Transport occupied-port/mismatch/reconnect/server-stop/timeout probes and graphical two-client roster/blocked-spawn/forgery/reconnect regressions pass. Practice startup passes 12 resizes and three maximize/minimize/restore cycles; its 600-frame graphical main-scene run exits cleanly. Movement screenshots were visually reviewed: daylight readability, clear local view, and muzzle-aligned dot remain present. No logged engine/script warnings/errors in final import/screen/main runs.

Final concurrent-input check passes headless and with a graphical client: A drives while B turns, neither controls the other's heading or position, both receive the same server state, and graphical B subsequently drives through the real keyboard/mouse reader. Scripted command holds are now paced by wall-clock duration and send a short continuous neutral stream, matching the live client; graphical catch-up ticks cannot collapse the hold into one server tick. Final loopback measurements: 41 ms median acknowledgement in both runs; max 49 ms headless/64 ms with graphical observer; first visible motion 82/116 ms. These supplement the earlier 35/69 ms measurements rather than imply a stable network guarantee. Final movement logs contain no warnings/errors. No new movement playtest acceptance is claimed.

## M4 issue 4 — interpolation and local prediction/reconciliation, 2026-09-27

The owner's latest "Works, continue" accepts the authoritative movement preview and authorizes issue 4. Remote tanks now play a short buffered timeline rather than jumping between 20 Hz snapshots. Own movement and whole-tank steering run immediately through the accepted motor against static world geometry. Server snapshots correct the local body, discard acknowledged commands, and replay a bounded history of pending commands. The server still owns peer identity, movement results, tank-to-tank collisions, and all competitive state. Clients never send poses or timesteps. Accepted practice remains the default scene and its movement/weapon tuning is unchanged.

Files/implementation: `NetworkMovement` adds snapshot validation/queueing, server-clock estimate, remote frame buffers, local intent/history, replay, small camera correction, and diagnostic counters/delayed-state testing. Server snapshots now include forward speed and grounded state; protocol advances to 4. `TankMotor` exposes the existing simulation step and authoritative-state restore without changing the practice calculation. `NetworkPlayerRoster` keeps client motors' automatic processing disabled; own tank collision is enabled on layer 2 with mask 1 for static-world prediction, remote colliders remain disabled, and all multiplayer authority IDs remain server 1. New pure `NetworkSmoothingRules`/`PendingPredictionInputs` and deterministic tests; new `network_smoothing_smoke.gd`/`Test-NetworkSmoothing.ps1`; movement/roster probes updated for the snapshot signature, prediction layer, and normal ground settling. README, setup, architecture, decision log, roadmap, status, and continuation documents updated. Original code/primitives only; no new assets/packages, toolchain changes, or legal/provenance concern.

Explicit presentation/network settings: remote playback delay 0.10 seconds; 32 frames maximum per remote tank; no extrapolation beyond the last available frame. Heading uses the short path across +/-pi. A discontinuity exceeding 2 units plus 30 units/second over the snapshot interval clears the remote buffer. Snapshot application is queued to the physics tick, bounded to 32 incoming messages. Local prediction history/replay is limited to 120 ticks (two seconds at 60 Hz); overflow drops oldest history and later server correction remains authoritative. Server-provided grounding is used for the first replay step, then Godot collision results take over. Translation-only camera correction decays with an 0.08-second time constant; corrections over 2 units or 45 degrees are immediate, and predicted contact clears retained translation. Camera yaw remains zero relative to the chassis, preserving the fixed-forward control decision. No movement/turn/jump speed changes. Existing 60 Hz simulation/input, 20 Hz snapshots, 0.25-second timeout, yaw/packet budgets, and ENet channel separation remain intact. Disconnect/removal resets interpolation, input/history, and correction state.

Validation: pinned required restore/build (zero warnings/errors)/deterministic tests pass. Pure checks cover clamped timeline interpolation, single-frame fallback, shortest heading wrap, frame-rate-independent correction decay, history cap/overflow, ack pruning, one-shot retention, and reset. Existing two-client authoritative movement and graphical real keyboard/mouse checks, forged input/state rejection, wall collision, peer isolation, input timeout, and roster/reconnect/cleanup checks pass with prediction enabled. Focused separate-process smoothing checks pass headless and with a graphical client. They impose 150 ms of extra client state-application delay (not a general WAN/loss simulation), prove local steering occurs before acknowledgement, exercise pending-command replay, delayed jump without extra impulse, client/server static wall collision, convergence after a large server relocation, camera settling, and bounded/reset buffers. A paused receiver holds the last available remote pose rather than extrapolating. The observer records motion between snapshots, demonstrating continuous playback. Matching graphical import and practice regressions are recorded after final checks below.

Measured evidence: first headless focused run showed local yaw response 26 ms with a delayed acknowledgement at 186 ms and at most 10 pending replay steps. Extended graphical-observer run measured 20 ms/191 ms and at most 11 replay steps; its remote observer recorded 166 movements between snapshot updates. That run's largest soft body correction was about 1.57 units, including setup/transitions, and the stopped pose converged. These are local process diagnostics, not guarantees or proof of cross-machine deterministic physics. Screenshots/logs: `.godot/network-smoothing-client.png`, `.godot/network-smoothing-*.log`; normal movement logs remain separate. Largest corrections and visible adjustment quality require owner review.

Known limits: local prediction covers static geometry only; other tanks are rendered with disabled client colliders, so server-controlled tank contacts can visibly correct the own body. Godot cached contact/platform state is not a fully serialized deterministic simulation; only pose, velocity, forward speed, and grounding are restored. Moving platforms, dynamic maps, cross-machine divergence, eight concurrent players, real LAN/internet, comprehensive latency/loss/reordering, and long disconnections are unproven. Remote playback intentionally adds 100 ms of presentation delay. Extended missing-state periods hold remote views; bounded history can require a visible hard correction when state returns. New smoothing/prediction is not owner-playtest accepted yet. Networked firing/projectiles/hits/death/respawn/radar/bots/scoring remain absent.

Next smallest step: playtest the smoother view while driving, turning, jumping, approaching walls, and meeting another tank; use feedback to tune correction comfort. Then M4 issue 5 adds server-owned firing, projectiles, hits, destruction, and respawn while preserving accepted no-absorption shot rules and practice tuning.

Final M4 issue 4 validation: required restore/build/tests pass with zero warnings/errors; graphical matching editor import and host/status/leave/practice-return probe pass. Extended smoothing checks pass headless and graphical, including delayed jump and held remote playback; final graphical run measured 20 ms local yaw response, 221 ms delayed acknowledgement, max 11 replay steps, max soft body correction about 1.43 units, and 174 remote movements between snapshots. Movement/real-input, roster/reconnect/forgery, transport timeout/mismatch/occupied-port/server-stop, practice startup/12 resizes/three window-state cycles, and 600-frame graphical main-scene regressions all pass. Final import/screen/main logs contain no warnings/errors. The smoothing capture was visually reviewed; accepted daylight, hidden own meshes, and fixed-forward reference dot remain intact. New smoothing/prediction awaits owner playtest.


## 2026-09-27 — M4 issue 5: authoritative combat

The owner accepted issue 4 smoothing with "Works, continue". That acceptance supersedes the earlier pending smoothing gate. At completion of issue 5, combat was locally validated and awaiting the owner's playtest. The owner subsequently accepted it with "Works, continue"; the issue 6a record below is current.

### Behavior and implementation

- Held left mouse fire travels in bounded sequenced input with the existing 0.25-second timeout. Only the server runs `TankWeapon`, physical `StandardProjectile`, hit decisions, and `TankDamageReceiver` lifecycle. Clients have no shot-spawn, hit, death, or respawn request RPC.
- Existing player tuning is preserved: four active shots, 0.12-second firing cooldown, 30 units/second, three-second lifetime, unlimited world ricochets (`-1`) and authored pass-through. Tank impacts and lifetime still terminate shells. One eligible hit destroys a tank. Spawn protection is cancelled by firing.
- Death stops the server motor/weapon, hides the body, disables collision, and shows the existing 0.25-second flash. Respawn becomes eligible after two seconds. Placement tests all eight authored markers for physical clearance and ground support, ranks distance from live opponents with the shared spawn-score rules (preferred distance 12, projectile clearance 6), and retries each physics tick if every marker is blocked. Two-second protection starts after placement. Out-of-bounds recovery uses the existing -10 Y / 100-unit boundary tuning and the same authoritative lifecycle.
- `NetworkCombat` sends complete reliable snapshots at 20 Hz and on shot/lifecycle changes. Capacity is eight tanks / 32 shells. Client shells contain only the original mesh/light presentation, blending between received poses over 50 ms and holding the last pose when updates stop. New arrivals receive active shells. Death preserves existing owned shells until their normal finish; disconnect removes them.
- Movement snapshots carry a life revision. Death/respawn clears controls, prediction history, remote playback, and camera correction without resetting accepted anti-replay sequences. Previous-life delayed state is skipped. A sequence floor prevents an old command from refilling the cleared prediction history. Static-world prediction and fixed-forward camera/aim stay intact.
- The multiplayer screen shows fire controls, server-reported available slots, destruction countdown, and protection. The local protection shell uses the same hidden-self visual layer as local tank meshes.
- At issue 5 completion, compatibility was **protocol 5** (superseded by protocol 6 in issue 6a); restart every server/client together. Three existing application channels are retained: reliable roster/combat on 0, ordered unreliable intent on 1, movement state on 2. Practice remains the default scene.

### Files changed

- New `src/networking/NetworkCombat.cs`; updated `NetworkMovement.cs`, `NetworkIntentBuffer.cs`, `NetworkPlayerRoster.cs`, and `ConnectionProtocol.cs`.
- Updated reusable `TankWeapon.cs` (projectile-created hook) and `TankDamageReceiver.cs` (server respawn placement callback and visual-only replica mode). Default practice behavior remains unchanged.
- Updated `scenes/tanks/network_player.tscn` and `src/presentation/ConnectionScreen.cs`.
- New `tests/network_combat_smoke.gd` / `Test-NetworkCombat.ps1`; expanded `NetworkIntentBufferTests.cs`; existing roster/movement/smoothing fixtures use protocol 5 and the new input/state arguments.
- Updated README, roadmap, architecture, multiplayer setup, decisions (D-028), and local continuation prompt.

### Validation completed

- Pinned `dotnet restore`, `dotnet build`, and the console gameplay test runner pass; build has **0 warnings / 0 errors**. Added pure checks for held fire, timeout, life-boundary neutralization, preserved stale-sequence rejection, and fresh input recovery.
- `Test-NetworkCombat.ps1` passes with a real server and two headless clients. Its graphical variant also passes with the actual connection/combat UI and real fire reader. Checks cover simultaneous four-shot caps, server ricochets, expiry/input timeout, replicated availability, visual-only client shells, client-forged state rejection, destruction, protected safe respawn, blocked-all-markers retry, post-respawn control/fire recovery, 150 ms delayed movement across death, late join during live shells, owned-shot cleanup, and disconnect/reset.
- Connection/version/reconnect/timeout probes, two-client roster probes, authoritative movement probes, and graphical delayed-state smoothing probes pass. The occupied-port test still permits only its expected native ENet-host error.
- Accepted practice regressions pass: `WORLD_SHOT_RULES_PASS` and `SHOT_RADAR_FIX_PASS` (non-absorbing thin/thick solids, muzzle sweep, tank-hit slot release, repeated ricochets, reused-slot cleanup).
- Matching graphical Godot .NET 4.7.2 editor import passes without errors. The graphical multiplayer screen/return-to-practice probe passes; the practice main scene runs cleanly for 600 frames on the configured Mobile/D3D12 renderer. The combat screenshot `.godot/network-combat-client.png` was inspected: clear first-person view, muzzle reference, visible shell, and readable combat controls/slot count.
- During development, validation caught a mixed-encoding script, auto-enabled client projectile physics, and old neutral commands refilling prediction after respawn. These are fixed: UTF-8 scripts, visual-only replica nodes, and the life sequence floor. The probe now waits for authoritative shot-cap/forgery acknowledgements rather than assuming graphical timing or immediate reliable delivery before disconnect. An early failing graphical probe also produced a native crash after its server had already aborted; final graphical editor, combat, screen, and main-scene runs pass. This does not establish long-term driver stability.

### Known limits and next step

- At the time issue 5 shipped, owner combat playtest was pending; the owner subsequently accepted it. Multiplayer radar, score/kill attribution, and bots were not added in issue 5. Eight-client capacity and LAN/internet are not established by two-client loopback tests.
- Reliable full combat snapshots favor a simple authoritative prototype; loss/backlog behavior and bandwidth at capacity require M4 issue 6 measurements. No shot prediction, lag compensation, or client collision simulation is provided. Fast impacts may occur between visual updates; shell blending can briefly differ from the exact reflection path. Death/respawn presentation may arrive before or after the separately buffered remote movement timeline.
- Server-only tank contacts and Godot contact-state replay limitations remain. This step does not claim cross-machine deterministic physics.
- No external assets, dependencies, competitor materials, or legal/provenance concerns were introduced. Original meshes/lights and existing rules/resources are reused.
- That issue's next step was owner combat playtesting, since accepted. See the issue 6a entry below for current work.


## 2026-09-27 — M4 issue 6a: actual adverse transport conditions

The owner accepted issue 5 combat with "Works, continue". This step implements the network-validation half of issue 6; server bot integration remains issue 6b. No new gameplay or weapon tuning, assets, packages, or external services were added.

### Changes and files

- `tests/TankArena.NetworkRelay/Program.cs` and its project: original one-client IPv4 loopback UDP relay, affecting actual bidirectional ENet datagrams. Seeded delay, jitter/reordering, random packet loss, and acknowledged pause/resume/stop controls; 120-second lifespan; at most 2,048 queued datagrams and 4 MiB. Bounded receive work and metadata-only statistics. A changed client endpoint flushes old queued traffic on reconnect.
- `Network-Relay.ps1`: optional foreground manual playtest helper, with one relay per client. `tests/Test-NetworkConditions.ps1` and `tests/network_conditions_smoke.gd`: real server/two-client probes, bounded waits, strict error/warning detection, queue/prediction/replica limits, owned-process cleanup, relay logs and metrics.
- `src/networking/ConnectionSession.cs`: wait for a reliable client-ready acknowledgement after authentication before admitting the player. This fixes a reproduced race where gameplay packets overtook the client's authentication completion during a lossy reconnect. Unready authenticated peers have a five-second deadline. All roster/movement/combat broadcasts use ready peers only. ENet timeout factor remains 8; its minimum and maximum become 5,000 ms to preserve a five-second grace under missing reliable acknowledgements. Input timeout remains 0.25 seconds.
- `ConnectionProtocol.cs` and explicit multiplayer test versions: protocol 6. Restart every server/client together; older builds are intentionally incompatible. Existing gameplay/prediction rules are unchanged.
- ROADMAP, DECISIONS, PROJECT_STATUS, and MULTIPLAYER_SETUP record acceptance, the new validation, and the next step.

### Validation and measured limits

Pinned restore, game build, gameplay console tests, and relay build pass with zero warnings/errors. Connection/version/occupied-port/server-stop/timeout, roster, authoritative movement, smoothing/prediction, and combat regression runners pass. Matching graphical Godot editor import and the main scene (600 frames) pass without script errors or warnings.

The new adverse-transport runner passes in headless and graphical modes using 80 ms delay per direction, ±40 ms independent jitter, and 10% random packet loss. It checks real movement and neutral braking, bounded firing, convergence, a 0.9-second transport blackout without disconnect, authoritative destruction/two-second protected respawn, a prolonged partition removing only the affected client, continued controls for the other client, fresh-identity reconnect, and shell/entity cleanup. Relay statistics confirm actual drops and reordering in both directions, no queue overflow, clean exit, and no pending packets at shutdown. The graphical screenshot `.godot/network-conditions-client.png` was inspected.

Graphical run: median applied-input acknowledgement 305 ms, maximum prediction replay 89 steps, zero prediction overflow before the prolonged partition, peak relay queue 17 packets. Headless run: median acknowledgement 267 ms, maximum replay 95, zero pre-partition overflow, peak queues 15/13 packets. These are observed samples, not latency guarantees. Drop counts include intentional blackout/partition drops. The 120-step prediction and 32-per-tank playback bounds and 32-shell limit remain enforced, including while disconnected.

Fixtures were corrected to continue neutral input while waiting, allow delayed replicated states to arrive, and avoid teleporting a target into a tank's previous physics location. They do not claim instantaneous delivery or four shots from a fixed short input burst under loss; the ordinary combat regression separately checks the full cap.

### Limitations and next step

This is local emulation with two clients and one sampled stress profile, not WAN/LAN or simultaneous eight-player capacity evidence. Reliable combat can visibly pause/backlog under loss; there is no lag compensation or local shot prediction. Dynamic tank collisions can still cause reconciliation adjustments. Prolonged loss correctly disconnects rather than guaranteeing seamless survival. The new networking changes are not separately owner-playtest accepted yet. Multiplayer bots, radar, and scoring remain unimplemented. No legal/provenance concern: relay and changes are original code using installed .NET/Godot APIs, with no external assets/dependencies.

Smallest next step: issue 6b server-owned bots using the accepted motor, weapon, lifecycle, and primitive presentation, then small-population validation and owner multiplayer playtest before M5.


## 2026-09-27 — M4 issue 6b: server-owned small-population bot

The owner accepted issue 6a with "This works, continue". This step adds one automatic opponent whenever exactly one human is present in the multiplayer arena. Zero humans cause no bot; a second human displaces it immediately, and a returning one-human match gains it again. `NetworkPlayerRoster.EnableBots` is an exported toggle, default on in the playable scene. Earlier network fixtures explicitly disable it to keep their human-only checks isolated.

`src/networking/NetworkBotController.cs` produces ordinary `TankInputIntent` on the server. It uses the existing `bot_default.tres` sight, reaction, aim, patrol, steering, and stuck-recovery values; it chooses the nearest living human, requires a clear sight ray and vulnerability before firing, and has no hidden target position. The bot uses the same `network_player.tscn`, `TankMotor`, `TankWeapon`, physical `StandardProjectile`, `TankDamageReceiver`, spawn clearance, two-second respawn/protection, and server state/combat replication as a human. Its warm red primitive material is original and programmatic. Client replicas cannot run its controller or decide shots/hits. The multiplayer HUD identifies human and bot counts. No new gameplay physics, weapon tuning, packages, services, or external assets were added.

`tests/network_bots_smoke.gd` and `tests/Test-NetworkBots.ps1` use a real server and two separate clients. Headless and graphical runs pass: no empty-server bot, one-human filler spawn and actual motor movement, bot-created physical shell destroying the human, replicated death/respawn of both human and bot, bot replacement by a second human, bot return after that human leaves, and shell/entity cleanup after all humans depart. The graphical screenshot `.godot/network-bots-client.png` was inspected and shows the bot count and arena view.

Pinned restore/build/gameplay tests pass with zero warnings/errors. Existing roster, movement, smoothing, and combat separate-process regressions pass. The prior issue 6a adverse-network check passes when run independently (80 ms per direction, ±40 ms jitter, 10% loss, short/prolonged outages). One run overlapped with the graphical bot probe and failed at death-revision/protection checks when a peer dropped; this combined-load condition is not yet characterized. It does not override the independent passing result and must not be presented as broad network stability evidence. Matching graphical Godot .NET editor import and 600-frame main scene pass after the final C# changes.

Limitations: this first multiplayer pilot uses simple direct sight/steering and waypoint patrol with reverse recovery. Unlike the practice bot, it does not yet use the practice navigation grid or projectile jump-dodge; it may get stuck or play weakly around complex cover. Only one filler bot and two-human replacement have been validated, not eight simultaneous humans, WAN behavior, bot aim balance, or sustained mixed bot/network impairment. Multiplayer radar and scoring remain open. The fixed bot identity is reserved internally; the server checks the active bot set before treating an actor as AI. There are no legal/provenance concerns: all code and material are original project work using existing Godot/.NET resources.

Smallest next step: owner plays the one-human multiplayer match with the bot and checks its challenge, navigation, firing, respawn, and handoff when a friend joins. Use feedback to tune or extend bot behavior, then decide whether M4's final multiplayer playtest is accepted before M5.


## 2026-09-27 — Owner acceptance of M4 issue 6b

The owner played the one-human multiplayer bot match and reported, "That works well." Mark the server-owned filler bot step playtest accepted at prototype quality. This accepts the tested bot behavior, not eight-human capacity, WAN reliability, or the unexplained failure when two heavy validation runs overlapped. No code, tuning, or validation result changed in this acceptance-only update. All M4 issue-sized playtests have now been accepted; the final integrated milestone review remains the next decision before M5 work.


## 2026-09-27 — M4 final integration and closeout

At the owner's request to finish M4, the full prototype foundation is complete. Owner playtests accepted connection/spawn, movement, smoothing, authoritative combat, adverse-network behavior, and the one-human filler bot individually. This closeout adds an automated eight-human integration check; it does not claim the owner played an eight-person match.

`tests/network_m4_capacity_smoke.gd` and `tests/Test-M4Capacity.ps1` run a real headless server and eight independent Godot clients. A single human initially gets the filler bot; the second human replaces it. All eight humans receive the same authoritative roster and occupy eight distinct authored slots. A ninth client fails to join and cannot displace an admitted player. Eight clients can concurrently create exactly 32 live server-owned shells (four each) without exceeding the bounded combat mirror. Two leave, their owned shells and tanks are removed, two fresh clients rejoin, all remaining clients converge on the final eight-person roster, and final disconnect leaves zero tanks/shells. Three final capacity runs passed, including the ninth-client check in the last run. A short initial diagnostic firing window produced 28 rather than all 32 requested shells under eight-process scheduling; extending only the test input window to 1.6 seconds produced 32 in repeated runs. Gameplay fire cooldown, slot limit, and shell tuning were not changed.

Final pinned restore, build, and gameplay console tests pass with zero warnings/errors. Separate-process connection, roster, movement, smoothing, combat, and bot regressions pass. Three independent adverse-network runs pass at 80 ms delay each way, ±40 ms jitter, and 10% loss; one simultaneous graphical-bot/adverse-network rerun also passed. Matching Godot .NET graphical editor import, 600-frame main scene, and multiplayer screen check pass with no script errors or warnings. One earlier overlapping heavy-run failure remains uncharacterized and is not erased by the successful rerun; no guarantee is made for arbitrary concurrent local test load.

No gameplay code, tuning values, packages, assets, or external services changed in this closeout. The new files are original validation code using installed Godot/PowerShell APIs, with no provenance concern. M4's prototype objective—server-authoritative local combat with small-population play and measured impairment—is met. Limits carried forward: no demonstrated LAN/WAN or eight-person human playtest, no shot prediction/lag compensation, no cross-machine deterministic physics, no multiplayer radar/scoring, and the simpler network bot navigation. These are future tests/features, not claims of M4 production readiness. M5 is next and has not started; its smallest first step is a bounded FFA scoring/scoreboard slice using server-owned hits.
