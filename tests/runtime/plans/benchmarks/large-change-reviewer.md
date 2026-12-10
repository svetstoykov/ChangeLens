
# Large-change reviewer

**Status:** Active

**Last updated:** 2026-12-07

**Applies to:** How one reviewer call behaves on a 59-file pull request at a 96,000-token output limit

Runs the real engine in live provider mode on one pinned clone case, [reactiveui/refit #2263](https://github.com/reactiveui/refit/pull/2263) ("perf: reduce runtime Refit memory allocations", squash-merged 2026-07-20; 59 files, +2,359 / −363, 51 non-test `.cs` files), 3 repeats. Curator and reviewer settings match `explanation-quality` (checker off, reviewer on, reasoning medium, throughput routing, model `deepseek/deepseek-v4.1-flash-1017`), except:

- `Analysis.Review.MaximumOutputTokens: 96000` (engine default 48,000).
- `Analysis.EvidenceBinder.CuratorOutputCharacters: 312000` and `Analysis.EvidenceBinder.ContextWindowTokens: 170000`, so the binder cap stays at 224,500 characters (default 224,000) and the input budget is unchanged.

This is the baseline that the deferred work on reviewing a change in bounded slices must beat. Accepted baselines live in [benchmark results](../../../../docs/evaluation/benchmark-results.md).
    

```yaml review-plan
id: large-change-reviewer
engine: working-tree
defaults:
  provider: { mode: live, model: deepseek/deepseek-v4.1-flash-1017 }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: true, Analysis.Review.ReasoningEffort: medium, Analysis.ModelCompletion.OpenRouterSort: throughput, Analysis.Review.MaximumOutputTokens: 96000, Analysis.EvidenceBinder.CuratorOutputCharacters: 312000, Analysis.EvidenceBinder.ContextWindowTokens: 170000 }
  deadlines: { run: 1200 }

cases:
  - id: refit-memory-allocations
    repository:
      clone: https://github.com/reactiveui/refit.git
      base: 8cc1c374c227f5cd05168e775d98741e06f5a485
      head: 8cea3f1cfebe6dca0fb78e6b2464b29666d2be4f
    repeat: 3
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
```
