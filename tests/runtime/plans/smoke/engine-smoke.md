
# Engine smoke

**Status:** Active

**Last updated:** 2026-12-07

**Applies to:** The runtime review tool's own offline end-to-end test

Runs the real engine once against `mixed-committed-change` with the valid scripted curator draft and the reviewer disabled. It checks the deterministic facts a healthy engine must produce without network access: a completed run, capture matching the oracle, resolving citations, no removals, one curator call, and no reviewer call. `pytest -m engine` runs this plan and nothing else.

- `mixed-change-lifecycle` (`mixed-committed-change`, `curator-valid-mixed-change`): capture, discovery, a valid draft, publication, and persistence in one offline run.
    

```yaml review-plan
id: engine-smoke
engine: working-tree
defaults:
  provider: { mode: scripted, script: curator-valid-mixed-change }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: false }

cases:
  - id: mixed-change-lifecycle
    fixture: mixed-committed-change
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
      - provider.calls.curator: 1
      - provider.calls.reviewer: 0
      - repo_unchanged: true
```
