# M10 — Isolated custom engine build

Started 2026-10-04 after owner continuation of the reviewed SVG patch/full-engine next step. D-069 records the custom Godot .NET 4.7.2 candidate direction. Installed tools, project version files and player binary catalogs are not replaced by this build.

## Exact inputs and workspace boundaries

- Godot MIT source: full detached checkout `ed1daf0bf001b61586d9930840f2f1394092c079` under `.godot/gsrc`, from the official repository. Only the two SVG backport files and the original SVG caller guard differ; [SVG_BACKPORT_REVIEW.md](SVG_BACKPORT_REVIEW.md) records upstream MIT provenance and before/after hashes.
- SCons 4.10.1: the pinned engine's own build recipe selects this version. PyPI wheel SHA-256 `bd9d1c52f908d874eba92a8c0c0a8dcf2ed9f3b88ab956d0fce1da479c4e7126` matches PyPI metadata. Main tool license MIT; retained wheel also contains its DocBook tooling notices. Installed only under `.godot/engine-build/pythonpackages`, without changing global Python packages. Python 3.14.7 is already installed.
- Complete Visual Studio 2026 Build Tools: `C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools`, MSVC 14.51.36231/compiler 19.51.36257.0; Windows SDK 10.0.26100.0. No compiler installation or system configuration change. This is distinct from the incomplete Community instance used for earlier focused diagnostics.
- .NET SDK remains 10.0.401, project SDK remains Godot.NET.Sdk 4.7.2, target/language remain net10.0/C# 12. Native build identification is `tankarena-svg2`; it must not be described as an unchanged official binary.

The following are the exact archives selected by the pinned engine's own dependency recipes. Each matches the maintainer release API's SHA-256 digest. They are retained/extracted only under ignored `.godot/engine-build` directories, with archive metadata and available license/source records in `review`.

| Build input | Revision / archive SHA-256 | Source / terms record |
|---|---|---|
| Mesa NIR, Windows x64 MSVC | 25.3.1-3; `f7796c97657fab348774906dc938bb46fbfd1e45434244141fc8886e5e4b5530` | Godot NIR wrapper MIT; Mesa submodule `5005a50879b11b953ade113fccd13a208f706ba0`. [Mesa license guidance](https://docs.mesa3d.org/license.html) specifies per-file terms. Archive preserves source headers, including MIT/Apache identifiers and license comments; notice aggregation remains required before promotion. |
| ANGLE, Windows x64 MSVC | chromium/7219; `ccca7ac3d989858f853ad1a84d1a791f10ae5ced0b3b88cadc27204ffe34147b` | Godot wrapper MIT; ANGLE submodule `d8c00a9d42834118e90c3a8a7fb562bcf86a7145`, [BSD-3-Clause license](https://chromium.googlesource.com/angle/angle/+/d8c00a9d42834118e90c3a8a7fb562bcf86a7145/LICENSE). The binary-only archive has no notice text; preserve source/embedded-third-party notice coverage before promotion. |
| AccessKit C | 0.22.3; `41b30b1382d03b225b6f7e8721269a32557a68065804f3797bdffc34a3273498` | Archive retains MIT, Apache-2.0 and Chromium BSD texts. Godot metadata identifies C source `826d672661f9453c8b269ab3946dbcbae6300555`; static Rust/third-party composition needs its own notice/advisory coverage. |

These records identify build inputs, not exhaustive license/advisory clearance. No game content, competitor material or chosen TankArena public license is introduced. Existing package guards continue to reject changed native files; the current catalog is never automatically refreshed from these inputs.

## Repeatable invocation

`packaging/Build-PatchedGodot.ps1` takes an isolated exact-source checkout and a local input manifest. It checks archive/library hashes, every retained extracted archive member and patch/license hashes, rejects other tracked/untracked source changes or custom defaults, applies the backport only if baseline inputs match, initializes the complete installed compiler, and records exact flags/compiler/script/input/output hashes. Failed outputs remain for diagnosis. `-ConfigureOnly` is a dry-run and never counts as compilation.

Targets are `editor`, `template_debug` and `template_release`. Current flags retain .NET, Direct3D 12, Vulkan/default modules, ANGLE, AccessKit, WinRT and the default advanced text server. PIX is disabled; no optional Agility runtime is selected, matching the current package's reliance on Windows D3D12 without accompanying Agility/PIX DLLs. No game renderer setting changes. Flags specify x64, six compiler jobs, no debug symbols or link-time optimization, and engine warnings as errors (upstream separately suppresses third-party warnings).

SCons 4.10.1 discovers the incomplete Community instance first and fails its compiler-file check without trying Build Tools. The original project-authored `packaging/engine-build/site_init.py` selects the verified Build Tools root in its process-local discovery cache, using SCons's site hook. It explicitly requires the reviewed SCons version and actual compiler/header presence. No SCons installation or Godot source file is edited by this selection workaround. The hook hash is part of the build record.

The first editor build lacked `msgfmt` and used Godot's PO fallback, reporting four build-tool warnings. The final build regenerates the four translation groups using the official [CPython 3.14.7 catalog compiler](https://github.com/python/cpython/blob/v3.14.7/Tools/i18n/msgfmt.py), SHA-256 `4465cbeac03dc656431b5b876bac00440e9b592234fb7c7cd15167553a7db54f`, with its [PSF license chain](https://github.com/python/cpython/blob/v3.14.7/LICENSE), SHA-256 `b0e25a78cffb43f4d92de8b61ccfa1f1f98ecbc22330b54b5251e7b6ba010231`. Both are isolated verified tooling inputs. The original small adapter removes `--no-hash` (the compiler already writes no hash table) and places output options before positional inputs. A local fixture verifies UTF-8, context, plural and fuzzy-entry behavior. Generated translations are retained/rebuilt; no system gettext installation is required.

`packaging/engine-build/inputs.json` records the local input layout and hashes. Preparing those ignored inputs from the exact upstream sources remains a separate step; the helper is not a downloader. Its translation launcher must contain exactly the selected Python executable and repository adapter invocation. Translation source/license, adapter and launcher hashes are recorded or checked. For example, after preparing the inputs, run `./packaging/Build-PatchedGodot.ps1 -SourcePath .godot/gsrc -InputsPath packaging/engine-build/inputs.json -Target editor`; repeat with `-Target template_release`. Output records are written beside the chosen input manifest, so use a copied manifest under `.godot/engine-build` to keep machine-specific evidence ignored.

Build logs/manifests live under `.godot/engine-build`; source and build outputs are ignored and excluded from game exports. The build helper does not install editor/templates, publish artifacts, edit NuGet sources, update the binary catalog or grant distribution clearance.

## Original caller guard discovered during full-loader validation

The first full-loader fixture assumed dimensionless XML must produce no image. ThorVG explicitly defaults such documents to 1 x 1, so strict rejection was the wrong invariant. Repetition then exposed a separate real issue: Godot ignored `Picture::size` failure and used unwritten `fw`/`fh` values, once reporting a 1 x 23543808 target before clamping. Local source inspection confirms the query can return `InsufficientCondition` without writing either value when no loader remains. No exploit or crash is claimed.

The original `godot-svg-size-guard.patch` initializes both values and releases/rejects the picture on a failed, nonfinite or nonpositive query, before canvas allocation. Its separate `svg-loader-guard.json` records baseline/patched source and patch hashes and the existing verbatim Godot MIT license. This is an additional project-authored caller check, not an upstream advisory fix or a whole-library upgrade. The full fixture allows only a documented 1 x 1 default or clean error for the dimensionless buffers, and verifies trusted rendering after every case.

An early extra fallback-text module was removed after API comparison identified its added class. Intermediate outputs and failed fixtures are retained as diagnostics. Changing the build name also left stale identity in cached objects despite a regenerated header; affected identity objects were retained and rebuilt. Final build records require the executable itself to report `4.7.2.stable.mono.tankarena-svg2.ed1daf0bf`, rather than trusting only build flags.

## Current validation and remaining work

The native editor and release template compile successfully on the complete installed Build Tools. Final compilation logs have no compiler/build-tool warnings or errors. Managed glue generation and Debug/Release GodotSharp/editor/SDK assembly builds pass using the upstream scripts and .NET 10.0.401. No generated NuGet package was substituted for the pinned project SDK. A debug export template has not been built; the current normal export requires the release template.

| Final output | SHA-256 |
|---|---|
| Editor EXE, 184912384 bytes | `0e905d7c79bbf93f4ab0d5cfb203c8061dfa1a552e17a3303e66e9dcdefc41ba` |
| Release template / exported EXE, 83369984 bytes | `8e7425ad0b5c4f35fe4f842b1ce5fab200e78b346b227124ef4b667b63cfd381` |
| Local input manifest | `d8d18abc0a425f55cc19765baf23ed6c8c73f2fe6d2674b1f5d49cc40766f171` |

Final records are `.godot/engine-build/build-editor.json` and `build-template_release.json`; final native logs are `editor-identity-build.log` / `template-identity-build.log`. Earlier compilation/translation logs are retained. Managed evidence is `generate-glue-final.log` / `managed-final-build.log`. `candidate-output-inventory.json` retains 273 managed/editor/export file hashes. Inputs, outputs and diagnostics remain ignored local evidence, not hosted artifacts.

Patch dry-run/application checks pass against exact baseline fixtures. The backport tool sets a process-local Git discovery ceiling so a nested fixture cannot silently skip patches through its parent repository. Protected-page tests also pass again with the complete compiler: 312 cases, 936 handler checks and two oversized-tag rejections; `prefix-final.log` retains the baseline control and result. The full-loader runner refuses the official executable before launch and rejects unexpected errors/warnings.

Passing final checks:

- Full SVG loader: two trusted 16 x 16 documents, red rendering, six bounded invalid buffers and trusted recovery after every case. All final invalid cases return errors with empty images. Expected loader diagnostics are retained separately; passing logs are under `.godot/patched-svg-9ca2ad4b7fb54242bf702707061453f3`. The runner checks both patches, source revision, completed build, build name and executable hash before launching.
- Native API: `tests/compare_engine_api.py` compares all JSON except the two build-identity header fields. Official dump SHA-256 `183e935f0aeb845adb1a24379741afd3fc6d322ead704ae5a7385cb33d353fe3`; candidate `109459b4246707cc4d578cd5ff02f4c59102f37aa666f71754ee09fd913cdd21`. No extra/removed classes or changed existing API. Generate dumps with each console launcher's `--headless --dump-extension-api` in separate empty directories, then pass both JSON paths to the comparison tool.
- Required pinned game restore/build/gameplay tests pass, with zero build warnings/errors. Final import passes in `game-svg2-import-repeat.log`. Graphical editor and actual main scene each run 120 frames with clean logs. These are automated checks, not owner playtest acceptance.
- Final three-process graphical combat and movement-smoothing probes, graphical host stability and process cleanup pass using the existing wrappers with the candidate explicitly selected.
- An isolated tracked-source project copy builds in Debug/Release and imports cleanly. Only its ignored preset selects the candidate template. The normal research export under `.godot/engine-build/export-svg2` passes diagnostics; its EXE exactly matches the template. Graphical startup runs 90 frames on Intel Arc / Windows D3D12 without warnings/errors. This is not a clean committed-source player package or the next distributable private build.
- All 188 other catalogued external binaries retain approved hashes; only `TankArena.exe` differs. The existing catalog correctly rejects it. Candidate built-in Godot license/copyright texts exactly match retained notices, but that database is not exhaustive new-build license/advisory clearance. Existing private.5 still passes layout, complete hashes, privacy and 189-binary/four-notice guards.

One import initially emitted `EditorNode::is_cmdline_mode` / null singleton after loading the editor layout, during shutdown. Repeat import, isolated-copy import and graphical editor checks are clean. The failed `game-svg2-import.log` is retained; the diagnostic is unexplained and is not treated as fixed. Investigate before installing the editor. Rejected/intermediate attempts do not count as passing evidence.

Next: review actual custom native linkage and aggregate Mesa/ANGLE/AccessKit input terms/advisory coverage, investigate the shutdown diagnostic, then stage a reviewed catalog and normal clean-source package with exported-flow checks. Do not bless hashes merely because a build succeeds. Full parser sanitizer/fuzz coverage, broader native coverage, clean-profile/other-machine/group evidence and owner license/name/contact/sharing gates remain separate. Installed tools, project versions and private.5/catalog are unchanged; the shipped finding remains open.
