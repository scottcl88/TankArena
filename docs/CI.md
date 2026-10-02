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

The first GitHub-hosted run is pending. Record the actual run URL and outcome before marking this CI checkpoint verified.
