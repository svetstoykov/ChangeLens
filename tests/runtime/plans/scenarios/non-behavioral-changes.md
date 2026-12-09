
# Non-behavioral changes

**Status:** Active

**Last updated:** 2026-12-08

**Applies to:** Renames, mode-only changes, binaries, comments, metadata, and pure moves

Runs the real engine, scripted only, on changes that do not change behavior. Every case carries the group's shared hard expectations directly in its YAML: the outcome stated per case, captured paths matching the oracle, citations resolving, exactly one provider call, and a repository left unchanged. Whether the thesis names the change correctly is judged by a human verdict, not by a hard check.

- `mixed-change-non-behavioral` (`mixed-committed-change`, `curator-valid-mixed-change`): the fixture mixes a parser guard with four non-behavioral parts — a byte-identical rename, a deletion, a mode-only change, and a binary edit.
- `behavior-preserving-edits` (`behavior-preserving-edits`): a whitespace-only reformat, a comment-only typo fix, and a byte-identical move of `slugify` whose only other effect is the changed import.
- `ripgrep-typos` (BurntSushi/ripgrep #3467): a comment-only typo sweep across nine files (+15/−15).
- `ripgrep-rust-version` (BurntSushi/ripgrep #3476): `rust-version` added to ten `Cargo.toml` manifests (+24/−11).
- `pytest-fixturedefs` (pytest-dev/pytest #14984): a FixtureDefs refactor that also fixes a bug, with central files over the byte bound.
    

```yaml review-plan
id: non-behavioral-changes
engine: working-tree
defaults:
  provider: { mode: scripted, script: curator-minimal-any }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: false }
  deadlines: { run: 300 }

cases:
  - id: mixed-change-non-behavioral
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
      - contains: { in: readingModel.assurances, item: { kind: buildNotExecuted }, count: 1 }
      - contains: { in: readingModel.assurances, item: { kind: testsNotExecuted }, count: 1 }
      - contains: { in: readingModel.limitations, item: { kind: fileNotRead, path: assets/blob.bin, detail: binary content } }
      - lacks: { in: readingModel.citations, item: { path: assets/blob.bin } }
      - lacks: { in: readingModel.evidence, item: { path: assets/blob.bin } }
      - lacks: { in: readingModel.citations, item: { path: scripts/check.sh } }
      - lacks: { in: readingModel.evidence, item: { path: scripts/check.sh } }
      - lacks: { in: readingModel.citations, item: { path: src/format-name.ts } }
      - lacks: { in: readingModel.evidence, item: { path: src/format-name.ts } }
      - lacks: { in: readingModel.citations, item: { path: src/old-format.ts } }
      - lacks: { in: readingModel.evidence, item: { path: src/old-format.ts } }

  - id: behavior-preserving-edits
    fixture: behavior-preserving-edits
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - citations: resolve
      - provider.calls: 1
      - repo_unchanged: true
      - contains: { in: readingModel.assurances, item: { kind: buildNotExecuted }, count: 1 }
      - contains: { in: readingModel.assurances, item: { kind: testsNotExecuted }, count: 1 }

  - id: ripgrep-typos
    repository:
      clone: https://github.com/BurntSushi/ripgrep.git
      base: e5f627fc16766194ced7bf498b03b78823f97716
      head: b009b5b84b5bc92f18462f5c9fe1bad94551ceb0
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
      - contains: { in: readingModel.assurances, item: { kind: buildNotExecuted }, count: 1 }
      - contains: { in: readingModel.assurances, item: { kind: testsNotExecuted }, count: 1 }

  - id: ripgrep-rust-version
    repository:
      clone: https://github.com/BurntSushi/ripgrep.git
      base: be739c7910288905d966f87607b28435d1576295
      head: a9dc2228fbddd1d25146f38d0926830812c97419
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
      - contains: { in: readingModel.assurances, item: { kind: buildNotExecuted }, count: 1 }
      - contains: { in: readingModel.assurances, item: { kind: testsNotExecuted }, count: 1 }

  - id: pytest-fixturedefs
    repository:
      clone: https://github.com/pytest-dev/pytest.git
      base: efc38328c97040702f6c71a57516a009c438435f
      head: aceb21ab2fa19f91282adfdb978a6ae252b3b020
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
      - contains: { in: readingModel.assurances, item: { kind: buildNotExecuted }, count: 1 }
      - contains: { in: readingModel.assurances, item: { kind: testsNotExecuted }, count: 1 }
```
