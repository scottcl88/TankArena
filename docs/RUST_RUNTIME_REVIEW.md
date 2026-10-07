# M10 — Rust runtime and compiler evidence

Reviewed 2026-10-04 for the isolated AccessKit C 0.22.3 Windows static library. This is partial provenance and candidate notice coverage, not distribution clearance. At this initial evidence checkpoint no compiler was installed or executed, dependency replaced, or project toolchain pin changed. The subsequent isolated component rebuild is recorded in [ACCESSKIT_FIXED_BUILD.md](ACCESSKIT_FIXED_BUILD.md); subsequent [engine integration](FIXED_ENGINE_INTEGRATION.md) passes while supplied/shipped inputs remain unchanged.

The library embeds Rust source revision `2d8144b7880597b6e6d3dfd63a9a9efae3f533d3`, identified by the official release manifest as Rust 1.97.0. Official Windows MSVC x64 standard-library and compiler archives match that manifest's SHA-256 checksums. `packaging/engine-build/rust-runtime-review.json` retains immutable source, archive, notice and object evidence. Exact legal texts are retained under `packaging/engine-build/rust-notices`; the full 15 MB compiler copyright report is excluded.

## Runtime attribution

The verified standard-library archive contains 276 compiler-builtins objects with bytes identical to AccessKit library members: 241 Rust compilation-unit objects and 35 compiler-rt C objects. Ten additional std matches are import/other records, not code objects. Matching static members identifies input provenance; it does not establish every final executable function's reachability or provenance after LTO. Embedded core/alloc/std paths supplement this evidence.

Retained material includes Rust MIT/Apache texts and COPYRIGHT, the publisher's unedited COPYRIGHT-library.html, Unicode 3.0 terms, in-tree compiler-builtins/libm legal texts, and exact LLVM compiler-rt license/credits. The generated library report is conservative across platforms and dependencies; inclusion does not mean every listed component ships in the Windows binary. It omits compiler-builtins, so its supplemental notices are retained separately. Compiler-builtins 0.1.160 in this exact Rust tree declares `MIT AND Apache-2.0 WITH LLVM-exception AND (MIT OR Apache-2.0)`; the same numbered crates.io package is not exact source proof.

Exact-version GitHub reviewed-advisory queries for standard-library hashbrown 0.17.1, cfg-if 1.0.4, rustc-demangle 0.1.27 and compiler_builtins 0.1.160 returned no entries on the review date. These are limited crate database observations; the last query does not cover the distinct in-tree implementation, compiler correctness or unpublished findings.

## Open compiler gate

Rust 1.97.1 fixes a critical x64 LLVM miscompilation and disables an IR change that made the problem more likely. See the [official release announcement](https://blog.rust-lang.org/2026/07/16/Rust-1.97.1/) and [primary issue 159035](https://github.com/rust-lang/rust/issues/159035). The candidate's AccessKit library was compiled with affected Rust 1.97.0. No AccessKit trigger, exploit or game failure has been established. Empty package advisory results cannot clear this compiler finding.

Before promotion, review a rebuild of the same AccessKit source with a fixed compiler, retain exact compiler/dependency/build provenance, and validate native ABI, accessibility, editor shutdown, SVG, API, gameplay/network and normal export behavior. The installed Godot/.NET pins and private.5 remain unchanged. Mesa/ANGLE coverage, reviewed catalog/package, clean-profile and real multiplayer evidence, and owner release decisions remain separate gates.

## Validation

`python tests/verify_rust_runtime_review.py` checks retained notice integrity. Add `--evidence .godot/engine-build/linkage-review --library .godot/engine-build/deps/accesskit-root/accesskit-c-0.22.3/lib/windows/x86_64/msvc/static/accesskit.lib` to verify archives, advisory snapshots and actual runtime object matches. `tests/compare_rust_archive_objects.py` parses regular ar/COFF archives with bounds checks and rejects missing compiler-builtins matches. Both tools report evidence only; neither promotes a binary nor clears release gates.

Local retained-evidence checks and actual object comparison pass. Five owned negative fixtures in `tests/test_native_review_integrity.py` reject changed Rust notices, changed AccessKit attribution, missing notice associations, truncated archives and absent runtime matches. The unchanged private.5 package layout/hash, four notices for 189 binaries and privacy guards pass. No native/C# build or graphical play was rerun for this review-only change.

## Subsequent candidate mitigation — 2026-10-04

[FIXED_ENGINE_INTEGRATION.md](FIXED_ENGINE_INTEGRATION.md) records forced editor/template relinks with the verified Rust 1.97.1 component and passing native/graphical/export regressions. This mitigates the identified compiler issue in the isolated candidate. The original supplied library reviewed above remains unchanged and affected; fixed-runtime source/notices, other native inputs and distribution promotion remain open.

## M10 private-candidate closeout — 2026-10-06

The exact fixed-runtime archive/member and nine-notice evidence is retained in `packaging/engine-build/fixed-runtime-review.json`; `verify_fixed_runtime_review.py --evidence` passes. Complete supplied library report and supplemental exact-revision terms match retained bytes. The corrected private.6 candidate and explicit remaining release holds are documented in [M10_CLOSEOUT.md](M10_CLOSEOUT.md).
