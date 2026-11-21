# Design review — Persistent Projects hub (feat/persistent-projects @ 4edee43)

Date: 2026-11-09 · Reviewer: Designer (ollama-cloud/kimi-k3) · Type: read-only critique
Standards: shared/policies/design-standards.md (v1.0), design-review-rubric.md (v1.0)
Context: phase1-audit.md (UX direction: quiet density, attention-first overview)

Note: screenshots predate a small CSS polish commit; findings are cross-checked against
HEAD code, and anything the polish commit already addressed is excluded.

## Checks run

- Read all 24 supplied screenshots (overview / TankArena overview / work / knowledge /
  activity / Weekend-hack overview × desktop 1200px + mobile 375px × light + dark).
- Read `web/src/next/HubView.tsx` (298 lines), `web/src/next/hub.ts`, the full
  `next.css` diff, and token/focus rules in the existing shell CSS.
- Verified token contrast math by value: `--text-3 #6b6b65` and `--warn #8a5300` on
  near-white ≥ 5:1; dark `--text-3 #9a9aa3`, `--warn #e0a84a` on near-black ≥ 7:1 — pass.
- Verified global `:focus-visible` outline exists (next.css:11) and hub uses native
  links/buttons/selects, so keyboard operability + focus indicator are inherited — pass.
- Verified page bottom padding (`.nx-main > .nx-page { padding-bottom:72px }`,
  next.css:171) so the sticky composer does not occlude hub content — pass.
- Empty states confirmed in code: hub empty (`nx-empty`), work/knowledge/activity/
  artifacts/chats per-tab empties all present — A3 mostly satisfied.

## Checks NOT run

- No live keyboard walkthrough (Tab order, focus return) — judged from markup only.
- No axe or automated scan; contrast computed only for tokens actually used in view.
- No screenshots at 768px tablet, or of the Artifacts and Chats tabs at any width —
  those states were not visually inspected.
- Server files (projectStore/projectImport/projectApi) not reviewed (out of design scope).

## What works (preserve)

- Attention-first overview matches the audit's UX direction: blocked + proposals
  surfaced above progress; no invented health scores.
- Evidence-required gate before marking a task done (WorkTab) enforces the
  "progress only from verified evidence" principle in the audit — good.
- "Proposed — not yet trusted" separated from authoritative knowledge with explicit
  Accept/Reject — exactly the proposal-review model the audit specifies.
- Segmented filter, search filter, import-safety copy, and both themes render cleanly;
  light/dark parity is good with no unreadable text observed at the two widths given.

## Findings

### P1 — Blocking
None found.

### P2 — Major

1. **Active tab invisible on mobile; Activity/Chats unreachable without an invisible
   scroll.** Evidence: `tank-activity-mobile-dark.png` shows only Overview–Artifacts,
   with the active "Activity" tab off-screen and no affordance (fade/arrow/scrollbar)
   that more tabs exist. `.nx-tabs` has `overflow-x:auto` (next.css hub block) but
   nothing scrolls the active tab into view.
   Fix: in `HubView.tsx` Workspace nav (~line 100), add `scrollIntoView({inline:'nearest'})`
   on the active tab via a ref/effect on `section` change, and add a right-edge fade
   or `scroll-snap` + visible overflow cue in the `.nx-tabs` rule.

2. **Failed list load is a dead end.** `HubView.tsx` Overview (line ~36): when
   `pjList()` rejects and `list` stays null, the UI shows only
   "Projects unavailable: {error}" with no retry. Violates A3 (errors recoverable).
   Fix: render a "Try again" button that calls `load()` next to the error; keep the
   empty state distinct from the error state.

3. **Touch targets below 44px on touch surfaces.** Shared `.nx-chip` is redefined at
   next.css:235 with `min-height:32` (the :119 definition says 36 — the duplicates
   conflict and 32 wins), and `.nx-seg button` is 32px. The hub's primary actions
   (Create, Accept/Reject, Link, status selects) are all chips. Violates A1 touch
   target guidance at 375px. Note: this is an inherited shell pattern, not introduced
   by this diff, but the hub multiplies its exposure.
   Fix: in a `@media (pointer:coarse)` block raise `.nx-chip`, `.nx-seg button`, and
   hub `<select>`s to ≥44px; and de-duplicate the two `.nx-chip` definitions.

### P3 — Minor

4. **Primary action not visually primary.** On the project overview, "Continue with
   assistant" is the dominant next step (per the audit's continuity goal) but is
   styled identically to "Edit" and ordered second. A4.
   Fix (HubView.tsx OverviewTab): order Continue → Catch me up → Edit, and give
   Continue an accent/filled style (e.g. `nx-chip primary`).

5. **Focus management in inline forms.** Clicking "Edit" swaps to the edit form with
   no `autoFocus`/focus move, and Save/Cancel does not return focus to the Edit button
   — keyboard users lose position. A1 (focus management). Same pattern in WorkTab's
   evidence form (which does use `autoFocus` on the input — replicate that).
   Fix: focus the first field on open; on close, return focus to the invoking button
   (store a ref to it).

6. **Inconsistent slug encoding.** Overview link to knowledge tab uses
   `'#/hub/' + p.slug + '/knowledge'` (HubView.tsx, "Needs your attention" proposals
   row) while all other hub links use `encodeURIComponent(p.slug)`. A slug with
   spaces/special chars breaks that one link.
   Fix: use `encodeURIComponent(p.slug)` there too.

7. **Destructive action with no confirm or undo.** Knowledge "Remove" deletes
   authoritative knowledge immediately (KnowledgeTab). It's honest but irreversible.
   Fix: either a lightweight confirm ("Remove 'X' from project knowledge?") or move
   it to `rejected` status so it can be recovered — the latter fits the store model
   better.

8. **Duplicate `.nx-chip` rule** (next.css:119 vs :235) — unrelated to this branch but
   creates exactly the min-height ambiguity in finding 3. Fix by consolidating to a
   single definition. (Also noted here because the hub CSS should not add a third.)

## Gate summary (rubric)

| Gate | Result |
|---|---|
| 1 Usability | Pass with P2-2, P2-1 |
| 2 Visual hierarchy | Pass; P3-4 polish |
| 3 Consistency | Pass (reuses nx- tokens/components) |
| 4 Accessibility | P2-3, P3-5; focus/semantics otherwise sound |
| 5 Responsive | P2-1; 768px unverified |
| 6 Interaction completeness | P2-2; states otherwise covered |
| 7 Performance/maintainability | Pass; P3-8 dedupe |

Verdict: no blocking defects; three Major items (mobile tab reachability, unrecoverable
list error, touch targets) should be fixed before declaring the UI task complete.
Per the rubric, independent Reviewer validation is still required — this review is
not the acceptance gate.
