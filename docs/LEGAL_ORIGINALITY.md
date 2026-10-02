# TankArena — Legal, Licensing, and Originality Guardrails

## Purpose

TankArena is intentionally designed as an **independent game inspired by general gameplay ideas**, not as a BZFlag fork or unofficial sequel.

These are conservative project rules intended to reduce copyright, trademark, licensing, and provenance risk. They are not legal advice. Before a public/commercial launch or any questionable interoperability/branding decision, obtain qualified legal review if warranted.

## Verified background

As of the September 2026 review:

- BZFlag's official repository states that BZFlag is distributed under either **GNU LGPL 2.1** or **Mozilla Public License 2.0**, at the user's option.
- The U.S. Copyright Office states that the **idea for a game** and the **methods for playing it** are not protected by copyright, while sufficiently original textual, pictorial, software, audiovisual, and other expressive elements can be protected.
- U.S. copyright law generally distinguishes unprotected ideas/processes/methods of operation from protected expression.
- Trademark is a separate issue. The USPTO explains that marks need not be identical to create a likelihood of confusion; similarity in appearance, sound, meaning, or commercial impression can matter when goods/services are related.

### Primary reference links

- BZFlag repository: https://github.com/BZFlag-Dev/bzflag
- BZFlag COPYING file: https://github.com/BZFlag-Dev/bzflag/blob/2.4/COPYING
- U.S. Copyright Office — Games: https://www.copyright.gov/register/tx-games.html
- U.S. Copyright Office — Copyright FAQ: https://www.copyright.gov/help/faq/faq-protect.html
- 17 U.S.C. §102 overview: https://www.copyright.gov/title17/92chap1.html
- USPTO — Likelihood of confusion: https://www.uspto.gov/trademarks/search/likelihood-confusion

## Why we are not basing TankArena on BZFlag source

Although BZFlag's open-source licensing may legally permit substantial code reuse when its license terms are followed, TankArena currently chooses **not to use BZFlag code**.

Reasons:

- cleaner provenance;
- independent architecture;
- freedom to choose TankArena's own project licensing strategy;
- no need to inherit decades of implementation assumptions;
- clearer separation between inspiration and implementation;
- easier explanation to contributors and future users;
- reduced chance that an AI agent accidentally mixes copied implementation details into original code.

If the project owner later decides to reuse BZFlag code, that must be a deliberate, documented licensing decision rather than an incidental AI shortcut.

## Mechanics vs expression

The project may independently implement general concepts such as:

- first-person/near-turret tank control;
- independently rotating aim/turret;
- projectiles;
- projectiles bouncing from surfaces;
- jumping;
- radar;
- one-hit destruction;
- fast respawn;
- capture-the-flag;
- free-for-all;
- teams;
- teleporters;
- unusual powerups;
- user-created maps;
- configurable game/server rules;
- player-hosted/community servers;
- leagues/groups/events;
- bots;
- spectators and replays.

What the project should **not** copy merely because the mechanics are allowed:

- another game's source implementation;
- distinctive names/terminology where avoidable;
- exact numerical tuning for the purpose of cloning feel;
- exact UI/HUD layouts;
- artwork/icons/models;
- distinctive audiovisual presentation;
- map layouts;
- documentation wording;
- marketing copy/branding.

There is no useful project rule such as "change 30%" or "make seven things different." Originality should come from independently specifying and implementing our own game.

## BZFlag-specific restrictions for this project

Without explicit project-owner approval, do not:

- clone/copy source from `BZFlag-Dev/bzflag`;
- ask an AI model to translate BZFlag C/C++ into C#;
- inspect specific BZFlag functions to reproduce their behavior;
- ship BZFlag maps or transformed versions of them;
- ship BZFlag textures/sounds/models/icons/UI assets;
- use the BZFlag logo/tank icon;
- use "BZFlag" in the product name;
- market TankArena as BZFlag 2, official BZFlag successor, or endorsed by BZFlag;
- reproduce exact BZFlag documentation/tutorial text;
- use BZFlag network services/protocols for interoperability without a deliberate technical/legal review.

It is acceptable to study public, player-facing descriptions of game behavior and then design our own specification.

## Competitor restrictions

The same principle applies to Rezarus and every other game.

Do not:

- decompile or inspect private implementation;
- copy source if any becomes available without explicit approval/license review;
- copy maps/assets/UI;
- imitate its brand;
- reproduce unique feature names/presentation merely because it is a competitor.

Competitive analysis should answer product questions such as "What problem does this solve?", "What do players like?", or "Where is onboarding weak?" — not "How can we clone this screen?"

## Branding and naming

TankArena is an internal codename only.

Before final branding:

1. generate original candidate names;
2. search the web, app stores, Steam, GitHub, and relevant game communities for conflicts;
3. search USPTO trademark records and, if relevant, international marks;
4. examine sound, appearance, meaning, and commercial impression — not just exact matches;
5. check domain/social availability only after conflict screening;
6. consider attorney clearance before meaningful marketing investment.

Avoid names that suggest affiliation with BZFlag.

## Maps and compatibility/importers

A future BZW/map importer may be technically possible, but file-format understanding does not automatically grant rights to redistribute every community-created map or asset.

If an importer is pursued:

- review interoperability/legal considerations first;
- do not bundle third-party maps without permission/license evidence;
- do not automatically bundle referenced BZFlag assets;
- keep conversion code independently implemented;
- let users import content they are authorized to use;
- document unsupported/proprietary/unclear dependencies.

A safer community program later would invite classic map authors to voluntarily license/port their work.

## Asset provenance policy

Every permanent non-original asset should have a provenance record containing at least:

```text
Asset name:
Type:
Creator:
Source URL:
License:
Date acquired:
Modification notes:
Attribution required:
Commercial use allowed:
Derivative works allowed:
Evidence/archive location:
Reviewed by:
```

If any field necessary to prove usage rights is unclear, do not ship the asset until reviewed.

### Preferred asset order

1. original project-created asset;
2. commissioned asset with written rights/license terms;
3. clearly licensed permissive/CC0 asset;
4. compatible Creative Commons asset with required attribution tracked;
5. other asset only after explicit review.

"Found on Google," "on a forum," or "downloadable from a website" is not a license.

## AI-generated assets

For the first gameplay prototype, permanent AI-generated art/audio is unnecessary. Prefer original primitives and simple project-created assets.

If generative assets are adopted later:

- record tool/model and creation date;
- preserve prompts/workflow when practical;
- avoid prompts asking for a competitor's exact style/assets;
- do not use copyrighted source images as transformation inputs unless authorized;
- run brand/originality review before making generated logos/mascots permanent;
- replace questionable output instead of arguing that it is "probably fine."

## Dependencies

Before adding a dependency:

- identify its license;
- confirm compatibility with TankArena's eventual license/distribution model;
- record attribution/notice requirements;
- avoid code copied from random snippets without known licensing/provenance;
- favor official packages and documentation.

A future `THIRD_PARTY_NOTICES`/SBOM process should be established before public release.

## Project license status

The game is intended to be free and open source.

**Final license is not locked yet.** MPL 2.0 is a strong candidate because it supports open development while allowing a broader ecosystem, but do not add/change the repository license solely on an AI agent's initiative.

The project owner must explicitly choose the license.

Asset licensing may differ from source-code licensing and should be stated clearly.

## Current prototype provenance snapshot — 2026-09-25

- Gameplay and presentation code in this repository was created specifically for TankArena from the project's own written specifications.
- Scenes use original in-engine Godot primitives, simple project-authored materials, and text labels.
- No copied BZFlag, Rezarus, or other competitor source, maps, UI, documentation text, tuning data, or assets are included.
- No third-party models, textures, audio, fonts, map files, or code snippets are included.
- The only declared build dependency is the official `Godot.NET.Sdk` version pinned in `TankArena.csproj`; the project otherwise uses Godot and .NET APIs.
- The final project source license remains undecided, so the archive must not be represented as released under MPL 2.0 or another license.
- `TankArena` remains an uncleared internal codename.

This snapshot is a project record, not a legal opinion. Re-run provenance review when adding any external dependency or permanent asset.

## Monetization guardrail

Commercial activity does not change the originality requirements.

Potential future funding approaches:

- donations/sponsorship;
- optional supporter cosmetics;
- hosted-server convenience services;
- other non-pay-to-win services.

Never assume "noncommercial" or "free" distribution excuses unlicensed copying.

## Escalation rule

When an implementation or asset creates a question such as:

- "Can we copy this?"
- "Is this logo too similar?"
- "Can we bundle this classic map?"
- "Can we import this file format?"
- "Does this dependency force a license obligation?"
- "Can we use this audio/model/image?"

**Stop. Record the question. Ask the project owner.**

Do not let schedule convenience decide a licensing question.
