# Pinned build CI

`.github/workflows/build.yml` runs on pushes to main, pull requests, and manual dispatch. A five-minute Windows source-review job checks the tracked tree and classifies the diff against the push-before/PR-base commit (full history fetched). Only all-Markdown changes use the lighter path; unknown/code/configuration/workflow changes run the build. Manual dispatch always forces the full build. Ordinary development-branch pushes do not trigger CI.

The 15-minute Windows build job installs the exact SDK from global.json (10.0.401, no roll-forward), verifies it, audits/restores all three projects, builds the Godot.NET.Sdk 4.7.2 game in Release, runs console gameplay tests, and builds the network relay. Built-in .NET analyzers use analysis level 10.0, and build warnings fail the check. NuGet audits include transitive packages and fail on high/critical advisories or restore warnings/errors. No added analyzer package is needed. Newer runs cancel older runs for the same ref.

Documentation-only changes still run source review and its rejection fixtures; the Windows build job completes an explicit lightweight step. Both job names therefore remain available as status checks without top-level path filters. A failed source review prevents the downstream build. Branch protection has not been configured; require only verified jobs if enabling it later.

## Source review scope

`Review-Source.ps1` checks changed-line whitespace, tracked private/generated paths, bounded common credential patterns without printing matched values, JSON/project-XML validity, all tracked PowerShell syntax, and immutable commit pins for remote workflow actions. GitHub itself validates/executes the workflow; this script is not a full YAML linter, complete secret scanner, license verifier or security audit. Missing/invalid base history fails rather than silently skipping review. Whole tracked source is checked even on a Markdown-only diff.

`Test-CiReview.ps1` uses isolated ignored Git fixtures to prove docs/code classification, forced build, and rejection of malformed JSON/XML/PowerShell, credential patterns, generated output, mutable actions, and missing history. These fixtures introduce no runtime dependency or exported asset.

The PR template includes a human-review checklist for authority/correctness, tests, cleanup/tuning/player effects, provenance/private data, and remaining risks. No AI review service is installed or claimed. Engine/network/package checks remain change-appropriate local evidence until a runner for them is validated.

The workflow has read-only repository permissions, does not retain checkout credentials, uses no project secrets, and does not export/publish a game or upload artifacts. Graphical Godot import, scene startup, interactive playtesting, and separate-process networking remain local validation requirements. A passing CI build is not proof of exported-build usability, separate-machine play, internet safety, or owner playtest acceptance.

## CI dependency provenance — 2026-10-02

These are build-service dependencies, not game runtime packages or bundled game assets. Official repository tag refs and SPDX license metadata were verified through GitHub before use; workflows reference immutable commit IDs.

| Action | Official source / license | Pin |
|---|---|---|
| actions/checkout v7 | https://github.com/actions/checkout / MIT | 3d3c42e5aac5ba805825da76410c181273ba90b1 |
| actions/setup-dotnet v6 | https://github.com/actions/setup-dotnet / MIT | a98b56852c35b8e3190ac28c8c2271da59106c68 |

No action implementation was copied into TankArena. These references do not select the game's source license. Review release changes and license evidence before updating a pin. The runner image and external package availability can change; failure to obtain the pinned toolchain must fail CI rather than silently retarget the game.

## Validation state

The broader owner-requested coverage is implemented with project-authored checks and the already pinned SDK/actions. Local guardrail fixtures and the exact analyzer/audit/build/test commands pass. Hosted execution evidence is recorded in PROJECT_STATUS.md; PR triggers are configured, but a real PR event has not yet been exercised. Automated/AI-assisted semantic review remains conditional on an available integration and human judgment remains necessary.

The first hosted run passed on 2026-10-02 for commit `996a818`: https://github.com/scottcl88/TankArena/actions/runs/37042543444. The Windows pinned build job completed in 54 seconds with every SDK/restore/build/test/relay step passing. The same Release commands also passed locally with zero build warnings/errors. No C# or gameplay changes were required. This verifies the recorded runner/toolchain sample, not future external availability or the local graphical/network gates.

Hosted expanded full-path verification: [main run 37045048870](https://github.com/scottcl88/TankArena/actions/runs/37045048870) passed for 6413528 on 2026-10-02 (source review 20 seconds, Windows build/test 60 seconds). Documentation-only run [37045377956](https://github.com/scottcl88/TankArena/actions/runs/37045377956) passed on `04ad456` with source review/fixtures and the explicit lightweight build-status step. Manual run [37045486493](https://github.com/scottcl88/TankArena/actions/runs/37045486493) passed on that same documentation commit and forced the complete audit/analyzer/build/test path.
