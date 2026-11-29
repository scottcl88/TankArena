# M10 — Security and privacy review

Reviewed 2026-10-03 against the current source and the private.4 external-binary inventory. This is an application review and targeted local validation, not a penetration test, legal assessment or internet-hosting clearance. The owner accepted the preceding notices/documentation slice with “Accepted, continue”. The changes below have executable validation; no new human gameplay acceptance is inferred.

## Boundaries inspected

| Boundary | Current controls | Remaining limits |
|---|---|---|
| Connection/admission | Eight clients, exact protocol/map hello, five-second authentication/ready deadlines, object decoding and peer relay disabled. | No encrypted transport, account authentication, trusted-server identity, network-level flood protection or persistent ban system. |
| Client to authority | Sender identity and readiness determine the actor. Server owns maps, positions, hits, shells, bots, scores and rounds. Movement has a 120/s budget, burst 12, bounded sequence advance and stale-input timeout. | Native ENet/RPC decoding and packet allocation happen before application validation. Connection churn and arbitrary datagram floods remain uncharacterized. |
| Fire intent | New per-ready-peer budget: 20 requests/s, burst four. Invalid sequences spend budget; sequence advance is bounded. Gates clear on leave/reset. Cooldown and active-shell limits still decide shots. | This bounds application processing after decoding; it is not a complete denial-of-service defense. |
| Server snapshots to client | Server sender only; count/length, identifier, sequence, revision, finite numeric and field checks. New null-array checks and generous magnitude envelope prevent extreme finite positions/velocities from reaching presentation. | A hostile host still controls normal match data and cannot be made trustworthy by validation. No exhaustive native parser fuzzing. |
| Saved files/operator input | Bounded file size, JSON depth, known fields/ranges and atomic replacement. Corrupt files are preserved. Operator commands are local, line/work bounded; kick is not a remote RPC. | The local account/operator controls files; there is no encrypted local storage or hostile-local-user sandbox. |
| Logs/privacy | Removed per-packet roster/phase rejection printing; aggregate counters remain. No automatic diagnostic upload found in game code. Root PRIVACY.md describes actual saved data, connections, clipboard and logs. | Engine/transport diagnostics may still repeat; no hard log quota or application retention policy. Operators choose their own retention. |
| Build/release | Pinned toolchain, source guardrails, warning-free builds, managed dependency audit, hash inventory and verified packaged notices. | Native component advisory mapping, public license/name/contact decisions, clean-profile and real multiplayer evidence remain gates. |

## Fixes and tuning

- `NetworkFireRequestGate` and `NetworkCombat`: independent token budget per ready human peer, bounded sequence acceptance, leave/rejoin/reset cleanup. Ordinary held fire continues through the existing movement path. Weapon tuning is unchanged: four slots, 0.12-second cooldown, three-second shells.
- `ConnectionProtocol`, `NetworkMovement`, `NetworkCombat`: snapshot vector length and absolute speed bounded to 1,000 world units (vector squared length at most 1,000,000), well above the current 64-unit maps and 30-unit/s shells. Protocol remains 14; packet shape is unchanged.
- Movement/combat/score/roster validation checks null arrays before accessing lengths. Player-name normalization checks the maximum input length before whitespace scanning.
- `NetworkPhasePanel` and `NetworkPlayerRoster`: count rejected requests without writing one log line per rejection.

## Executable evidence

- Reviewed source checkpoint `5eb525269a1efd443455cfe9a0294f9a3ebd36c1` is pushed to the verified private repository. [Hosted main validation](https://github.com/scottcl88/TankArena/actions/runs/37156892834) passed source guardrails, all three project audits, analyzer-enabled Release game/relay builds and gameplay tests. Working-tree source review and new documentation link checks also passed.
- Exact .NET SDK 10.0.401; restore with all-mode, low-severity NuGet audit and warnings-as-errors passed. Debug and Release builds passed with zero warnings/errors; gameplay math tests passed, including token refill, invalid/backward clocks, stale/large sequence attempts, 10,000-request bursts, normal cadence, independent peers and null/oversized input.
- `tests/Test-NetworkSecurity.ps1`: actual Godot server plus attacker and observer. A 256-request fire burst yielded 252 rate rejections; 128 forged roster and 128 phase requests were rejected without per-packet logs. The observer fired successfully during the burst. Valid fire recovered after refill; leave/rejoin received a fresh gate; final disconnect removed all gates/shells.
- The observer rejected three malformed movement and three combat snapshots (extreme finite vectors and array mismatch), unsafe score names, duplicate roster identities and a nonfinite phase. Later legitimate state continued, without poisoning sequence/revision acceptance. All three processes exited cleanly with pass markers. Logs: `.godot/security-check-6b872569e18e4fe487292ae93749c079`.
- Existing graphical combat and smoothing, connection/version/reconnect/occupied-port/timeout, and rotation regressions passed. Matching graphical Godot .NET 4.7.2 editor import and main scene ran 120 frames without errors/warnings.
- Initial security-fixture attempts failed. Setup now waits for Playing explicitly, and server shot checks use weapon-owned active projectile counts rather than the client-only HUD availability accessor. These fixture repairs do not change gameplay rules. One wrapper incorrectly treated a stale native exit code as failure after the combat script had printed all three pass markers; the script's own process/log checks passed.

This evidence is same-machine local testing, with targeted RPC payloads after decoding. It does not cover arbitrary raw packet fuzzing, internet-scale flooding, cross-machine play, eight simultaneous adversarial clients or long-term hardware stability. No new export was produced for this slice: private.4 predates these source fixes.

**Subsequent accepted slice:** private.5 now contains these fixes, notices and reviewed privacy text, exported from clean source `19424f82273d3e746aae1958af988d45ec4bff9a`. Normal startup, isolated exported player/helper flow and package guards pass; see WINDOWS_PACKAGING.md. Specific native mapping is dispositioned below; public-release gates remain.

## Dependency findings requiring disposition

**Current broader finding:** [BROAD_NATIVE_REVIEW.md](BROAD_NATIVE_REVIEW.md) records an open ThorVG SVG parser advisory in the pinned engine source, plus caller/platform exclusions and incomplete advisory coverage. Private.5 remains local with distribution review pending. Prepare reviewed engine remediation before external distribution or untrusted creator-content ingestion.

**Prepared remediation, 2026-10-04:** [SVG_BACKPORT_REVIEW.md](SVG_BACKPORT_REVIEW.md) records a licensed exact-source backport and passing focused native boundary tests. The later [isolated custom-engine increment](CUSTOM_ENGINE_BUILD.md) builds/validates editor/release template plus an original size-query caller guard. Installed tools/player binaries remain unchanged; input notices/linkage, shutdown diagnostic, catalog/player-package promotion and closure remain pending.

**Follow-up, 2026-10-03:** The specific DiaSymReader/MsQuic version/source questions below are now mapped and dispositioned in [NATIVE_ADVISORY_REVIEW.md](NATIVE_ADVISORY_REVIEW.md). Signed-runtime hash equality and exact source dependency metadata identify the patched DiaSymReader package; independent MsQuic Schannel package hash equality resolves its version/variant. No toolchain change. The original investigation below is historical; broader native review and release gates remain.

Managed restore audit passed, but it does not establish clearance of all native binaries in the exported runtime. Godot's [advisory page](https://github.com/godotengine/godot/security/advisories) had no published advisories at review time; absence is not evidence that its code has no vulnerabilities.

Three upstream September 2026 advisories describe native PDB parsing memory corruption: [CVE-2026-71328](https://github.com/dotnet/runtime/security/advisories/GHSA-63gh-g2x5-x69v), [CVE-2026-69522](https://github.com/dotnet/runtime/security/advisories/GHSA-2j8r-3c22-8565), and [CVE-2026-69439](https://github.com/dotnet/runtime/security/advisories/GHSA-527h-q9f6-p7qx). They identify `Microsoft.DiaSymReader.Native` package ranges and a patched package. The shipped `Microsoft.DiaSymReader.Native.amd64.dll` reports file/product version `14.50.35738.0`; that is not the advisory's NuGet package version. Do not compare these different version schemes to declare it safe. Map its actual upstream source/component revision and patch inclusion before release disposition. The current game does not offer user PDB import or executable mods, which limits the observed input path but does not close the finding.

The inventory also includes `msquic.dll` version `2.5.10.154561281`; record source/patch mapping and applicable native advisories alongside the other bundled native components. No pinned engine/SDK/runtime changes were made. If a vulnerable component is confirmed, prepare an explicit toolchain/update decision and repeat package/provenance validation.

## Disclosure and release gates

[SECURITY.md](../SECURITY.md) documents the owner-designated security-report contact, Niche Cloud, LLC (support@nichecloud.io); delivery and monitoring remain unverified. A public private-reporting route must be configured and tested before publication. GitHub documents private vulnerability reporting for [public repositories](https://docs.github.com/en/code-security/how-tos/report-and-fix-vulnerabilities/configure-vulnerability-reporting/configure-for-a-repository); the current private repository's reporting endpoint returned 404 and is not claimed enabled.

[PRIVACY.md](../PRIVACY.md) is now staged byte-for-byte as player-readable PRIVACY.txt, referenced by READ_ME.txt and required by new package validation. Historical packages without it require explicit -AllowLegacyWithoutPrivacy for inventory-only evidence. Follow [RELEASE_CHECKLIST.md](RELEASE_CHECKLIST.md). Specific native mapping is dispositioned; local validation of corrected private.6 is recorded in [M10_CLOSEOUT.md](M10_CLOSEOUT.md). The owner selected GPL-3.0-only and designated a security-report contact; dependency/notice/asset compatibility, contributor terms, contact verification, public name/sharing approval and broader native review remain required before public release.

The application security implementation and its test code are original project work using existing Godot/.NET APIs. That slice introduced no dependency, external asset or competitor material. The later prepared engine backport separately records upstream MIT source provenance in SVG_BACKPORT_REVIEW.md.
