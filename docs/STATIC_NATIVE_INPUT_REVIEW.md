# M10 — Static native input review increment

Reviewed 2026-10-04. This records observed composition and editor linkage, not exhaustive notice/advisory clearance. Exact archives and source revisions are in [CUSTOM_ENGINE_BUILD.md](CUSTOM_ENGINE_BUILD.md).

## Actual linkage and composition

The diagnostic editor linker map identifies public symbols contributed by all five reviewed static libraries: AccessKit, libEGL, libGLES, libNIR and libANGLE. Public-symbol entries respectively number 1998, 20, 7015, 20632 and 55913. These counts are map entries, not object counts, distinct functions, runtime usage or complete dependency inventories. The diagnostic editor's code section matches the previous editor byte-for-byte. Template configuration uses these libraries; its own linker-map proof remains pending.

Library member lists contain 3328 AccessKit, 2 EGL, 13 GLES, 309 NIR and 372 ANGLE members. These include compiler and Windows import machinery. Inspection identifies ANGLE's embedded xxHash and Chromium zlib code and NIR's BLAKE3/SHA1/SoftFloat helpers. ANGLE's exact zlib submodule is `c2469fdd73f192383d2d94288da0ff5b9a3869f5`; its header identifies `1.3.0.1-motley`, so plain upstream-version assumptions are insufficient. Exact source license/header research remains isolated rather than being treated as a completed distribution notice set.

AccessKit's verified library embeds source paths for accesskit 0.24.1, accesskit_consumer 0.38.0, accesskit_windows 0.34.0, foldhash 0.2.0, hashbrown 0.16.1, uuid 1.19.0, windows/windows-core 0.62.2, windows-result 0.4.1 and windows-strings 0.5.1. These versions agree with the exact C-wrapper Cargo.lock at `826d672661f9453c8b269ab3946dbcbae6300555`. They are an observed subset, not a complete Windows runtime closure: release LTO merges Rust code, compiler-builtins contribute members, and the lock also includes other-platform/build dependencies.

## Retained evidence and next gate

Ignored `.godot/engine-build/linkage-review` retains member lists, embedded path extraction, linker log/map summaries, exact upstream Cargo files and ANGLE submodule/license/header research. `Build-PatchedGodot.ps1 -LinkageReport` enables `/MAP /VERBOSE:LIB` and records that choice; ordinary builds keep the option off. Use a copied input manifest for machine-specific output records.

Next: resolve the actual Windows dependency closure and per-component terms, aggregate required notices, review advisories against exact fork revisions, and verify release-template linkage. None of these observations updates the package catalog or closes a finding. Installed tools and private.5 are unchanged; public sharing, owner license/name/contact decisions and environment/multiplayer gates remain open.
