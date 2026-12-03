# Contributing to TankArena

TankArena is currently a private-development prototype with an internal codename. Its original project source is designated GNU GPL version 3 only (GPL-3.0-only); see [LICENSE](LICENSE). Dependency/asset license-compatibility review is complete; public contributions and distribution remain gated by the owner's publication/visibility approval.

Read [AGENTS.md](AGENTS.md), every Markdown document under `docs/`, and [PROJECT_STATUS.md](docs/PROJECT_STATUS.md) before changing gameplay or architecture. Preserve accepted arcade controls, original expression, and the pinned toolchain. Make one small, reviewable change at a time; discuss new dependencies, assets, and changes to locked decisions with the owner first.

## Contributor License and Certificate of Origin

By contributing to TankArena, you license your contribution under the same terms as the project — **GNU GPL version 3 only (GPL-3.0-only)** — and you certify the Developer Certificate of Origin below (inbound = outbound). There is no contributor license agreement (CLA) and no copyright assignment.

Every commit must carry a `Signed-off-by:` trailer certifying the DCO. Add it with `git commit -s`, or enable the GitHub "sign off" option, for example:

```
Signed-off-by: Name <email>
```

```
Developer Certificate of Origin
Version 1.1

Copyright (C) 2004, 2006 The Linux Foundation and its contributors.

Everyone is permitted to copy and distribute verbatim copies of this
license document, but changing it is not allowed.

Developer's Certificate of Origin 1.1

By making a contribution to this project, I certify that:

(a) The contribution was created in whole or in part by me and I
    have the right to submit it under the open source license
    indicated in the file; or

(b) The contribution is based upon previous work that, to the best
    of my knowledge, is covered under an appropriate open source
    license and I have the right under that license to submit that
    work with modifications, whether created in whole or in part
    by me, under the same open source license (unless I am
    permitted to submit under a different license), as indicated
    in the file; or

(c) The contribution was provided directly to me by some other
    person who certified (a), (b) or (c) and I have not modified
    it.

(d) I understand and agree that this project and the contribution
    are public and that a record of the contribution (including all
    personal information I submit with it, including my sign-off) is
    maintained indefinitely and may be redistributed consistent with
    this project or the open source license(s) involved.
```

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
