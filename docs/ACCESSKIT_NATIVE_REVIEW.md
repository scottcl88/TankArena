# M10 — AccessKit Windows dependency review

Reviewed 2026-10-04 for the isolated custom-engine candidate. This increment retains exact dependency/version/notice evidence; native and distribution review remain incomplete. It introduces no new product runtime or public source/content license decision.

## Exact scope and dependency selection

AccessKit C 0.22.3 source is `826d672661f9453c8b269ab3946dbcbae6300555`; the verified static library SHA-256 is `298e80ac2837631fd5ed6ebffee3f61d622725459d64aebe1a6693dde11878e7`. Publisher Cargo.lock contains 162 cross-platform packages. Starting from its Windows `accesskit` and `accesskit_windows` roots gives 22 locked packages, including compile-time dependencies. The original C-wrapper metadata and normalized metadata from exact crate archives were checked for relevant feature selections.

- AccessKit enables no optional serde/schemars/Python features. Its uuid dependency disables defaults; UUID generator/random-number/hash features are not selected.
- Both consumer and Windows adapter disable hashbrown defaults and enable only `default-hasher`, selecting foldhash rather than allocator-api2/equivalent/rayon/serde.
- The Windows adapter selects ten explicit Windows API feature groups. The windows crate also depends on collections/core/future/numerics; windows-core uses implement/interface procedural macros and link/result/strings, while future includes threading.
- Implement/interface macros bring proc-macro2/quote/syn/unicode-ident as build-time support. Static assertions are declarative macros. They are included conservatively in the notice record; all 22 are not claimed to be independently linked runtime libraries.

`packaging/engine-build/accesskit-review.json` records the exact versions, Cargo checksums, observed role, source/metadata hashes, notice associations and advisory snapshot for each package. All 22 complete crate archives now match the publisher lock checksum, including UUID 1.19.0 and windows 0.62.2 after successful transport retries. Their embedded publisher revisions are `7527cef15f39fe493a92bda19d28eebec2c73ebf` and `32c3144490c016fe496a0aed769bce60987a2e9d`, respectively. This supersedes the earlier two-unavailable-archives checkpoint.

## Retained notice material

Thirteen distinct upstream notice files are retained byte-for-byte under `packaging/engine-build/accesskit-notices`. Provenance and hashes were recorded before inclusion. These are candidate review material, excluded from player exports and not automatically staged by the existing four-notice package workflow.

Most package expressions are MIT OR Apache-2.0, with both available texts retained conservatively. Foldhash is Zlib. Unicode-ident additionally requires Unicode-DFS-2016 alongside its MIT/Apache alternative; its Unicode notice is retained separately. Shared identical text is stored once without editing upstream attribution or whitespace. AccessKit's crate archives omit root license files, so its exact source revision's root MIT/Apache texts are retained. Seventeen original leading copyright/license comments from the three AccessKit source crates are retained in `accesskit-attributions.json`, with exact archive hashes. These preserve Chromium and kurbo derived-work credits alongside the SDK Chromium BSD text and AUTHORS. No implementation source is included. Rust runtime evidence and an open compiler correctness gate are recorded in [RUST_RUNTIME_REVIEW.md](RUST_RUNTIME_REVIEW.md); complete file-level closure remains pending; this is not a blanket compatibility determination for TankArena's unselected license.

## Advisory evidence and validation

The primary GitHub Advisory Database API was queried for each of the 22 exact package versions on 2026-10-04. All returned empty reviewed-advisory result arrays. Raw responses are retained in ignored `linkage-review/advisories`, with their SHA-256 and exact queries in the manifest. A positive control using time 0.1.44 returns GHSA-wcg3-cvx6-7396, confirming the exact-version filter can return an affected package. That control is research only, not a dependency addition. This is a dated database observation, not proof that no vulnerability exists; it does not cover unpublished findings, every external source, native compiler libraries or future disclosures.

`python tests/verify_accesskit_review.py` verifies retained notice hashes/associations offline. Add `--evidence .godot/engine-build/linkage-review` to check lock/root metadata, the 22-package lock graph, all 22 archives, retained metadata and advisory responses. It always reports distribution review pending. Local integrity checks pass; owned negative fixtures reject changed notice bytes and missing notice associations. Private.5 package layout/hash/privacy/189 binaries/four notices still pass. No C# changes or gameplay tuning were made; prior gameplay/editor tests remain historical rather than newly rerun here.

## Remaining gate

Resolve the affected Rust compiler provenance through a reviewed AccessKit rebuild, finish runtime/file-level closure, and complete Mesa/ANGLE notices and exact-fork advisory coverage. The source-only notice record cannot promote a binary, replace installed tools, refresh the catalog, close the shipped SVG finding or clear public sharing. Clean-source package/exported-flow, environment/multiplayer and owner license/name/contact/sharing gates remain.
