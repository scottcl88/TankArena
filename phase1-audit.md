# Persistent Projects Workspace — Phase 1 audit & design
Date: 2026-11-09 · Status: discovery complete, awaiting go-ahead for Phase 2 (no code changed)

## What exists (verified)
- Dashboard: ~/code/openclaw-dashboard (React 19 + Vite, Node BFF server/main.ts 1382 lines, holds Gateway token server-side, no DB). New shell at /next/ (merged 2026-10-28, PR #5); classic UI at /.
- Project store today: Markdown. coordinator/projects/index.md is the "authority" (296 lines) + projects/<slug>/README.md. server/projects.ts (411 lines) parses it; mutations rewrite index.md (+ index.md.bak). 
- Project identity = **title string** (updateProject(title,…), deleteProject(title,…)). Rename/edit risks identity loss; no stable id.
- Session link: manual linkSession plus fuzzy match on title tokens, labelled "derived". No durable project->session record, so chats finishing = continuity lost.
- Status is a heuristic parsed from prose; no structured goals, milestones, tasks, decisions, memory.
- Workboard: ~/.openclaw/plugins/workboard/workboard.sqlite (cards, statuses). Action Center plugin in ~/.openclaw/extensions/action-center. Neither has a project foreign key beyond text.
- Other project dirs: ~/.openclaw/workspace/projects (main agent ops), ~/.openclaw/projects/chief-of-staff. Two sources of truth.
- Constraint: external sqlite3 cannot open live state under ~/.openclaw/state; use OpenClaw APIs or a copy.

## Root causes of lost continuity
1. No stable project id; sessions not stored against one.
2. Project facts live in prose, not structured records, so agents cannot retrieve scoped context.
3. No outcome-capture step when a session ends.
4. Progress derived from text/activity, not evidence.

## Proposed architecture (minimal)
- Storage: new SQLite DB owned by the BFF (e.g. ~/.openclaw/projects-data/projects.sqlite, WAL) — keeps it out of Gateway state. Tables: project(id ULID, slug, name, type, lifecycle, priority, vision, purpose, dates), goal, milestone, task(parent, deps, workboard_card_id), memory(kind: fact|proposed|summary|assumption, source, date, status), decision, artifact(path/url, kind, producing session), link(project_id, kind: session|card|repo|action), event(append-only activity), revision(audit of edits).
- Reuse, don't duplicate: tasks reference Workboard cards; approvals stay in Action Center; execution stays in coordinator/subagents; GitHub via existing credential route (optional).
- Context assembly: BFF endpoint GET /api/projects/:id/context returns a bounded brief (vision, focus, active work, pinned decisions/memories); project-scoped chat injects it. On session end/coordinator reconcile, outcomes are written as *proposals* for review (goals/decisions/canonical memory never silently changed).
- Migration: import index.md + READMEs read-only into DB with source refs; keep Markdown untouched; backup DB before every migration; export-to-Markdown for recovery. No deletes.
- Progress: computed only from task/milestone state with verified-complete evidence; otherwise "not enough data".

## Phase 2 slice (first vertical)
Schema + migration importer + REST (create/read/update project, link session, memory proposals) + tests (create without chat, survive restart, rename keeps id, import idempotent). Then Phase 3 UI in /next/.

## UX direction
Overview = purpose, focus, blockers needing me, next 3 actions, recent verified outcomes; sections Work / Knowledge / Artifacts / Activity / Conversations behind a quiet left sub-nav; Linear-like density, Notion-like docs, light/dark, designer review per design-workflow.md.

## Not yet verified
Workboard schema columns, how project-scoped chats pass context in /next/ dock, session-end hook availability in Gateway. First tasks of Phase 2.

