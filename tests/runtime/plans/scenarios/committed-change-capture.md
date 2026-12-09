
# Committed change capture

**Status:** Active

**Last updated:** 2026-12-07

**Applies to:** Committed work on the `mixed-committed-change` fixture and on six pinned public pull requests

Runs the real engine, scripted only, on committed changes: the fixture, three small pull requests, and three larger ones. Every case checks the deterministic half of the review: a completed run, captured paths matching the Git oracle, every citation resolving to frozen content, exactly one provider call, and a repository left unchanged. Five cases use the `curator-minimal-any` draft, which cites only the binder's first node, so they check repository and pipeline facts rather than the published reading model. `mixed-change-small-fix` uses the valid `curator-valid-mixed-change` draft and pins the cited after-side paths.

Each cloned case prepares a bare clone at the pinned head with the base commit as the comparison target. The clone cache is shared across the suite, so only the first run pays for the network.

- `mixed-change-small-fix` (`mixed-committed-change`, `curator-valid-mixed-change`): the parser gains an empty-name guard and its caller adapts. The draft cites both changed files on the after side; `src/nonce.ts` is not cited and draft validation removes nothing.
- `flask-autoescape` (pallets/flask #6013): autoescape selection stops considering extension case, plus a changelog line (+6/−1).
- `gin-tree-fix` (gin-gonic/gin #4819): eight lines in `tree.go` plus a 97-line regression test (+105/−0), so most added lines are test code.
- `gin-query-method` (gin-gonic/gin #4806): HTTP QUERY support across six files (+152/−4), adding the method constant, the routes interface, and the shortcut.
- `pytest-doctest` (pytest-dev/pytest #15033): the fix that stops doctest option flags leaking between docstrings (+91/−3), with source and tests in different directories.
- `ky-max-response` (sindresorhus/ky): the `maxResponseSize` option threaded through the client across 15 files (+801/−25).
- `ky-merged-pr` (sindresorhus/ky): the same squash-merged `maxResponseSize` commit against its parent, checked for capture alone.
    

```yaml review-plan
id: committed-change-capture
engine: working-tree
defaults:
  provider: { mode: scripted, script: curator-minimal-any }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: false }
  deadlines: { run: 300 }

cases:
  - id: mixed-change-small-fix
    fixture: mixed-committed-change
    provider: { mode: scripted, script: curator-valid-mixed-change }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - citations: resolve
      - removals.count: 0
      - provider.calls: 1
      - repo_unchanged: true
      - contains: { in: readingModel.citations, item: { path: src/parse-name.ts, side: after } }
      - contains: { in: readingModel.citations, item: { path: src/label.ts, side: after } }
      - lacks: { in: readingModel.citations, item: { path: src/decoy.ts } }

  - id: flask-autoescape
    repository:
      clone: https://github.com/pallets/flask.git
      base: 06ea505ce2b2042af26e96d35ebf159af7c0869d
      head: dcbede0cb00df32e7f1895e19e37d5f40a75d1f6
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - citations: resolve
      - provider.calls: 1
      - repo_unchanged: true

  - id: gin-tree-fix
    repository:
      clone: https://github.com/gin-gonic/gin.git
      base: d8f2d588d7573b3438cfc95b7a47f9ec8966273c
      head: 3b08cd7235bd5ad2f055aa9e38135f111f6c5926
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - citations: resolve
      - provider.calls: 1
      - repo_unchanged: true

  - id: gin-query-method
    repository:
      clone: https://github.com/gin-gonic/gin.git
      base: 05b14df992a31fe8ff567338bb6c934f1aa3872f
      head: b1f77cf536154f67e3332fc5d0965b891be86606
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - citations: resolve
      - provider.calls: 1
      - repo_unchanged: true

  - id: pytest-doctest
    repository:
      clone: https://github.com/pytest-dev/pytest.git
      base: 6a9ba0f02f827a54cff6ab4da0dddecd65444ff6
      head: f9554ee56d264da285f3951ebfdf6f1d59ba4077
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - citations: resolve
      - provider.calls: 1
      - repo_unchanged: true

  - id: ky-max-response
    repository:
      clone: https://github.com/sindresorhus/ky.git
      base: 071a9b97d3d149a576c91e0b92532f11aab456c5
      head: 0d59458a0a58e1c3d7c6db0ab17ed5c7cd671e47
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - citations: resolve
      - provider.calls: 1
      - repo_unchanged: true

  - id: ky-merged-pr
    repository:
      clone: https://github.com/sindresorhus/ky.git
      base: 071a9b97d3d149a576c91e0b92532f11aab456c5
      head: 0d59458a0a58e1c3d7c6db0ab17ed5c7cd671e47
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - repo_unchanged: true
```
