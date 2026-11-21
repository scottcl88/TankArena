# Review: PR #30 (outcome capture) + PR #31 (GitHub panel)

Reviewed diff `66ad9a6..main` (365 lines, 9 files). Read-only; no edits/pushes/messages made.

## Scope confirmed

- #30: `web/src/next/hub.ts` (extractProposals, messageText, PROPOSAL_INSTRUCTION), `HubView.tsx` (collectFrom, nx-session-created auto-link, GithubBlock), `AssistantDock.tsx` (event dispatch).
- #31: `server/projectGithub.ts` (parseRepo, findToken, repoActivity), `server/projectApi.ts` (projectGithub), `server/main.ts` (route), `web/src/lib/api.ts` (pjGithub), `HubView.tsx` (GithubBlock).

## Verified-good (evidence)

- **Token never returned/logged.** Token is read server-side (`findToken`), attached only as `Authorization: Bearer …` header, never in URL/query, never in `out` body. Error path sets `out.error = 'GitHub ' + r.status` only (no headers). Test `projectGithub.test.ts` asserts `!JSON.stringify(r).includes('SECRET')` and `seen.every(([,a]) => a === 'Bearer SECRET')`.
- **No SSRF.** `parseRepo` (`projectGithub.ts:16-19`) anchors `^https://github\.com/`, restricts owner/repo to `[A-Za-z0-9_.-]`, rejects path traversal (`../../x` → null, tested). The fetch URL is always `https://api.github.com/repos/<validated owner/repo>` + fixed suffix; no user string reaches the host/port. Invalid refs short-circuit to an `error` field, never a fetch.
- **Proposals can only become `proposed` via this feature.** `collectFrom` hardcodes `status: 'proposed'` (`HubView.tsx:302`). `extractProposals` validates `kind` against `PROPOSAL_KINDS`, drops invalid/empty titles, truncates title to 200 / body to 2000 (`hub.ts`). `buildContext` injects only `status='authoritative'` memory as knowledge; `proposed` only bumps `pendingProposals` count (`projectStore.ts:186-190`). So chat-derived content never becomes authoritative fact without explicit `resolveMemory`.
- **Route ordering.** `GET /api/pj/:id/github` is registered before the catch-all `GET /api/pj(?:/(.*))?` and `routes.find` picks the first match (`main.ts:1029-1032`, `main.ts:1316`).
- **Cache/error.** Errors are not cached (`if (!out.error) cache.set(...)`), failures degrade to `error` field, CI block has its own inner try/catch. 60s TTL.

## Findings

### P1 — none.

### P2

**1. Auto-link and session cache are keyed by project *name*, not id — same-named projects collide.**
- `HubView.tsx:103` — `if (label === 'Project: ' + d.project.name)` matches the session-created event by name.
- `AssistantDock.tsx:47-50` — the localStorage map `KEY = 'nx-assistant-sessions'` is keyed by `context.label` = `'Project: ' + name`.
- `createProject` enforces slug uniqueness only, not name (`projectStore.ts:82-84`); two projects can share a name (slugs `foo` / `foo-2`).
- Effect: with two projects named "Foo", opening project B reuses project A's cached session key (localStorage hit), sends B's context into A's session, and the `nx-session-created`/auto-link can attach the session to the wrong project.
- Fix: key by the stable project id (or slug). Pass `id` through the event (`detail: { id: d.project.id, key }`) and through `AssistantDock`'s context so both the localStorage key and the auto-link match on `id`/`slug`, not `name`.

**2. `addMemory` accepts `status: 'authoritative'` at the API boundary with no review/evidence gate (defense-in-depth).**
- `projectStore.ts:128-136` and route `POST /api/pj/:id/memories` (`projectApi.ts:38`) forward the body straight to `addMemory`, which allows `status: 'authoritative'` with no gate (unlike tasks, which require evidence for `done`).
- The new feature path is safe (hardcodes `proposed`), but the "only proposed, never authoritative" guarantee is enforced **only in the frontend**, not at the API. Any client can POST `{kind:'decision', title:'x', status:'authoritative'}` and it becomes injectable fact in `buildContext`.
- This is pre-existing (projectStore.ts unchanged in these PRs), so not a regression, but it undercuts the safety claim this feature relies on. Fix: remove `authoritative` from `addMemory`'s accepted statuses and force authoritative to flow only through `resolveMemory(id, 'authoritative')` (the human-review path).

### P3

**3. Server has no length bounds on memory title/body.** `extractProposals` truncates (200/2000), but `addMemory` (`projectStore.ts:134-136`) stores `m.title`/`m.body` verbatim. Any direct API call can persist arbitrarily large strings. Defense-in-depth: cap title (~200) and body (~2000) server-side to match.

**4. `findToken` token regex and selection are fragile.** `projectGithub.ts:27` — `/oauth_token:\s*["']?([A-Za-z0-9_]+)/` truncates at the first `-` (or other char) if a PAT contains one, and returns the *first* match across all subdirectories of `credentials/github/personal` (arbitrary `readdirSync` order) — wrong account or broken token on multi-account hosts. Fix: reuse the documented `shared/scripts/git-credential-openclaw-github` helper rather than re-reading `hosts.yml`, or anchor the token pattern and select deterministically.

**5. Unbounded in-memory cache.** `projectGithub.ts:35` module-level `Map` keyed by repo with a 60s TTL is never evicted; many distinct repos grow the map indefinitely for the process lifetime. Fix: cap size (LRU) or delete expired entries on access.

**6. Invalid repo ref echoed verbatim.** `repoActivity` returns `{ repo: ref, error: 'Not a github.com repository URL' }` (`projectGithub.ts:39`) — the raw user-supplied string is reflected into the response and rendered in `GithubBlock` (`HubView.tsx:350`). React escapes it (no XSS), so low risk, but prefer returning the sanitized/empty repo instead of the raw input.

**7. Minor.** `parseRepo` rejects URLs with a query string (e.g. `https://github.com/a/b?tab=readme`) because of the `$` anchor; a pasted URL with query params shows "Not a github.com repository URL". Optional: allow a trailing query/fragment.

## Test gaps (checks not run / coverage missing)

- **No test for auto-link** (`nx-session-created` → `pjPost links`) or the same-name collision (P2#1).
- **No test for `projectGithub` route handler** in `projectApi.ts`: 404 for missing project, and filtering links to `kind='repo'` only (the SQL path is untested).
- **No test for `extractProposals` bounds** (title 200 / body 2000 truncation) or non-string body → `''`.
- **No test for `addMemory`** status gate / length bounds (server-side).
- `parseRepo` untested cases: single-segment `github.com/a`, non-https scheme, missing scheme, trailing slash, uppercase host, query string.
- No test for cache eviction / concurrent same-repo requests (in-flight dedup absent — two simultaneous requests double-fetch).
- `GithubBlock` / `collectFrom` rendering has no component test.

## Checks run

- Read full diff and source: `projectGithub.ts`, `projectApi.ts`, `projectStore.ts`, `projects.ts`, `main.ts` (route order), `hub.ts`, `HubView.tsx`, `AssistantDock.tsx`, `route.ts`, `projectImport.ts`, `projectGithub.test.ts`, `hub.test.ts`.
- Confirmed route matching order (`routes.find`, first-match).
- Confirmed `collectFrom` dedup refreshes via `run → reload()` (so cross-chat dedup is correct; earlier stale-memory concern is not a bug).
- Confirmed repo-link creation path: `projectImport.ts` only imports `card`/`session` links today — **no UI/import currently creates a `repo` link**, so `GithubBlock` is inert until a repo link is added (not a defect, but means P1 SSRF path is exercised only via direct `POST /api/pj/:id/links {kind:'repo', ref:...}`).

## Checks not run

- Did not execute the test suite (`node --test`) — reviewed source/tests statically.
- Did not verify live GitHub auth/token file contents (read-only, no token access).
- Did not run the app or component-render the new UI.

Model: ollama-cloud/deepseek-v4-pro.
