# M10 — Editor documentation lifecycle review

Reviewed 2026-10-04. This is an original editor-only patch to the isolated MIT Godot candidate, not an installed tool replacement or a gameplay change.

## Reproduction and diagnosis

The previous editor SHA-256 `0e905d7c79bbf93f4ab0d5cfb203c8061dfa1a552e17a3303e66e9dcdefc41ba` intermittently failed while importing an isolated game copy with a deliberately stale native documentation cache. Windows Application Error 1000 recorded access violations, including attempts whose parent exit code was zero. The fault RVA was `0x1c893a0`.

A diagnostic relink with `/MAP /VERBOSE:LIB` mapped that address exactly to `EditorFileSystemDirectory::get_subdir_count`. The original and diagnostic `.text` sections were byte-identical: 103839744 bytes at RVA 4096, SHA-256 `9a71d612d1253293247e8553813286b4da518fe1d55c641bb4bdcfbfe74eae0c`. Local evidence is retained under `.godot/editor-shutdown-review` and `.godot/engine-build/linkage-review`.

Source inspection shows deferred documentation callbacks can run after editor teardown. Filesystem exit-tree handling releases its directory tree; late script-cache regeneration can then traverse that released tree. Documentation cleanup also leaves already queued callbacks that could recreate documentation or use a null documentation object. The mapped fault and this source path support the diagnosis; no complete crash stack or general thread-race clearance is claimed.

## Patch and provenance

`packaging/engine-patches/godot-editor-doc-lifecycle.patch` adds lifetime checks before deferred script-cache work, prevents documentation regeneration after cleanup begins, and skips extension documentation work when its document is gone. It does not suppress errors or change runtime gameplay. Its separate `editor-doc-lifecycle.json` records exact baseline/patched source, patch and retained Godot MIT license hashes. The editor guard adds `editor/doc/editor_help.cpp` to the build helper's permitted source changes. Existing SVG changes and the subsequent empty-bounds guard remain separately recorded.

The rebuilt editor is 184912384 bytes, SHA-256 `5bd2c4193b06b7e3071cd963596ff91cde13449b1f3d7b8a9ace76f89e24fa42`, reporting `4.7.2.stable.mono.tankarena-svg2.ed1daf0bf`. Build warnings/errors are absent in `editor-lifecycle-build.log`; `build-editor.json` records the added patch. This intermediate editor exposed the independent empty-scene bounds issue during SVG repetition. Both native targets were subsequently rebuilt with the separately recorded original bounds guard; current hashes and build records are in CUSTOM_ENGINE_BUILD.md. Failed SVG evidence remains retained.

## Repeatable regression and limits

`tests/Test-EditorDocLifecycle.ps1` accepts only a matching completed lifecycle build and a built isolated project below `.godot`. It creates a unique portable editor/profile, derives a stale cache from its own generated native resource, and checks cold, repeated stale and warm imports. Every process has a bounded wait, a retained log and strict exit/error/warning checks. It also checks Windows Application Error events for the unique copied executable, since exit status alone missed baseline crashes. No owner profile or installed editor is modified.

Two independent batches passed: 16 stale imports, two cold imports, two fixture runs and two warm imports, with zero matching Windows application crashes. Native API comparison passes, excluding only the two established build identity fields. After the bounds guard, a further eight stale imports and cold/warm checks pass, with no matching Windows application crashes. Ten consecutive full SVG regressions and strict graphical editor/main-scene checks pass against the final rebuilt editor. These are automated checks, not owner playtest acceptance.

No tuning, C# gameplay, dependency, asset or public-license decision changed. Remaining limits include other editor shutdown paths, already-running script loaders, in-process editor recreation and broader parser/fuzz coverage. The next step is exact static-input notice/advisory aggregation, then reviewed catalog and clean-source package validation before promotion. The shipped SVG finding remains open.
