# M10 — Static native input review increment

Reviewed 2026-10-04. This records observed composition and editor linkage, not exhaustive notice/advisory clearance. Exact archives and source revisions are in [CUSTOM_ENGINE_BUILD.md](CUSTOM_ENGINE_BUILD.md).

## Actual linkage and composition

The diagnostic editor linker map identifies public symbols contributed by all five reviewed static libraries: AccessKit, libEGL, libGLES, libNIR and libANGLE. Public-symbol entries respectively number 1998, 20, 7015, 20632 and 55913. These counts are map entries, not object counts, distinct functions, runtime usage or complete dependency inventories. The diagnostic editor's code section matches the previous editor byte-for-byte. Release-template linker-map proof now also confirms all five libraries: respectively 1998, 20, 7028, 20657 and 55948 public-symbol entries. The diagnostic template and validated ordinary template have identical `.text`: 55710208 bytes at RVA 4096, SHA-256 `38eeba400f34de712151ccb30bb177171dea800cadf3eed81fd9c76c86477f54`. Original ordinary template executables were preserved and restored, matching their completed normal build record. `packaging/engine-build/template-linkage-review.json` retains hashes, patch/input provenance and map samples.

Library member lists contain 3328 AccessKit, 2 EGL, 13 GLES, 309 NIR and 372 ANGLE members. These include compiler and Windows import machinery. Inspection identifies ANGLE's embedded xxHash and Chromium zlib code and NIR's BLAKE3/SHA1/SoftFloat helpers. ANGLE's exact zlib submodule is `c2469fdd73f192383d2d94288da0ff5b9a3869f5`; its header identifies `1.3.0.1-motley`, so plain upstream-version assumptions are insufficient. Exact source license/header research remains isolated rather than being treated as a completed distribution notice set.

AccessKit's verified library embeds source paths for accesskit 0.24.1, accesskit_consumer 0.38.0, accesskit_windows 0.34.0, foldhash 0.2.0, hashbrown 0.16.1, uuid 1.19.0, windows/windows-core 0.62.2, windows-result 0.4.1 and windows-strings 0.5.1. These versions agree with the exact C-wrapper Cargo.lock at `826d672661f9453c8b269ab3946dbcbae6300555`. They are an observed subset, not a complete Windows runtime closure: release LTO merges Rust code, compiler-builtins contribute members, and the lock also includes other-platform/build dependencies.

## Retained evidence and next gate

Ignored `.godot/engine-build/linkage-review` retains member lists, embedded path extraction, linker log/map summaries, exact upstream Cargo files and ANGLE submodule/license/header research. `Build-PatchedGodot.ps1 -LinkageReport` enables `/MAP /VERBOSE:LIB` and records that choice; ordinary builds keep the option off. Use a copied input manifest for machine-specific output records.

The Windows AccessKit subset and retained license/advisory evidence are now recorded in [ACCESSKIT_NATIVE_REVIEW.md](ACCESSKIT_NATIVE_REVIEW.md). All 22 exact archives are checksum verified. Derived attributions and [Rust runtime/compiler evidence](RUST_RUNTIME_REVIEW.md) are retained; Rust 1.97.0 compiler correctness and broader coverage remain open.

`tests/inspect_native_linkage.py` records static map contributions only after verifying diagnostic and baseline code identity; it rejects different code. Successful local template evidence and changed-code rejection checks pass.

Next: review a fixed-compiler AccessKit rebuild and finish toolchain coverage, Mesa/ANGLE per-component notices and exact-fork advisory review. None of these observations updates the package catalog or closes a finding. Installed tools and private.5 are unchanged; public sharing, owner license/name/contact decisions and environment/multiplayer gates remain open.

## Fixed AccessKit integration — 2026-10-04

The original maps/inputs above remain historical evidence. [FIXED_ENGINE_INTEGRATION.md](FIXED_ENGINE_INTEGRATION.md) records the subsequent fixed-library editor/template maps, each with 1,997 AccessKit public-symbol entries, ordinary/diagnostic code identity and passing native regressions. Supplied SDK inputs are restored. Native notice/advisory closure and package promotion remain open.

## ANGLE notice increment — 2026-10-05

[ANGLE_NATIVE_REVIEW.md](ANGLE_NATIVE_REVIEW.md) retains six exact legal texts and 31 leading attribution comments, including Chromium additions and Intel credits. Immutable wrapper/submodule/source evidence and the unchanged archive/library/member hashes verify all 18 selected zlib translation units plus xxHash. Full ANGLE derived-work/runtime closure and exact-fork advisory coverage remain open, alongside Mesa and fixed-runtime review. These candidate legal records do not expand player-package notice staging automatically.

[ANGLE_SOURCE_ADVISORY_REVIEW.md](ANGLE_SOURCE_ADVISORY_REVIEW.md) now extends this to all 369 ANGLE-named archive members, supplementary parser/AUTHORS notices (nine total), publisher patch provenance and bounded zlib audit/Chrome CNA evidence. Ordinary/diagnostic code identity is rechecked before using current editor/template maps. This closes the compiled-member attribution association gap while leaving headers/providers, exact ANGLE fixes and broader native review open.
