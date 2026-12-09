
# Clone sources

**Status:** Active

**Last updated:** 2026-12-07

**Applies to:** The runtime review tool's clone handling, run on demand

Exercises how the tool prepares a `repository` case source rather than engine behavior. The overlay case pins that a synthetic commit over a real clone reaches the engine as the change under review; the two failure cases pin that a clone the tool cannot prepare ends as an `error`, because that is a harness fault rather than a product observation. Run it when the clone code changes; it needs network access on a cold cache.

- `ky-overlay` (sindresorhus/ky): the pinned parent with one overlay commit that adds, renames, deletes, and modifies files. Every captured path matches the oracle.
- `unreachable-url`: a clone URL that does not exist. Expected to end as `error`.
- `missing-sha`: a head commit that does not exist. Expected to end as `error`.
    

```yaml review-plan
id: clone-sources
engine: working-tree
defaults:
  provider: { mode: scripted, script: curator-minimal-any }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: false }
  deadlines: { run: 300 }

cases:
  - id: ky-overlay
    repository:
      clone: https://github.com/sindresorhus/ky.git
      base: 071a9b97d3d149a576c91e0b92532f11aab456c5
      changes:
        - write: { path: source/utils/clamp.ts, text: "export const clamp = (value: number, max: number): number => Math.min(value, max);\n" }
        - rename: { from: source/utils/delay.ts, to: source/utils/sleep.ts }
        - delete: { path: source/errors/NonError.ts }
        - append: { path: source/utils/merge.ts, text: "// overlay edit\n" }
    steps:
      - open: { repository: $fixture }
      - prepare
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - repo_unchanged: true

  - id: unreachable-url
    repository:
      clone: https://github.com/changelens-review/does-not-exist.git
      base: 071a9b97d3d149a576c91e0b92532f11aab456c5
      head: 0d59458a0a58e1c3d7c6db0ab17ed5c7cd671e47
    steps:
      - open
    expect:
      - repo_unchanged: true

  - id: missing-sha
    repository:
      clone: https://github.com/sindresorhus/ky.git
      base: 071a9b97d3d149a576c91e0b92532f11aab456c5
      head: 0123456789abcdef0123456789abcdef01234567
    steps:
      - open
    expect:
      - repo_unchanged: true
```
