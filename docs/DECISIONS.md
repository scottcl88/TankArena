# TankArena — Decision Log

This document captures current decisions and clearly separates locked direction from tentative ideas.

## D-001 — Independent game and original identity

**Status:** Locked unless project owner explicitly changes it.

TankArena will independently implement its gameplay and architecture, with its own assets, terminology, tuning, maps and brand. Design-history inspiration is recorded in RESEARCH_CONTEXT.md.

Reasoning:

- simpler provenance;
- modern architecture;
- stronger original identity;
- avoids accidental source-derived implementation;
- preserves freedom around future licensing/technology.

## D-002 — Legal/originality constraints are engineering constraints

**Status:** Locked.

AI agents and contributors must not copy protected source/assets/branding or use unverified third-party assets. Ambiguity is escalated rather than guessed through.

## D-003 — Arcade tank game, not military simulation

**Status:** Locked product direction.

No realistic armor penetration, historical military simulation, large tech trees, war-focused progression, or realism-first handling.

## D-004 — Preserve the design ingredients that made classic arena tank play interesting

**Status:** Locked direction, implementation/tuning open.

Core ingredients to prototype:

- constrained tank movement/no normal strafe;
- coupled horizontal chassis/aim/turret control;
- jump;
- visible projectiles;
- ricochet;
- radar;
- fast one-hit-style destruction/respawn;
- maps as gameplay;
- behavior-changing powerups;
- community-hosted/customizable play in later phases.

Values, presentation, names and behavior are specified independently for TankArena.

## D-005 — Godot + C#

**Status:** Selected for initial development.

The M0 baseline is:

- Godot .NET `4.7.2`;
- Godot .NET SDK `4.7.2`;
- .NET SDK `10.0.401` for development/build tooling;
- `net10.0` as the game and deterministic test projects' target framework;
- C# `12.0` as the explicitly selected language version.

The exact .NET SDK is pinned in `global.json`, while the Godot SDK, target framework, and C# language version are pinned in `TankArena.csproj`. The deterministic test project matches the game target framework. Upgrade these deliberately as a reviewed toolchain change rather than implicitly on one developer's machine.

## D-006 — AI workflow is repository-instruction driven

**Status:** Revised 2026-09-25.

The project owner selects the available coding model in the current ChatGPT/Codex client. `AGENTS.md`, the documents under `/docs`, the pinned toolchain, and executable validation are the durable authority; the repository does not depend on one model name.

The model must implement issue-sized work, inspect the repository, run available builds/tests, and report failures honestly. The human project owner remains the final technical/product decision-maker.

## D-007 — Server authority for competitive state

**Status:** Architectural direction locked before multiplayer implementation.

Clients provide inputs/intents; authoritative server determines movement outcomes, projectiles, collisions/hits, powerups, scoring, objectives, and match results, with client prediction/reconciliation where justified.

## D-008 — Prove combat before platform

**Status:** Locked milestone discipline.

No meaningful investment in accounts, matchmaking platform, monetization, social features, creator marketplace, or production backend before the combat loop reaches a convincing playtest checkpoint.

## D-009 — Bots are core, not an afterthought

**Status:** Locked product direction.

The game should remain useful at very low concurrent population. Conventional AI bots arrive early and should eventually yield slots gracefully to humans.

## D-010 — First default hit model is one hit = destruction

**Status:** Prototype decision; tunable after playtesting.

Normal tanks do not begin with RPG-style health bars. Special shields may exist later as explicit mechanics.

## D-011 — Fast respawn

**Status:** Prototype decision; tune through playtesting.

Initial target is roughly two seconds, subject to spawn fairness and game feel.

## D-012 — First-person/tank-height view is the initial balance target

**Status:** Prototype decision.

Third-person can be evaluated later and may become a ruleset/server option because it changes information around corners.

## D-013 — Community creation is a long-term differentiator

**Status:** Product direction locked; implementation deferred.

Long-term features may include:

- in-game map creation;
- versioned map format;
- custom rulesets;
- easy community servers;
- groups/leagues/events;
- replays/spectating;
- safe mod/extensibility APIs.

The editor is not part of Prototype 0.1.

## D-014 — Server browser should not be the only front door

**Status:** Long-term UX direction.

Future UX should include Quick Play and friend/private flows while preserving a powerful server browser for advanced/community use.

## D-015 — No pay-to-win

**Status:** Locked.

Potential future revenue may include donations, supporter cosmetics, or optional hosted-server convenience services. Gameplay advantage must not be sold.

## D-016 — Project source license

**Status:** GNU General Public License version 3 only (GPL-3.0-only), selected by the owner on 2026-10-10; compatibility review remains open.

The owner's “GPLv3” decision is recorded as GPL-3.0-only; no “or later” permission is granted. The root `LICENSE` contains the unmodified GNU GPL version 3 text. Review compatibility with retained dependencies, notices, assets and contributor scope before external distribution. Do not substitute the AGPL or another license.

## D-017 — TankArena is an internal codename

**Status:** Locked until branding work begins.

Do not assume it is legally clear or market-ready. Final name requires independent trademark/brand clearance.

## D-018 — Product research and implementation provenance

**Status:** Locked.

Study product positioning and public player experience only. Do not copy another game's assets, UI, code, names, maps, or distinctive presentation. This preserves the original competitor-specific restriction across all product references.

## D-019 — Coupled horizontal aim is the default control model

**Status:** Prototype decision selected by the project owner after M0 playtesting.

Mouse yaw rotates the chassis, turret, and view together. Mouse pitch remains independent for vertical camera/barrel aim, and A/D remain available as supplemental chassis turning. Horizontal momentum remains unchanged while airborne even if the tank's facing direction changes.

This supersedes the earlier independent-yaw wording in D-004. The behavior is independently specified for TankArena and does not adopt another game's source implementation or exact tuning.

## D-020 — Fixed-forward turret, barrel, and view

**Status:** Prototype decision selected by the project owner after further M0 playtesting.

The turret, barrel, and first-person view remain fixed to the chassis centerline. Mouse yaw steers the entire tank, A/D remain optional supplemental turning, and mouse pitch does not move the weapon or camera. The player aims by positioning and rotating the tank itself.

This supersedes D-019's independent vertical-pitch behavior. It is an independently implemented general control method; no external source code, assets, UI, or exact tuning are used.

## D-021 — M0 movement baseline accepted for combat prototyping

**Status:** Prototype checkpoint selected by the project owner after playtesting.

The current fixed-forward driving, steering, and jumping behavior is good enough to begin M1 combat work. Movement may still become slightly more agile through later tuning, but that preference does not block projectile and combat-loop validation.

## D-022 — Spawn protection is brief and forfeited by firing

**Status:** Prototype decision; implementation passed regression validation and owner playtesting.

Newly spawned tanks receive approximately two seconds of visible protection from projectile destruction. Movement is immediately available. Firing cancels the shooter's protection before the projectile is launched, and the bot should not deliberately fire at a protected player.

This prevents immediate spawn loops without creating a protected attacker. The value and presentation remain tunable.

## D-023 — Tank collision and respawn safety are explicit invariants

**Status:** Prototype decision; implementation passed regression validation and owner playtesting.

Player and bot bodies must have an enabled collision shape and non-zero collision layer/mask before their motors run. Respawn returns each tank to a known safe transform, re-enables collision before completing control/firing restoration, and recovers tanks that fall below the arena or travel implausibly far from their spawn.

Current recovery thresholds are prototype safeguards, not a future spawn-selection system.

## D-024 — M3 accepted; M4 begins with a bounded connection experiment

**Status:** Revised by owner continuation on 2026-09-27.

The owner reports the latest playtest is acceptable and fun and requests continuation with the plan. This accepts M3 at prototype quality and authorizes the next issue-sized M4 step. Start with a separate connection experiment, then server-owned join/spawn and intent-driven movement, before networked combat. The accepted practice scene stays the default. Accounts, matchmaking, hosted services, databases, storefront integration, monetization, clans, and a full map editor remain deferred.

## D-025 — Clear player view and no world-shot absorption

**Status:** Owner-directed change on 2026-09-27; implemented and owner-playtest accepted.

The owner accepted the daylight overhaul, requested a better player perspective, and specified that objects must never absorb shots. Keep the fixed-forward tank-height camera and ballistic origin, hide the local tank meshes from its own camera, and provide a small muzzle-aligned reference marker. External views retain the tank model. All ordinary world colliders ricochet; authored pass-through and decorative noncolliding objects transmit shells. Default player/bot ricochet count is unlimited within the finite shell lifetime. Tank-hit/protection rules still apply. This supersedes the previous designated-reflector/absorber baseline and three-bounce default without altering one-hit destruction, firing cooldown, shot cap, lifetime, steering, or camera height.

## D-026 — Measure authoritative movement before prediction

**Status:** M4 issue 3 implemented, locally validated, and owner-playtest accepted on 2026-09-27.

The owner accepted the join/spawn preview and requested continuation. Use the accepted motor/tuning on the server, bounded sequenced client commands, and direct state snapshots as the initial measurable movement baseline. Clients cannot choose identity, positions, or simulation timestep. Reject stale/malformed inputs, bound packet/yaw work, neutralize commands after 0.25 seconds, and consume jump/yaw only once. Preserve airborne momentum. Current simulation/input rate is 60 Hz and snapshots 20 Hz, without interpolation or prediction. Local acknowledgements measured about 35 ms median and 69 ms maximum; wider network behavior remains untested. Add smoothing/prediction through the roadmap's next separate issue, preserving authoritative collision outcomes. Combat comes afterward; practice remains the accepted default.
## D-027 — Bounded static-world prediction and remote playback

**Status:** M4 issue 4 implemented and locally validated on 2026-09-27; smoothing owner-playtest accepted with "Works, continue".

The owner accepted authoritative movement and requested continuation. Predict local commands immediately through the same accepted motor against static world geometry, then restore server state and replay only bounded unacknowledged history. Server authority is unchanged; clients never submit poses or simulation time. Keep remote colliders disabled and let the server resolve tank contacts. Render remote tanks from a 100 ms buffer without extrapolation. Cap incoming/per-tank snapshots at 32 and prediction history/replay at 120 ticks. Brief translation-only camera correction must not introduce independent view yaw; large changes/contact clear offsets. Protocol 4 adds forward speed and grounding for replay. A 150 ms delayed-state experiment verifies prompt local steering, replay, normal jumping, wall collision, server corrections, stalled playback, and cleanup. Godot contact/platform state and cross-machine determinism remain limitations, not guarantees. Combat follows after this reviewable step.
## D-028 — Server-owned combat with life revisions

**Status:** M4 issue 5 implemented and owner-playtest accepted on 2026-09-27 with "Works, continue".

The owner accepted smoothing and requested continuation. Fire remains sequenced held intent; only the server instantiates physical shells and applies cooldown, slots, hits, protection, death, and respawn. Preserve accepted practice tuning and D-025 world ricochet/pass-through rules. Clients receive bounded complete reliable combat snapshots at 20 Hz and on transitions, rendering original meshes/lights without physics. A life revision in movement state prevents prior-life reconciliation; transitions clear controls/history while retaining anti-replay sequences. Respawn waits for physically clear supported markers, preferring distance from opponents and active shells. Live owned shots survive death until their ordinary termination; disconnect removes them. Protocol 5 excludes earlier builds. No scoring, radar, bots, shot prediction, lag compensation, new dependencies, or external assets are added in this issue. Reliable combat traffic under loss remains an issue 6 measurement target.

## Remaining open decisions

The following are intentionally unresolved:

- exact movement/turning/jump/projectile numbers;
- final spawn-protection duration and spawn selection rules;
- final bot reaction, aim-error, recovery, and dodge values;
- final camera implementation;
- final public game name;
- final source-code license;
- asset license policy details;
- final initial powerup names/roster;
- final map serialization format;
- future scripting/mod runtime;
- backend/cloud architecture;
- monetization/pricing;
- third-party map interoperability/import tooling;
- Steam/other storefront strategy.




## D-029 — Gate gameplay admission on client readiness and validate real impaired UDP

**Status:** Implemented and locally validated on 2026-09-27; separate owner feedback pending.

After the owner's combat acceptance, issue 6a tests the actual ENet transport through original bounded loopback relays rather than delaying only applied snapshots. Delay/jitter/loss/reordering and short/prolonged outages cover authoritative control, lifecycle, isolation, reconnect, and cleanup. A reproduced authentication race requires a reliable client-ready message before spawning or sending arena RPCs; unready peers expire after five seconds. Protocol 6 excludes previous builds. ENet acknowledgement grace uses minimum/maximum 5,000 ms and factor 8; the independent 0.25-second stale-control timeout remains. No new services, packages, assets, or gameplay tuning. Issue 6b server bots remains next; M4 is not complete.


## D-030 — One authoritative filler bot for a one-human match

**Status:** Implemented, locally validated, and owner-playtest accepted on 2026-09-27 with "That works well".

After owner acceptance of M4 issue 6a, use one server-owned bot only while exactly one human is present. The bot fills a real arena tank slot and yields to an arriving human; no client AI or hit decision is allowed. Reuse the network tank's motor, weapon, physical shells, damage/respawn, clearance, and replication. Reuse existing `bot_default.tres` values for sight, reaction, imperfect aim, patrol, steering, and recovery. This is a small-population pilot, not a commitment to permanent bot counts or final difficulty. A server toggle permits human-only diagnostics. No new dependency, external asset, hosted service, or gameplay physics tuning is introduced. Keep M4 open for the final integrated multiplayer acceptance decision before M5.


## D-031 — Close M4 at prototype quality after local integration

**Status:** M4 implementation complete on 2026-09-27 at the owner's request to finish it.

All issue-sized M4 behavior has owner playtest acceptance. A final separate-process local integration check verifies eight human clients, a rejected ninth, bot seat handoff, 32 live server shells, leave/rejoin, and cleanup. Pinned builds/tests, core networking regressions, adverse-network samples, and graphical import/startup pass. This satisfies the M4 prototype goal of authoritative combat, not production networking: LAN/WAN, an eight-person human playtest, broader simultaneous load, shot prediction/lag compensation, and multiplayer radar/scoring remain open. No toolchain, gameplay tuning, assets, dependencies, or external services change in the closeout. Start M5 as separate reviewable FFA match slices; do not treat prototype completion as approval for accounts or cloud infrastructure.

## D-032 — Prove complete-match clarity and original identity before platform expansion

**Status:** Roadmap planning decision on 2026-09-27; no M5/M6 implementation or owner playtest acceptance implied.

The owner reports the prototype is fun, asks for the next milestones, and raises concerns about similarity to its inspiration and overall polish. Keep M5 focused on a server-owned FFA match plus essential readable visual/audio feedback, then require owner and mixed-experience group play before broadening content. Reframe M6 around testing a distinctive, compact arena interaction and original style kit; CTF, powerups, and multiple maps depend on that gate rather than being automatic first tasks. A reactive arena is a hypothesis only, not a locked mechanic. Continue to prohibit copied source, assets, UI, maps, tuning, and branding under AGENTS.md and LEGAL_ORIGINALITY.md. Treat legal/provenance review and public-name clearance as separate prelaunch decisions. Preserve hosting and creator work as conditional milestones; their numbering later changed in D-049 and D-050.

## D-033 — Attribute FFA kills only from authoritative projectile destruction

**Status:** M5 first slice implemented and locally validated on 2026-09-27; owner playtest pending.

The server records a death when a tank is destroyed and credits a kill only when one of its owned physical projectiles actually destroys another vulnerable tank. Ricochet and close-muzzle hits use that same path. Self-hit and unattributed destruction award no kill. Replicate bounded kills/deaths snapshots to clients for presentation; reject client score updates. Scores belong to active peer identities for now and clear on disconnect/reset, avoiding invented account persistence. Display a basic ordered scoreboard using temporary peer IDs until the names/match-flow slice. Protocol 7 prevents mixing this build with older peers. No copied implementation, asset, dependency, or tuning was introduced.

## D-034 — Server-owned short FFA rounds and automatic rematch

**Status:** M5 second slice implemented and locally validated on 2026-09-27; owner playtest pending.

Begin play when the first human joins. End at five kills or 180 seconds, declare a unique top kill scorer or a draw on tied/zero kills, then automatically restart after eight seconds. During the result break, stop scoring/firing and clear live shells. At restart, clear scores, return active tanks to their assigned authored spawns, refresh life protection, and reopen weapons. Late joiners enter the current round at zero; empty servers return to waiting. Clients receive bounded display state and cannot decide time or winner. These numbers are prototype tuning values, not copied targets, and require playtest feedback. Protocol 8 excludes earlier builds; no new asset, service, or external dependency is introduced.

## D-035 — Reuse the accepted radar for multiplayer presentation

**Status:** Implemented and locally validated on 2026-09-27 after owner feedback; owner radar playtest pending.

The local multiplayer client binds the existing heading-up `ArenaRadar` to its current tank. Already replicated opponent tanks, bot, shells, and tagged geometry supply display positions. The local tank is never drawn as an opponent marker. The radar occupies a clipped upper-right panel so the temporary match text can remain on the left. The host spectator and disconnected screen do not show a player radar. Keep existing 36-unit/0.05-second radar tuning and protocol 8 unchanged; do not add a separate client-trusted sensor channel. No external asset or license issue is introduced.

## D-036 — Server-validated match-only display names

**Status:** Implemented and locally validated on 2026-09-28; included in the owner-accepted visual preview. The prior multiplayer radar preview is owner accepted.

Carry a requested name in the existing client-ready message, before roster admission. The server normalizes, bounds, and disambiguates it, then replicates accepted labels with score snapshots and a finished-round winner. Keep these labels separate from peer identity and avoid accounts/persistence. Accept ASCII letters, digits, underscore, hyphen, and internal spaces; limit display names to 16 characters and reject requests over 32 characters to the default `Pilot`. Reserve `Bot` for the server bot. Protocol 9 prevents mixing the new wire shape with older builds. A dark match panel improves basic contrast without committing to a final UI style. No external asset or dependency is added.

## D-037 — Snapshot-derived visual combat cues

**Status:** First visual pass implemented and locally validated on 2026-09-28; owner accepted the preview before the separate sound/impact pass.

Derive client presentation from the existing server-owned combat snapshot: shell appearance for firing, observed velocity change for ricochet, and tank lifecycle transitions for destruction/respawn. Use short original primitive pulses in the arena and compact local text. Keep local firing pulses out of the near-camera world view. These cues are never a source of hit or score authority and add no network message or protocol change. A separate sound/impact pass can address protected hits and rapid bounces missed between snapshots. No external asset or dependency is introduced.

## D-038 — Server-confirmed protected-hit feedback and synthesized tones

**Status:** Implemented and locally validated on 2026-09-28; owner accepted the multiplayer sound/impact playtest. The previous visual-cue preview was also owner accepted.

Protected tank contact ends the shell without damage or score, as before, and now produces a reliable server-owned presentation event with shooter, victim, and bounded impact position. Clients reject non-server events. The victim gets `BLOCKED`, the shooter gets `SHIELDED`, and nearby players see a violet cue. Protocol 10 excludes older builds. Generate five short original 16-bit mono tones in code for fire, ricochet, protection, destruction, and respawn; position remote cues in 3D and cap overlapping voices. No external audio, new dependency, changed combat rule, or provenance concern is introduced.

## D-039 — Share combat presentation with practice

**Status:** Implemented and locally validated on 2026-09-28; owner accepted the practice presentation before M6 work.

The accepted multiplayer cue and synthesized-tone renderers also serve the practice scene. A small scene adapter translates local player/bot projectile and damage events into the same presentation vocabulary; physical ricochets are reported by the existing projectile without altering their outcome. Keep practice gameplay independent of network authority and protocol messages. Use a readable outlined local cue above the sight line in both modes. No new external asset, dependency, protocol version, or combat tuning is introduced.

## D-040 — Advance to M6 while deferring group networking validation

**Status:** Explicit project-owner direction on 2026-09-29.

The owner cannot currently test on multiple machines or recruit a group, finds the game fun, and wants M6 to proceed. Treat M5 as a locally validated prototype accepted for continuation, while retaining cross-machine and fresh-player group play as open evidence requirements. Do not claim LAN/WAN or community-server readiness from same-machine checks. Keep M6's first experiments small and practice-first; no mode, map set, public identity, or service expansion is preapproved.

## D-041 — One shot per click and a practice-only changing shot surface

**Status:** Implemented and locally validated on 2026-09-29; owner accepted the playtest before the multiplayer pilot.

One captured left-mouse press requests one standard shot; holding no longer repeats. The practice weapon keeps its existing cooldown and active-slot limits. In multiplayer, a click sends one reliable server-validated shot request, while ordinary movement intent remains sequenced and unreliable; clients still cannot decide shot legality, hit, or score. A recapture click should only recapture the cursor. Protocol 11 excludes builds using held-fire input. The first M6 identity hypothesis is a fixed-position practice panel that stays solid for tanks and changes only shell behavior: five seconds of ricochet, five seconds of pass-through, with a one-second amber `PASS SOON`/`BANK SOON` warning before each switch. Compare this with simple fixed shot surfaces before selecting a signature mechanic. No copied asset, external dependency, final style lock, or combat speed/cap tuning is introduced.

## D-042 — Pilot the accepted panel under server authority

**Status:** Practice interaction and multiplayer pilot owner-playtest accepted on 2026-09-29; signature choice remains open.

The owner likes the first M6 click control and practice panel. Put the same east-lane panel in multiplayer without selecting it as TankArena's final signature. The server advances the 10-second phase cycle and uses it for physical shell collisions. Clients mirror validated, sequenced phase snapshots and show the corresponding warning/rule; joining clients receive the current phase. Tank collision remains solid. Protocol 12 excludes builds without this world rule. Keep the cross-machine/group gate deferred as requested. Compare this mechanic against simpler fixed bank/pass geometry before an identity or art lock. No copied asset, external dependency, or combat tuning is introduced.

## D-043 — Compare changing and fixed shot geometry in practice

**Status:** Fixed comparison implemented, locally validated, and owner-playtest accepted on 2026-09-29; final mechanic choice remains open.

The owner reports that the server-owned changing panel works and seems neat. Keep that multiplayer pilot intact while testing whether a simpler static choice produces better play. In practice, F4 swaps the same east-lane footprint between the changing panel and a fixed cyan bank/violet pass pair, both solid for tanks. Inactive surfaces have neither collision nor radar presence. This controlled comparison does not choose a signature mechanic or alter multiplayer rules. Its original primitive visuals use no external asset, copied material, dependency, or weapon tuning.

## D-044 — Shared shot-surface visual language before a signature choice

**Status:** First style component implemented and locally validated on 2026-09-29; rejected by owner on 2026-10-01 and superseded by D-045.

The owner likes the fixed comparison but has not chosen between fixed and changing rules. Give both a consistent, original arena-equipment presentation: a dark rim, colored signal rails, and large two-sided words. Cyan bank, violet pass, and amber transition remain redundant with text. A shared `ShotPanelVisual` builds only in-engine primitive visuals inside the existing panel footprint. The physical bank/pass rule, timing, collision, and multiplayer authority do not depend on this presentation. This is the first provisional style-kit component, not a final palette, brand, or signature-mechanic lock. No external asset or dependency is introduced.

## D-045 — Replace the rejected framed style with simple opaque forms

**Status:** Owner-directed redesign; implemented, locally validated, and playtest accepted on 2026-10-01.

The owner rejected D-044's appearance and reported black lines/flashing. Remove that design rather than merely repairing its overlapping faces. Bank uses a rounded mint tile; pass uses separated lavender bands; warnings remain steady amber with text. Use opaque closed meshes and no overlapping trim. Keep the accepted physical rules and collider. PASS gaps are visual, not tank openings. Fix the independently reproduced skipped multiplayer warning by delivering the existing small phase snapshots reliably; protocol data shape remains unchanged. The owner accepted this modern, simple direction after playtesting.

## D-046 — Trial one original exterior tank silhouette

**Status:** First trial implemented and locally validated on 2026-10-01; owner found it better than the original but too cartoonish, superseded by D-047.

Use one shared, low toy-like exterior across practice, bots, targets, and multiplayer: chamfered hull, rounded side runners, shallow canopy, and compact front emitter. Keep each tank's identity color on its hull and radar marker; derive light/dark accents from it. Do not alter first-person sight, collision, muzzle, movement, firing, or network protocol for an exterior trial. Generate original opaque primitives in the engine, with no external model, texture, dependency, or competitor reference. Test from multiple angles and in an actual match before locking the silhouette or extending it to the arena.

## D-047 — Revise the tank exterior toward a grounded silhouette

**Status:** Owner found the angular direction improved but the guarded track blocks glitchy and unclear; track treatment superseded by D-048.

The owner wants modern and fun but more tank-serious than D-046's domes and rounded runners. Replace them with an angular hull and turret housing, guarded dark tracks, a gun collar and muzzle sleeve, and a small hatch. Reserve the identity color for the turret and a muted hull tint; keep neutral matte tracks and gun. Preserve the accepted clear first-person view, collision, muzzle, and all arcade rules. This is a presentation choice, not a move to armor simulation, realistic warfare, copied vehicle designs, or military branding. Validate the shared look in practice and multiplayer before extending it to arena materials.

## D-048 — Make track geometry continuous and readable

**Status:** Owner-directed track revision implemented, locally validated, and provisionally playtest accepted on 2026-10-01.

The owner says the angular tank is moving in the right direction, but its track blocks look glitchy and do not look like tracks. Replace each layered track/guard pair with a single closed belt and four visible outer road wheels. Place the wheels distinctly in front of the belt side face without coplanar trim. Preserve the approved arcade movement and existing collision; this geometry is visual only. Review multiple angles and camera movement, then obtain an in-game owner judgment before treating the exterior as accepted. No external texture, model, dependency, or competitor reference is used.

## D-049 — Add public-readiness milestones before platform expansion

**Status:** Planning decision recorded on 2026-10-01; ordering and numbering superseded by D-050. No release work is implemented or approved as complete.

The owner wants GitHub and contribution readiness, a polished standalone player experience, a limited audience test, and a security/legal review represented in the roadmap. Track these as M7–M10 and renumber the conditional community-server, creator, social, and extensibility milestones to M11–M14. Numbering does not force serial execution: start provenance/security inventory and private repository preparation early, while M6 identity work continues. Public source and downloads require the applicable licensing, provenance, and security review; limited outreach requires a usable standalone build. Keep cross-machine/group evidence open before community-server or public multiplayer-readiness claims. Do not select a license, public name, marketing spend, or public release by implication.

## D-050 — Prioritize accessible community servers before public playtests

**Status:** Owner-directed roadmap revision recorded on 2026-10-01; implementation remains planned.

The owner considers accessible servers and gameplay essential when the game becomes public, and prefers community-server work before desktop polish and possibly before repository preparation. Move Community Server Foundation from M11 to M7, immediately after M6. Shift repository/contribution readiness to M8, standalone desktop experience to M9, security/licensing review to M10, and limited audience testing to M11; creator/social/extensibility remain M12–M14. Begin M7 with a practical self-host/join path and small-population bot support, avoiding an assumed hosted matchmaking platform. Private repository and early security/provenance work may overlap. Do not expose public servers or claim multiplayer readiness until the applicable security review and real cross-machine/group validation pass. The limited outreach milestone should test an accessible match, not merely a downloadable practice build.

## D-051 — Carry a mix of fixed and changing shot surfaces through M6

**Status:** Owner selected the mix and accepted the mixed/layout candidate in playtesting on 2026-10-01. The later polish pass is pending owner review.

Keep the east timed BANK/PASS panel and add a permanent fixed BANK/PASS pair in the west lane in both practice and multiplayer. Preserve F4 as an east-lane comparison in practice. Apply restrained shared arena materials and provide three original practice layouts—Circuit, Causeway, and Switchback—using project-authored geometry. F6 reloads practice to cycle layouts; multiplayer stays on Circuit until M7 can synchronize map choice across clients. No change to combat rules, server authority, network protocol, or accepted tank silhouette is intended. Defer CTF and powerups until playtests show that they improve the mixed-surface core. Mark M6 accepted only after the owner plays the new combination and layouts; fresh-player identity evidence is still needed before wider outreach.

## D-052 — Add quiet arena surface detail and occasional stationary target fire

**Status:** Historical implementation on 2026-10-01; target tracking and ground joints were rejected by the owner and superseded by D-053.

Give ground and perimeter walls broad material-only joints and slight color variation without overlapping trim or external textures. In practice, let stationary tanks turn in place toward a visible vulnerable player and fire occasional normal shells. Keep their position fixed, require a clear sight ray, and preserve the existing weapon, collision, protection, and ricochet rules. Use 4–6-second randomized shot intervals, one live shell per target, 30-unit sight, 75°/second turning, and ±5° aim error as tunable starting values. This is not a multiplayer bot, combat-rule change, network update, or final art lock. Owner review of feel and in-motion surfaces is still required.

## D-053 — Keep practice targets completely fixed and remove center floor lines

**Status:** Owner-directed correction on 2026-10-01; implemented, locally validated, and now owner-playtest accepted. Supersedes D-052's target-turning and ground-joint choices.

The stationary target body, turret, and barrel never translate or rotate. Keep occasional 4–6-second shots, but fire only along each target's authored heading; do not sense, follow, or aim at the player. Remove the long raised lane-marking meshes from the shared course and its inherited layouts, and remove the ground material grid. Refine the ground with smooth opaque procedural variation and the perimeter with restrained panel joints, base shading, and a lighter cap. Keep geometry, collisions, multiplayer authority, and shot rules unchanged. This correction adds no external art or dependency.

## D-054 — Start M7 with bounded local dedicated-server settings

**Status:** Implemented and locally validated on 2026-10-01 after owner acceptance of D-053; hosting workflow owner accepted with “Looks good, continue.”

Use one versioned local JSON file to choose the existing explicit IPv4 bind/port, FFA clock/target/break, and filler-bot toggle. Fail invalid files before hosting; provide a check mode that opens no port. Keep accepted defaults and protocol 12, one bot only with one human, and eight-human capacity. Do not accept these files from clients or treat them as a creator ruleset format. Keep Circuit until the next M7 slice can synchronize server map choice. No hosted directory, public exposure, package, external dependency, or final release decision is implied. Cross-machine/group play and applicable M10 review remain required before community-ready claims.
## D-055 — Select a shipped multiplayer layout before admission

**Status:** Implemented on 2026-10-01 after owner acceptance of saved server settings; locally validated and now owner-playtest accepted with “Looks good, accepted. Continue.” Startup-only scope is extended by D-056.

A headless operator's version-1 settings file can choose circuit/causeway/switchback, defaulting to Circuit; graphical hosts get the same choices. Protocol 13 adds one bounded map ID to the compatibility hello. The server chooses it, ignores client map preferences, and clients load geometry before completing authentication/ready admission. Use project-authored layout scenes and multiplayer-only spawn overrides to preserve eight clear slots. Keep the chosen layout for the whole server session, including rematches. No arbitrary scene path, map download, custom creator format, live rotation, new gameplay tuning, or external asset is introduced. Public/cross-machine/group gates remain open.

## D-056 — Optional server-owned rotation after a completed round break

**Status:** Implemented and locally validated on 2026-10-01 after owner acceptance of D-055; now owner-playtest accepted with “Looks good, accepted. Continue.” Extends D-055's fixed-session scope.

Add an optional `mapRotation` array to local version-1 settings, default empty, at most eight shipped names, with its first entry matching `map`. Allow repeated names and wrap deterministically; do not change accepted round tuning or automatically rotate an empty server. Preserve connections and spawn-slot identities, announce the next layout in the break, then replace only course geometry before resetting tanks/scores and resuming the next round. Protocol 14 sends ordered server-only map changes and gates movement/input/fire by map revision so delayed prior-world traffic cannot affect the new round. Late join/reconnect must receive the current map before roster admission. Graphical hosting stays fixed-map; custom content, downloads, map voting, hot reload, new bot behavior, moderation, and public readiness remain outside this slice. All implementation and diagnostic relay use project-authored code; no external asset/dependency enters the product.

## D-057 — Headless operators use a bounded local terminal for status and kicking

**Status:** Implemented and locally validated on 2026-10-01 after owner acceptance of rotation; owner operator-workflow accepted on 2026-10-02 with “Looks good, accepted. Continue.”

Support only `help`, `status`, and `kick <connected-human-id>` on dedicated server stdin. Read bounded text off the main thread and execute queued commands on the main thread; accept an initial UTF-8 BOM for Windows redirection. Keep 128 characters per line, 16 pending commands, and four commands per frame. Status lists current round/map and human IDs/names/scores plus bot count. Kicking uses the existing leave/refill flow, rejects non-human/stale IDs, preserves other connections, and permits rejoining. Add no remote admin RPC/listener, account/password, persistent ban, reason delivery, server-rule change, external dependency, or protocol change. Graphical operator controls, broader moderation, and actual cross-machine/group evidence remain separate work. The client keeps its existing generic disconnect message under protocol 14.

## D-058 — Explicitly saved local server addresses precede hosted discovery

**Status:** Implemented and locally validated on 2026-10-02 after owner acceptance of operator controls; owner saved-address workflow accepted on 2026-10-02 with “Looks good, accepted. Continue.”

Add Save address, a saved-address dropdown, and Remove saved to the existing graphical join menu. Keep at most eight normalized IPv4/ASCII hostname-plus-port entries in bounded version-1 local JSON. Selecting an entry fills the fields without connecting; Join remains explicit. Save no player identity/password and initiate no DNS lookup, ping, discovery, or directory service while managing entries. Preserve invalid files and prior data on failed writes; use atomic replacement and keep manual joining available. The list is user-local, CLI/headless joins do not populate it, and concurrent clients use last successful explicit save. Keep protocol 14, all gameplay/server tuning, and the actual cross-machine/group gate unchanged. This slice is not the M9 full settings/onboarding milestone or a public server browser.

## D-059 — Unified player GUI and broader PR/main validation

**Status:** Owner-directed update on 2026-10-02. M8 guardrails/change-aware tests/analyzers/audits are implemented and hosted code/docs/manual paths pass; actual PR-event/AI review integration remain unexercised. M9 unified GUI implementation is recorded in D-060.

M8 follow-up includes meaningful tests and review checks on PRs/main where supported, with change-appropriate or manual heavier probes rather than full validation on every edit. Automated review supplements human judgment and must be configured/verified before claiming coverage. No new service or dependency is selected.

M9 combines solo and multiplayer into one application and normal GUI launch: Play Solo, Host a Match and Join a Match. Hosting and playing use the same instance; normal play requires no script, separate server launch or second local window. Dedicated server/test tooling remains advanced. Share lifecycle/UI/components while preserving accepted behavior and authority until deliberate changes are validated. Implement unified GUI entry before private packaged-flow validation. Other players still run clients; cross-machine/group and public-release gates remain open.

## D-060 — One player GUI with an embedded authority for host-and-play

**Status:** Implemented and locally validated on 2026-10-02; owner accepted the unified flow and latest resizing/host movement correction after D-063.

Normal launch opens Play Solo, Host a Match, Join a Match, Controls and Quit. Solo preserves accepted practice; multiplayer retains authoritative rules and protocol 14. Host starts the existing authority in a separate physics world and custom multiplayer subtree in the same Godot process, then connects the visible client through loopback. This keeps ordinary client admission/prediction and counts the host toward eight-human capacity. Leaving returns to the title and closes both transports; guests receive the existing disconnect feedback. LAN access defaults on with a checkbox to choose loopback only; no firewall changes or public-reachability claim. Keep dedicated operator/test launchers advanced. Do not merge bot behavior or retune combat as part of this UX slice. Private Windows export/runtime validation, settings/onboarding, real other-machine/group evidence and applicable M10 gates remain open. No runtime dependency, external asset or licensing decision is added.

## D-061 — Restore intended server bandwidth and manageable native startup

**Status:** Corrective M9 slice on 2026-10-02 after owner reports host jitter and resizing trouble; locally validated, owner retest pending.

Reassert zero/unlimited incoming and outgoing ENet host bandwidth after successful server creation to work around the pinned engine's incorrect receive limit. Preserve ordinary ENet congestion adaptation, server authority, protocol 14, prediction and application input/rate/resource caps; no transport bypass or engine upgrade. Start the native window at 1280×720 rather than 1920×1080, retaining fixed 1600×900 rendering, Mobile/D3D12 and resize/maximize support. The exact owner resize failure remains unreproduced; programmatic title/practice/host checks pass, and manual/editor-embedding observations remain open. Record measured correction/outage limits without claiming perfect smoothness, every-run reconnect reliability or cross-machine readiness. No new dependency, external asset/source or license decision.

## D-062 — Preserve grounded camera smoothing and distinguish editor sizing

**Status:** Focused corrective patch written on 2026-10-02; agent execution deferred at the owner's request. Initially followed by partial improvement and severe startup jitter; the subsequent D-063 correction and resizing are now owner accepted. Extended fixtures remain unrun by the agent.

Ordinary floor contact must not discard a soft camera correction. NetworkMovement now clears translation offsets only for wall or ceiling contact, keeping existing correction tuning, immediate authoritative body reconciliation and zero independent camera rotation. Extend the host fixture with grounded correction retention/decay/convergence and synthetic normal-reader input. Validate before claiming smoothness or changing host architecture. No dependency, asset, wire or toolchain change.

The small static game area was reproduced in Godot's maximized run window. Document Game Window Options → Keep Aspect Ratio rather than changing native resolution again: the editor defaults to Fixed Size and controls its own wrapper. No editor preference was changed automatically. Further local build/run/desktop automation is excluded for this session by the owner's explicit instruction; record the unvalidated state and resume checks only when execution is authorized.

## D-063 — Deliver the host's validated movement once per simulation tick

**Status:** Corrective patch owner accepted on 2026-10-02 with “That works now. Accepted. Continue with plan.” Agent build/run and extended regression execution remain deferred under the no-build session instruction.

Keep host ENet admission, player capacity, server snapshots/reconciliation and combat, but deliver its movement intent directly to the same server validator in the same process. Locally bind after Join initializes; clear binding on session reset. The server's movement priority is -9, after host movement/input (-10) and before motors (0). Preserve ready-human/map checks and all intent/sequence/rate caps; do not submit client positions or expose local wiring through RPC. Guests/dedicated clients continue using network movement. This addresses the coalesced-input acknowledgement hazard during frame catch-up without a new protocol or authoritative-view architecture. Add immediate held-input/catch-up and paused-polling regressions. Keep the existing grounded-camera correction. No new dependency, external asset/source or gameplay tuning. Owner smoothness acceptance now permits packaging preparation; no local builds or desktop automation this session.

## D-064 — Stage the complete pinned Windows export before distribution

**Status:** Implemented as source/configuration on 2026-10-02 after owner accepts D-063 and continues M9. Export/startup and clean-machine checks are unexecuted.

Use the official pinned Godot .NET Windows x64 exporter and its complete runtime output, separate PCK and explicit D3D12 support. Do not replace the accepted renderer, hand-copy development binaries, require player scripts or introduce an installer/updater. Stage into a fresh ignored version folder; include original player instructions and a relative SHA-256/source-state manifest. Add layout/self-contained runtime validation and an optional bounded exported C# menu startup probe. Private build labels follow major.minor.patch-private.number; they do not select a public release version. Preserve existing user data during complete-folder updates. Actual exported dependency versions/notices must be reviewed before distribution. No download/archive/publication automation, new dependency, license/name choice or gameplay tuning. Keep M9 open until package GUI, clean-profile/machine and later settings/onboarding gates pass; record static-only validation during the owner's no-build session.

## D-065 — Client preferences with reversible display changes

**Status:** Source preparation implemented on 2026-10-02 after owner continuation; unbuilt/unplaytested under the continuing no-build/no-desktop-automation instruction. Package validation stays open while this source slice advances.

Add title-menu settings for native fullscreen, master volume and mouse sensitivity plus a dismissible first-run guide. Persist a bounded strict version-1 local JSON file through a client autoload; keep unknown/invalid files intact, use defaults and block replacement after failed load. Atomic explicit saves retain prior settings on failure. Headless servers skip player preferences. Apply sensitivity through the shared local input reader without changing aim resources or server authority. Defaults preserve windowed startup, existing sound levels and 0.12°/pixel steering. Fullscreen changes need 15-second confirmation with rollback on timeout/Escape/revert/focus loss/teardown. F11 forces a safe decorated window and mouse release even when saving fails, overriding pending preview. Embedded-editor display controls are disabled; retain the previous embedding-sizing guidance. Key remapping, graphics-quality menus and in-match settings are later refinements. No new dependency, asset, protocol, toolchain or public license/name choice.

## D-066 — Reuse settings during play and clarify private LAN invitations

**Status:** Source preparation implemented on 2026-10-02 after owner continuation. New behavior and extended probes are unbuilt/unplaytested under the no-build/no-desktop-automation session instruction.

Expose the same settings after Escape in practice and network play. An owned modal input block suppresses local intent and mouse recapture, including local roster respawns, and releases on close/teardown/session failure. Uncaptured practice input also becomes zero intent; arena physics/momentum/bots/networking continue. Closing settings does not resume capture or fire. Preserve the existing display confirmation, client preferences and server authority. Show separate LAN address/port and an explicit address-only copy action, suppress invites for loopback/unavailable addresses, and explain Join fields/retry. Keep firewall/network configuration, discovery, protocol, default LAN hosting, tuning, license/name and dependencies unchanged. Real other-machine/group evidence and package validation remain open.

## D-067 — Let hosts choose among local invite addresses

**Status:** Source preparation implemented on 2026-10-02 after owner continuation; unbuilt/unplaytested under the continuing no-build/no-desktop-automation session restriction.

Retain default all-interface GUI hosting and the first eligible IPv4 suggestion, but offer a session-local Address to share selector after Escape when multiple addresses exist. Filter/deduplicate/bound candidates through an independently implemented pure helper; a specific bind offers only its address. Never infer adapter reachability, change the bind when selecting, or persist the choice. Show brief feedback for an explicit address-only clipboard copy. Keep loopback/no-address behavior, separate ports, authority/protocol/tuning and firewall/network configuration unchanged. Add pure rule checks to the existing PR/main gameplay-test path and conditional GUI checks without clipboard writes. No external dependency/asset or license/name decision; real adapter, other-machine and package evidence remain open.

## D-069 — Build an isolated Godot 4.7.2 SVG remediation candidate

- Date: 2026-10-04
- Status: Custom build/validation authorized by owner continuation after the reviewed patch and proposed full-engine next step; production promotion pending evidence.
- Decision: Build the exact Godot source `ed1daf0bf001b61586d9930840f2f1394092c079` with the two-file maintainer SVG backport and original caller size-query guard found during full-loader validation, using the complete installed Windows x64 Build Tools. Include the separately recorded original editor-only documentation lifecycle guard after reproducing late shutdown cache work; and the separately recorded original empty-scene bounds-query guard exposed by repeated SVG validation. These do not change gameplay or expand native clearance. Keep all downloaded build inputs and resulting editor/templates in ignored workspace directories. Preserve Godot.NET.Sdk 4.7.2, .NET SDK 10.0.401, net10.0, C# 12 and the game renderer/authority contract. Record exact archive hashes, upstream sources/licenses, build flags, compiler/SDK versions, patched source and output hashes.
- Gate: A successful compilation is not promotion or native clearance. Validate complete SVG behavior, generated managed API compatibility, editor/gameplay/network behavior and a clean export with reviewed binary inventory/notices before replacing official tools/catalogs or closing the shipped finding. Owner public license/name/contact/sharing and other environment/multiplayer gates remain separate.

## D-070 — Select the public name and sharing scope

- Date: 2026-12-03
- Status: Owner decision recorded; executed 2026-12-03 — the repository visibility was changed private -> public (https://github.com/scottcl88/TankArena) under GPL-3.0-only.
- Decision: Keep "TankArena" as the public name (previously an internal codename). Share the original source publicly under GPL-3.0-only. This does not authorize distributing the built executable, making the repository public, or opening internet servers — those remain separate held gates pending the publication/visibility approval and the applicable environment/exposure reviews.
- Related: The dependency/asset/notice license-compatibility review (2026-12-03) inventoried 22 license families and found no GPL-3.0-only incompatibility for the combined distribution as the repo structures it (separately-licensed engine/runtime alongside GPL-3.0-only source). Contributor terms were adopted the same day: DCO + inbound=outbound GPL-3.0-only (see CONTRIBUTING.md).
- Trademark: "TankArena" is a provisional/working name. It is not trademarked, the owner does not currently intend to seek trademark protection, and no counsel has confirmed clearance. Treat the public name as a working title until/unless that changes.

## D-068 — Validate restricted exports through isolated QA resource packs

- Date: 2026-10-03
- Status: Implemented; local validation passes
- Decision: Preserve pinned official templates' external path/script restrictions. Check normal graphical launch separately; use developer-only QA copies for scripted exported flow/persistence. Keep EXE/DLL/runtime bytes and original gameplay resources unchanged, verify hashes, and add only QA fixtures/class registration/packed entry-and-data identity override to the copy. Do not include probes in the normal export or distribute QA copies. Preparation uses the matching editor/PCKPacker but never builds/re-exports game source. Save bounded owned-process logs and keep original package hashes intact.
- Validation: Final private.3 normal launch from a folder with spaces, exported QA menu/solo/host/join/cleanup and disk persistence/recovery pass. Isolated data/two same-build folders are not clean Windows profile/machine or future schema-migration evidence. Owner final playtest and clean-profile gate remain; other-machine/group and notice/public-sharing review stay distinct. No product tuning, new dependency, public license/name decision or gameplay authority change.
