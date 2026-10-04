# Candidate SVG backport — not an installed engine

Prepared 2026-10-04. This directory contains a narrowly adapted upstream fix for the existing MIT-licensed ThorVG dependency. It does not change the pinned Godot tools, export templates, package catalog or player build.

Provenance recorded before inclusion:

- Upstream: ThorVG Project, MIT; retained verbatim `THORVG_LICENSE.txt` from the fix commit.
- Fix: https://github.com/thorvg/thorvg/commit/8b054ced971d8a1a964594093437f27acbf5ed54 (included upstream in v1.1.1).
- Findings: GHSA-c2qc-59qf-xpr9 and GHSA-7c8w-36jw-m7hj.
- Target: Godot source `ed1daf0bf001b61586d9930840f2f1394092c079`, bundled ThorVG 1.0.3 (`d114cd9e3c32d7f77bc9b324ae5c71d7775cb7ae`).
- Adaptation: retain older loader types, factory/stack flow and loader-level increments; replace only the attribute boundary result and the two opening-handler prefixes. Preserve the upstream unsigned-char whitespace correction. No renderer/API upgrade or unrelated feature change.

Apply only to a separate exact-source checkout after review. `tests/Test-ThorvgSvgBackport.ps1 -SourcePath <checkout>` verifies the three baseline file hashes and dry-runs the patch. It copies those files to a unique ignored fixture, applies there and verifies patched hashes; the supplied checkout is never edited. The header is a test input and is not patched.

For native regression validation, run the script with `-Native`, Python available and an x64 Visual Studio developer environment initialized. It compiles extracted parser/helper code and both opening-handler prefixes with the Windows compiler and runs bounded buffer tests next to a protected memory page. This is focused source validation, not a complete ThorVG/Godot build or proof of complete SVG safety.

The full-engine regression subsequently found an independent caller issue: Godot ignored a failed `Picture::size` query, leaving local dimensions unwritten. `godot-svg-size-guard.patch` is an original check in the existing MIT Godot caller. It initializes dimensions and rejects failed, nonfinite or nonpositive size results before canvas allocation, releasing the picture on that path. It is not attributed to the ThorVG advisory fix. `svg-loader-guard.json` records exact source/patch/license hashes; the existing verbatim Godot license is retained under `packaging/notices`. Full candidate provenance and validation are recorded in [CUSTOM_ENGINE_BUILD.md](../../docs/CUSTOM_ENGINE_BUILD.md).

Promotion requires an explicit custom-engine decision, full engine/editor/export-template builds, reviewed build inputs/license notices/binary inventory, matching import and gameplay/network/package regressions. Keep the existing candidate local and the findings open until those gates pass. Do not replace official binaries or bless new package hashes from this source-only evidence.

The original editor-only `godot-editor-doc-lifecycle.patch` rejects late documentation/cache callbacks after editor teardown. `editor-doc-lifecycle.json` records exact source/patch and existing MIT license hashes. Diagnosis and bounded portable-profile regression are in [EDITOR_DOC_LIFECYCLE_REVIEW.md](../../docs/EDITOR_DOC_LIFECYCLE_REVIEW.md). This is separately authored lifecycle work, not attributed to an upstream security fix.

An additional original `thorvg-empty-bounds-guard.patch` initializes bounds and handles a failed empty-scene query before its values become SVG dimensions. `empty-bounds-guard.json` records provenance/hashes and the existing MIT license. Full-loader repetition exposed this separately from the opening-tag advisory. Keep its regression and promotion gates explicit.
