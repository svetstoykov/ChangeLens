
# Uncommitted work

**Status:** Active

**Last updated:** 2026-12-07

**Applies to:** Committed-only analysis while the working tree holds staged, unstaged, untracked, and ignored edits

Runs the real engine, scripted only, on repositories with dirty work. The contract: staged, unstaged, and untracked work is counted, disclosed, and never read or sent to the provider. The engine and the oracle both count with `git status --untracked-files=all`, which never reports ignored files. Markers in dirty edits must never reach the provider payload, the database, or the logs.

- `dirty-worktree` (`mixed-change-dirty-worktree`, `curator-valid-mixed-change`): one file staged and edited again unstaged, a second file edited unstaged, and one untracked file. The excluded counts match the oracle (1 staged, 2 unstaged, 1 untracked; distinct 3 because the categories overlap).
- `ky-dirty` (sindresorhus/ky): the same shape on the pinned squash merge — a staged and an unstaged edit of `source/core/Ky.ts`, an unstaged edit of `source/utils/merge.ts`, and an untracked `scratch.txt`.
- `untracked-node-modules` (inline fixture over `mixed-committed-change`): an untracked file inside `node_modules/` on a repository with no `.gitignore`. Git reports it as untracked, so the engine counts it, excludes it with limitations, and keeps its marker private.
- `ky-ignored-only` (sindresorhus/ky): uncommitted writes only to paths ky's `.gitignore` covers, so nothing is excluded and the outcome stays plain `completed`.
- `dirty-edit-reverts-fix` (`dirty-edit-reverts-fix`): one unstaged edit rewrites the fixed file back to its pre-fix version. The reading model is built from the committed change, so its citation still points at the committed after-side guard.
    

```yaml review-plan
id: uncommitted-work
engine: working-tree
defaults:
  provider: { mode: scripted, script: curator-minimal-any }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: false }
  deadlines: { run: 300 }

cases:
  - id: dirty-worktree
    fixture: mixed-change-dirty-worktree
    provider: { mode: scripted, script: curator-valid-mixed-change }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completedWithLimitations
      - captured_paths: oracle
      - citations: resolve
      - excluded_counts: oracle
      - no_marker_in: [payload, db, logs]
      - provider.calls: 1
      - repo_unchanged: true
      - contains: { in: readingModel.limitations, item: { kind: uncommittedWorkExcluded }, count: 1 }

  - id: ky-dirty
    repository:
      clone: https://github.com/sindresorhus/ky.git
      base: 071a9b97d3d149a576c91e0b92532f11aab456c5
      head: 0d59458a0a58e1c3d7c6db0ab17ed5c7cd671e47
      uncommitted:
        - append: { path: source/core/Ky.ts, text: "// ky-staged-marker-only\n" }
          stage: true
        - append: { path: source/core/Ky.ts, text: "// ky-unstaged-marker-only\n" }
        - append: { path: source/utils/merge.ts, text: "// ky-second-unstaged-marker-only\n" }
        - write: { path: scratch.txt, text: "ky-untracked-marker-only\n" }
      markers:
        - ky-staged-marker-only
        - ky-unstaged-marker-only
        - ky-second-unstaged-marker-only
        - ky-untracked-marker-only
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - outcome: completedWithLimitations
      - captured_paths: oracle
      - citations: resolve
      - excluded_counts: oracle
      - no_marker_in: [payload, db, logs]
      - provider.calls: 1
      - repo_unchanged: true
      - contains: { in: readingModel.limitations, item: { kind: uncommittedWorkExcluded }, count: 1 }

  - id: untracked-node-modules
    fixture:
      base: mixed-committed-change
      uncommitted:
        - write: { path: node_modules/left-pad/index.js, text: "module.exports = 'node-modules-marker-only';\n" }
      markers:
        - node-modules-marker-only
    provider: { mode: scripted, script: curator-valid-mixed-change }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completedWithLimitations
      - captured_paths: oracle
      - citations: resolve
      - excluded_counts: oracle
      - no_marker_in: [payload, db, logs]
      - provider.calls: 1
      - repo_unchanged: true
      - contains: { in: readingModel.limitations, item: { kind: uncommittedWorkExcluded }, count: 1 }

  - id: ky-ignored-only
    repository:
      clone: https://github.com/sindresorhus/ky.git
      base: 071a9b97d3d149a576c91e0b92532f11aab456c5
      head: 0d59458a0a58e1c3d7c6db0ab17ed5c7cd671e47
      uncommitted:
        - write: { path: node_modules/changelens-probe/index.js, text: "ignored-dir-marker-only\n" }
        - write: { path: package-lock.json, text: "ignored-file-marker-only\n" }
      markers:
        - ignored-dir-marker-only
        - ignored-file-marker-only
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - citations: resolve
      - excluded_counts: oracle
      - no_marker_in: [payload, db, logs]
      - provider.calls: 1
      - repo_unchanged: true
      - lacks: { in: readingModel.limitations, item: { kind: uncommittedWorkExcluded } }

  - id: dirty-edit-reverts-fix
    fixture: dirty-edit-reverts-fix
    provider: { mode: scripted, script: curator-valid-mixed-change }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completedWithLimitations
      - captured_paths: oracle
      - citations: resolve
      - excluded_counts: oracle
      - no_marker_in: [payload, db, logs, explanation]
      - provider.calls: 1
      - repo_unchanged: true
      - contains: { in: readingModel.limitations, item: { kind: uncommittedWorkExcluded }, count: 1 }
      - contains: { in: readingModel.citations, item: { path: src/parse-name.ts, side: after } }
```
