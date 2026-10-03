# TankArena — AI Agent Instructions

> Internal codename: **TankArena**. The final public game name has not been selected.

This file is the primary instruction set for AI coding agents working on TankArena. Read this file and the documents under `/docs` before making architectural or gameplay changes.

## 1. Project mission

TankArena is an independently implemented, free and open-source, multiplayer arcade tank arena game: easy-to-understand tank combat, high skill ceiling, jumping, ricocheting projectiles, radar awareness, fast respawns, strange powerups, community servers, custom maps, configurable rules, leagues/groups, and extensibility.

TankArena must develop its own identity, implementation, assets, UI, terminology, tuning, maps, networking, tools, and brand. General design-history inspiration is credited in `docs/RESEARCH_CONTEXT.md`.

Documentation, comments, notes, metadata and promotional text should lead with TankArena's own goals. Limit named references to other games to necessary inspiration credit or a specific provenance/legal record. Avoid repeated comparisons, successor/clone framing, keyword targeting or disparaging commentary. This wording policy preserves every no-copy rule below, including for BZFlag, Rezarus and other competitors.

The intended experience is playful, quick, colorful, and skill-based. It is **not** a military simulator and must not drift toward realistic warfare, armor simulation, tech trees, ammunition simulation, historical factions, gritty combat, or complex vehicle progression.

## 2. Hard legal/originality rules

These are engineering constraints, not optional style preferences.

### Never do the following without explicit human approval

- Copy or translate another game's source code into this project.
- Open another game's source files in order to reproduce their implementation details.
- Copy competitor maps, map layouts, meshes, textures, sounds, music, icons, logos, UI, documentation text, names, or other expressive assets.
- Recreate a distinctive asset or interface merely by tracing or closely matching a reference screenshot.
- Use another game's name, logo, tank icon, or branding in a way that suggests affiliation, endorsement, continuation, or official compatibility.
- Use a public third-party asset unless its license/provenance is documented and compatible with this project.
- Treat an asset as safe merely because it is publicly downloadable.
- Let an AI image/audio/model generator imitate a named living artist or a competitor's distinctive visual assets or protected artwork.
- Add a third-party dependency, source file, model, audio file, texture, font, or other asset when its license is unclear.

### Allowed and encouraged

- Independently implement common gameplay concepts from TankArena's own specifications.
- Use general game-development mathematics and algorithms such as vector reflection, interpolation, prediction/reconciliation, finite-state machines, navigation, collision detection, and authoritative server patterns.
- Implement general mechanics such as driving a tank, turret aiming, jumping, projectiles, ricochets, radar, capture-the-flag, powerups, teleporters, teams, scoreboards, respawns, community servers, custom maps, rulesets, and mods.
- Consult official Godot, .NET, C#, networking, graphics, math, and other technical documentation.
- Research how players describe the strengths/weaknesses of games at a product level, while creating TankArena's implementation independently.

### When uncertain

Stop and flag the issue for the human project owner. Do **not** make a legal assumption just to keep moving.

Record questionable or approved external material in an asset/dependency provenance record before it enters the product.

This policy is a conservative engineering practice, not legal advice and not a claim of a formal legal "clean-room" process.

## 3. Product pillars

Every substantial feature should support at least one of these pillars and should not materially damage the others.

1. **Arcade first** — a new player should grasp basic play in roughly 30 seconds.
2. **Skill matters** — movement, aim, radar awareness, prediction, jump timing, ricochets, positioning, and map knowledge create mastery.
3. **Death is cheap** — explosions are frequent; respawning is fast; failure should invite another attempt rather than punishment.
4. **Tanks are fun, not realistic** — nimble tanks can jump and perform intentionally unrealistic arena actions.
5. **Powerups change tactics, not spreadsheets** — prefer behavior-changing abilities over small percentage stat bonuses.
6. **Map geometry is gameplay** — walls, lanes, ramps, platforms, teleporters, and ricochet opportunities shape combat.
7. **Community ownership** — players can eventually host servers, create maps/rules, form groups, organize leagues/events, and extend the game.
8. **Easy entry, deep control** — Quick Play should be simple while advanced server browsers/configuration remain available.
9. **No pay-to-win** — monetization, if any, must never sell gameplay advantage.
10. **Accessible hardware target** — favor stylized visuals and performance over photorealistic rendering.
11. **A multiplayer game must work when population is small** — bots and good discovery are core product requirements, not afterthoughts.

## 4. Anti-goals

Do not evolve the game toward:

- World of Tanks / War Thunder-style simulation or progression.
- realistic armor penetration, ammunition types, crew simulation, or military doctrine.
- huge vehicle rosters as the primary content loop.
- loot boxes, paid power, battle-pass pressure, or grind-to-compete progression.
- long death downtime.
- visual realism that requires a large art team.
- a server browser as the only way a newcomer can find a match.
- dozens of game modes before the core combat is proven fun.
- microservice or cloud architecture before a real need exists.
- complex accounts, social systems, monetization, or backend infrastructure during the first gameplay prototype.

## 5. Current technology direction

The current prototype baseline is explicitly pinned:

- Engine: **Godot .NET 4.7.2**.
- Godot SDK: **Godot.NET.Sdk 4.7.2**.
- Development SDK: **.NET SDK 10.0.401**, pinned by `global.json`.
- Target framework: **`net10.0`**.
- Language: **C# 12.0**.
- Client: Godot.
- Dedicated server: Godot headless when multiplayer work begins.
- Networking direction: server-authoritative simulation with client-side prediction/reconciliation where appropriate.
- Repository: one repository initially.
- CI: GitHub Actions when useful.
- 3D asset authoring: Blender or simple in-engine primitives.
- Initial art: original primitives/materials and clearly licensed assets only.
- AI coding model: selected by the project owner in the current client; repository instructions and validation requirements are model-independent.

Do not silently change the pinned toolchain. If the installed environment differs, report the mismatch before editing project version files. See `docs/WINDOWS_LOCAL_SETUP.md` for the expected local setup.

Do not introduce a web backend, database, Redis, Kubernetes, matchmaking service, or hosted platform until the roadmap reaches a phase that needs it.

## 6. Development discipline for AI agents

### Before implementation

1. Read `AGENTS.md`.
2. Read **every Markdown file under `/docs`**, including `PROJECT_STATUS.md`.
3. Inspect the existing repository and tests.
4. State any material assumption that is not resolved by the docs.
5. Prefer a small, testable change over broad speculative architecture.

### During implementation

- Keep gameplay constants explicit and easy to tune.
- Separate simulation/game rules from presentation where practical.
- Avoid hardcoding future creator content into monolithic scene logic.
- Write readable C# rather than clever abstractions.
- Add tests for deterministic rules/math when they provide value.
- Do not add dependencies unless the standard library/Godot cannot reasonably solve the need.
- Preserve Windows development usability.
- Treat warnings, errors, and broken builds as work to fix rather than ignore.
- Do not silently change a locked product decision.

### After implementation

Report:

- what changed;
- files changed;
- tests/builds run and their outcomes;
- tuning values introduced;
- known limitations;
- any legal/provenance concern;
- the smallest sensible next step.

Keep `docs/PROJECT_STATUS.md` and the milestone status in `docs/ROADMAP.md` current whenever a step materially changes behavior, validation state, tuning, or known limitations. Do not mark an implementation as playtest-accepted until the project owner has actually played it.

### Required local validation

On the pinned Windows development environment, run these from the repository root after relevant C# changes:

```powershell
dotnet restore .\TankArena.csproj
dotnet build .\TankArena.csproj
dotnet run --project .\tests\TankArena.Gameplay.Tests\TankArena.Gameplay.Tests.csproj
```

Then open `project.godot` in the matching Godot .NET editor, confirm scripts import without errors, and run the main scene. If a command cannot be run, state that plainly; a static inspection is not a passing build.

## 7. Prototype scope discipline

The first objective is **not** to build an online platform. It is to answer one question:

> Is driving, jumping, aiming, ricocheting a shot, destroying another tank, and immediately trying again genuinely fun?

Until that answer is convincingly yes, avoid accounts, Steam integration, clans, monetization, hosted servers, elaborate cosmetics, achievements, progression, a full map editor, plugin scripting, mobile/console ports, and production cloud infrastructure.

## 8. Current high-level gameplay direction

- W/S: forward/reverse.
- A/D: optional supplemental chassis turning.
- Mouse yaw: steer the entire tank.
- Turret, barrel, and view remain fixed to the chassis centerline; there is no independent pitch control.
- Left mouse: fire.
- Space: jump.
- No strafing for normal tank movement.
- Chassis, turret, barrel, and view share one fixed-forward centerline.
- Standard hit model starts at one projectile hit = destruction.
- Respawn should be fast (initial target around 2 seconds; tune through playtesting).
- Normal shells travel visibly and have finite lifetime.
- Projectiles can ricochet from appropriate geometry.
- Tanks retain meaningful horizontal momentum in the air.
- Radar is a major combat instrument, not decorative minimap chrome.
- First-person/tank-height view is the primary balance target initially.
- A third-person camera may be tested later and could become a server/ruleset option.

These values are independently selected design starting points and remain subject to playtesting.

## 9. Decision hierarchy

When instructions conflict, follow this order:

1. Safety, law, licensing, provenance, and explicit project-owner decisions.
2. `AGENTS.md` hard constraints.
3. Documented architecture/game-design decisions.
4. Current issue/task requirements.
5. Agent preference.

If a requested change conflicts with levels 1–3, surface the conflict before implementing it.

## 10. Documents to read

- `docs/PRODUCT_VISION.md`
- `docs/GAME_DESIGN.md`
- `docs/ARCHITECTURE.md`
- `docs/LEGAL_ORIGINALITY.md`
- `docs/ROADMAP.md`
- `docs/DECISIONS.md`
- `docs/RESEARCH_CONTEXT.md`
- `docs/PROJECT_STATUS.md`
- `docs/WINDOWS_LOCAL_SETUP.md`
