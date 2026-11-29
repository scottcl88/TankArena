# M10 — Fixed AccessKit engine integration

Validated 2026-10-04. The isolated Godot .NET 4.7.2 editor and release template now link the reviewed AccessKit C library rebuilt with Rust 1.97.1. This mitigates the identified compiler issue in this candidate. Installed tools, supplied SDK archives, private.5, the package catalog and public-sharing clearance remain unchanged. The shipped SVG finding remains open until a reviewed replacement package is produced.

## Build and linkage evidence

`packaging/Build-FixedAccessKitGodot.ps1` verifies exact component inputs and its completed build record, temporarily substitutes only the reviewed static library, and invokes the existing five-patch native build. It preserves prior executables and supplied library bytes, checks the substituted bytes after linking, and restores the supplied SDK library in `finally`, including on failure. Run one integration build at a time. The C header and engine compile flags remain unchanged. Godot/.NET project pins remain unchanged.

The first incremental attempt reused existing outputs despite the changed library. The wrapper therefore removes the target executables into a recoverable ignored backup before every build, forcing an actual relink. The native archive guard permits exactly the reviewed AccessKit member substitution; it checks its original publisher checksum and all other extracted members normally. It does not grant a general archive exception.

Both diagnostic linker maps record 1,997 AccessKit public-symbol entries, plus the other four expected static inputs. These are map entries, not distinct functions, runtime usage or complete dependency inventories. Ordinary and diagnostic `.text` sections match for each target. `packaging/engine-build/fixed-engine-review.json` retains completed build records, exact ordinary/diagnostic output hashes, map hashes/samples, input provenance and validation evidence. The supplied SDK library is restored to its original SHA-256 after both builds. Prior candidate outputs remain recoverable under ignored `accesskit-fixed/engine-before-integration` and per-build backups.

## Validation

- Pinned restore, game build and gameplay rule tests pass; build has zero warnings/errors. Native API matches the official baseline except its two explicit custom identity fields.
- The ordinary editor passes three consecutive complete SVG rendering/rejection/recovery fixtures and portable cold/eight-stale/warm documentation imports with zero matching Windows application crash events.
- Portable graphical editor and main scene each run 120 frames on Windows D3D12 / Intel Arc with accessibility forced on, without errors/warnings. Three-process authoritative combat and prediction/smoothing pass with a graphical client.
- Normal research export succeeds, exactly matches the ordinary release template executable, and runs 120 graphical frames with accessibility enabled. This uses an isolated research project; it is not the final clean-source player package.
- `tests/Test-AccessKitEngine.ps1` compiles the original PID-restricted UI Automation client and checks native discovery of a named button plus invocation reaching its Godot callback. Editor and exported release-template fixtures pass. No real screen reader, full game accessibility audit or fresh owner playtest is claimed.
- `tests/Test-FixedEngineReview.ps1` verifies current output/helper hashes, restored SDK and recorded linkage, and rejects an altered replacement checksum before mutation. Existing private.5 layout/hash/189-binary/four-notice/privacy guards pass.

The release template retains its prohibition on command-line path overrides. Its accessibility test therefore uses a separate exported fixture, passed with `-FixtureExecutable`, whose executable must match the reviewed template hash. Fixtures are excluded from player builds. The client queries only the owned Godot main window. Discovery follows the public [Microsoft UI Automation element API](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-obtainingelements); no third-party client implementation is copied.

## Remaining gate

Complete fixed-runtime supplemental source/file-level notice coverage and Mesa/ANGLE exact-component notice/advisory closure before staging a reviewed catalog and normal clean-source player package with exported-flow checks. M9 environment evidence, real multiplayer and owner license/name/contact/sharing decisions remain separate. This candidate validation does not clear every compiler/runtime finding or broadly certify accessibility. No gameplay tuning was introduced.

Private implementation checkpoint `3d6ac36a0ad756b1293988b2e9ff1621a6f25f72` is pushed with passing full [hosted CI run 37256256776](https://github.com/scottcl88/TankArena/actions/runs/37256256776). Native integration and graphical probes remain local evidence; hosted CI validates source and managed build/tests.

## M10 private-candidate closeout — 2026-10-06

The subsequent [M10 closeout](M10_CLOSEOUT.md) records ANGLE correction integration, completed retained Mesa/fixed-runtime/header/provider notices and clean-source private.6 package validation. Historical output hashes here remain preserved; use `Test-FixedEngineReview.ps1 -PreservedOutputs` for them and `Test-M10NativeReview.ps1` for the final candidate. Public distribution and broader native/content/server risks remain held.
