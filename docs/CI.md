# Pinned build CI

`.github/workflows/build.yml` runs on pushes to main, pull requests, and manual dispatch. It uses a GitHub-hosted Windows 2025 runner, installs the exact SDK from global.json (10.0.401, no roll-forward), checks the selected version, restores/builds the Godot.NET.Sdk 4.7.2 game in Release with warnings treated as errors, runs the console gameplay tests, and builds the diagnostic network relay. Each job has a 15-minute timeout; newer runs cancel older runs for the same ref.

The workflow has read-only repository permissions, does not retain checkout credentials, uses no project secrets, and does not export/publish a game or upload artifacts. Graphical Godot import, scene startup, interactive playtesting, and separate-process networking remain local validation requirements. A passing CI build is not proof of exported-build usability, separate-machine play, internet safety, or owner playtest acceptance.

## CI dependency provenance — 2026-10-02

These are build-service dependencies, not game runtime packages or bundled game assets. Official repository tag refs and SPDX license metadata were verified through GitHub before use; workflows reference immutable commit IDs.

| Action | Official source / license | Pin |
|---|---|---|
| actions/checkout v7 | https://github.com/actions/checkout / MIT | 3d3c42e5aac5ba805825da76410c181273ba90b1 |
| actions/setup-dotnet v6 | https://github.com/actions/setup-dotnet / MIT | a98b56852c35b8e3190ac28c8c2271da59106c68 |

No action implementation was copied into TankArena. These references do not select the game's source license. Review release changes and license evidence before updating a pin. The runner image and external package availability can change; failure to obtain the pinned toolchain must fail CI rather than silently retarget the game.

## Validation state

The existing hosted build/test workflow is verified; broader M8 coverage is pending. The owner's 2026-10-02 update calls for meaningful tests and review checks on PRs/main, with heavier engine/network/package probes selected by affected behavior or manual dispatch. Every edit/development-branch push need not run the full suite. Documentation-only work may use lighter checks with deliberate required-status handling.

Add useful compiler/analyzer, configuration/workflow, dependency/provenance and security checks where supported, and validate jobs before requiring them. PR review covers behavior, regression evidence, risks and originality. Automated/AI-assisted review supplements human judgment only after an available integration is configured and exercised; the current workflow does not claim that coverage. No paid service or new third-party tool is selected by this plan.

The first hosted run passed on 2026-10-02 for commit `996a818`: https://github.com/scottcl88/TankArena/actions/runs/37042543444. The Windows pinned build job completed in 54 seconds with every SDK/restore/build/test/relay step passing. The same Release commands also passed locally with zero build warnings/errors. No C# or gameplay changes were required. This verifies the recorded runner/toolchain sample, not future external availability or the local graphical/network gates.
