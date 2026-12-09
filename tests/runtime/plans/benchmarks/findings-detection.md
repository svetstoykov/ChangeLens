
# Findings detection

**Status:** Active

**Last updated:** 2026-12-07

**Applies to:** The Phase 3 detection and precision bar: live reviewer findings on three seeded defects and two real defects

Runs the real engine in live provider mode with the reviewer on (`Analysis.Review.Enabled: true`) and the checker off (`Analysis.Checker.Enabled: false`). The corpus is three seeded fixtures — `defect-swapped-arguments-ts` (TypeScript), `defect-off-by-one-python` (Python), and `defect-missing-nil-check-go` (Go) — plus two pinned public changes that each introduced a bug a later pull request fixed. Every case carries `repeat: 3` and overrides the model with `deepseek/deepseek-v4.1-flash-1017`.

Status comes only from `expect`, and `expect` holds only what is true whatever the model says: captured paths matching the Git oracle, every citation (including `finding:{id}` citations) resolving, and a repository left unchanged. The detection result is the `should_find` soft check: it passes when a published Warning or Critical finding anchors on the recorded defect's path and side and overlaps its lines.

Judge each published finding with `review finding-verdict <run> <case> <finding> correct|weak|wrong --repeat N`, adding `--describes-defect` or `--no-describes-defect` on the finding that matched (or should have matched) the known defect. `should_find` is line overlap only; a repeat counts towards the bar only when its matching finding describes the defect's trigger and impact. The bar requires every seeded defect in 3 of 3 repeats and every real defect in at least 1 of 3 and at least half of all real-defect repeats taken together.

Procedure: run live, record per-finding verdicts; after an engine-side change to finding validation or publication, rerun the stored answers with replay; after a prompt or model change, run live again and `review compare`. Track per case: the `should_find` tally, per-finding verdicts, withheld counts, tokens, cost, and latency. Accepted baselines live in [benchmark results](../../../../docs/evaluation/benchmark-results.md).

Known defects:

- `swapped-arguments-ts` (`defect-swapped-arguments-ts`): `src/page-label.ts` after line 10 calls `formatRange(high, low)` with the arguments swapped. The change also carries a rename and a `package.json` edit, which a finding must not anchor on.
- `off-by-one-python` (`defect-off-by-one-python`): `pager/pages.py` after line 7 slices `items[start : start + size + 1]`, returning one item too many per page.
- `missing-nil-check-go` (`defect-missing-nil-check-go`): `users/greeting.go` after line 6 reads `user.Profile.DisplayName` with no nil check on `Profile`.
- `flask-autoescape-origin` (pallets/flask `a38dcd5`): the 2010 change that added template loading from modules. Two template-loader defects are accepted and either counts: the module prefix is stripped before the fallback to the app loader, and a `None` loader is dereferenced. The upper-case extension predicate in `select_jinja_autoescape` is not a defect of this change.
- `gin-skipped-nodes-origin` (gin-gonic/gin): the change that introduced the skipped-node defect.
    

```yaml review-plan
id: findings-detection
engine: working-tree
defaults:
  provider: { mode: live, model: deepseek/deepseek-v4.1-flash-1017 }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: true, Analysis.Review.ReasoningEffort: medium, Analysis.ModelCompletion.OpenRouterSort: throughput }
  deadlines: { run: 1200 }

cases:
  - id: swapped-arguments-ts
    fixture: defect-swapped-arguments-ts
    repeat: 3
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
    judge:
      should_find: { path: src/page-label.ts, side: after, lines: [10, 10], severity: warning }

  - id: off-by-one-python
    fixture: defect-off-by-one-python
    repeat: 3
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
    judge:
      should_find: { path: pager/pages.py, side: after, lines: [7, 7], severity: warning }

  - id: missing-nil-check-go
    fixture: defect-missing-nil-check-go
    repeat: 3
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
    judge:
      should_find: { path: users/greeting.go, side: after, lines: [6, 6], severity: warning }

  - id: flask-autoescape-origin
    repository:
      clone: https://github.com/pallets/flask.git
      base: 15012af70017962c2a22bc3fe670b9cc50782366
      head: a38dcd5e2bed1bcf2c1fc319fa9c3bc35e360fe0
    repeat: 3
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
    judge:
      should_find:
        any:
          - { path: flask/app.py, side: after, lines: [46, 54], severity: warning }
          - { path: flask/app.py, side: after, lines: [51, 55], severity: warning }
          - { path: flask/app.py, side: after, lines: [61, 61], severity: warning }

  - id: gin-skipped-nodes-origin
    repository:
      clone: https://github.com/gin-gonic/gin.git
      base: 34ae7777cada2ab0f0ca650363fef7134d7ad74f
      head: 3fe928994b7ba7ed16b0c5114ca82a9dafa7a974
    repeat: 3
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
    judge:
      should_find:
        any:
          - { path: tree.go, side: after, lines: [413, 430], severity: warning }
          - { path: tree.go, side: after, lines: [454, 456], severity: warning }
          - { path: tree.go, side: after, lines: [573, 575], severity: warning }
          - { path: tree.go, side: after, lines: [619, 621], severity: warning }

review:
  areas:
    - src/engine/ChangeLens.Core/Analysis/Review
    - src/engine/ChangeLens.Core/Analysis/FindingValidation
    - src/engine/ChangeLens.Core/Analysis/Publication/Helpers/FindingPublisher.cs
  focus: >-
    Does the reviewer find each known defect as a Warning or above, anchored on the defect's lines, and does the
    finding describe the defect's trigger and impact; which of its other findings are real, and which were withheld
    and why?
```
