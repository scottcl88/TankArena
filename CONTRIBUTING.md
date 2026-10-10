# Contributing to TankArena

TankArena is currently a private-development prototype with an internal codename. The owner selected the GNU GPL family for the source on 2026-10-10; the exact version/variant and compatibility review remain open, and no license text has been added. Public contributions and distribution remain gated by the owner's M10 release review.

Read [AGENTS.md](AGENTS.md), every Markdown document under `docs/`, and [PROJECT_STATUS.md](docs/PROJECT_STATUS.md) before changing gameplay or architecture. Preserve accepted arcade controls, original expression, and the pinned toolchain. Make one small, reviewable change at a time; discuss new dependencies, assets, and changes to locked decisions with the owner first.

## Set up and validate

Follow [WINDOWS_LOCAL_SETUP.md](docs/WINDOWS_LOCAL_SETUP.md) for Godot .NET 4.7.2 and .NET SDK 10.0.401. From the project root:

```powershell
dotnet restore .\TankArena.csproj
dotnet build .\TankArena.csproj
dotnet run --project .\tests\TankArena.Gameplay.Tests\TankArena.Gameplay.Tests.csproj
```

For relevant C# changes, also import in the matching graphical Godot editor and run the main scene. Choose the separate-process tests in `tests/` that exercise the changed behavior; hosting examples are in [SERVER_HOSTING.md](docs/SERVER_HOSTING.md). Static inspection does not count as a passing executable check. Local networking tests do not establish separate-machine or internet readiness.

[CI](docs/CI.md) checks the pinned Release build, console gameplay tests, and network test relay on Windows. Check the workflow result for your exact commit; graphical/network play checks remain local.

PR/main CI also reviews tracked source/configuration and action pins, checks common credential/private-output patterns, and runs built-in analyzers plus dependency audits on the build path. All-Markdown diffs take a lighter path; manual dispatch forces the full build. Use the PR reviewer checklist and report relevant unrun engine/network/package checks. These guardrails supplement human review and provenance records.

## Describe a change

Explain the problem, resulting behavior, files affected, validation performed, new tuning, and limitations. Update `docs/PROJECT_STATUS.md` and `docs/ROADMAP.md` when behavior or validation changes. Only the owner's actual playtest establishes owner acceptance. Record external source/asset provenance before including it; disclose AI assistance as described in [AI_ASSISTANCE.md](AI_ASSISTANCE.md).

## Report a problem

Use the issue template once the private remote is available, or send the same details to the owner: version/checkpoint, Windows and toolchain versions, exact steps, expected/observed behavior, frequency, and relevant redacted logs. For multiplayer, include map, settings, human/bot count, and whether clients used one machine, LAN, or WAN. Remove player identifiers, private addresses, credentials, and personal filesystem paths before sharing logs. Send security-sensitive reports to the owner-designated contact, **Niche Cloud, LLC** at **support@nichecloud.io**. Delivery and monitoring have not been independently tested; see [SECURITY.md](SECURITY.md).

Keep generated `.godot`, `bin`, `obj`, local configuration, credentials, logs, and packaged builds out of source commits. Review the staged diff before committing. Do not change the source license or publish the repository without the owner's release decision.
