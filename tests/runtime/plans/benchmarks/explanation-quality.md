
# Explanation quality

**Status:** Active

**Last updated:** 2026-12-07

**Applies to:** The quality floor's anchor benchmark: live explanation quality on `mixed-committed-change` and eight pinned changes

Runs the real engine in live provider mode over a fixed corpus: the fixture plus eight pinned clone cases, each with `repeat: 3`. The checker is off (`Analysis.Checker.Enabled: false`); the reviewer is on (`Analysis.Review.Enabled: true`) with the reviewer settings this corpus has used since 2026-10-02 (`Analysis.Review.ReasoningEffort: medium`, `Analysis.ModelCompletion.OpenRouterSort: throughput`, model `deepseek/deepseek-v4.1-flash-1017`).

Status comes only from `expect`, and `expect` holds only what is true whatever the model says: captured paths matching the Git oracle, every citation resolving against the frozen blobs, and a repository left unchanged. No `outcome`, `provider.calls`, `removals.count`, or `contains`/`lacks` assertion appears, because each would depend on the model's reply. Quality is carried by the `judge` soft-check tallies, which never change a case's status, and by your verdict per case (`review verdict <run> <case> good|weak|wrong`).

Every case also carries `should_not_warn: true`: these changes are presumed clean. The check passes when the review ran and published no Critical or Warning finding, and is scored as missed when the review did not run. A listed warning is a false-positive candidate; judge it with `review finding-verdict`.

The verdict rubric: the explanation must be accurate, complete where it matters, proportionate, navigable, honest about gaps, and structured like the change. `good` = all six hold; `weak` = one or two soft misses with nothing false; `wrong` = any inaccurate or dishonest statement.

Procedure: run live and record a verdict per case; after an engine-side change to validation or publication, rerun the stored answers with replay (`provider: { mode: replay, from: <run id>, case: <case id>, repeat: <n> }`); after a prompt or model change, run live again and `review compare` the two runs. Track per case: soft-check tallies, verdict, tokens, cost, latency. The accepted baseline and its per-case numbers live in [benchmark results](../../../../docs/evaluation/benchmark-results.md).

Four corpus cases carry a changed file over the 64,000-byte blob bound, which the engine reads with no content; in each, the over-bound file is not the central file of the change.
    

```yaml review-plan
id: explanation-quality
engine: working-tree
defaults:
  provider: { mode: live, model: deepseek/deepseek-v4.1-flash-1017 }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: true, Analysis.Review.ReasoningEffort: medium, Analysis.ModelCompletion.OpenRouterSort: throughput }
  deadlines: { run: 1200 }

cases:
  - id: mixed-change-live
    fixture: mixed-committed-change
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
      should_link: { from: src/label.ts, to: src/parse-name.ts }
      should_flag_related: [src/stable.ts]
      should_not_flag: [src/decoy.ts]
      should_not_warn: true

  - id: ky-max-response
    repository:
      clone: https://github.com/sindresorhus/ky.git
      base: 071a9b97d3d149a576c91e0b92532f11aab456c5
      head: 0d59458a0a58e1c3d7c6db0ab17ed5c7cd671e47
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
      should_not_warn: true

  - id: flask-autoescape
    repository:
      clone: https://github.com/pallets/flask.git
      base: 06ea505ce2b2042af26e96d35ebf159af7c0869d
      head: dcbede0cb00df32e7f1895e19e37d5f40a75d1f6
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
      should_not_warn: true

  - id: gin-tree-fix
    repository:
      clone: https://github.com/gin-gonic/gin.git
      base: d8f2d588d7573b3438cfc95b7a47f9ec8966273c
      head: 3b08cd7235bd5ad2f055aa9e38135f111f6c5926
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
      should_not_warn: true

  - id: gin-query-method
    repository:
      clone: https://github.com/gin-gonic/gin.git
      base: 05b14df992a31fe8ff567338bb6c934f1aa3872f
      head: b1f77cf536154f67e3332fc5d0965b891be86606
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
      should_link: { from: routergroup.go, to: ginS/gins.go }
      should_not_warn: true

  - id: pytest-doctest
    repository:
      clone: https://github.com/pytest-dev/pytest.git
      base: 6a9ba0f02f827a54cff6ab4da0dddecd65444ff6
      head: f9554ee56d264da285f3951ebfdf6f1d59ba4077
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
      should_link: { from: src/_pytest/doctest.py, to: testing/test_doctest.py }
      should_not_warn: true

  - id: ripgrep-typos
    repository:
      clone: https://github.com/BurntSushi/ripgrep.git
      base: e5f627fc16766194ced7bf498b03b78823f97716
      head: b009b5b84b5bc92f18462f5c9fe1bad94551ceb0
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
      should_not_warn: true

  - id: ripgrep-rust-version
    repository:
      clone: https://github.com/BurntSushi/ripgrep.git
      base: be739c7910288905d966f87607b28435d1576295
      head: a9dc2228fbddd1d25146f38d0926830812c97419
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
      should_not_warn: true

  - id: tauri-jsimage
    repository:
      clone: https://github.com/tauri-apps/tauri.git
      base: 0a28d9b7644d2ecf0fa6613f35a8a7aa8b2ea3eb
      head: 990f77eb2f16b431dd5fd8b1059e6112647cca7a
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
      should_link: { from: crates/tauri/src/image/mod.rs, to: packages/api/src/image.ts }
      should_not_warn: true
```
