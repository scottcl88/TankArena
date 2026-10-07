# TankArena — Development Roadmap

## Guiding rule

Do not build the platform before proving the game.

The early roadmap is a sequence of risk-reduction experiments rather than a promise of launch features.

## Current checkpoint — 2026-10-03

| Milestone | State | Evidence / remaining gate |
|---|---|---|
| M0 — Driving Around | **Playtest accepted** | Fixed-forward whole-tank steering, movement, jumping, collision course, and centralized tuning are working and were accepted by the project owner. |
| M1 — Pew Pew | **Prototype implemented; regression gate passed** | Build/tests and import/smoke checks pass. Owner confirmed the firing/collision/respawn regression checklist passed. |
| M2 — Awareness | **Playtest accepted** | Radar is visible and useful after the fixed-size-window stability workaround. |
| M3 — Something Shoots Back | **Playtest accepted** | Owner reports the last playtest is acceptable and fun and requests continuation. Latest bot/navigation/dodge and projectile/radar changes are accepted as a prototype baseline. |
| M4 — Multiplayer Foundation | **Complete at prototype quality; issue playtests accepted** | Headless/local ENet connection experiment, compatibility checks, reconnects, failure handling, and connection screen pass local automated validation. Server-owned spawning and movement are validated with two clients. Join/spawn and movement previews accepted by owner. Remote interpolation and local prediction/reconciliation implemented and locally validated; smoothing is now owner-playtest accepted. Authoritative combat is owner-playtest accepted. Actual adverse transport checks pass and are owner accepted. Server bot integration is owner-playtest accepted. Final local integration verified eight human connections, a rejected ninth, 32 live server shells, leave/rejoin, and cleanup. Cross-machine and group play remain unproven. |
| M5 — First Complete Game | **Local prototype accepted; cross-machine/group validation deferred by owner** | Score/round flow, radar, named HUD, and combat feedback pass local checks; the owner finds the game fun and authorizes M6. A same-machine LAN IPv4 bind passes, but play between machines and a fresh-player group have not happened. Keep those checks open before public/community-server claims. |
| M6 — Distinctive Identity / Early Content | **Owner-playtest accepted at prototype quality** | The owner accepted the revised ground/perimeter and completely fixed periodic-firing targets after accepting the mixed surfaces and three layouts. Fresh-player identity evidence remains deferred; synchronized multiplayer maps belong to M7. |
| M7 — Community Server Foundation | **Local feature slices owner accepted; integration checkpoint passes** | Saved dedicated-server settings and a check/start workflow; server-selected maps are accepted; round-boundary rotation is accepted; local terminal controls are accepted; saved server addresses are implemented; saved-address workflow is owner accepted; real cross-machine/group validation remains open. |
| M8 — Repository and Contribution Readiness | **Foundation checkpoint complete** | Private backup, contributor guidance, clean-checkout validation, and pinned Windows CI are verified. PR/main source guardrails, change-aware tests, analyzers and dependency audits pass hosted main validation; optional cleanup remains maintenance. Public visibility waits for M10 and owner license choice. |
| M9 — Standalone Desktop Experience | **Owner-accepted local desktop checkpoint; clean-profile validation open** | Owner accepted the delivered private.3 build/checkpoint on 2026-10-03. Pinned source, engine, normal export/launch, isolated QA flow and persistence checks pass. Clean Windows profile, conditional other-machine coverage and detailed adapter/clipboard/round-map-transition evidence remain unverified. Notices/public-sharing gates belong to M10. |
| M10 — Security, Licensing, and Release Review | **Patched engine candidate locally validated; promotion open** | Editor/template, managed/API/SVG/shutdown and graphical game/network/research export pass. ANGLE wrapper/zlib/xxHash notices and integrity checks are retained; full native notice/advisory closure, reviewed catalog/package and broader gates remain; private.5 unchanged. |
| M11 — Limited Marketing and Audience Test | **Planned** | Share a player-ready build and accessible match through a small, low-cost, opt-in test; gather feedback before broader promotion. |
| M12 — Creator Platform | **Later** | Creator tools follow validated maps and rules. |
| M13 — Social / Community Layer | **Later** | Actual usage must justify social systems. |
| M14 — Safe Extensibility | **Later** | Constrained data-driven extension comes before any scripting. |

The accepted M3 practice baseline uses the original 64×64 arena, 1920×1080 window, fixed 1600×900 viewport, and Windows Mobile/Direct3D 12 backend. Automated startup, 12 resizes, three maximize/minimize/restore cycles, and clean exit pass. The owner accepted the latest build as fun; this is prototype acceptance, not proof of long-term driver stability. Direct standalone launcher and historical evidence are in `PROJECT_STATUS.md`.

`docs/PROJECT_STATUS.md` is the detailed handoff record. The status above distinguishes code that exists from behavior that has been locally accepted.

## Next work sequence — updated 2026-10-05

The owner accepted the delivered M9 local desktop checkpoint with “Looks good, accepted. Update the plan.” This records acceptance of the delivered increment, not completion of every individual manual/environment checklist. Accepted desktop work plus the M10 notices/wording increment is now preserved privately at 162c1551f3d47860fc2b8b7ba11f756abcc43a1d. [Main CI](https://github.com/scottcl88/TankArena/actions/runs/37155241829) passes for that checkpoint. Earlier M8 CI remains historical evidence.

1. **Preserve the accepted private source and validate CI — complete at 162c155.** Private visibility/remote equality, source review and hosted main validation pass; see M10_NOTICES_CHECKPOINT.md. Original scope: Review the accumulated changes and generated UID metadata, create a private source checkpoint, push to the existing private repository and verify the existing main build/test/review workflow. Use the PR review/test path when working through a PR; actual PR-event/optional AI-review coverage remains explicitly unexercised until run. Do not commit generated packages, private configuration or secrets. The private checkpoint and main CI are now complete; no public visibility/distribution action occurred.
2. **M10 first slice: dependency/provenance inventory and package notices — implemented and locally validated in private.4.** See DEPENDENCY_NOTICES.md for current evidence. Original scope: Inventory the actual Godot, built-in third-party and .NET/native runtime output; document exact versions, upstream sources/licenses and required notices. Preserve/supply verified notices in normal packages and check future staging includes them. Keep output local until this distribution review passes; never share QA copies as player builds.
3. **M10 security, privacy and release review — application slice accepted; fixed local candidate validated.** See SECURITY_REVIEW.md for hardening and targeted tests, NATIVE_ADVISORY_REVIEW.md for specific patched/unaffected dependency mappings, and WINDOWS_PACKAGING.md for clean-source private.5 startup/flow/privacy/notices evidence. Broader native review and release gates remain. Local tests do not establish internet safety.
4. **M10 owner decisions.** Record the owner's source-license and public-name choices, appropriate contributor terms and intended release scope. Prepare public-facing license/provenance/privacy/disclosure documents from verified behavior. Do not choose a name/license or make the repository/build/server public without those decisions and the applicable review.
5. **Finish M9 environment evidence alongside M10.** Launch the normal complete package from a clean Windows user profile; when available, separately verify a Windows machine without development tools. Retain real multi-interface selection/address-only copying, physical focus and round/map-transition checks as specific coverage gaps. Owner checkpoint acceptance closes general owner review; it does not create clean-profile/machine evidence. M9 is not fully closed until its required environment gate passes.
6. **Complete M5/M7 real multiplayer when testers are available.** Test cross-machine reachability, join/rejoin, bot handoff, rotating rounds, operator removal and sustained group play. This remains separate from local QA and clean-profile startup.
7. **M11 only after the applicable gates.** Plan a small opt-in audience test after a usable validated build and M10 sharing clearance. Public multiplayer invitations also require the deferred M5/M7 evidence. M12–M14 remain deferred; no new gameplay mode, creator platform, account or backend work is queued.

**Immediate next slice: fixed-runtime and Mesa/ANGLE notice/advisory closure.** [CUSTOM_ENGINE_BUILD.md](CUSTOM_ENGINE_BUILD.md) records passing isolated editor/release-template, managed/API/full-SVG, graphical gameplay/network and normal research-export checks. An original caller guard fixes unchecked size-query failure found during validation. Actual editor/template linkage and repeated shutdown checks pass. Fixed-compiler AccessKit is now integrated into both isolated native targets; accessibility, SVG, shutdown, API, graphical game/network and normal research export pass (FIXED_ENGINE_INTEGRATION.md). The identified compiler issue is mitigated in the candidate; supplied/shipped inputs remain unchanged. Complete runtime/Mesa/ANGLE terms and advisory coverage, then prepare a reviewed catalog and clean-source player package with exported-flow checks. Installed tools/private.5 remain unchanged; shipped finding remains open. Broader native coverage, M9 environments, real multiplayer and owner license/name/contact/sharing gates remain separate.

The 2026-10-05 [ANGLE notice checkpoint](ANGLE_NATIVE_REVIEW.md) retains six legal texts, 31 attribution headers and exact source/object associations for all 18 selected Chromium zlib sources plus xxHash. Notice/evidence checks and ten negative integrity fixtures pass. Complete ANGLE derived-work coverage and exact-fork advisories next, followed by Mesa/fixed-runtime closure. This advances candidate provenance only; installed tools, catalog, private.5 and release gates are unchanged.

The subsequent [ANGLE compiled-source/advisory increment](ANGLE_SOURCE_ADVISORY_REVIEW.md) maps all 369 ANGLE-named translation units and retains nine total notices, including the generated-parser exception. Five zlib audit findings have limited source/configuration/map dispositions; three Chrome CNA records require exact fix/backend mapping. Source/advisory/code-identity checks and thirteen native integrity tests pass. Finish ANGLE fix and included-header/provider coverage, then Mesa/fixed-runtime closure; no distribution clearance or package promotion.

The latest [ANGLE fix mapping](ANGLE_FIX_MAPPING.md) associates the three CNA issue numbers with four exact commits. Shared validation/translator changes are absent from pinned source in supplied/linked units; the identified OpenGL workaround units are absent from these libraries/maps. All three CVEs stay open. Source/commit/CNA/map checks and sixteen native integrity tests pass. Next: exact Godot GLES context/shader-path and complete-fix review before remediation selection, plus broader advisory/provider/header/Mesa/fixed-runtime closure. No gameplay, package/catalog, tuning or distribution change.

Owner-requested lighting priority, 2026-09-27: overhaul arena readability before the next multiplayer issue. The previous environment requested sky ambient light without defining a sky, leaving shaded faces black. A reusable daylight environment now supplies explicit color ambient, a procedural sky/reflections, gentler key shadows, and an opposing unshadowed fill. Ground and perimeter materials were adjusted for readability. Graphical multi-view review and startup/resize validation pass; the owner has now accepted the lighting playtest. M3's previous gameplay acceptance remains recorded; M4 player join/spawn stays the next networking step after this visual review.

Local validation update, 2026-09-24 (America/New_York): pinned toolchain confirmed; restore, build (zero warnings/errors), deterministic tests, matching Godot editor import, and a 600-frame headless main-scene smoke run passed. The graphical editor launched with a clean startup log. The owner subsequently confirmed the interactive collision/firing/respawn, F3, and radar/window checks passed. At that historical checkpoint M3 issue 1 was complete; issues 2 and 3 have since been implemented as recorded below.

## M0 — Driving Around

**Status:** Playtest accepted.

### Goal

Determine whether controlling the tank can become satisfying.

### Scope

- initialize/pin Godot + C# project;
- original primitive tank scene;
- basic ground/arena;
- input mapping;
- `TankMotor` or equivalent;
- forward/reverse acceleration;
- chassis turning;
- fixed-forward camera/turret with whole-tank mouse steering;
- jumping;
- collision with simple geometry;
- ramps/boxes/walls;
- debug/tuning values accessible in one obvious place.

### Exit criteria

- tank control is stable and understandable;
- movement constants can be changed rapidly;
- no major architecture prevents future authoritative simulation;
- project builds/runs reliably on the main development environment.

## M1 — Pew Pew

**Status:** Prototype implemented; latest regression gate passed by executable validation and owner playtest.

### Goal

Establish the core combat interaction.

### Scope

- standard projectile;
- firing cooldown/active-shot rule;
- projectile/world collision;
- ricochet on solid geometry, with authored pass-through and no world absorption (owner revision 2026-09-27);
- projectile lifetime;
- tank hit detection;
- destruction event;
- simple explosion feedback;
- respawn;
- spawn points.

### Exit criteria

- indirect ricochet shots can be intentionally executed;
- hit/death/respawn loop is readable;
- projectile speed/lifetime/ricochet counts are easy to tune;
- combat does not depend on copied external assets/code.

## M2 — Awareness

**Status:** Radar baseline playtest accepted; latest practice build accepted as fun on 2026-09-27. Automated Windows startup/resize checks pass with Mobile/Direct3D 12. Long-term driver stability and other hardware remain unproven.

### Goal

Test whether radar creates the desired second layer of skill.

### Scope

- radar representation;
- own tank;
- opponents/targets;
- projectile indicators;
- major geometry;
- useful elevation cue if necessary;
- UI readability settings needed for testing.

### Exit criteria

- radar provides actionable information;
- it does not replace the world view entirely;
- incoming projectiles can be tracked meaningfully.

## M3 — Something Shoots Back

**Status:** Playtest accepted on 2026-09-27. The owner's acceptance supersedes pending gates in the historical issue checklist below; no claim is made that every individual checklist item was separately exercised.

### Goal

Make single-player/low-population combat useful.

### Scope

- simple bot controller;
- target acquisition;
- basic movement/positioning;
- imperfect aim/prediction;
- firing;
- simple reaction to incoming projectiles;
- respawn behavior.

### Exit criteria

- one human can have a meaningful practice/fun session;
- bot is not dependent on ML infrastructure;
- bot difficulty variables are explicit.

### Smallest next implementation plan

Work through these as separate reviewable issues. Stop for playtesting after each meaningful behavior change.

1. **Validate the current regression patch on the pinned local toolchain — complete, owner playtest confirmed.**
   - `dotnet restore`, game build, and deterministic tests complete without errors or warnings.
   - Godot imports and runs the main scene without script errors.
   - Player fires at initial spawn and after respawn; firing immediately cancels spawn protection.
   - Player and bot collide with the arena boundary and obstacles.
   - Player and bot respawn at their safe transforms and cannot fall indefinitely outside recovery bounds.
2. **Add deterministic bot stuck detection and a minimal recovery maneuver — implemented; owner playtest pending.**
   - Bot detects lack of planar progress while commanded to move.
   - Recovery is time-bounded, tunable, and does not teleport through geometry.
   - Steering/recovery decision logic receives focused deterministic tests.
   - Implemented baseline: less than 0.25 planar units of progress for 1.0 second triggers opposite throttle 0.55 plus alternating full turns for 0.75 seconds, through the existing motor. Idle/airborne/lifecycle resets and F3 recovery telemetry are included.
   - Restore/build (zero warnings/errors), deterministic tests, Godot import, and headless/graphical main-scene smoke runs passed. Escape quality and post-change regressions remain an owner playtest gate; complex corners may still trap the bot.
3. **Add imperfect reaction and aim — implemented; owner liked the direction and requested stronger navigation/dodging.**
   - Owner-requested encounter pass adds 0.9-second reaction, 0.45-second aim observations, seeded ±6-degree error, 28-unit/140-degree sight, 1.8-second last-sighting memory, and authored patrol routes.
   - Six clear spawn candidates prioritize distance/cover; initial spawns are roughly 57 units apart. Original firing HUD exposes the unchanged four-shot limit and 0.12-second interval.
   - Restore/build/tests, graphical editor import, headless/graphical encounter checks, and startup/resize checks pass; human balance acceptance remains open.
   - Reaction delay and aim error are explicit bot tuning values.
   - The bot remains understandable and beatable rather than perfectly tracking every physics tick.
   - Seed/control randomness where required so rule tests remain deterministic.
4. **Add a simple incoming-projectile reaction and owner-requested ground pathfinding — implemented; owner playtest pending.**
   - Collider-sampled ground grid, original A*, swept route smoothing, periodic replanning, and longer patrol legs route around static obstacles without hidden target tracking.
   - Visible collision-course shells can trigger ordinary jump input after 0.18 seconds of reaction; 80% notice chance and a 1.25-second cooldown keep reactions imperfect. Grounding, ceiling, landing, and cover checks constrain jumps.
   - Build/tests, graphical editor import, headless/graphical real navigation/jump tests, encounter regressions, and startup/resize checks pass. Physical route and shell-clearance tests are documented in PROJECT_STATUS.md.
   - Bot reacts only to clear near-term threats and sometimes jumps or changes movement.
   - Reaction timing/error remains tunable and intentionally imperfect.
   - No external navigation dependency or machine-learning infrastructure is introduced. Ground routing is now in scope by explicit owner request; elevation links, crowd avoidance, and dynamic map changes remain deferred.
5. **M3 balance/playtest gate — active owner feedback and bug fixes.**
   - Owner reports the navigation/dodge pass is better. Follow-up fixes distinguish the red bot from pink stationary radar targets and prevent shots spawning beyond close thin geometry; explicit projectile completion immediately returns the shot slot.
   - Build/tests, graphical import, focused shot/radar tests, and existing encounter/navigation regressions pass. Recheck the owner's reported firing scenarios before considering this regression accepted.
   - One human can complete a meaningful practice session without spawn trapping or obvious collision cheating.
   - F3 telemetry provides enough information to diagnose bot intent and lifecycle state.
   - Owner decides whether to tune M3 further or authorize M4 planning.

## M4 — Multiplayer Foundation

**Status:** Authorized by the owner's 2026-09-27 acceptance and instruction to continue with the plan. Issues 1–5 are owner-playtest accepted. Issue 6a adverse-network validation is owner-playtest accepted. Issue 6b server-owned bots is owner-playtest accepted with "That works well". All issue-sized M4 playtests have been accepted. The final local integration review passes; M4 is complete at prototype quality. M5 scoring work has since begun; see its own status below.

### Smallest implementation sequence

Owner gameplay priority after lighting acceptance, 2026-09-27: clear the player's self-tank silhouette and remove world absorption. Local meshes are hidden from the own camera with a small aiming reference; world solids now ricochet and explicit pass-through is supported. Player/bot shells bounce until lifetime expiry instead of ending after three reflections. Build/math tests and initial real-physics checks pass; final regression results are in PROJECT_STATUS.md. The owner accepted these view/shot changes and requested continuation on M4. Lighting itself is now owner-playtest accepted.

1. **Connection experiment — implemented.** Separate headless server and client connection scene using built-in Godot ENet. Versioned fixed-length compatibility handshake, eight-client cap, five-second connection/authentication timeout, disconnect/reconnect, occupied-port and server-stop messages. Loopback is the default bind. Separate-process probes and graphical screen/return-to-practice checks pass. This first step included no replicated player simulation.
2. **Player join/spawn/leave — owner-playtest accepted.** Server owns peer-to-tank assignment and clear spawn placement in a separate multiplayer arena. Disconnect removes only the departing player's entity. Two clients observe the same roster; clients cannot spawn arbitrary tanks. Separate-process tests cover simultaneous joins, blocked placement, forged roster rejection, leave/reconnect, and shutdown; graphical local-view and screen checks pass. The owner confirmed this preview works and requested continuation; movement is implemented in issue 3.
3. **Authoritative movement — owner-playtest accepted.** Clients send bounded, sequenced intent; server validates and runs the existing motor. Measure two-client behavior before implementing prediction. Reject stale/malformed input and stop ground movement after a 0.25-second input timeout. Existing motor runs at 60 Hz on the server; direct 20 Hz state snapshots update both clients. Separate-process driving/steering/jump/collision/timeout/forgery and real graphical reader checks pass. Local acknowledgement round trips measured 35–41 ms median and up to about 69 ms; this is loopback evidence only.
4. **Remote interpolation and measured local prediction/reconciliation — owner-playtest accepted.** Remote tanks play a 100 ms buffered timeline with shortest-path yaw and no extrapolation. Local input runs the accepted motor immediately against static world geometry; authoritative snapshots restore position/heading/velocity/speed/grounding and replay up to 120 unacknowledged steps. Brief camera translation correction keeps fixed-forward yaw coupled to the chassis. Separate-process delayed-state, jump, wall, correction, stalled-playback, and cleanup checks pass; Godot contact-state/dynamic-tank limitations are documented in PROJECT_STATUS.md.
5. **Authoritative projectiles, hits, destruction, and respawn — owner-playtest accepted.** Sequenced held-fire intent goes through the existing server weapon and physical shell rules. Clients render bounded shell/lifecycle snapshots and cannot declare shots or hits. Four slots, 0.12-second cooldown, 30-unit/s shells, three-second lifetime, unlimited world ricochets, one-hit destruction, and two-second respawn/protection are preserved. Respawns choose a clear supported marker, retry if blocked, and clear old controls/prediction at a life revision. Two-client cap/ricochet/hit/protection/blocked-respawn/late-join/forgery/cleanup checks pass. The owner accepted combat with "Works, continue".
6. **Latency/loss and bot integration checks — owner-playtest accepted.** Issue 6a adds a bounded original UDP loopback relay and separate-process checks with 80 ms delay each way, ±40 ms jitter, 10% packet loss, a brief outage, and a prolonged partition/reconnect. A client-ready gate fixes gameplay packets arriving before authentication completes; protocol 6 requires matching builds. Headless/graphical results and measured limits are in PROJECT_STATUS.md. Issue 6a is owner accepted. Issue 6b supplies one server-owned bot while exactly one human is present, using the accepted motor, weapon, projectiles, damage, and respawn. The bot yields immediately to a joining human and returns when the match drops back to one human. Headless and graphical bot checks pass; the owner reports the bot match works well. The integrated local check also passes with eight humans, the rejected ninth connection, 32 live shells, leave/rejoin, and cleanup. M4 is complete at prototype quality; keep LAN/WAN and group-play limits explicit in M5.

Each issue is a separate reviewable step with focused validation. Internet hosting, accounts, directories, services, and infrastructure remain deferred. See `docs/MULTIPLAYER_SETUP.md` for the current combat preview.

### Goal

Prove authoritative networked combat.

### Scope

- headless dedicated server;
- local/remote connection workflow;
- player join/leave/spawn;
- authoritative movement/state;
- remote interpolation;
- client prediction/reconciliation where necessary;
- authoritative projectile creation;
- authoritative collisions/hits;
- authoritative destruction/respawn;
- artificial latency/loss testing tools.

### Early UX is allowed to be ugly

A development flow like this is acceptable:

```text
Name: Scott
[Host]
[Join by address]
```

Do not build accounts/server directories before networking itself is proven.

## M5 — First Complete Game

**Status:** Local prototype complete at the owner's direction to proceed to M6. Scoring, match flow, radar, named HUD, and feedback are implemented and locally validated; the owner finds the game fun and accepted the latest feedback passes. Cross-machine and small-group checks are deferred because testers and multiple machines are unavailable. Preserve `M5_GROUP_PLAYTEST.md` as a later validation gate before community-server/public-readiness claims.

### Goal

Create a small FFA match that can be playtested as a game rather than a tech demo.

### Scope

- FFA scoring;
- scoreboard;
- match timer/score target;
- match start/end/restart;
- bots filling empty slots where appropriate;
- basic player names;
- a first presentation pass: legible score/time/state HUD, clear hit/ricochet/death/respawn feedback, readable tank silhouettes and team-neutral materials, and a small original sound palette;
- cross-machine and small-group play checks, including whether the one-human bot match remains useful.

### Reviewable sequence

1. **Scoring baseline implemented; owner playtest pending.** Server-owned projectile kills and tank deaths appear in a replicated scoreboard. Direct projectile kill, bot kill credit, unattributed death, client convergence, and forged-score rejection pass local checks. Ricochet kills use the same projectile hit event but have not been separately exercised end-to-end. Self-hit credit is suppressed by rule. Tie ordering is deterministic. Scores currently leave with a departing peer and new peers start at zero; readable names and match persistence are later M5 work.
2. **Match flow implemented; owner playtest pending.** A round starts with the first human, runs for 180 seconds or until someone reaches five kills, announces the unique kill leader (draw on tied or zero kills), then automatically restarts after eight seconds. A new round clears shells/scores, returns active tanks to their authored slots, and reapplies spawn protection. Late joiners enter the current round at zero. Real-client score-target, rematch, timeout-draw, late-join, and forged-state checks pass. Tune the three values through playtesting rather than copying another game's numbers.
3. **Multiplayer radar and named HUD owner-playtest accepted at prototype quality.** The heading-up radar shows replicated opponents, bots, shells, and tagged geometry. Players can enter a server-validated name at join. Names appear in the scoreboard and winner text; a dark match panel improves contrast.
4. **Multiplayer and practice combat feedback owner-playtest accepted.** Remote shots, observed ricochets, destruction, and respawn create short colored primitive pulses, with compact local text. Server-confirmed protected tank impacts add a violet pulse, distinct shooter/victim text, and no death or score. Five short synthesized sounds accompany the cues. The practice scene reuses those renderers and listens to local player, bot, target, and projectile events. Cue text has a dark outline and sits above the sight line. Protocol 10 is unchanged. Rapid unobserved multiplayer bounces, low-end performance, and color-vision readability remain for review.
5. **Same-machine LAN-address preflight passed; real group play pending.** A real server and two clients completed the combat/round regression using the host's Wi-Fi IPv4 address, headless and with a graphical client. This verifies local bind/join behavior but not traffic between devices or fresh-player clarity. Use `M5_GROUP_PLAYTEST.md` for a mixed-experience group of approximately 5–10 people across sessions (at most eight connected at once). Capture what players understand, what caused deaths, whether they request another round, and how they describe the game's identity in their own words.

### Major gate

**Deferred by explicit owner direction on 2026-09-29.**

Invite a small group (approximately 5–10 people across sessions if available, with no more than eight concurrent clients under the current cap), including people with no familiarity with the inspirational games. Test whether players can understand the match and its winner, read shots and deaths, and want another round. Ask for unaided descriptions of the game's personality; if the only description is another game's name, improve the identity before scaling content.

The owner reports the current game is fun and explicitly chooses to iterate in M6 without waiting for a group. Keep LAN/WAN and eight-human play claims separate from local automated capacity checks. Run this group gate when machines and testers become available, before treating networking as community-ready.

## M6 — Distinctive Identity / Early Content

**Status:** Owner-playtest accepted at prototype quality on 2026-10-01, including the revised ground/perimeter and entirely fixed targets. Public name and final brand remain unselected; fresh-player identity review stays deferred to M11.

The owner authorized M6 while explicitly deferring M5's group gate. Make one compact original play idea and a coherent look/feel the center of the next test. The first **reactive arena** hypothesis is a panel that remains solid for tanks but alternates every five seconds between reflecting and transmitting shells, with a one-second warning and state words/colors. The owner likes it in practice and multiplayer. Practice offers a matched alternative: press F4 to replace it with adjacent permanent bank and pass halves in the same lane footprint. The owner likes that comparison too, but has not chosen a final mechanic. This is a design experiment, not a promise of dynamic-map infrastructure.

M6 review sequence: (1) the owner compared changing and fixed surfaces, then selected a **mix**; (2) both now coexist in practice and multiplayer, while F4 retains the east-lane fixed comparison; (3) a small original style kit covers shot surfaces, tank exterior, and arena materials; (4) Circuit, Causeway, and Switchback provide three original practice layouts for testing that interaction. M7 now supports these three server-selected multiplayer maps; optional saved rotation is now owner accepted at prototype quality. CTF and powerups are deferred until playtests show a need for more variety.

Build an original style kit in parallel: external tank silhouette, arena shape language, palette/materials, lighting, HUD/radar hierarchy, effects, and sound vocabulary. The rounded tile/band panels and revised belt-and-wheel tank exterior are provisionally accepted components documented in `M6_STYLE_KIT.md`. The restrained arena material rhythm is now implemented for review without obscuring combat. The direction should be fun, modern, simple, tank-serious, and legible at tank height on modest hardware. Make source sketches and briefs from TankArena's needs, not traced competitor screenshots; record asset provenance before adding anything external.

The three practice layouts exercise different approaches to the mixed surfaces using original, shared geometry. The owner accepted the layout preview at prototype quality; its revised material and fixed-target pass is now owner accepted. M7 synchronizes startup map selection before client admission; optional saved round-boundary rotation is now owner accepted at prototype quality. Two-team CTF, powerups, team visuals, objective-aware bots, and spectator extensions remain deferred until playtests justify them.

**M6 owner gate:** The owner accepted the mixed surfaces and practice layouts as a provisional game baseline. Play the revised ground/perimeter surfaces and fixed-heading target cadence in practice: confirm the center floor has no distracting lines, the wall/ground feel more finished in motion, and targets never rotate or translate. The owner has now accepted that revised pass and authorized roadmap continuation; M7 has begun. A fresh-player identity check remains required before broader outreach (M11), but is deferred while testers are unavailable and does not block M7 development. Review proposed names, UI, maps, assets, sounds, and marketing expression for avoidable similarity, with qualified legal/brand advice where warranted before a public launch. Local validation is not a claim of legal clearance.

## Release-readiness sequence

M7 now comes directly after M6 because a public multiplayer game needs a reachable, understandable way to host and join matches. Build that foundation before M9 desktop polish and M11 outreach; M8 private repository work and M10 provenance/security work can begin alongside it. Milestone numbers are tracking priorities, not a ban on parallel work. Public source, downloads, and reachable servers require the applicable M10 review. M7 can be implemented with local multi-client tests while the owner lacks other machines, but it cannot be marked community-ready until the deferred M5 cross-machine and group checks pass. These milestones do not select a public name, license, release date, hosting provider, or marketing budget.

## M7 — Community Server Foundation

**Status:** In progress after owner acceptance of M6. The owner accepted saved server settings. Server-selected built-in maps are now owner accepted. Optional saved map rotation is now owner accepted. Local terminal status/kick controls are now owner accepted. Saved server addresses are now owner accepted. The combined local M7 integration checkpoint passes. The current authoritative server works in same-machine tests; no cross-machine session or public hosting has been validated.

**Goal:** Make multiplayer practically accessible when the game is shared, including for a small population.

First reviewable slice: a versioned local JSON settings file chooses an explicit IPv4 bind, UDP port, FFA clock/target/break, and the existing filler-bot toggle. The launcher checks it without opening a port, or starts the headless server with it; invalid files fail rather than silently changing values. Defaults remain 127.0.0.1:28740 and 180/5/8, with the one-human filler enabled. See [SERVER_HOSTING.md](SERVER_HOSTING.md). The second slice adds server-selected Circuit/Causeway/Switchback layouts, applies map geometry during compatibility checking before client admission, and includes a graphical host map selector. The third slice adds an optional ordered rotation through shipped maps after the round break, preserving connections and slot identities, naming the next map, and rejecting previous-map movement/fire traffic. The fourth slice adds local headless terminal help/status/kick commands with bounded input and the existing disconnect/bot-refill flow. The fifth slice adds eight explicitly saved local server addresses to the join menu, with selection/removal and safe persistence. The local M7 integration checkpoint now passes; M8 local repository preparation has begun while the cross-machine/group gate stays open. Broader moderation/discovery remains conditional on actual hosting needs.

- Make the existing dedicated server straightforward to configure, launch, stop, and update on Windows; retain a headless self-hosting path. Document ports, firewall/router requirements, capacity, logs, and common connection failures.
- Give players a clear host/join path with server address and match status. Test whether a small public/private server list or lightweight discovery is actually needed; do not assume a hosted matchmaking service.
- Provide simple rules, map rotation, bot count, and admin/moderation controls needed for a first community match. Preserve the bot handoff so an empty server is still playable.
- Verify the full path on separate machines and networks when available: server reachability, join/rejoin, version mismatch, bot replacement, match completion, and sustained play. Keep local multi-process and adverse-network tests as preparation, not substitutes.
- Coordinate with M9 so hosting and joining are understandable in the finished desktop UI, and with M10 before exposing any server to the internet.

**Exit criteria:** A new host can start and maintain a match using documented steps; another player can find or join it and play a full round; a one-human match remains useful. Actual cross-machine and small-group evidence is required before claiming public multiplayer readiness. A hosted service, accounts, and a broad server browser are not assumed.

## M8 — Repository and Contribution Readiness

**Status:** Foundation checkpoint complete. Local Git/private backup, reviewed source rules, contribution/AI-assistance guidance, issue/PR templates, clean-checkout validation, and the first pinned Windows CI run are verified. Optional cleanup remains maintenance; see [REPOSITORY_READINESS.md](REPOSITORY_READINESS.md).

**Goal:** Make development recoverable and the eventual public source understandable and maintainable.

**Owner scope update — 2026-10-02:** The broader M8 follow-up is implemented: source guardrails, change-aware tests, SDK analyzers and dependency audits pass on GitHub main. PR triggers are configured; an actual PR event and optional AI review integration remain unexercised. See CI.md. The continuing policy follows. PRs and main workflows should run meaningful tests and review checks where supported. Every edit/development-branch push need not run the full suite. Keep fast checks on PR/main code changes; select heavier engine/network/package probes by affected behavior or explicit dispatch. Documentation-only changes can use lightweight checks with deliberate required-status handling. Record checks actually run and omitted coverage.

Include useful compiler/analyzer, workflow/configuration, dependency/provenance and security checks where tooling is available. PR review covers correctness, regression evidence, risks and originality. Automated/AI-assisted review supplements human judgment only when an available integration is configured and exercised; no paid service or new dependency is assumed. Set required checks/branch protection only around verified jobs. Human design review and owner playtesting remain separate gates.

- Initialize Git and establish a private GitHub remote, after checking tracked files and history for secrets, local paths, generated outputs, and material without clear provenance.
- Remove dead prototype code and stale instructions in small reviewable changes; preserve accepted gameplay, pinned tooling, and reproducible Windows setup.
- Add a concise project overview, architecture and run instructions, a contribution guide, an AI-assistance disclosure describing human review and asset/source provenance, and issue/PR guidance. Keep `AGENTS.md` and internal notes under deliberate review before public visibility.
- Add CI for the pinned restore, build, and deterministic tests when the repository is ready. Document how contributors report bugs and provide useful reproduction details.
- Prepare a license file, third-party notices, and security-reporting guidance only after the M10 decisions/reviews establish their actual contents.

**Exit criteria:** A private remote has a clean, reproducible source tree; a new contributor can set up, build, test, and understand the current scope from the docs. Public visibility is a separate release gate requiring the owner's license decision and M10 provenance/security review. A GitHub upload by itself is not an open-source release.

## M9 — Standalone Desktop Experience

**Status:** Owner-accepted local desktop checkpoint; clean-profile validation open. Owner accepted the delivered private.3 build/checkpoint on 2026-10-03. Pinned source, engine, normal export/launch, isolated QA flow and persistence checks pass. Clean Windows profile, conditional other-machine coverage and detailed adapter/clipboard/round-map-transition evidence remain unverified. Notices/public-sharing gates belong to M10. Acceptance does not imply every manual checklist item was individually exercised. Normal launch and modified QA-pack coverage remain distinct.

**Goal:** Let a new Windows player launch the game and reach a useful match without the Godot editor, .NET SDK, scripts, or setup knowledge.

**Owner scope update — 2026-10-02:** Combine solo practice and multiplayer into one player-facing application and launch path. The title menu offers **Play Solo**, **Host a Match**, **Join a Match**, settings, controls and quit. Solo starts bot play immediately. Hosting starts a session and enters play in the same instance; joining uses an address or saved entry in the GUI. Normal play requires no PowerShell, separate server launch or second local game window. Other human players use their own clients; dedicated headless hosting and multi-instance probes remain advanced tools.

Share session lifecycle, HUD/settings and gameplay components where practical. Preserve accepted solo behavior, bot differences, server authority and tuning until deliberate changes are separately tested. This unified UX does not require collapsing all simulation code into one scene. Leaving any session returns to the same menu with clean state; host shutdown, connection errors/retry, mouse capture and quit need clear feedback and cleanup.

**Sequence:** first make the unified GUI reachable from the normal main scene, then package that flow for private Windows validation without development tools, then refine onboarding/settings. Test solo → menu → host → menu → join, repeated sessions, failed join/retry and one-human bot fill. Additional test clients may validate multiplayer; the host player's normal workflow uses one instance.

- Export and package a working Windows desktop build with the correct Godot .NET runtime files and a clear folder/install experience; define versioning, save/config location, and a straightforward update path appropriate to a small test release.
- Replace development entry points with a coherent title screen and clear **Practice**, **Host**, **Join**, **Settings**, **Controls**, and **Quit** paths as applicable. Practice against a bot must be the obvious no-server starting point; do not imply hosted Quick Play exists.
- Add first-run/control guidance, readable menu and match text, feedback for connection/export errors, pause/return flow, and consistent visual/audio hierarchy. Keep the modern, simple, tank-serious M6 direction and accessible hardware target.
- Provide basic display, audio, and control settings with persistence and safe defaults; verify keyboard/mouse capture, fullscreen/windowed transitions, and recovery from a bad display choice.
- Smoke-test a packaged build from a clean user profile and, when available, a separate Windows machine. Retain the M5 cross-machine multiplayer gate separately.

**Exit criteria:** A first-time player launches one application, enters solo bot play, hosts and plays in the same instance, or joins through the GUI. Normal play needs no script, separate server launch or second local window. Controls, settings, leaving/retrying sessions and quitting are understandable without developer docs. The package runs without development tooling; machine-coverage limits remain explicit.

## M10 — Security, Licensing, and Release Review

**2026-10-06 scope and closeout:** Owner explicitly defers public name, source/content license and vulnerability-reporting decisions. Remaining engineering proceeds through a corrected clean-source private candidate. See [M10_CLOSEOUT.md](M10_CLOSEOUT.md) for ANGLE/Mesa/fixed-runtime notices, integration evidence and explicit public-distribution/content/server holds. Final normal player packaging is pending at this source checkpoint. Public M10 release criteria remain gated by the deferred decisions and applicable exposure/environment review.

**Status:** In progress. Owner accepted private.5/local candidate checkpoint. Broader native review retains an open shipped SVG finding and incomplete coverage; see BROAD_NATIVE_REVIEW.md. Isolated editor/release template, managed/API/full-SVG, graphical game/network and research-export checks pass; see CUSTOM_ENGINE_BUILD.md. Original editor lifecycle and empty-scene bounds guards pass repeated stale-cache shutdown and full-SVG checks; actual editor static linkage is recorded in EDITOR_DOC_LIFECYCLE_REVIEW.md and STATIC_NATIVE_INPUT_REVIEW.md. Release-template linkage/code identity and the AccessKit Windows notice/advisory increment are recorded in ACCESSKIT_NATIVE_REVIEW.md. All 22 AccessKit archives now verify; derived notices and Rust runtime evidence are retained in RUST_RUNTIME_REVIEW.md. A critical x64 compiler miscompilation fixed after the linked Rust 1.97.0 is an open promotion gate; an AccessKit trigger is not established. Fixed-compiler integration and native/graphical/export regressions now pass (FIXED_ENGINE_INTEGRATION.md); candidate mitigation leaves shipped inputs unchanged. Remaining runtime/Mesa/ANGLE notice/advisory closure, reviewed catalog/player package, broader coverage and owner release decisions remain. M9 environment evidence can proceed alongside this work; no release clearance is claimed.

- Inventory source, generated and external assets, fonts, sounds, packages, and their licenses/provenance. Resolve questionable material before public distribution; keep the no-copy originality rules in `LEGAL_ORIGINALITY.md`.
- Have the owner choose the public project license and review contributor terms. Prepare accurate license and third-party notices; document AI-assisted source/asset workflow and human verification without claiming all output is copyright-protected or risk-free.
- Lead documentation, comments, notes and search metadata with TankArena. Limit named competitor references to necessary credit or provenance/legal records; preserve hard originality rules.
- Review candidate public name, branding, UI, maps, and promotional material for avoidable similarity. Obtain qualified legal advice where the risk or launch scope warrants it.
- Threat-model the client, authoritative server, connection/discovery path, exported files, and future community content. Recheck malformed/untrusted packets, rate/resource limits, denial-of-service exposure, dependency vulnerabilities, secrets, build provenance, and a private vulnerability-reporting route.
- Decide what player information, logs, crash reports, or telemetry (if any) are collected; document retention and user-facing disclosure before collecting them. Keep accounts/analytics out of the prototype unless justified.
- Define a lightweight release checklist for public repository visibility, downloadable builds, and any publicly reachable server. Revisit it as distribution or networking scope changes.

**Exit criteria:** The owner has recorded a license/name decision appropriate to the intended release, provenance and notices are complete, serious release risks have been addressed or explicitly held, and security/disclosure documents reflect actual behavior. Do not call local multiplayer tests proof of internet safety or cross-machine usability.

## M11 — Limited Marketing and Audience Test

**Status:** Planned; follows accessible M7 multiplayer, a usable M9 build, and the applicable M10 public-sharing gate.

**Goal:** Learn whether unfamiliar players find the game understandable, fun, and distinct enough to merit a wider launch.

- Start with a small, free or explicitly capped-cost opt-in playtest using original screenshots/short gameplay footage and honest descriptions. Pick a few relevant communities or direct invitations; follow their posting rules and avoid spam or inflated claims.
- Offer a simple download/start guide and a short feedback path. Ask where players got confused, whether they wanted another round, how they describe the game's identity, and whether the visuals and controls communicate the intended tone.
- Track only useful, consented qualitative feedback and a few simple counts (invited, played, responded). Do not add invasive analytics, accounts, or paid acquisition for this experiment.
- Complete the deferred M5 cross-machine/group validation before inviting people to a public multiplayer test. A practice-only test may happen earlier, but must be labeled as such.

**Exit criteria:** Summarize observed strengths, friction, originality concerns, and the next changes to make. Decide whether to iterate on the game/UX or expand outreach; reach, likes, and downloads alone do not satisfy the gate.

## M12 — Creator Platform

**Gate before implementation:** M6 maps and rules should demonstrate what creators actually need to author and test. Keep the first format/editor narrow enough to preserve readability and server validation.

- versioned map format;
- in-game/basic editor;
- primitive placement;
- spawn/objective tools;
- immediate play-test mode;
- validation;
- publish/share workflow;
- creator metadata;
- map discovery/rating only when population/content justifies it.

Long-term aspiration:

> Create → Test → Invite → Publish without leaving the game.

## M13 — Social / Community Layer

Only after actual usage validates need:

- accounts/identity;
- friends;
- parties;
- groups/clans;
- events;
- match history;
- player/server stats;
- leagues/tournaments;
- replay/spectator improvements;
- featured servers/maps/rotations.

## M14 — Safe Extensibility

Start with constrained data-driven extensibility and only later consider sandboxed scripting.

Possible progression:

1. rulesets;
2. map entities;
3. approved custom game components;
4. Lua/WASM evaluation;
5. versioned plugin/mod APIs.

Do not allow untrusted arbitrary code execution in clients/servers as a convenience shortcut.

## Population strategy

Server customization can fragment a small community. Countermeasures should eventually include:

- bots;
- Quick Play;
- featured community experiences;
- scheduled events/game nights;
- smart population/fill behavior;
- clear visibility into active matches;
- bot slots that gracefully yield to humans;
- creator diversity without presenting 100 empty servers as the primary experience.

## Deferred intentionally

Until later milestones, avoid spending meaningful time on:

- final brand/name;
- monetization implementation;
- Steamworks integration;
- premium hosting platform;
- full clan system;
- achievements;
- battle passes/progression (likely never in that form);
- mobile;
- consoles;
- complex cloud orchestration;
- third-party map import;
- broad plugin scripting;
- dozens of game modes.
