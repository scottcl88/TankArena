# M10 Windows dependency and notice inventory

This is the first M10 implementation slice, dated 2026-10-03. It inventories the existing Windows x64 export and stages upstream notices. It does not select TankArena's license or clear public distribution.

Historical follow-up candidate (superseded by private.6): private.5 contained unchanged reviewed external binaries/notices plus accepted application fixes and player privacy text. Its clean source, actual output hashes, normal startup, isolated player/helper flow and guards passed; see WINDOWS_PACKAGING.md. Specific native patch/variant disposition is in NATIVE_ADVISORY_REVIEW.md; broader native review remains open.

## Reviewed components

| Component | Actual version / evidence | Notice coverage |
|---|---|---|
| Godot engine / GodotSharp | 4.7.2, official ed1daf0bf; Windows .NET export templates from the official release | MIT engine text plus complete built-in copyright/license database |
| Microsoft.NETCore.App.Runtime.win-x64 | 10.0.12; repository dotnet/dotnet, commit 95017c711e6afc1085133d440e42b4bd78155701 from package metadata | Exact package LICENSE.TXT and THIRD-PARTY-NOTICES.TXT, including native-runtime notices |
| TankArena assembly, scenes and presentation | Project-authored code, primitives, shader and synthesized PCM | Original project source is designated GPL-3.0-only; see root `LICENSE`. Dependency/notice compatibility review remains open. |
| Optional D3D12 Agility / PIX / ANGLE libraries | Absent from the reviewed export | Any later addition fails the inventory guard and requires review |

All 187 exported managed/native .NET runtime files match the installed NuGet package byte-for-byte, including msquic, hostfxr, createdump and diagnostic libraries. `dotnet nuget verify --all` passes its Microsoft author and NuGet repository signatures; package SHA-512 content hash is retained in `packaging/dependency-inventory.json`. This is provenance evidence for that package, not a vulnerability audit. The development SDK remains 10.0.401.

Godot engine/GodotSharp notices come from the matching engine's `Engine.get_license_text`, `get_copyright_info` and `get_license_info` APIs. The original developer extraction script is `packaging/capture_engine_notices.gd`. It emits the complete component copyrights, file associations, license expressions and referenced license texts. This conservative upstream database includes editor/other-platform components; it does not claim every listed component is linked or used by this game. No competitor source was consulted.

The official template archive's previously verified release SHA-256 is 92f8681e349ef1f90891b792da95e3b2b0bd1ed610b78018c58feb2d87e15a9d. The catalog pins the actual exported engine/GodotSharp hashes alongside the 187 runtime hashes. It is an external-binary inventory, not a complete machine-readable dependency graph or proof of reproducible builds.

## Sources and preservation

- [Official Godot 4.7.2 templates](https://github.com/godotengine/godot-builds/releases/tag/4.7.2-stable).
- [Godot's notice guidance](https://docs.godotengine.org/en/stable/about/complying_with_licenses.html) describes engine notice APIs and accompanying desktop license files.
- [Microsoft runtime package](https://www.nuget.org/packages/Microsoft.NETCore.App.Runtime.win-x64/10.0.12); exact notices were copied from the signed installed package without editing.

The four texts under `packaging/notices` are retained upstream license/notice material, not game content or a newly introduced runtime dependency. Their SHA-256 hashes and package origin are recorded before inclusion in a build. Godot's database text is formatted by the extractor; its copyright strings and license texts are preserved. Runtime notices remain byte-identical to the package files. Their terms apply to upstream software, not to TankArena's original source or assets.

## Staging and regression checks

`Stage-WindowsPackage.ps1` now verifies all 189 upstream executable/library hashes, rejects added/removed binaries and changed runtime versions, and copies `THIRD_PARTY_NOTICES.txt` plus four license files before recording the package manifest. The own TankArena assembly may change. Staging is offline and never downloads notice text. `packaging/*` is excluded from the PCK; player notices are accompanying files.

`Test-WindowsPackage.ps1` verifies the notice inventory and contents as well as the existing manifest. Historical private.1–3 packages need explicit `-AllowLegacyWithoutNotices` for local inventory checks. That switch does not grant distribution approval. New staging always requires notices.

Run `tests/Test-ThirdPartyNotices.ps1 -PackagePath <build-folder>` to check rejection of damaged notices, changed runtime version, changed native-library bytes and an added unreviewed DLL. It modifies only a unique ignored copy. Future dependency changes must refresh provenance and notice review before updating hashes; do not blindly bless a failing export.

## Remaining M10 work

The source-only [SVG backport bundle](../packaging/engine-patches/README.md) retains its upstream MIT notice and exact fix/target/hash provenance. It is excluded from player exports and has not replaced a runtime. A future custom-engine build requires fresh binary and notice review; existing catalog hashes are not automatically updated by preparation.

Review security/authority, malformed packets and resource bounds, dependency advisories, logs/privacy, secrets and release provenance. Verify the owner-designated disclosure contact, then complete the release checklist; review GPL-3.0-only compatibility, public name and sharing scope. Clean Windows-profile and real cross-machine/group gates remain open. Notice staging alone does not establish internet safety, license compatibility, or permission to share the build.

## Isolated native candidate follow-up

[ACCESSKIT_NATIVE_REVIEW.md](ACCESSKIT_NATIVE_REVIEW.md) records 22 checksum-verified Windows dependency archives including conservative compile-time coverage, thirteen retained notice texts, derived attributions and dated exact-version advisory checks. [STATIC_NATIVE_INPUT_REVIEW.md](STATIC_NATIVE_INPUT_REVIEW.md) records actual editor/release-template static linkage. These candidate records do not replace the reviewed player inventory or expand its four staged notices automatically. Runtime, Mesa/ANGLE and promotion gates stay open.

## Additional isolated native review material — 2026-10-04

[AccessKit review](ACCESSKIT_NATIVE_REVIEW.md) now verifies all 22 Windows dependency archives and retains derived-work attribution headers plus SDK Chromium BSD/AUTHORS notices. [Rust runtime review](RUST_RUNTIME_REVIEW.md) retains exact publisher runtime legal material and compiler-builtins/LLVM/Unicode supplements. These remain excluded from player exports and the existing four-notice package workflow. The subsequent [fixed engine integration](FIXED_ENGINE_INTEGRATION.md) mitigates the identified Rust compiler issue in the isolated candidate; supplied/shipped inputs remain unchanged. Fixed-runtime notice closure, complete notice/license compatibility review and sharing clearance remain open.

## ANGLE legal material — 2026-10-05

[ANGLE_NATIVE_REVIEW.md](ANGLE_NATIVE_REVIEW.md) records six upstream legal texts and 31 leading attribution comments for the unchanged candidate ANGLE wrapper, xxHash and Chromium zlib fork. Selected Chromium BSD additions and Intel credits are retained alongside original zlib terms. The older LICENSE version label and exact fork header are both preserved. Source/archive/object integrity and three new negative fixtures pass. Full ANGLE source/header and exact-fork advisory coverage, Mesa/fixed-runtime closure and package promotion remain pending. Player staging still uses its reviewed four-notice inventory.

The subsequent [compiled-source/advisory review](ANGLE_SOURCE_ADVISORY_REVIEW.md) retains nine candidate notices and source legal associations for all 369 ANGLE-named archive members, including generated Bison parser terms/exception and ANGLE AUTHORS. Primary audit/CNA evidence has limited source/configuration/map dispositions and open exact-fix mapping. Header/provider and full compatibility review remain pending; no new product license, staged player notice or external binary is selected.

## M10 private-candidate closeout — 2026-10-06

The corrected private.6 package now stages the separate hash-bound 189-binary/56-notice catalog. Mesa, ANGLE/header/provider and fixed-runtime source/legal associations pass; earlier four-notice packages remain unchanged. The completed private engineering review and explicit public/native-content/server holds are in [M10_CLOSEOUT.md](M10_CLOSEOUT.md). Notice records do not select a source/content license or authorize public distribution.
