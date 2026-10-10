# M10 engineering and private-candidate review

At the 2026-10-06 engineering closeout, public name, source/content license and
vulnerability-reporting decisions were deferred. The owner subsequently
selected GPL-3.0-only for TankArena's original project source and designated a
security-report contact on 2026-10-10. Public distribution, repository
visibility changes, internet servers and audience outreach remain unauthorized.

## Candidate corrections and provenance

The isolated Godot .NET 4.7.2 candidate keeps the pinned .NET 10.0.401 SDK,
Godot SDK 4.7.2 and game settings. It contains the reviewed upstream ThorVG
SVG corrections and original size/bounds/editor-shutdown guards. Unchanged
AccessKit C 0.22.3 source is rebuilt with verified Rust 1.97.1. The supplied
AccessKit SDK is restored byte-for-byte after every integration build.

The ANGLE nested sampler ordering correction derives from upstream commit
`af0386cb8fc9658a9da46ae7bf5169f9a4e5798f`; the original compatibility helper
uses the pinned translator's existing type API. Exactly one of 372 archive
objects changes. The original bounded shader probe verifies successful HLSL
translation, not every possible shader or exploit. The archive wrapper contains
timestamps, so repeat assembly can change the archive hash while all member
bytes stay identical. Each actual integration binds its exact input hash.

The identified transform-feedback fix is conditional on WebGL compatibility.
Godot's Windows ANGLE caller requests native GLES 3 through D3D11 and does not
set that attribute; the pinned ANGLE default is false. The PowerVR/OpenGL
workaround uses backend units absent from the supplied Windows archive. These
are bounded configuration dispositions, not blanket CVE clearance. The
sampler translator is shared and receives the correction.

`packaging/engine-build/m10-native-review.json` retains actual ordinary native
builds, component evidence, preserved previous outputs and linker-map/code
identity. Historical fixed-engine evidence remains independently verifiable
with `Test-FixedEngineReview.ps1 -PreservedOutputs`.

## Notices and originality

The separate M10 catalog binds all 189 external binaries and 56 notice/credit
files. The other 188 external binaries match the original catalog. Complete
Godot/.NET upstream notices remain intact. Additional AccessKit/crate,
fixed-runtime, ANGLE/parser/header/provider and Mesa notices supplement them.
No license is granted for TankArena content by those notices.

The Mesa record covers 299 publisher-selected source units, ten generated
objects, 408 supplied headers and 23 generator scripts. Exact wrapper hunks
account for all six substantive supplied-header changes; newline differences
are compared separately. Generator legal comment/string templates are read
without execution. Eight upstream legal texts include the embedded BLAKE3
alternatives. Header legal comments are preserved. Source/object associations
do not claim a reproducible publisher compilation or exhaustive final linkage.

The fixed-runtime report binds verified Rust 1.97.1 archives, 276 matching
compiler-builtins objects, ten std import records and nine notice files.
The complete supplied library report and supplemental Unicode,
compiler-builtins/libm/compiler-rt terms match the retained bytes. ANGLE's
conservative supplemental coverage retains legal comments from 1,179 headers
and the exact wrapper ASTC header-provider terms. Conservative inclusion does
not mean every header/platform is shipped.

TankArena's code, primitives, maps, synthesized audio, UI and tuning retain
their independent project provenance. [AI_ASSISTANCE.md](../AI_ASSISTANCE.md)
and [LEGAL_ORIGINALITY.md](LEGAL_ORIGINALITY.md) describe the workflow and human
verification limits. The wording review leaves only necessary policy references
and one inspiration credit. No competitor implementation or expressive asset
is incorporated. New retained external material consists of licensed technical
dependency corrections and their provenance/legal records.

## Explicit release holds

| Area | Disposition for this milestone | Condition before expanding scope |
|---|---|---|
| Earlier private.5 SVG/Rust inputs | Historical package stays unchanged and held; corrected candidate supersedes it for local validation. | Use the reviewed corrected package, not the old package. |
| Broader native advisory/semantic coverage | Public distribution is held. Hashes, version inventory and empty advisory feeds are not safety proof. Mesa/ANGLE and runtime reachability limits remain explicit. | Complete applicable native advisory/call-path review for the intended public artifact. |
| HarfBuzz versionless fuzzer report and separate .NET compression copies | Uncertain cases remain held; no custom fonts or peer-selected compressed-content import is added. | Exact affected/fixed/configuration mapping before exposing these content paths. |
| FreeType/libwebp | The official FreeType site identifies 2.14.3 as its security-maintenance release; that version is pinned. Prior unavailable lookup is superseded by this observation. This and libwebp release metadata do not establish exhaustive advisory coverage. | Recheck official advisories and exact input paths for public distribution. |
| Internet multiplayer | Held: no encrypted transport/trusted host identity or characterized connection/datagram flood protection. Application bounds remain documented. | Separate server exposure review and real cross-machine/group tests. |
| M9 environment coverage | Clean Windows profile, separate hardware, physical focus/clipboard and longer round transitions remain distinct unverified gates. | Record actual environment/player evidence; local QA cannot substitute. |
| Public name | Still deferred; TankArena remains an internal codename. | Owner selection and appropriate clearance before public branding. |
| Project source license | GPL-3.0-only selected; root `LICENSE` contains its unmodified text. | Review dependency/notice/asset compatibility and contributor terms before external distribution. |
| Security reporting | Owner designated Niche Cloud, LLC at support@nichecloud.io; delivery/monitoring not independently verified. | Verify mailbox delivery/monitoring and supported-release process before public source/build distribution. |

The [security review](SECURITY_REVIEW.md), [privacy disclosure](../PRIVACY.md)
and [release checklist](RELEASE_CHECKLIST.md) describe current behavior. No
accounts, analytics, telemetry upload, backend or new content-ingestion feature
is introduced. Logs remain local/operator controlled, without a hard quota.
The FreeType observation comes from its [official release page](https://freetype.org/).

## Validation and private packaging

Pinned restore/build/gameplay tests pass with zero warnings/errors. Native API
identity, SVG render/rejection/recovery, native editor accessibility,
cold/eight-stale/warm shutdown with zero matching application crash events,
graphical editor/main, three-process combat/prediction and normal research
export/startup pass. Corrected release-template UI Automation discovery and
invocation pass in a separate original fixture. Initial fixture exports ran
the normal menu or attached a button during parent setup; those fixture errors
were corrected and are not counted as passing engine evidence.

Twenty-five owned native-integrity tests pass, including changed/missing legal
records, unsafe archive paths, changed publisher patch context and additional
ANGLE object changes. Source/archive/member evidence checks pass. Earlier
private.5 layout/hash/privacy/notices and damaged-notice/runtime/binary rejection
fixtures still pass.

M10 engineering and private-candidate review are complete within the owner's
requested scope. Private.6 was exported from clean source
`8f15ae4172c5657df52b4f2062b71560b2a8e35d` (`sourceDirty=false`), with 252
manifested files, 189 external binaries and 56 notice/credit files. Its native
executable exactly matches the final ordinary release template. Normal
graphical startup, isolated exported solo/host/join/leave/rejoin/helper flows,
settings write/read/corrupt-file/read-only recovery, privacy and notice/runtime/
binary rejection checks pass. Original package hashes still pass after QA;
only separate ignored QA resource packs were modified.

Executable SHA-256:
`870731e18d771fb2f9f98fa5d330f86aa60eb4ceffa020a676c4d4d109839bd5`.
Manifest SHA-256:
`4e08c14b848e90e2be0c73ae48beb0cc1445e01fa20335bffaf50d7d5c8eb848`.
Package flow evidence: `.godot/packaged-check-1ee295f2e3b74fac8e016b9308a1731f`.
Persistence evidence: `.godot/TankArena-M9-QA-8a788186e4bb4e758b99dceac419bc8f`.

Full [hosted CI run 37552672450](https://github.com/scottcl88/TankArena/actions/runs/37552672450)
passes source guardrails, pinned SDK, restore/audit, Release game build/gameplay
tests and relay build for the package source. Native and graphical evidence
remain local. The source is pushed to the verified private remote. Matching
QA-script UID metadata emitted during import is tracked separately; tests are
excluded from the normal player export.

Final committed-byte review identified mixed Windows line endings in the
project-authored SVG patch-provenance JSON. Its catalog now records the
canonical committed source hash and the exact reviewed output conversion
(CRLF except the final LF). No upstream legal text is transformed. Restaging
all 56 files from canonical source reproduces the original private.6 notice
bytes and unchanged full-package manifest hashes; package and rejection
checks pass. `Test-M10NoticeCheckout.ps1` retains that regression fixture.

Files changed: native patch/build/review tools and exact notice/provenance
records; a separate candidate catalog and notice index; package-stage/guard
support; original integrity tests and QA UID metadata; status/security/release
documentation. No gameplay tuning, installed engine/template or pinned project
version changes. No new owner playtest or hardware coverage is claimed. Public
release remains held as listed above. The next sensible steps are the applicable
license-compatibility, contact and environment/exposure reviews before any M11
audience test.

## Owner decisions follow-up — 2026-10-10

The owner clarified “GPLv3” as GNU GPL version 3 only (GPL-3.0-only) for TankArena original project source. The unmodified license text is in the root [LICENSE](../LICENSE); this does not relicense third-party components. Dependency/asset/notice compatibility and contributor terms remain to be reviewed. The owner designated **Niche Cloud, LLC** ([nichecloud.io](https://nichecloud.io), **support@nichecloud.io**) as the security-report contact; delivery and monitoring are not independently verified. The public game name and approval for public sharing remain undecided. No public distribution, repository visibility change, internet server, or audience outreach is authorized by this follow-up. See [DECISIONS.md](DECISIONS.md), [SECURITY.md](../SECURITY.md), and [RELEASE_CHECKLIST.md](RELEASE_CHECKLIST.md).
