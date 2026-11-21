# TankArena — Release checklist

Use this per candidate; record actual source revision, package version, date, reviewer and evidence. Unchecked items remain gates. This checklist does not authorize publishing.

## Private local candidate

- [x] Preserve a reviewed clean source checkpoint; corrected private.6 records 8f15ae4172c5657df52b4f2062b71560b2a8e35d and exact tools/runtime. Source/CI/build/test and local network/package evidence pass; see M10_CLOSEOUT.md and WINDOWS_PACKAGING.md.
- [x] Resolve the specific DiaSymReader/MsQuic advisory/source questions in SECURITY_REVIEW.md; see NATIVE_ADVISORY_REVIEW.md. Recheck the candidate hashes; broader native review remains open before distribution. Do not use managed NuGet audit as native clearance.
- [x] Export the normal player package from that checkpoint. Private.6 hashes, 189 external binaries, 56 notices/credits and reviewed player-readable privacy information pass.
- [x] Launch the unchanged complete package; separately identify modified QA-copy evidence. Private.6 normal startup, isolated player/helper flows and persistence/recovery pass. Never distribute QA copies, private server/operator files, development logs or credentials.
- [ ] Record the M9 clean Windows-profile result. Keep conditional other-machine, physical focus, interface/clipboard and round/map-transition evidence distinct.
- [x] Record targeted native corrections and explicit holds for incomplete coverage. M10_CLOSEOUT.md records SVG/Rust/ANGLE corrections, native/code/linker/notice evidence and the validated clean-source package. Public distribution, new untrusted SVG/image/font/shader or creator-script ingestion and internet servers remain held. This disposition does not clear all native advisories.

Private.6 contains the application security fixes and corrected native candidate with complete retained notice records and passing local package evidence. On 2026-10-10, the owner selected GNU GPL version 3 only (GPL-3.0-only) and designated a security-report contact. Dependency/notice compatibility review, contact-route verification, public name, clean-profile and applicable public-distribution/multiplayer gates remain open; the checkboxes above record local evidence and explicit holds. Private.5 remains unchanged and held as the historical baseline.

## Sharing source or a build beyond the current private workspace

- [x] Owner selected GNU GPL version 3 only (GPL-3.0-only) for original project source; unmodified license text is in root `LICENSE`.
- [ ] Review compatibility with dependency/asset terms and approve contributor terms appropriate to the scope; provenance records alone do not license project code or establish compatibility.
- [ ] Owner selects the intended name and approves the specific sharing scope; retain necessary credit and originality constraints while presenting the project's own identity.
- [x] Document owner-designated security contact: Niche Cloud, LLC, support@nichecloud.io.
- [ ] Verify mailbox delivery/monitoring and identify supported releases; update SECURITY.md with the tested process before public distribution.
- [ ] Review PRIVACY.md against the candidate and intended hosting/log retention. Supply it with the player build and accessible source documentation.
- [ ] Review the exact public artifact for secrets, personal data, local paths and private configuration; attach hash/source/runtime/notice evidence and open limitations.
- [ ] Obtain approval for the concrete publication/visibility/distribution action. A private source push is not public-release approval.

## Windows player download

- [ ] Build a versioned portable EXE from a clean tagged source candidate with the bundled runtime, project license, notices and privacy text.
- [ ] Verify timestamped Authenticode signatures for the launcher, game EXE and all payload DLLs on the release candidate. Record the publisher and compute the download SHA-256 after signing.
- [ ] Download the same bytes on a clean Windows 11 x64 machine. Verify standard-user startup, a Bot Duel, exit and relaunch with default Windows protections and no development tools installed. Record any prompts. Test ARM64 separately before listing it as supported.
- [ ] Attach the signed EXE and SHA-256 to the intended GitHub release. Verify access to the exact corresponding source and download availability for the intended audience.

See [Windows packaging](WINDOWS_PACKAGING.md#signed-windows-release-candidates) for the signing and launch procedure.

## Multiplayer invitations and server exposure

- [ ] Complete deferred M5/M7 cross-machine reachability, join/rejoin, bot handoff, rotating rounds, operator removal and sustained group play. Local multi-process tests do not substitute for this evidence.
- [ ] For any internet exposure, separately assess native decoding, connection churn/floods, resource/log limits, host identity/unencrypted traffic and operator controls. Define the hosting boundary and operating procedure before exposure.
- [ ] Give testers the intended network/privacy limitations, reporting route and a verified complete normal package; share only the approved address/scope.

M11 audience testing follows applicable gates. No accounts, hosted backend, marketing outreach or new game mode is required to finish this review.
