
# .NET library and runtime defects

**Status:** Deferred. Approved 2026-10-02; deferred to the quality backlog on 2026-11-24, so this plan is kept and never run.

**Last updated:** 2026-12-07

**Applies to:** A defect class `findings-detection` does not cover: a change makes several units share one stateful object, and the defect shows only through that object's documented .NET or library behavior

Measures one defect class: state kept across calls, state left changed when a call throws, or use from more than one thread when the type is documented as not thread-safe. Every case is C# / .NET (your decision, 2026-10-02) so you can judge every finding. When this plan is picked up, run it live like `findings-detection`, with per-finding verdicts; accepted baselines belong in [benchmark results](../../../../docs/evaluation/benchmark-results.md).
    

```yaml review-plan
id: dotnet-library-defects
engine: working-tree
defaults:
  provider: { mode: live, model: deepseek/deepseek-v4.1-flash-1017 }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: true, Analysis.Review.ReasoningEffort: medium, Analysis.ModelCompletion.OpenRouterSort: throughput }
  deadlines: { run: 1200 }

cases:
  - id: aimusic-guest-purge-origin
    repository:
      clone: https://github.com/rankinbc/AIMusicAnalysisSite.git
      base: 0b63dfe8d7d6214cf1ee313b92b6f4a3db9df659
      head: e1bc81921e4c6021552646bb1b806834477d5f75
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
          - { path: components/bff/src/Spectr.Bff/Services/RetentionSweepScheduler.cs, side: after, lines: [123, 126], severity: warning }
          - { path: components/bff/src/Spectr.Bff/Services/RetentionSweepScheduler.cs, side: after, lines: [142, 172], severity: warning }
          - { path: components/bff/src/Spectr.Bff/Services/AccountTeardown.cs, side: after, lines: [26, 54], severity: warning }

  - id: bitwarden-exec-output-origin
    repository:
      clone: https://github.com/bitwarden/server.git
      base: 02b6ec2c567db2228701de9caf2a765054c2aad6
      head: e1c67a42b8f43485f814e0f87f65fce9bba977c3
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
      should_find: { path: util/Setup/Helpers.cs, side: after, lines: [127, 139], severity: warning }

  - id: vigie24-feed-retry-origin
    repository:
      clone: https://github.com/walbydev/vigie24.git
      base: 1d55c7eff3a4577a6afd340d7231c7a7d0621281
      head: 865a3eb748b5c4fcb74527bd54ffd939f32bde58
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
      should_find: { path: src/Vigie24.Worker/Worker.cs, side: after, lines: [158, 167], severity: warning }

  - id: eqtool-inventory-upload-origin
    repository:
      clone: https://github.com/smasherprog/EqTool.git
      base: d0b020e6728e7801054cef08fe57050f0df01780
      head: a2eb9654c38fba61cc6d5d3c18b68bb3e827aa9b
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
          - { path: EQTool/Services/InventoryWatcherService.cs, side: after, lines: [144, 145], severity: warning }
          - { path: EQTool/Services/InventoryWatcherService.cs, side: after, lines: [79, 79], severity: warning }

review:
  areas:
    - src/engine/ChangeLens.Core/Analysis/Review
    - src/engine/ChangeLens.Core/Analysis/FindingValidation
  focus: >-
    Does the reviewer find, as a Warning or above, a defect that shows only through documented .NET or library behavior
    when a change makes several units share one stateful object (a DbContext, a StringBuilder, an HttpRequestMessage, an
    HttpClient's default headers): state kept across calls, state left changed when a call throws, or concurrent use of a
    type documented as not thread-safe; does each matching finding describe the trigger and the impact, and which of its
    other findings are real?
```
