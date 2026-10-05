# M10 — ANGLE compiled-source and advisory increment

Reviewed 2026-10-05 for the isolated fixed-engine candidate. All 369 ANGLE-named translation units in the three supplied libraries now have source attribution associations. Five primary zlib audit findings and three Chrome CNA records have bounded review evidence. Included headers/providers, broader advisories and distribution review remain open.

## Source and legal evidence

The exact Google ANGLE source archive is pinned to `d8c00a9d42834118e90c3a8a7fb562bcf86a7145`, SHA-256 `7dbaedb4bcac9fcd364605a3ce4d63a119c314e5e74c5fd50b2054e6478ce029`. The Godot wrapper source archive is pinned to `c7c2bb9a034bc6e31379a987fb2f461d31ec9362`, SHA-256 `c1b7905dfee8edce461e539eaf510e751a12e289ca3c2098a92cd37ec8e79769`. Both stay in ignored research storage. No upstream script, generator, source build or exploit was executed.

`packaging/engine-build/angle-source-attributions.json` associates every ANGLE-named archive member with its upstream source path/hash, object hash and legal-comment offsets. Together with the earlier 18 zlib associations this accounts for all 387 members across libANGLE/libEGL/libGLES. It retains 23 distinct legal comment blocks without implementation source. Source preparation also includes three publisher patch files; their hashes and changed paths are recorded. These cover Metal buffer pools, MinGW interoperability and zlib CPU detection. Upstream-source association plus patch provenance is not proof that the binary was reproduced from those exact prepared bytes.

The notice set now contains nine files. New material preserves the original ANGLE AUTHORS, GPL v3 text supplied with its Bison skeletons, and generated-parser notices including the explicit larger-work exception. Both generated parser objects have that exception in their upstream source. Original ANGLE BSD attribution appears later in those generated files and is retained too. The record does not classify the whole game as GPL or select TankArena's public license; complete license compatibility and included-provider review remain separate.

## Exact-fork advisory observations

The maintainers' [zlib 1.3.2 release](https://github.com/madler/zlib/releases/tag/v1.3.2) addresses an audit of upstream zlib. The [7ASecurity/OSTIF primary audit](https://ostif.org/wp-content/uploads/2026/01/ZLB-01-zlib_OSTIF-Audit-Public-RC1.1.pdf) is retained only in ignored research storage with its hash. The Chromium fork is reviewed against source behavior, not assigned a plain upstream release version.

`angle-advisory-review.json` records the following observations for five audit findings:

- ZLB-01-002, ZLB-01-003 and ZLB-01-010: the fork retains the signed-length CRC loop and whole-window stream-copy patterns. The implicated `Cr_z_*` public functions are absent from both current editor/template linker maps. These are source-level concerns with bounded map evidence; no game trigger or source fix is claimed.
- ZLB-01-001: legacy formatting branches remain in source. The supplied gzwrite object contains `vsnprintf`, while its public formatting functions are absent from both candidate maps. This is not complete preprocessing proof.
- ZLB-01-004: source has a conditional runtime table-building branch. Supplied inflate/infback objects contain fixed-table names without the initialization-flag name, and the wrapper does not request BUILDFIXED. This supports the default configuration observation, not complete compiler-path proof.

Map hashes match the previous fixed integration record. Diagnostic and ordinary candidate code sections still match. Positive controls identify the fork's ordinary inflate/deflate functions in both maps, keeping this namespace distinct from other bundled zlib copies. Absence of a public symbol does not independently prove all equivalent or inlined code absent, nor clear other APIs or variants.

Official Chrome CNA snapshots retain [CVE-2025-6558](https://www.cve.org/CVERecord?id=CVE-2025-6558), [CVE-2025-10502](https://www.cve.org/CVERecord?id=CVE-2025-10502) and [CVE-2026-95350](https://www.cve.org/CVERecord?id=CVE-2026-95350). Their Chrome fixed-version boundaries are 138.0.7204.157, 140.0.7339.185 and 154.0.8037.57. The last description specifies Android. Exact standalone ANGLE fix/backend applicability remains pending for all three; Chrome release numbering and a platform description alone do not clear this Windows candidate. These are representative records, not exhaustive ANGLE advisory coverage.

## Validation and next step

`tests/verify_angle_source_review.py` verifies retained associations and, with `--evidence .godot/engine-build/linkage-review --libraries`, exact source/wrapper archives, legal-comment extraction, all 369 source/object associations and patch provenance. `tests/verify_angle_advisory_review.py --evidence .godot/engine-build/linkage-review --candidate` verifies source/primary snapshots, CNA ranges, map hashes and ordinary/diagnostic code identity. Both pass, alongside the expanded nine-notice check and thirteen native integrity tests. New regressions retain a non-leading generator exception and reject missing compiled-file attribution or changed advisory counts.

Existing fixed-engine and private.5 hash/layout/notice/privacy checks pass. This changes candidate review metadata, legal text and original validation tools only. Local native/C# builds, editor import and graphical play were not rerun; prior integration evidence remains historical. No gameplay tuning, dependency version, installed engine, player package, catalog or owner playtest changes. The new legal files remain excluded from exports and the existing four-notice player staging workflow.

Private checkpoint `e9f7901540489b1de543bf74cbdacc29d3efc8b4` is pushed. Full [hosted CI run 37376788466](https://github.com/scottcl88/TankArena/actions/runs/37376788466) passes source guardrails, pinned SDK verification, dependency restore/audit, Release game build/gameplay tests and relay build. All twelve retained notice/attribution/review files match their recorded hashes directly in that commit. Source/object/advisory and package evidence above is local; hosted CI does not compile the custom engine or run graphical probes.

Next: map the pending ANGLE fixes to the exact backend/source, extend current advisory coverage and finish included-header/provider/generated-input attribution. Preserve the limited zlib map/configuration dispositions until source remediation or stronger reachability evidence is available. Mesa and fixed Rust runtime notice closure, reviewed catalog/clean-source export, environment/multiplayer and owner release gates remain open.

Subsequent [issue-linked fix mapping](ANGLE_FIX_MAPPING.md) associates all three CNA issue numbers with four upstream commits and verifies missing introduced identifiers plus supplied/map member observations. Shared validation/translator changes remain absent; the identified OpenGL backend units are excluded from these Windows libraries/maps. All CVEs stay open pending complete fix/context/reachability review. Sixteen integrity tests now pass; the thirteen-test count above describes the earlier checkpoint.
