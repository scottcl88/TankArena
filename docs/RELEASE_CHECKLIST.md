# TankArena — Release checklist

Use this per candidate; record actual source revision, package version, date, reviewer and evidence. Unchecked items remain gates. This checklist does not authorize publishing.

## Private local candidate

- [x] Preserve a reviewed clean source checkpoint; corrected private.6 records 8f15ae4172c5657df52b4f2062b71560b2a8e35d and exact tools/runtime. Source/CI/build/test and local network/package evidence pass; see M10_CLOSEOUT.md and WINDOWS_PACKAGING.md.
- [x] Resolve the specific DiaSymReader/MsQuic advisory/source questions in SECURITY_REVIEW.md; see NATIVE_ADVISORY_REVIEW.md. Recheck the candidate hashes; broader native review remains open before distribution. Do not use managed NuGet audit as native clearance.
- [x] Export the normal player package from that checkpoint. Private.6 hashes, 189 external binaries, 56 notices/credits and reviewed player-readable privacy information pass.
- [x] Launch the unchanged complete package; separately identify modified QA-copy evidence. Private.6 normal startup, isolated player/helper flows and persistence/recovery pass. Never distribute QA copies, private server/operator files, development logs or credentials.
- [ ] Record the M9 clean Windows-profile result. Keep conditional other-machine, physical focus, interface/clipboard and round/map-transition evidence distinct. _2026-12-03: owner confirms the build runs as expected on two real machines (laptop + desktop); a strictly clean-profile launch remains unrecorded._
- [x] Record targeted native corrections and explicit holds for incomplete coverage. M10_CLOSEOUT.md records SVG/Rust/ANGLE corrections, native/code/linker/notice evidence and the validated clean-source package. Public distribution, new untrusted SVG/image/font/shader or creator-script ingestion and internet servers remain held. This disposition does not clear all native advisories.

Private.6 contains the application security fixes and corrected native candidate with complete retained notice records and passing local package evidence. On 2026-10-10, the owner selected GNU GPL version 3 only (GPL-3.0-only) and designated a security-report contact. Dependency/notice compatibility review, contact-route verification, public name, clean-profile and applicable public-distribution/multiplayer gates remain open; the checkboxes above record local evidence and explicit holds. Private.5 remains unchanged and held as the historical baseline.

## Sharing source or a build beyond the current private workspace

- [x] Owner selected GNU GPL version 3 only (GPL-3.0-only) for original project source; unmodified license text is in root `LICENSE`.
- [x] Review compatibility with dependency/asset terms and approve contributor terms appropriate to the scope; provenance records alone do not license project code or establish compatibility. _2026-12-03: dependency/asset/notice compatibility review complete — 22 license families, no GPL-3.0-only incompatibility. Contributor terms adopted: DCO + inbound=outbound GPL-3.0-only (CONTRIBUTING.md + CI DCO check). See D-070._
- [x] Owner selects the intended name and approves the specific sharing scope; retain necessary credit and originality constraints while presenting the project's own identity. _2026-12-03: name = "TankArena" (kept as public name); scope = share original source publicly under GPL-3.0-only (D-070)._
- [x] Document owner-designated security contact: Niche Cloud, LLC, support@nichecloud.io.
- [x] Verify mailbox delivery/monitoring and identify supported releases; update SECURITY.md with the tested process before public distribution. _2026-12-03: live round-trip verified — SES test email to support@nichecloud.io delivered (owner confirmed). Monitoring: DMARC rua/ruf -> scott.lewis@nichecloud.io; SES DKIM SUCCESS; bounce/complaint -> SNS -> Firestore. Supported release = current public main source._
- [x] Review PRIVACY.md against the candidate and intended hosting/log retention. Supply it with the player build and accessible source documentation. _2026-12-03: PRIVACY.md verified accurate against code (player_settings.json/saved_servers.json under user://; no analytics/telemetry/voice/updater); already shipped with the build via Stage-WindowsPackage.ps1._
- [x] Review the exact public artifact for secrets, personal data, local paths and private configuration; attach hash/source/runtime/notice evidence and open limitations. _2026-12-03: source clean (gitleaks, 2 SHA-256 hash false positives). Built artifact v0.1.0 TankArena-Windows-x64.exe (SHA-256 48c5d7c3... matches SHA256SUMS) scanned clean: 0 secrets, 0 emails/personal data, 0 local/build-machine paths, 1 generic PDB name._
- [x] Obtain approval for the concrete publication/visibility/distribution action. A private source push is not public-release approval. _2026-12-03: owner approved; repository visibility changed private -> public. Repo is public at https://github.com/scottcl88/TankArena (GPL-3.0)._

## Multiplayer invitations and server exposure

- [x] Complete deferred M5/M7 cross-machine reachability, join/rejoin, bot handoff, rotating rounds, operator removal and sustained group play. Local multi-process tests do not substitute for this evidence. _2026-12-03: owner confirms cross-machine verification completed._
- [ ] For any internet exposure, separately assess native decoding, connection churn/floods, resource/log limits, host identity/unencrypted traffic and operator controls. Define the hosting boundary and operating procedure before exposure. _2026-12-03: assessment written — docs/INTERNET_EXPOSURE.md. Conclusion: internet exposure remains HELD (no encrypted transport / host identity / network-level flood protection; native decoding precedes application validation). LAN/trusted-network only._
- [ ] Give testers the intended network/privacy limitations, reporting route and a verified complete normal package; share only the approved address/scope. _2026-12-03: prerequisites public — PRIVACY.md (limitations), SECURITY.md (reporting route), signed v0.1.0 package. M11 audience outreach not started._

M11 audience testing follows applicable gates. No accounts, hosted backend, marketing outreach or new game mode is required to finish this review.
