# TankArena — Research Context and Lessons

## Why this document exists

This captures the product lessons from the initial BZFlag/competitor research so future contributors and AI agents understand the reasoning behind the product direction.

It is background context, not permission to copy another game's implementation or assets. `LEGAL_ORIGINALITY.md` and `AGENTS.md` control what may be reused.

## BZFlag: what matters to this project

BZFlag is historically important to TankArena because it proved that a mechanically simple first-person tank game can support deep, long-lived community play.

The aspects worth learning from at a **design level** include:

- constrained tank movement paired with simple, direct aiming controls;
- jumping despite tanks being unrealistic candidates for jumping;
- visible projectiles and dodge timing;
- ricochet geometry that rewards prediction and map knowledge;
- radar as a meaningful second information channel;
- very fast death/respawn rhythm;
- unusual flags/powerups that change behavior rather than just stats;
- capture-the-flag and compact arena modes;
- player-run servers;
- configurable server rules;
- custom maps;
- plugins/extensibility;
- leagues and community identity.

The lesson is not "copy BZFlag." The lesson is that a few simple interacting systems can produce a high skill ceiling and a strong creator/server community.

## BZFlag is maintained, but maintenance did not preserve population

The official BZFlag repository is still maintained and contains a very long development history. This is important because it weakens a simplistic theory that the community declined only because "the developers stopped updating it."

Product implication:

> Keeping software technically alive is not enough to keep a multiplayer ecosystem socially alive.

A successor needs better onboarding, population handling, discovery, creator workflow, and modern community UX in addition to competent software maintenance.

## BZ-Next lesson

Prior research identified BZ-Next as a serious renderer/modernization experiment that aims to preserve BZFlag compatibility and gameplay while modernizing rendering/technology.

Product implication:

> TankArena should not justify itself merely as "BZFlag with a newer renderer."

Its differentiation should be an independently designed modern game/platform with creator/community features and low-friction play.

## Rezarus lesson

Rezarus is a modern arcade tank-arena competitor and is actively relevant to this idea.

It demonstrates that:

- modern visuals/engine technology can be applied to this genre;
- the general first-person arcade tank concept is not unique to TankArena;
- simply modernizing the surface-level shooter formula does not guarantee a large or durable population.

Product implication:

TankArena's long-term differentiation should emphasize:

- open source;
- community-operated servers;
- integrated creation tools;
- configurable rules;
- strong low-population bot support;
- Quick Play/discovery;
- groups/events/leagues if the community justifies them;
- easy self-hosting;
- a recognizable original identity.

Rezarus is a competitor/product reference only, never an implementation or asset source.

## WinBolo 2.0 lesson

The earlier research also identified WinBolo 2.0 as a useful modernization precedent for an older multiplayer tank game. Relevant ideas included modern networking, cross-platform play, creator/editor features, optional accounts, stats, replays, bots/programming concepts, and a supporter-style funding model while keeping the game free/open.

Product implication:

> A respectful modernization can preserve community ownership while adding modern infrastructure and usability.

This is a strategic precedent, not a template to copy.

## Why players liked BZFlag-like play

Themes from historical/community research:

### Simple rules with emergent mastery

The player can understand "drive, aim, shoot, capture" quickly, while mastery comes from timing, angles, movement, prediction, and information.

### Ricochets create memorable skill expression

Geometry turns the map itself into part of the weapon system. Skilled players can intentionally create indirect shots rather than relying only on line-of-sight aim.

### Radar changes the cognitive game

Players are not simply reacting to what the camera sees. Radar creates anticipation and lets skilled players reason about threats and positions outside the immediate view.

### Weird powerups create situations rather than grind

Powerups that alter how weapons/movement/information work create tactical shifts without requiring RPG progression or weapon-stat spreadsheets.

### Community servers make players participants

A server can represent a specific community, map rotation, physics preference, league, or social group. Players can operate the ecosystem rather than merely queue into a publisher-controlled playlist.

### Maps have personalities

Simple geometry and rules can create recognizable play styles. This supports creator identity and replayability without requiring massive AAA content production.

## Important weaknesses/risks learned from the old ecosystem

### New-player friction

Veterans can understand radar, map angles, ricochets, server conventions, and movement at a level that makes a newcomer die repeatedly without understanding why.

TankArena response:

- clear visual/audio feedback;
- bot training;
- approachable Quick Play;
- readable radar;
- sensible newcomer experiences;
- fast respawn;
- later matchmaking/discovery decisions that avoid throwing every new player directly into veteran-heavy environments.

### Population fragmentation

Community servers and custom experiences are powerful, but a small population split among many servers looks dead.

TankArena response:

- bots;
- Quick Play;
- featured rotations;
- scheduled events;
- active-match visibility;
- community servers remain available without making a giant list of empty servers the only entrance.

### Creator friction

Classic community creation often requires external editors, manual files, hosting knowledge, and separate websites/forums.

TankArena long-term response:

> Create → Test → Invite → Publish

The map editor and server configuration should eventually feel like part of the product, not a specialist side project.

### Externalized community systems

Historically, leagues, stats, forums, events, and identity often lived outside the game.

TankArena response:

Integrate the most valuable social/community functions over time, but only after core gameplay earns an audience. Do not build a social network before building a fun tank game.

## Design thesis derived from the research

TankArena should aim to become:

> A lightweight open multiplayer tank arena platform where the immediate game is easy and ridiculous, mastery comes from movement/aim/radar/geometry, and the long-term ecosystem is powered by community servers, maps, rules, events, and safe extensibility.

It should **not** become:

> A realistic tank combat game with a BZFlag nostalgia skin.

It should also **not** become:

> A prettier clone that assumes old mechanics alone will regenerate the old player population.

## Current application to the prototype

The accepted M3 work applies the low-population lesson directly: the practice opponent uses conventional rule-based behavior and the same tank/weapon/lifecycle contracts as the player. M4 now begins with a separate local connection experiment. No external competitor implementation was consulted for steering, firing, collision, respawn, or networking code.

The current bot is intentionally small. Stabilizing collision, safe respawn, understandable aim, and imperfect reactions is more important than adding pathfinding infrastructure or content breadth. This preserves the research conclusion—bots matter—without treating another game's bot behavior as an implementation template.

## Research sources to revisit deliberately

When product research is needed, useful starting points include:

- https://www.bzflag.org/
- https://forums.bzflag.org/ (may use anti-bot protection; manual review may be needed)
- https://github.com/BZFlag-Dev/bzflag
- BZFlag community/wiki/history materials
- BZ-Next project materials
- Rezarus public store/community materials
- WinBolo 2.0 public project/store materials
- historical BZFlag mailing-list/SourceForge/community discussions

Remember: product-level research does not authorize copying implementation or expressive content.

No new third-party research material, competitor code, maps, assets, UI, text, or tuning was incorporated in the current prototype handoff.
