# TankArena — Legal, Licensing, and Originality Guardrails

## Purpose

TankArena is an **independent game with original implementation and expressive content**. General gameplay ideas may inform its own specifications.

These are conservative project rules intended to reduce copyright, trademark, licensing, and provenance risk. They are not legal advice. Before a public/commercial launch or any questionable interoperability/branding decision, obtain qualified legal review if warranted.

## Verified background

As of the September 2026 review:

- The U.S. Copyright Office states that the **idea for a game** and the **methods for playing it** are not protected by copyright, while sufficiently original textual, pictorial, software, audiovisual, and other expressive elements can be protected.
- U.S. copyright law generally distinguishes unprotected ideas/processes/methods of operation from protected expression.
- Trademark is a separate issue. The USPTO explains that marks need not be identical to create a likelihood of confusion; similarity in appearance, sound, meaning, or commercial impression can matter when goods/services are related.

### Primary reference links

- U.S. Copyright Office — Games: https://www.copyright.gov/register/tx-games.html
- U.S. Copyright Office — Copyright FAQ: https://www.copyright.gov/help/faq/faq-protect.html
- 17 U.S.C. §102 overview: https://www.copyright.gov/title17/92chap1.html
- USPTO — Likelihood of confusion: https://www.uspto.gov/trademarks/search/likelihood-confusion

## Independent implementation policy

TankArena does not use competitor source code. Another project's open-source status does not override TankArena's provenance policy or authorize reuse without explicit review.

Reasons:

- cleaner provenance;
- independent architecture;
- freedom to choose TankArena's own project licensing strategy;
- no need to inherit decades of implementation assumptions;
- clearer separation between inspiration and implementation;
- easier explanation to contributors and future users;
- reduced chance that an AI agent accidentally mixes copied implementation details into original code.

Any later decision to reuse another game's code must be a deliberate, documented owner licensing decision.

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

## Restrictions for other games

These restrictions explicitly include BZFlag, Rezarus and every other competitor. Inspiration credit does not authorize source, asset or brand reuse.

Without explicit project-owner approval, do not:

- clone/copy another game's source;
- ask an AI model to translate another game's implementation;
- inspect specific competitor functions to reproduce their behavior;
- ship competitor maps or transformed versions of them;
- ship competitor textures/sounds/models/icons/UI assets;
- use another game's logo/tank icon;
- use another game's name in the product name;
- market TankArena as another game's sequel, official successor or endorsed product;
- reproduce another game's documentation/tutorial text;
- use another game's network services/protocols for interoperability without a deliberate technical/legal review.

It is acceptable to study public, player-facing descriptions of game behavior and then design our own specification.

## Competitor restrictions

The same principle applies to every product reference.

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

Avoid names that suggest affiliation with another game.

## Maps and compatibility/importers

A future third-party map importer may be technically possible, but file-format understanding does not automatically grant rights to redistribute every community-created map or asset.

If an importer is pursued:

- review interoperability/legal considerations first;
- do not bundle third-party maps without permission/license evidence;
- do not automatically bundle referenced external assets;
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

The Windows notice inventory/staging process is documented in [DEPENDENCY_NOTICES.md](DEPENDENCY_NOTICES.md). Re-review it when binaries change; compatibility of the selected project license with dependencies/notices and remaining release review stay open.

## Project license status

The game is intended to be free and open source. On 2026-10-10, the owner selected the GNU General Public License version 3 only (GPL-3.0-only) for TankArena's original project source. The root [`LICENSE`](../LICENSE) contains the unmodified license text.

No “or later” permission is granted. Compatibility with retained dependencies/notices/assets and contributor terms remains to be reviewed before external distribution. Third-party components retain their own licenses; this decision does not relicense them.

Do not represent the project as cleared for public distribution based on the license decision alone.

Asset licensing may differ from source-code licensing and should be stated clearly.

## Current prototype provenance snapshot — 2026-09-25

- Gameplay and presentation code in this repository was created specifically for TankArena from the project's own written specifications.
- Scenes use original in-engine Godot primitives, simple project-authored materials, and text labels.
- No copied competitor source, maps, UI, documentation text, tuning data, or assets are included.
- No third-party models, textures, audio, fonts, map files, or code snippets are included.
- The only declared build dependency is the official `Godot.NET.Sdk` version pinned in `TankArena.csproj`; the project otherwise uses Godot and .NET APIs.
- This 2026-09-25 snapshot predates the owner's GPL-3.0-only decision recorded on 2026-10-10.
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

## Windows packaging preparation — 2026-10-02

The Windows preset, staging/check scripts and player instructions are project-authored. No external asset or dependency is added and no exported binary is checked in. The pinned exporter will bundle existing Godot/.NET and selected D3D12 support. Inventory actual exported versions and upstream license/notice requirements, including Godot built-in third parties, .NET runtime, Agility SDK and PIX, before distributing any package. No package export/distribution or license/name decision occurred in this slice. See WINDOWS_PACKAGING.md.

## Actual local Windows inventory — 2026-10-03

The owner authorized local validation/export. Official Godot 4.7.2 .NET templates were downloaded from godotengine/godot-builds' 4.7.2-stable release and release SHA-256 verified: 92f8681e349ef1f90891b792da95e3b2b0bd1ed610b78018c58feb2d87e15a9d. Matching Windows x64 templates, version metadata and ICU data were installed without overwriting existing files. Engine/GodotSharp version 4.7.2 (ed1daf0bf); actual bundled Microsoft.NETCore.App runtime 10.0.12, commit 95017c711e6afc1085133d440e42b4bd78155701. SDK remains 10.0.401.

Final private.3 stays local/ignored. Its manifest inventories actual files; optional Agility/PIX DLLs and standalone upstream license/third-party-notice texts are absent. Actual Godot/built-in/.NET/native-runtime notice review remains open before copying to testers or distribution. No legal clearance or public source-license/name selection is inferred.

QA tools are project-authored and consult official pinned Godot APIs, resource-pack format and command-line/export behavior. No competitor material, third-party source file or new dependency/asset is added. QA copies are explicitly marked and never player-distribution builds. Full details/source links are in WINDOWS_PACKAGING.md.

## M10 notice and wording checkpoint — 2026-10-03

Private.4 includes verified engine/runtime notices and rejects unreviewed binary changes. Exact signed-package and engine notice evidence is recorded in DEPENDENCY_NOTICES.md. These upstream notices do not choose TankArena's license or clear sharing. Documentation, comments, notes and metadata should lead with TankArena; named references belong only in necessary inspiration credit or specific provenance/legal records. All no-copy constraints remain in force.

## M10 private-candidate closeout — 2026-10-06

The owner explicitly defers public name and source/content license decisions. The corrected private.6 candidate retains licensed technical dependency corrections, exact legal texts and source associations; TankArena assets/maps/UI/tuning remain independently authored. [M10_CLOSEOUT.md](M10_CLOSEOUT.md) records the completed private engineering scope and public-distribution holds. No competitor material, permanent generative asset or gameplay tuning is introduced.
