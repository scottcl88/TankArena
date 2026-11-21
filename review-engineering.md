# Engineering review — feat/persistent-projects (HEAD 4edee43)

Reviewer: reviewer agent · Date: 2026-11-09
Scope: `git diff main...HEAD` — persistent project store (SQLite), Markdown importer, REST API (`/api/pj`), and Project hub UI.

## Checks run
- `npm test` — **153/153 pass** (includes projectStore, projectApi, projectImport, hub, route tests).
- `npm run typecheck` (`tsc --noEmit`) — **clean** (EXIT 0).
- Manual reproduction of enum/evidence bypasses via a scratch script (read-only, no repo edits).
- Read `server/main.ts` auth path to confirm `/api/pj` sits behind existing auth.

## Checks not run
- `scripts/hub-e2e.mjs` (Puppeteer screenshots + axe) — not executed; it is a design-QA gate, not unit coverage.
- Full integration test against a live gateway server (no gateway available in this review context).
- Migration against the real `~/.openclaw/...` Markdown index (test used a fixture).

## Verified OK
- **Authz is enforced.** `server/main.ts:1302` rejects every non-`/api/login|logout` `/api/` path before routing, so `/api/pj` (GET/POST) is behind `authorized()`. No authz gap.
- **No cross-project context/memory leakage.** All queries are scoped by `project_id`; `buildContext` only emits `status='authoritative'` memory for the target project (test asserts `'B secret'` absent).
- **SQL is parameterized** everywhere except `backup()` (see P3) and the hardcoded-table helper in `detail()` (`t` is an internal literal, not user input).
- **Import is idempotent and read-only** to Markdown, keyed on `source_ref`; artifacts upsert; imported summaries are `proposed`, not authoritative.
- **Evidence gate works on the `task-status` path** (`setTaskStatus` requires evidence for `done`).

## Findings

### P1 — Evidence gate bypass via `addTask`
**File:line:** `server/projectStore.ts:108-117` (addTask), exposed at `server/projectApi.ts:35`.
**Requirement violated:** "Progress: computed only from task/milestone state with verified-complete evidence" (audit), and the store's own doc "A task can only become done with evidence."
**Evidence:** `addTask` accepts an arbitrary `status` and validates only membership in `TASK_STATUS` — it never enforces evidence for `'done'`. Reproduced: `addTask(p.id, {title:'fake done', status:'done'})` yields `status='done', evidence=null` and `progress() → {done:0,total:1}`. So a done task renders struck-through in the UI but is silently excluded from the done count — an internally inconsistent, user-visible state that defeats the core evidence gate.
**Fix:** In `addTask`, reject `status === 'done'` without evidence (or force `'backlog'` when no evidence). Simplest: `if (status === 'done' && !input.evidence?.trim()) throw new Error('evidence is required to mark a task done')` and accept/record an optional `evidence` field on task creation. Add a regression test mirroring the existing `done requires evidence` test but going through `addTask`.

### P2 — No runtime validation on enum fields from the API (data corruption / stranded rows)
**File:line:** `server/projectApi.ts:38` (`resolveMemory` decision), `:40` (`link` kind), `:37` (`addMemory` status).
**Requirement violated:** Durable-store integrity; typed unions imply validation that is not enforced at the boundary.
**Evidence:** Reproduced: `resolveMemory(id, 'bogus')` writes status `'bogus'` (memory then invisible to both "proposed" and "authoritative" lists, effectively stranded); `link(p.id, 'garbage-kind', 'ref1')` inserts `kind='garbage-kind'`. `addMemory` similarly accepts any `status` string. The store methods carry TypeScript union types but no runtime guard, and `body` is `any`.
**Fix:** Validate at the store boundary: `resolveMemory` accept only `'authoritative'|'rejected'`; `link` accept only `'session'|'card'|'repo'|'url'|'action'`; `addMemory` accept only `'authoritative'|'proposed'` (or omit/undefined). Throw `new Error('invalid ...')` like `MEMORY_KINDS`/`TASK_STATUS` already do, and let the existing 400 handler surface it. Add tests for each rejected value.

### P2 — `buildContext` does not bound total injected size (per-item bodies unbounded)
**File:line:** `server/projectStore.ts:182-197` (buildContext), consumed at `web/src/next/HubView.tsx:82` (`JSON.stringify(c).slice(0,4000)`).
**Requirement violated:** "Bounded brief" (audit) — bounded in item *count* only, not bytes.
**Evidence:** `knowledge` selects full `body` with `LIMIT 8`; a single authoritative memory body can be arbitrarily large and is returned in full by `/api/pj/:id/context`. The 4000-char truncation happens only client-side, so the API can still emit unbounded payloads and the assistant context boundary relies entirely on the frontend slice.
**Fix:** Bound per-item text in SQL (e.g. `substr(body,1,2000) AS body`) and/or cap total response size in `buildContext`. Keeps the brief genuinely bounded regardless of client.

### P3 — `backup()` builds `VACUUM INTO` with hand-rolled quote escaping
**File:line:** `server/projectStore.ts:220-223`.
**Requirement violated:** Defense-in-depth; parameterized SQL is the norm here.
**Evidence:** `"VACUUM INTO '" + dest.replace(/'/g, "''") + "'"` is a string-concatenated SQL statement with manual single-quote doubling — the classic injection shape. Not currently reachable from the API (`backup` has no route), so this is latent, not exploitable today.
**Fix:** Keep the escape (or switch to a filesystem copy via `VACUUM INTO ?` if node:sqlite supports parameters here), but at minimum document it as internal-only and prefer a safe alternative when `dest` ever becomes user-influenced.

### P3 — API error responses leak internal error text
**File:line:** `server/projectApi.ts:42-44`.
**Requirement violated:** Principle of least information.
**Evidence:** The catch-all returns `{ error: (err as Error).message }` for any store error, which can include SQLite/schema details and file paths. Behind auth, so low risk.
**Fix:** Return a stable generic message for unexpected errors (log the detail server-side), keeping the specific messages only for the known validation errors already thrown by the store.

### P3 — Import is not transactional and no pre-import backup (design divergence)
**File:line:** `server/projectImport.ts:13-29`.
**Requirement violated:** Audit Phase 2 says "backup DB before every migration."
**Evidence:** `importFromMarkdown` performs per-project `createProject`/`addMemory` in autocommit mode with no `BEGIN/COMMIT` and no `store.backup()` call. A mid-import failure leaves a partial import (self-heals on re-run via idempotency, so impact is low).
**Fix (optional):** Wrap the import loop in a transaction and/or call `store.backup()` before mutating, matching the stated migration contract.

## Test gaps (non-blocking)
- No regression test for the P1 `addTask(status:'done')` bypass.
- No tests asserting rejection of invalid `decision`/`link.kind`/`memory.status` values (P2).
- No test that `/api/pj` requires auth end-to-end (covered indirectly by `main.ts` logic, but the new routes have no direct HTTP-level auth assertion).
- `resolveMemory(..., 'rejected')` path and `memory-delete` of a non-existent id are not exercised in `projectApi.test.ts`.
