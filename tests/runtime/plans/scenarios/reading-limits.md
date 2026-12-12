
# Reading limits

**Status:** Active

**Last updated:** 2026-12-07

**Applies to:** Cases where the blob bound, the quote-window cap, or the binder budget binds

Runs the real engine, scripted only, on changes that cross a reading limit. The blob bound is `Snapshots.FrozenGitTree.MaximumBlobBytes` (64,000 bytes): a changed file over it is read with no content, so none of its hunks can be quoted. The quote-window cap and the binder budget bind on smaller changes. Every case expects a completed run, captured paths matching the oracle, and a repository left unchanged. The per-case notes name the limitations the reading model must carry and the paths nothing may cite.

- `mixed-change-blob-bound` (`mixed-committed-change`): an inline change whose file sits over the byte bound. The reading model records `fileNotRead` with the exact path, no evidence cites it, and the limitation detail names the bound.
- `mixed-change-quote-window` (`mixed-committed-change`): a hunk larger than the quote-window cap. The published quote is truncated to the cap and the truncation is disclosed.
- `mixed-change-binder-budget` (`mixed-committed-change`): more evidence than the binder budget admits. The omission summary counts what was dropped, distinct from the sample counts.
- `django-fetch-peers` (django/django): a four-line `FETCH_PEERS` batching change in `django/db/models/query.py` (121,797 bytes at head) plus a test and a release note. The oversized file must appear as `fileNotRead` and nothing may cite it.
- `flask-teardown` (pallets/flask #5928): all teardown callbacks run despite errors. Both `src/flask/app.py` (65,423 bytes) and `CHANGES.rst` (73,377 bytes) are over the bound, so `fileNotRead` must keep `totalCount: 2` distinct from its sample counts.
- `ripgrep-incremental` (BurntSushi/ripgrep): the incremental-build change whose central files cross the bound.
    

```yaml review-plan
id: reading-limits
engine: working-tree
defaults:
  provider: { mode: scripted, script: curator-minimal-any }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: false }
  deadlines: { run: 300 }

cases:
  - id: django-fetch-peers
    repository:
      clone: https://github.com/django/django.git
      base: 376909dc434395ae0156ac74e998d828e9551989
      head: 6ade6258480fba84a7e895b4b1e1716dfc954778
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
      - contains: { in: readingModel.limitations, item: { kind: fileNotRead, path: django/db/models/query.py, detail: Skipped because the file exceeds the analysis size limit } }
      - lacks: { in: readingModel.evidence, item: { path: django/db/models/query.py } }
      - lacks: { in: readingModel.citations, item: { path: django/db/models/query.py } }

  - id: flask-teardown
    repository:
      clone: https://github.com/pallets/flask.git
      base: 7b0088693ece1bd3a9238a6fdf56ed8df7a4d43b
      head: c34d6e81fd8e405e6d4178bf24b364918811ef17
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
      - contains: { in: readingModel.limitations, item: { kind: fileNotRead, path: src/flask/app.py, detail: Skipped because the file exceeds the analysis size limit } }
      - contains: { in: readingModel.limitations, item: { kind: fileNotRead, path: CHANGES.rst, detail: Skipped because the file exceeds the analysis size limit } }
      - contains: { in: readingModel.omissionSummaries, item: { sourceKind: fileNotRead, reason: Skipped because the file exceeds the analysis size limit, totalCount: 2, sampleCount: 2, resolvedSampleCount: 2 } }
      - lacks: { in: readingModel.evidence, item: { path: src/flask/app.py } }
      - lacks: { in: readingModel.citations, item: { path: src/flask/app.py } }

  - id: ripgrep-incremental
    repository:
      clone: https://github.com/BurntSushi/ripgrep.git
      base: c55818fd32d68cf742aea67bce86529f198bc985
      head: b621e65b4fc8a50b55576b07526f21c5d051ad71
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
      - lacks: { in: readingModel.limitations, item: { path: crates/ignore/src/incremental.rs } }
      - contains: { in: readingModel.limitations, item: { kind: fileNotRead, path: crates/ignore/src/walk.rs, detail: Skipped because the file exceeds the analysis size limit } }

  - id: mixed-change-blob-bound
    fixture: mixed-committed-change
    config: { Analysis.Checker.Enabled: false, Snapshots.FrozenGitTree.MaximumBlobBytes: 160 }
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
      - contains: { in: readingModel.limitations, item: { kind: fileNotRead, path: src/parse-name.ts, detail: Skipped because the file exceeds the analysis size limit } }
      - lacks: { in: readingModel.limitations, item: { kind: fileNotRead, path: src/label.ts } }
      - lacks: { in: readingModel.evidence, item: { path: src/parse-name.ts } }
      - lacks: { in: readingModel.citations, item: { path: src/parse-name.ts } }

  - id: mixed-change-quote-window
    fixture: mixed-committed-change
    config: { Analysis.Checker.Enabled: false, Analysis.EvidenceGraph.MaximumQuoteWindowNodes: 3 }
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
      - contains: { in: readingModel.limitations, item: { kind: fileNotQuoted } }
      - contains: { in: readingModel.omissionSummaries, item: { sourceKind: noEvidenceSelected } }
      - contains: { in: readingModel.assurances, item: { kind: repositoryNotFullyRead }, count: 1 }

  - id: mixed-change-binder-budget
    fixture: mixed-committed-change
    config: { Analysis.Checker.Enabled: false, Analysis.EvidenceBinder.MaximumBinderCharacters: 6000 }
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
      - contains: { in: readingModel.assurances, item: { kind: repositoryNotFullyRead }, count: 1 }

review:
  areas:
    - src/engine/ChangeLens.Core/Analysis/Snapshots/Services/FrozenGitTreeReader.cs
    - src/engine/ChangeLens.Core/Analysis/ChangeAnatomy/Services/ChangeAnatomyService.cs
    - src/engine/ChangeLens.Core/Analysis/EvidenceBinder/Services/EvidenceBinderService.cs
    - src/engine/ChangeLens.Core/Analysis/Publication/Helpers/ReadingModelBuilder.cs
    - src/engine/ChangeLens.Engine/Analysis/Pipeline/Services/AnalysisPipeline.cs
  focus: >-
    When a changed file is over the blob bound or a cap binds, does the reading model say exactly
    what was left out, and does anything cite content that was not read?
```
