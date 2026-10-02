# TankArena — Product Vision

## Status

Working product vision for the early prototype. **TankArena** is an internal codename, not a selected public brand.

The owner accepted the latest M3 practice build as fun on 2026-09-27. M4 — Multiplayer Foundation is complete at prototype quality. M5's local FFA match and feedback are implemented; the owner finds the game fun and explicitly advanced to M6 on 2026-09-29 despite deferring cross-machine and group play until testers and machines are available. One server-owned filler bot supports a one-human match, and local eight-human integration passed; neither proves a real group session. The owner accepted M6's click fire, changing shot surface in practice and multiplayer, F4 fixed bank/pass comparison, simple rounded panel look, and revised tank-serious exterior as provisional baselines. The owner also accepted the mixed fixed/changing surface placement and three practice layouts. The owner also accepted the wall/ground refinement and completely fixed periodic-firing practice targets on 2026-10-01. The owner accepted M7 dedicated-server settings. Server-selected Circuit/Causeway/Switchback multiplayer maps are now locally validated and await map-playtest acceptance. No public brand is selected. Platform features remain intentionally deferred.

## One-sentence concept

A lightweight, skill-driven, open-source multiplayer tank arena game where jumping, radar, ricochets, fast deaths, strange powerups, community servers, creator-made maps, custom rules, and social competition create depth without military realism or grind.

## The opportunity

Classic BZFlag demonstrated that very simple tank controls can produce deep play when combined with:

- constrained vehicle movement;
- simple fixed-forward tank-and-aim control;
- jumping;
- visible projectiles;
- ricochets;
- tactical radar;
- map geometry;
- unusual powerups;
- capture-the-flag and other compact modes;
- player-run servers;
- custom maps and server rules;
- leagues and community identity.

The project should preserve those **design principles**, not BZFlag's implementation, brand, assets, source code, UI, maps, or exact tuning.

The modernization opportunity is larger than "old game with new graphics." Modern graphics alone are not enough. The differentiator should be a modern combination of:

- frictionless onboarding;
- bots that make low-population play viable;
- quick play and intelligent discovery;
- creator tools built into the experience;
- one-click or easy community hosting;
- modern authoritative networking;
- integrated social/community features when the core game earns them;
- open-source ownership and extensibility.

## Competitive context

### BZFlag

BZFlag remains maintained as software, but its player population is small compared with its historical peak. The lesson is that maintenance alone does not preserve a multiplayer community.

### BZ-Next

BZ-Next is a modernization effort focused heavily on replacing/improving rendering while maintaining BZFlag compatibility. TankArena should not compete by merely becoming another compatibility-focused renderer refresh.

### Rezarus

Rezarus is a modern, actively developed arcade tank arena competitor and an important reference point. Its existence reinforces that "modern BZFlag-like tank combat" is not, by itself, a sufficient differentiation strategy. TankArena should avoid copying Rezarus and should differentiate through community ownership, creation, discoverability, openness, and polished low-friction play.

### Large tank games

World of Tanks, War Thunder, and similar games are not the target experience. TankArena intentionally rejects realistic armor, war simulation, enormous vehicle rosters, long-term equipment grind, and militaristic complexity.

## Target emotional experience

A player should regularly experience moments like:

- "I cannot believe that shot bounced off the wall and hit me."
- "I jumped that at exactly the right time."
- "I saw the shot on radar before I saw the player."
- "One more round."
- "We should make a map that forces people through this ridiculous tunnel."
- "Let's host this ruleset for game night."

The game should invite laughter and mastery more often than frustration or seriousness.

## Identity direction to test

The prototype has a fun core, but jumping tanks, radar, and ricochets alone do not make a distinctive product promise. The next question is what players remember as *this game's* play and presentation after a session. The M6 candidate mixes a timed changing shot surface with fixed bank/pass choices, so a lane can reward both timing and deliberate angles. It must be telegraphed clearly enough that players can anticipate and exploit it. This remains a playtest candidate, not a final brand or art lock.

The early look/feel pass should make the whole match easier to parse: original tank silhouettes, recognizable arena forms, a restrained color/material system, soft readable lighting, clear shot and hit cues, a scoreboard/radar hierarchy, and a small coherent sound palette. The owner prefers fun, modern, simple, and tank-serious visuals over a cartoonish toy look; gameplay remains firmly arcade rather than military simulation. M5 established basic feedback and readability, and M6 assembled a provisional style kit. Do not derive assets or layouts by tracing a competitor reference.

## Design pillars

### 1. Arcade first

Basic controls and goals should be immediately understandable. Complexity should emerge from interaction between simple systems.

### 2. High skill ceiling

Mastery should come primarily from player decisions and execution:

- movement;
- aim;
- prediction;
- radar awareness;
- positioning;
- jump timing;
- ricochet geometry;
- map knowledge;
- understanding unusual powerups.

### 3. Fast consequence, fast recovery

A normal hit can destroy a tank, but the player returns quickly. Death is information, not a lengthy punishment.

### 4. Deliberately unrealistic tanks

The tank is an arena avatar. It may jump, accelerate quickly, survive absurd maneuvers, use strange weapons, and fight in fantastical spaces.

### 5. Behavioral powerups

Powerups should create new decisions. "Your shot can home" is more interesting than "+7% damage."

### 6. Geometry matters

Maps are not scenery behind gunplay. Walls, gaps, ramps, elevated areas, corridors, open spaces, and teleporters create tactics.

### 7. Community is part of the game

Long-term vision includes:

- self-hosted/community servers;
- server discovery;
- custom rulesets;
- user-created maps;
- groups/clans;
- leagues/tournaments;
- replays/spectating;
- events;
- moderation;
- eventually safe modding/extensibility.

### 8. Small populations must still have fun

A multiplayer indie game cannot assume thousands of concurrent players. Bots, Quick Play, featured rotations, scheduled events, and graceful server population are core design concerns.

### 9. Open source without pay-to-win

The base game is intended to be free and open source. Possible future revenue can support hosting/development through optional services, donations, supporter cosmetics, or convenience, but gameplay advantage must never be sold.

## Audience

Primary audience:

- players who enjoy skill-based arena games;
- former/current BZFlag players who miss its style of play;
- players who prefer community servers and creator-driven games;
- friend groups that want quick, understandable multiplayer;
- technically inclined communities that enjoy hosting/modding.

The game should also be approachable to players with no knowledge of BZFlag.

## Visual direction

Aim for a distinctive **stylized arcade / light sci-fi arena** identity rather than realism.

Prefer:

- clean silhouettes;
- strong team readability;
- simple geometric architecture;
- bold shells and effects;
- colorful powerups;
- playful explosions;
- readable environments;
- scalable performance.

Avoid:

- photorealistic military vehicles;
- national militaries/factions as the default identity;
- blood/gore;
- grim battlefield tone;
- camouflage as a core visual language;
- art direction that requires a large studio-sized content team.

## Product UX direction

Long-term top-level flow should favor:

- **Quick Play** — fastest path into a good match.
- **Play With Friends** — low-friction party/private play.
- **Server Browser** — advanced/community control.
- **Training** — bots/tutorial/practice.
- **Create** — map/rules/server creation once that phase is reached.

A server browser should remain powerful without becoming the mandatory front door.

## Success criteria for the first prototype

Before platform features, the project must prove that this loop is fun:

1. drive;
2. position;
3. aim;
4. fire;
5. react to incoming shots;
6. jump/dodge;
7. use geometry/ricochet;
8. destroy or be destroyed;
9. respawn quickly;
10. immediately want to try again.

If this loop is not fun, stop adding platform features and tune/rethink it.

## Current evidence and next product question

The owner accepted the practice game as fun and all issue-sized M4 multiplayer playtests as working. Automated local integration supports up to eight human connections, but cross-machine and group play are unproven. The next question is:

> Can a small group play a complete, clear match, want another round, and describe a TankArena identity beyond the familiar jumping-tank/radar/ricochet ingredients?

M5 answers the complete-match and readability parts. M6 tests a distinctive arena interaction and cohesive presentation before expanding modes or committing to community infrastructure. The public name remains undecided and needs its own clearance process later.
