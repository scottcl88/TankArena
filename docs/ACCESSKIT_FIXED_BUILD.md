# M10 — Fixed-compiler AccessKit component build

Reviewed 2026-10-04. The unchanged AccessKit C 0.22.3 source now builds with isolated Rust 1.97.1, which fixes the compiler issue identified in [RUST_RUNTIME_REVIEW.md](RUST_RUNTIME_REVIEW.md). This is a rebuilt component checkpoint. The subsequent [engine integration checkpoint](FIXED_ENGINE_INTEGRATION.md) passes native validation with this component. Supplied/shipped inputs remain unchanged and distribution review stays open.

## Exact inputs

`packaging/engine-build/accesskit-fixed-inputs.json` pins the official Rust release manifest, compiler/Cargo/std archives, exact AccessKit source archive and executable/linker hashes. Rust commit is `8bab26f4f68e0e26f0bb7960be334d5b520ea452`. All tools, caches, source and outputs stay under ignored `.godot/engine-build/accesskit-fixed`; no global Rust installation or Godot/.NET version change.

AccessKit source revision remains `826d672661f9453c8b269ab3946dbcbae6300555`. Cargo.toml, Cargo.lock and source are unmodified. The selected Windows normal/build graph exactly matches the 22 previously reviewed package versions. Release settings remain LTO enabled, size optimization, one codegen unit, abort on panic and debug information. Cargo's `--crate-type staticlib` selects the required output without changing source or features. A preliminary combined DLL/static build produced only MSVC's informational import-library linker message; the final static-only build is warning-free.

Official compiler archives were checked before extraction. The initial locked build populated an isolated registry index using the already checksum-verified crate archives; subsequent helper builds use `--frozen`, requiring the same lock and offline inputs. A first link attempt selected the incomplete Community installation and failed for missing msvcrt.lib. The helper explicitly uses the complete Visual Studio 18 Build Tools and verifies the selected linker hash.

## Reproducible checks

With the pinned archives and populated isolated cache present, run `packaging/Build-AccessKit.ps1`. Its input verifier checks exact archive checksums, extracted source/tool bytes, consumed crate archives/source, source metadata, compiler revision and selected dependency graph before recording a completed build. It rejects extra source files, inherited Cargo overrides and Cargo-home configuration. It does not download tools or alter installed ones. An empty-output-directory build was exercised; prior artifacts were preserved separately.

`packaging/engine-build/accesskit-fixed-review.json` retains the completed build record, output hash, header identity, named-export comparison, focused static ABI evidence and remaining gates. The upstream C header is byte-identical to the supplied SDK. A preliminary DLL has the same 445 named exports; this checks names, not every ABI layout or behavior.

`tests/Test-AccessKitAbi.ps1` compiles the original `accesskit_abi_probe.cpp` against each exact static library. Both pass 1,000 node allocate/UTF-8 label copy/clear/free cycles and struct-by-value affine scale/inverse checks. Original probe warnings are errors; upstream header warnings are isolated because that header uses anonymous unions. This does not test screen readers, Windows UI Automation callbacks or full engine behavior. Seven negative integrity fixtures also pass, including rejection of changed extracted source and an extra build script.

## Attribution and remaining gate

Four leading Windows C-wrapper source attribution headers are retained in the review record, including its rustls-ffi credit and MIT/Apache/ISC alternatives. Root MIT/Apache terms remain retained; no ISC alternative is selected. The fixed compiler's MIT, Apache, COPYRIGHT and generated library notice report are byte-identical to the existing retained texts. This observation does not finish supplemental runtime/source attribution or establish a complete product license determination.

Integration into the isolated editor/release template and accessibility, SVG, shutdown, API, graphical game/network and normal research export checks now pass; see [FIXED_ENGINE_INTEGRATION.md](FIXED_ENGINE_INTEGRATION.md). Complete runtime/Mesa/ANGLE coverage before reviewed catalog and clean-source player packaging. Installed tools, private.5 and the package catalog remain unchanged; prior engine outputs are preserved for recovery and the shipped SVG finding stays open. No gameplay tuning or new owner playtest acceptance.

Full hosted CI for private checkpoint `e99c8b94ee7c9caeb66e04be795c8127f28d1395` passes [run 37254057004](https://github.com/scottcl88/TankArena/actions/runs/37254057004). Local new-library object comparison matches 276 compiler-builtins objects from verified Rust 1.97.1, with ten std import records and zero std code-object matches; the full ignored comparison is retained for integration review. Existing private.5 package guards pass. Native integration subsequently passes; notice/promotion review remains pending.
