# Design review 2 — Projects hub, single-page edition (screenshots-v2)

Date: 2026-11-09 · Reviewer: Designer (ollama-cloud/kimi-k3) · Type: read-only critique
Standards: shared/policies/design-standards.md (A1–A4), design-review-rubric.md (7 gates)
Prior: review-design.md (P2s and P3s re-verified below)
Code read: `web/src/next/HubView.tsx` (387 lines), `hub.ts`, `next.css` hub block
(next.css:315–343), `NextApp.tsx` redirect (:159–163), `route.ts`, retired
`ProjectsView.tsx` for the regression comparison.

## Checks run

- Read 12 of 28 supplied screenshots end-to-end (overview / tank overview / work /
  knowledge / activity / hack / redirect × desktop 1366 + mobile 375 × light + dark);
  skimmed the remainder for parity. Read 24 screenshots' axe results in
  `evidence.json` — all zero violations (supports but does not replace judgment).
- Verified prior-review fixes in code: Overview list error now has "Try again"
  (HubView.tsx:36); active tab `scrollIntoView` in the tab `<nav>` ref (HubView.tsx:101)
  plus right-edge fade mask (next.css:343) — visible in tank-knowledge-mobile
  screenshots; `pointer:coarse` ≥44px rule (next.css:342); Continue given
  `nx-chip nx-primary` (HubView.tsx:168, next.css:340); proposals link now uses
  `encodeURIComponent` (HubView.tsx:201); knowledge Remove now has `window.confirm`
  (HubView.tsx, KnowledgeTab); edit form focuses first input via `editRef`
  (HubView.tsx:159); redirect of retired `#/projects` routes (NextApp.tsx:159–163)
  confirmed visually — redirect-old screenshots show the new hub list.
- Compared retired `ProjectsView.tsx` features against the hub for lost functionality.

## Prior-review verification

| Prior item | Status |
|---|---|
| Major 1 mobile tab reachability | Fixed (scrollIntoView + fade; active "Knowledge"/"Work" visible centered in mobile shots) |
| Major 2 unrecoverable list error | Fixed ("Try again" buttons at list and workspace level) |
| Major 3 touch targets <44px | Fixed by code (next.css:342 pointer:coarse); not verifiable from screenshots, no touch emulation available |
| Minor 4 primary action | Mostly fixed — Continue is filled accent; still ordered second after Edit (HubView.tsx:167–168) |
| Minor 5 focus management | Partially fixed — focus moves into form; focus is not returned to the invoking button on Cancel/Save |
| Minor 6 slug encoding | Fixed |
| Minor 7 knowledge delete confirm | Fixed |
| Minor 8 duplicate `.nx-chip` rule | Not fixed — next.css:119 (min-height:36) vs :235 (min-height:32) both still present; 32 wins on specificity order |

## Checks NOT run

- No live keyboard walkthrough or focus-return observation (static markup + shots only).
- Manual axe myself; used supplied `evidence.json` axe output.
- Artifacts and Chats tabs not screenshotted → judged from code only.
- AgentWorkBlock not screenshotted (temp board had no linked cards) → judged from code only.
- 768px tablet and 1920px desktop breakpoints not covered by supplied shots.
- Touch-target sizes not measurable from screenshots; pointer:coarse rule assumed to
  engage (code-correct).
- GitHub CI states other than `success` and the `r.error` repo-error state not shown.

## Findings

### P1 — Blocking
None found.

### P2 — Major

1. **Retiring the old page removed all project lifecycle management: no rename, no
   delete, no archive/restore.** The hub edit form covers focus/description/vision/
   lifecycle only (HubView.tsx:160–185); the retired `ManageBar` (ProjectsView.tsx,
   ManageBar) offered rename, archive/restore, and delete with trash confirmation.
   Lifecycle "archived" exists but there is no way to delete a junk project or rename
   one from the UI, so management now requires editing store files by hand. Gate 6
   (interaction completeness — states/management actions) and gate 1.
   Fix: add rename to the existing edit form (one field + slug-warning copy), an
   Archive/Restore chip that maps to lifecycle, and a "Delete…" confirm patterned on
   the old ManageBar (explain what is and isn't touched). If deletion is deliberately
   out of scope, say so in the empty-state/import copy.

2. **Old page's curated project-record reading is gone for imported projects' core
   documents.** The old detail rendered README open items, "Key facts", and "From the
   record" inline (ProjectsView.tsx, ProjectDetail); the hub only links artifacts.
   Users who relied on inline status/open-item reading now make an extra click per
   document, and nothing on the Overview replaces the old status line for projects
   whose substance lives in the record rather than the new task store. Gate 1/6;
   mitigated because Artifacts tab + doc viewer route still work (NextApp.tsx:159).
   Fix: on Overview, if a README/index doc artifact exists, render its first
   open-items section under "Needs your attention", or at minimum pin a "Project
   record" artifact link in the statusline row.

### P3 — Minor

3. **Agent work rows are dead text; old page linked each card to the Workboard.**
   AgentWorkBlock (HubView.tsx:364–386) renders `<li class="nx-row">` spans, no link.
   Old page: `<a href="#/workboard">` per card. Also the whole block returns `null`
   while loading and when empty (`if (!cards || !cards.length) return null`) — loading,
   "board empty for this project", and success-with-cards are indistinguishable, and a
   user can't tell whether the integration exists at all.
   Fix: link rows to the Workboard (or to a filtered board view); render the section
   header with a muted "No Workboard cards linked to this project yet." empty state
   when `cards.length === 0`, keep `null` only during initial load or make loading a
   muted line like GithubBlock does.

4. **Blocked-task rows under "Needs your attention" are not links** (HubView.tsx:199–200)
   while the proposals row right below them is. Nothing to click to unblock.
   Fix: wrap each blocked row in an `nx-row` link to
   `#/hub/<slug>/work`, matching the proposals row.

5. **GitHub block error is unrecoverable in-page** (HubView.tsx, GithubBlock):
   "GitHub unavailable: …" with no retry, inconsistent with the list/workspace errors
   that gained "Try again" this round. Also no empty state for `repos = []` —
   the section renders header + footer sentence with nothing between.
   Fix: add a retry that re-invokes the fetch effect (state bump), and a
   "No repositories linked." muted line for the empty case.

6. **Duplicate `.nx-chip` definitions still both present** (next.css:119 min-height:36
   vs next.css:235 min-height:32). Carried over from prior review P3-8; the hub
   correctly did not add a third, but the ambiguity stands and :235 wins.
   Fix: consolidate to one rule (keep 36px; the pointer:coarse block overrides to 44).

7. **Focus not returned after edit form closes** (HubView.tsx:159–185): `editRef`
   focuses the input on open, but Cancel/Save leave focus on a removed node.
   Old page returned focus to the invoking button (ProjectsView.tsx `toView`).
   Fix: keep a ref to the Edit button and focus it in the setEdit(false) paths.

8. **Relative-time formatting inconsistency**: same data renders "now" on desktop
   shots and "0m"/"1m" on mobile shots (`relTime` in lib/types.ts, e.g.
   overview-mobile-light "· 0m", tank-mobile "last activity 1m"). "0m"/"1m" reads
   like broken data.
   Fix: treat <2 minutes as "now" in `relTime` (one helper change; not hub-specific
   but surfaced by the hub's dense status lines).

9. **"Suggested conversations" matching lost in retirement.** Old Conversations
   section suggested sessions matched by name (ProjectsView.tsx, Conversations);
   ChatsTab (HubView.tsx) requires manual pick from a 100-session dropdown. Name
   matching was the fast path to linking.
   Fix: reuse the old name-match heuristic to sort/flag the first few options in the
   link dropdown, or pin suggestions above it.

10. **Mobile Work tab done-row wraps awkwardly** (tank-work-mobile-dark.png): the
    struck-through title + evidence fill the row and the status `<select>` orphans on
    its own line at the left edge, visually detached from the task it controls.
    Caused by `.nx-splitrow` wrap at ≤640px (next.css:333).
    Fix: at that breakpoint give the select `align-self:flex-end` or keep title and
    select together by letting the evidence line wrap instead (`flex-basis:100%` on
    the evidence span).

## Empty-state audit (gate 6)

Covered: hub no-projects (create-or-import with safety copy), list no-match row,
In-progress empty with "Add a task" link, Recent "No activity recorded.", Knowledge
empty with explanatory copy, Work no-tasks ("Small projects can stay this way."),
Artifacts empty with import hint, no-repo GithubBlock hidden entirely (good),
Chats no-linked copy, evidence-required flow. Gaps: GitHub `repos = []`, Agent work
loading/empty collapse (finding 3), GithubBlock error retry (finding 5).

## Hierarchy: big vs weekend project

TankArena Overview reads well top-down: statusline → focus → description → primary
action (filled Continue) → attention → in-progress → GitHub (with CI tag, clearly
marked informational) → Recent. Weekend bot degrades gracefully to focus + "Add a
task" + "Project created"; no empty GitHub chrome, which is correct. One residual
hierarchy nit: Edit still precedes the primary Continue action (prior P3-4,
half-addressed); ordering Edit last would finish it.

## Gate summary (rubric)

| Gate | Result |
|---|---|
| 1 Usability | P2-1, P2-2 (management + record reading regressions) |
| 2 Visual hierarchy | Pass; P3-10, minor Edit-order nit |
| 3 Consistency | Pass (nx- tokens/components reused; primary chip added consistently) |
| 4 Accessibility | Pass with P3-7 (focus return); axe output supplied shows 0 violations; touch targets fixed in code, unverified on device |
| 5 Responsive | Pass at 375/1366 supplied; 768/1920 not inspected |
| 6 Interaction completeness | P2-1; P3-3/4/5 state gaps |
| 7 Performance/maintainability | P3-6 duplicate rule; otherwise lean |

Verdict: all three prior Major items are fixed and confirmed; no new blocking defects.
Two Major regressions in functionality lost from the retired page (project
management actions, inline record reading) should be corrected or explicitly
excepted before the retirement is declared complete. Independent Reviewer
validation still required — this review is not the acceptance gate.
