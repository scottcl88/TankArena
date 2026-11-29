# M10 — ANGLE candidate notice checkpoint

Reviewed 2026-10-05. Six upstream legal texts and 31 leading source attribution comments are retained for the isolated engine candidate. This advances notice coverage; ANGLE derived-work closure, exact-fork advisory review and distribution approval remain open.

## Exact inputs and retained material

`packaging/engine-build/angle-review.json` binds the reviewed binary archive and all three unchanged static libraries to their existing hashes. The publisher's `chromium/7219` wrapper resolves to `c7c2bb9a034bc6e31379a987fb2f461d31ec9362`. Its immutable submodule metadata identifies ANGLE `d8c00a9d42834118e90c3a8a7fb562bcf86a7145` and Chromium zlib `c2469fdd73f192383d2d94288da0ff5b9a3869f5`. The pinned wrapper source list and submodule configuration match the earlier research bytes. No upstream build script was executed.

Provenance was recorded before retaining legal material under `packaging/engine-build/angle-notices`:

- Complete wrapper MIT and ANGLE BSD-3-Clause notices.
- Complete zlib LICENSE and its exact source-header legal comment. The LICENSE says 1.2.12/2022, while zlib.h identifies `1.3.0.1-motley` and carries 2023 attribution. Both are preserved without correcting publisher text; the older license-file label is not treated as the binary version.
- xxHash's original BSD-2-Clause header comment.
- The Chromium repository BSD-3-Clause notice referenced by selected Chromium additions. Its bytes are pinned to Chromium 139.0.7219.0 revision `9b7bd962087a6e6c670bfd73f83a5033f690f199`. This identifies the notice source, not the full source revision used to build the zlib fork.

`angle-attributions.json` retains only legal comments from the 18 zlib translation units selected by the wrapper, 11 supporting zlib headers, and xxHash's source/header. This includes Chromium 2017/2018/2019, Intel 2013 and original zlib/xxHash credits. Three generated table headers were examined and recorded without adding implementation text. Supporting headers are conservative review coverage, not a complete preprocessor include graph.

The verified libANGLE archive contains corresponding named objects for all 18 selected zlib sources and xxHash. Their exact member hashes/sizes are retained. All three libraries remain at 372/2/13 archive members. This demonstrates supplied archive composition, not a source rebuild or final executable reachability. Actual engine linkage remains recorded separately in [FIXED_ENGINE_INTEGRATION.md](FIXED_ENGINE_INTEGRATION.md).

## Validation and remaining work

Run `python tests/verify_angle_review.py` for offline retained-notice, attribution and association checks. Add `--evidence .godot/engine-build/linkage-review --libraries` to verify ignored immutable source/header evidence, submodule/source selection, fork version, exact binary archive/libraries and object records. Both modes pass locally. The expanded native integrity suite passes ten tests, including rejection of an altered Chromium notice, a missing component notice and missing zlib source coverage.

Existing candidate output/helper/SDK restoration checks and private.5 package layout/hash/notice/privacy guards pass. This increment changes review metadata and validation tools only. Native and C# builds, editor import and graphical play were not rerun; the previous integration evidence remains historical. No gameplay tuning, dependency version, installed engine, package catalog or player package changes. No new owner playtest acceptance.

Finish ANGLE source/header derived-work coverage and exact Chromium zlib fork/ANGLE advisories, then Mesa and fixed Rust runtime notice closure. Empty plain-upstream zlib version queries would not clear this fork. The retained files stay excluded from player exports and are not automatically added to the current four-notice staging workflow. Complete notice/license compatibility review, a reviewed catalog and clean-source player export remain required before promotion; owner release decisions and environment/multiplayer gates remain separate.

Private checkpoint `9f0b31b04c712aafcd89668bcec59f3989111cc9` passes full [hosted CI run 37373843715](https://github.com/scottcl88/TankArena/actions/runs/37373843715): source guards, pinned SDK, restore/audit, Release game build/gameplay tests and relay build. Native evidence validation remains local. Committed bytes for all six notices and the attribution record match their manifest hashes.

The subsequent [compiled-source/advisory increment](ANGLE_SOURCE_ADVISORY_REVIEW.md) maps all 369 ANGLE-named translation units, retains three supplementary legal texts (nine total) and records five zlib audit/three Chrome CNA observations. Earlier six-notice/ten-test counts above describe this original checkpoint. Included headers/providers, exact ANGLE fixes and broader review remain pending.

## M10 private-candidate closeout — 2026-10-06

The nested sampler ordering correction now replaces exactly one archive object; bounded original translation checks and integrated candidate validation pass. Conservative legal coverage adds 1,179 headers and the exact ASTC header-provider terms. The separate private.6 catalog stages the retained notices/credits. [M10_CLOSEOUT.md](M10_CLOSEOUT.md) records bounded configuration dispositions and explicit public native/content/server holds; no blanket CVE clearance is claimed.
