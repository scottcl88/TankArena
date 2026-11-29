# M10 — Targeted SVG backport preparation

Prepared and tested 2026-10-04. **The backport and original caller guard have a locally validated isolated editor/release-template/research export; see [CUSTOM_ENGINE_BUILD.md](CUSTOM_ENGINE_BUILD.md). Installed tools/private.5 are unchanged; the shipped finding remains open.**

## Change and provenance

[The candidate bundle](../packaging/engine-patches/README.md) adapts the ThorVG maintainer's [fix commit](https://github.com/thorvg/thorvg/commit/8b054ced971d8a1a964594093437f27acbf5ed54), included in v1.1.1, to Godot's exact `ed1daf0bf001b61586d9930840f2f1394092c079` source. It addresses the shared opening-tag boundary cause described by GHSA-c2qc-59qf-xpr9 and GHSA-7c8w-36jw-m7hj. This is a two-file source backport, not a whole-library upgrade.

The boundary finder returns the end of attribute-free content. Both opening handlers derive their tag and attribute length from that bounded result; the scans for a closing delimiter outside supplied content are removed. The upstream unsigned-char whitespace correction is retained. Older loader types, level bookkeeping and factory/stack flow are preserved. No changes to rendering APIs, gameplay, network protocol, tuning or player input paths.

The bundle records exact before/after SHA-256 hashes for both changed files and the unchanged parser header, plus the patch and verbatim upstream MIT license. Provenance is recorded before inclusion. The patch is source material from an existing technical dependency; its terms do not select a license for TankArena's own code. Bundle and tests are excluded from player exports by the existing packaging/tests exclusions. Upstream runtime notice/catalog hashes remain unchanged.

## Local validation

- `Test-ThorvgSvgBackport.ps1` verifies the three exact baseline input hashes, patch/license hashes and patch dry-run, then applies only inside a unique ignored fixture and checks all patched hashes. It rechecks the supplied source afterward. Git's line-ending behavior is explicitly set for this operation so Windows settings cannot silently invalidate evidence. Use LF source inputs matching the manifest.
- Native tests compile the exact boundary finder, its entity helper/table and both opening-handler prefixes, with minimal surrounding type stubs. They do not replace the targeted code with a test implementation. Tests use the C runtime's string/whitespace operations and actual Windows protected pages.
- **Pass:** 312 cases next to an inaccessible page, 936 handler-prefix checks and two oversized-tag rejections. Cases include empty/attribute-free content, embedded NUL bytes, all 256 byte values after `svg`, quoted attributes, whitespace, a recognized entity, and truncated attribute strings. Returned pointers and derived attribute extents must remain within supplied content. Oversized names return before downstream parsing.
- **Pass:** separately compiled baseline control confirms the old boundary finder returns null for attribute-free `svg`; unsafe baseline handlers are never executed. This proves the new invariant distinguishes the old code without crashing the player engine.
- **Pass:** mismatched/already-patched source is rejected before application; supplied baseline hashes are unchanged.
- **Pass:** existing private.5 layout, self-contained declaration, complete file hashes, privacy text, 189 external binary hashes and four notice texts. No export or installed engine/SDK/catalog change.

Native log: `.godot/svg-native-final.log`; final native fixture: `.godot/svg-backport-94a15b8e62c64fa6a7ab1d8d3b8d28cf`. Compiler: installed MSVC x64 `19.51.36257.0` (binary SHA-256 `315a654ea116864516a1674858e587e535e3bc3045ff32ed2f2739a2c1ec5640`), installed ScopeCppSDK vc15 headers, installed MSVC 14.51 onecore x64 libraries and Windows SDK 10.0.26100.0. The normal developer-shell setup lacks complete headers/library paths; these existing inputs were explicitly configured for this diagnostic. Nothing was installed. This mixed diagnostic environment is not established as the future full-engine build environment. Warning exclusions cover unused extracted surrounding declarations and the existing pointer-to-int assignment; all test buffers are bounded and small.

Earlier attempts encountered Windows line-ending conversion, incomplete compiler environment, upstream/extraction warnings, and one Application Control launch rejection. Those attempts are not passing evidence. The final standard compile/run succeeds with no policy change or security-control bypass. No hostile SVG was loaded into the installed editor or player package. These are focused prefix tests, not full SVG parsing, sanitizer/fuzz coverage, rendering correctness or a complete engine build. No relevant C# changes occurred, so restore/build/gameplay/editor checks were not rerun locally for this source-only increment; prior evidence remains historical.

## Promotion gate and next step

The subsequent [full-engine increment](CUSTOM_ENGINE_BUILD.md) supersedes the build-environment uncertainty below and adds the original size-query caller guard and native/managed/API/SVG/editor/game/network/research-export evidence. This page preserves the focused-check checkpoint; promotion/notices/package review remains open.

The prepared direction is a custom Godot .NET 4.7.2 build with this minimal backport, preserving the pinned SDK and game contract. Before replacing the official editor/templates or package catalog, record the explicit toolchain decision and establish a complete reproducible native build environment. Build editor and appropriate export templates from the exact engine source, retain patch/build provenance and licenses, review resulting binary inventory/notices, then repeat import, gameplay/network regression, clean-source export, normal graphical launch and package validation. Inspect complete parser behavior against the upstream fixes before closing the advisory disposition.

The existing private.5 package remains local with distribution review pending. Broader native coverage, M9 clean-profile and real multiplayer/environment evidence, owner source-license/name/contact/sharing decisions remain separate. This increment grants no distribution clearance.

Private source checkpoint `c7e9a878bedcf489a3ddbcd66fffa08468c2d050` has [passing hosted main validation](https://github.com/scottcl88/TankArena/actions/runs/37224219298): source checks, pinned restore/audit, game build, gameplay rule tests and relay build. Native prefix checks are the separate local evidence above; CI did not build a patched Godot engine.
