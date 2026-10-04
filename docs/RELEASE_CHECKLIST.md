# TankArena — Release checklist

Use this per candidate; record actual source revision, package version, date, reviewer and evidence. Unchecked items remain gates. This checklist does not authorize publishing.

## Private local candidate

- [x] Preserve a reviewed clean source checkpoint; private.5 records 19424f82273d3e746aae1958af988d45ec4bff9a and exact tools/runtime. Source/CI/build/test and relevant network/package evidence pass; see WINDOWS_PACKAGING.md.
- [x] Resolve the specific DiaSymReader/MsQuic advisory/source questions in SECURITY_REVIEW.md; see NATIVE_ADVISORY_REVIEW.md. Recheck the candidate hashes; broader native review remains open before distribution. Do not use managed NuGet audit as native clearance.
- [x] Export the normal player package from that checkpoint. Private.5 hashes, actual external-binary inventory, notices and reviewed player-readable privacy information pass; see WINDOWS_PACKAGING.md.
- [x] Launch the unchanged complete package; separately identify any modified QA-copy evidence. Private.5 normal startup and isolated QA flow pass. Never distribute QA copies, private server/operator files, development logs or credentials.
- [ ] Record the M9 clean Windows-profile result. Keep conditional other-machine, physical focus, interface/clipboard and round/map-transition evidence distinct.
- [ ] Disposition/remediate the open ThorVG SVG finding and incomplete native coverage in BROAD_NATIVE_REVIEW.md before distribution. A source-group version inventory and passing startup are not native clearance. No new untrusted SVG/image/font or creator-script ingestion until relevant review.
  SVG_BACKPORT_REVIEW.md records patch/prefix evidence; CUSTOM_ENGINE_BUILD.md records passing isolated full-engine/managed/API/SVG/game/network/research-export checks. Input notices/linkage, transient shutdown diagnostic and reviewed clean-source player package remain required before promotion/closure.

Private.5 contains the accepted security fixes and reviewed privacy information, with clean source provenance and passing local package evidence. This checklist remains incomplete: clean-profile and applicable distribution/multiplayer gates are open. Private.4 predates the fixes.

## Sharing source or a build beyond the current private workspace

- [ ] Owner selects the source license, confirms compatible dependency/asset terms, and approves contributor terms appropriate to the scope. Add actual license text; provenance records alone do not license project code.
- [ ] Owner selects the intended name and approves the specific sharing scope; retain necessary credit and originality constraints while presenting the project's own identity.
- [ ] Establish and test the private vulnerability-reporting contact route; update SECURITY.md with actual supported releases and contact details.
- [ ] Review PRIVACY.md against the candidate and intended hosting/log retention. Supply it with the player build and accessible source documentation.
- [ ] Review the exact public artifact for secrets, personal data, local paths and private configuration; attach hash/source/runtime/notice evidence and open limitations.
- [ ] Obtain approval for the concrete publication/visibility/distribution action. A private source push is not public-release approval.

## Multiplayer invitations and server exposure

- [ ] Complete deferred M5/M7 cross-machine reachability, join/rejoin, bot handoff, rotating rounds, operator removal and sustained group play. Local multi-process tests do not substitute for this evidence.
- [ ] For any internet exposure, separately assess native decoding, connection churn/floods, resource/log limits, host identity/unencrypted traffic and operator controls. Define the hosting boundary and operating procedure before exposure.
- [ ] Give testers the intended network/privacy limitations, reporting route and a verified complete normal package; share only the approved address/scope.

M11 audience testing follows applicable gates. No accounts, hosted backend, marketing outreach or new game mode is required to finish this review.
