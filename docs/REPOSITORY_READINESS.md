# Local repository checkpoint — 2026-10-02

M8 has begun with a local Git repository on `main`, source ignore/line-ending rules, contribution and AI-assistance guidance, and private issue/PR templates. The owner supplied https://github.com/scottcl88/TankArena. GitHub confirms private visibility and owner ADMIN access. Origin now points to that repository; the reviewed baseline and updated handoff are uploaded on main; GitHub still reports private visibility and remote main matches the local commit. The initial local baseline uses the existing configured Git author identity; no identity was invented.

## Source review

The initial candidate inventory contained 294 text source/configuration/documentation files, including 112 Godot `.uid` companions. Those UIDs are source metadata and remain included. Adding this checkpoint brings the inventory to 295 files. Empty editor template directories are not tracked. `.godot`, nested `bin`/`obj`, local server settings, credentials, logs, and export output are excluded; representative paths were checked with Git's ignore rules. Only the reviewed `config/server.example.json` is a server JSON example in this baseline.

A pattern scan of source candidates found no common private-key, GitHub-token, AWS-access-key, or personal absolute user-path patterns. This is a bounded review, not a guarantee that every possible secret is detectable. Logs and test screenshots remain in ignored `.godot`; the owner's saved-address data lives outside the repository. Review `git diff --cached` and `git ls-files` before every future upload, and review history once commits exist. The internal continuation prompts and AGENTS.md are deliberately retained for private development and need another review before public visibility.

The source inventory contains project-authored code, Godot primitive scenes/materials/shader, documentation, and tests. No third-party media or competitor implementation was added. The game references the already pinned official Godot.NET.Sdk 4.7.2; test/relay projects use the .NET SDK and no additional package reference. This checkpoint does not establish public-distribution notices or select a license. Follow [LEGAL_ORIGINALITY.md](LEGAL_ORIGINALITY.md) and the M10 gate before public source, downloads, or servers.

## Validation and local history

Pinned restore, build (zero warnings/errors), gameplay tests, connection regressions, graphical editor import, and the main scene pass for this baseline. The combined M7 checks above also pass. The first local commit records this source checkpoint; its hash is available with `git log -1 --oneline`. There is no earlier Git history to audit.

## Clean-checkout evidence — 2026-10-02

A separate local Git clone of `8e04a82` started without `.godot` or test build output. It used the installed pinned tools and the existing machine-wide NuGet cache; this is a clean source checkout, not a clean Windows installation. .NET 10.0.401 restore, build (zero warnings/errors), gameplay tests, Godot .NET 4.7.2 graphical editor import and main scene pass. Connection probes pass for occupied port, version mismatch, reconnect/server stop and timeout. Graphical server-settings checks pass for bots enabled/disabled and production valid/invalid configs. Fresh graphical saved-address save/join/corrupt-file checks pass. Git status remained clean after validation; no missing source or new setup repair was required.

The initial remote had no branches. All initial history and 295 tracked files were rechecked for common credential/personal-path patterns and excluded output before upload. No new external source, asset, dependency, license choice or gameplay tuning is introduced. Post-push GitHub API and Git checks confirm private visibility, default branch main, and remote/local commit equality. Baseline plus evidence were uploaded at `658b9ea`; a following documentation commit records successful verification. The ignored validation clone is retained locally as test evidence, not uploaded.

## CI checkpoint and remaining maintenance

Owner follow-up is implemented: PR/main source guardrails, change-aware build/tests, SDK analyzers and dependency audits. Main full validation passes at https://github.com/scottcl88/TankArena/actions/runs/37045048870. Documentation-only run 37045377956 and forced manual run 37045486493 also pass; both check-status paths are verified. PR triggers are configured but an actual PR event and optional AI review integration remain unexercised. See CI.md for bounded coverage; M9 unified GUI is next.

- Pinned Windows CI is implemented and its first GitHub-hosted run passed; see [CI.md](CI.md) for scope, provenance pins, and run evidence. The M8 foundation checkpoint (private backup, contribution guidance, clean source validation, automated build/tests) is complete.
- Make any stale-instruction/dead-code cleanup separately, preserving accepted gameplay.

M7 hosting, rotation, operator, and saved-address checks pass locally. Actual separate-machine and small-group play remain unverified. License, public name, security/disclosure and release review remain M10 decisions; there is no public-release claim.
