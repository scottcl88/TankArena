# TankArena — Internet exposure assessment

- **Date:** 2026-12-03
- **Scope:** application-level assessment of exposing the TankArena server beyond a trusted local network. **Conclusion: internet exposure remains HELD.** This document records current controls, the remaining gaps, and the boundary/operating procedure required before any internet hosting.
- **Evidence basis:** `docs/SECURITY_REVIEW.md` (network hardening), `docs/M10_CLOSEOUT.md` ("Explicit release holds"), `../PRIVACY.md`, and the networking source under `src/networking/`.

## Verdict

TankArena's multiplayer uses plain UDP (ENet) with **no encryption, no account authentication, and no trusted-server identity**. The application-layer bounds described below limit what a *well-formed* client can force the server to do, but they sit **after** native ENet/RPC decoding and packet allocation. Internet exposure would allow arbitrary, unauthenticated datagram floods to reach native decoding before any application validation, and would expose all match traffic to passive observation. **Do not host on the internet.** LAN / trusted-network play is the supported boundary today.

## Current controls (application layer)

From `docs/SECURITY_REVIEW.md`, the hardening landed in the M10 security slice (private.5+, and in the public release):

| Boundary | Controls |
|---|---|
| Connection/admission | Eight clients; exact protocol + map hello; five-second authentication/ready deadlines; object decoding and peer relay disabled. |
| Client → authority | Server owns maps, positions, hits, shells, bots, scores, rounds. Movement budget 120/s (burst 12), bounded sequence advance, stale-input timeout. |
| Fire intent | Per-ready-peer budget 20 requests/s (burst 4); invalid sequences spend budget; gates clear on leave/reset. |
| Server snapshots | Server sender only; count/length/id/sequence/revision checks; null-array checks; 1,000-unit magnitude envelope. |
| Saved files / operator input | Bounded file size + JSON depth + known fields/ranges; atomic replacement; corrupt files preserved. Operator commands are local and line/work bounded; kick is not a remote RPC. |
| Logs | Per-packet rejection printing removed; aggregate counters only; no automatic diagnostic upload. |

## Remaining gaps (what keeps this held)

| Dimension | Gap |
|---|---|
| **Transport security** | No encrypted transport; no host-identity verification (no account/certificate). All match traffic and player names are plaintext on the wire. |
| **Network-level flood protection** | No network-level rate limiting, admission, or ban system. `NetworkFireRequestGate` and `NetworkMovement` budgets bound *application* processing after decode, not packet ingress. |
| **Native decoding before validation** | ENet/RPC decoding and packet allocation occur before application validation; no exhaustive raw-packet fuzzing of the native engine path has been run. |
| **Connection churn** | Rapid connect/disconnect cycles are not characterized or bounded at the network level. |
| **Resource/log limits** | No hard log quota or retention policy; operators choose their own retention. |
| **Host trust** | A hostile host still controls normal match data and cannot be made trustworthy by validation. |
| **Native advisory coverage** | Broader native advisory/semantic coverage remains open (see `docs/M10_CLOSEOUT.md` "Explicit release holds"). |

## Hosting boundary

- **Supported today:** LAN and trusted local networks, where the operator controls the network and the participants are known.
- **Not supported:** public internet hosting, port-forwarding to the public internet, or any exposure to untrusted senders. The game's own hosting screen defaults to LAN with an explicit loopback-only option; no public-reachability claim is made.

## Operating procedure before any internet exposure (do not proceed without these)

1. Add transport security: encrypted transport and a trusted-server identity mechanism (account/certificate), or route through a VPN/private overlay that already provides them.
2. Add network-level flood/churn protection at the host boundary (rate limiting, admission control, and a ban/persistence mechanism) — not just application-layer budgets.
3. Run raw-packet fuzzing against the ENet/RPC decoding path and close the native advisory gaps (FreeType/libwebp/HarfBuzz/native coverage) for the exact shipped engine.
4. Add a hard log quota and retention policy.
5. Record cross-machine and, if internet-facing, internet-scale group-play evidence (reachability, join/rejoin, bot handoff, rotating rounds, operator removal, sustained play) — see `RELEASE_CHECKLIST.md`.
6. Re-run this assessment against the exact release candidate, and obtain owner approval for the concrete hosting/exposure action.

## Related

- `docs/SECURITY_REVIEW.md` — detailed network-hardening controls and limits.
- `docs/M10_CLOSEOUT.md` — "Internet multiplayer" release hold.
- `../PRIVACY.md` — plaintext/trust disclosure for players.
- `docs/RELEASE_CHECKLIST.md` — "Multiplayer invitations and server exposure" gates.
