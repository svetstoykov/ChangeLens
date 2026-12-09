
# Findings validation

**Status:** Active

**Last updated:** 2026-12-07

**Applies to:** Scripted reviewer replies on `defect-swapped-arguments-ts`

Runs the real engine, scripted only, with the review enabled and the checker off. Every case serves the valid curator draft for the seeded swapped-argument defect, then one reviewer reply or fault. The cases pin that findings cite real evidence, that a failed review never hides the explanation, and that withheld findings never read as a clean review.

- `valid-findings` (`reviewer-valid-swapped-arguments`): two valid findings — a Warning anchored on the swapped call and an Info on `pluralize`. Both publish and the recommendation is `issuesWorthAddressing`.
- `mixed-invalid-findings` (`reviewer-invalid-mixed`): eleven findings, four invalid (an undisclosed node, a rename fact, an ambiguous anchor, and an id over the finding cap). Seven publish, four are withheld with reasons, and the recommendation stays `issuesWorthAddressing`.
- `all-withheld` (`reviewer-all-withheld`): both findings fail validation. The review ran, publishes nothing, withholds two, and reads `noDefectsConfirmed`, never `noDefectsFound`.
- `explicit-empty` (`reviewer-empty`): `{"findings": []}` is a clean review that reads `noDefectsFound` with no limitations.
- `unreadable-object`, `unreadable-array`, and `provider-fault` (`reviewer-unreadable-object`, `reviewer-unreadable-array`, `reviewer-fault`): a bad strict parse or a 503 fails the review while the explanation still publishes. The run completes with limitations and no finding is published.
    

```yaml review-plan
id: findings-validation
engine: working-tree
defaults:
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: true }

cases:
  - id: valid-findings
    fixture: defect-swapped-arguments-ts
    provider: { mode: scripted, script: reviewer-valid-swapped-arguments }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - provider.calls.curator: 1
      - provider.calls.reviewer: 1
      - provider.calls: 2
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
      - removals.count: 0
      - response.readingModel.review.status: ran
      - response.readingModel.review.recommendation: issuesWorthAddressing
      - response.readingModel.review.withheldCount: 0
      - contains: { in: readingModel.findings, item: { id: f1, severity: warning } }
      - contains: { in: readingModel.findings, item: { id: f2, severity: info } }
      - contains: { in: readingModel.citations, item: { claimId: "finding:f1", path: src/page-label.ts, side: after, focus: [{ nodeId: n001, startLine: 10, endLine: 10 }] } }
    judge:
      should_find: { path: src/page-label.ts, side: after, lines: [10, 10], severity: warning }

  - id: mixed-invalid-findings
    fixture: defect-swapped-arguments-ts
    provider: { mode: scripted, script: reviewer-invalid-mixed }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - provider.calls.curator: 1
      - provider.calls.reviewer: 1
      - provider.calls: 2
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
      - removals.count: 4
      - response.readingModel.review.status: ran
      - response.readingModel.review.recommendation: issuesWorthAddressing
      - response.readingModel.review.withheldCount: 4
      - contains: { in: validationRemovals, item: { scope: finding, id: f2, reason: undisclosedEvidence } }
      - contains: { in: validationRemovals, item: { scope: finding, id: f3, reason: anchorMismatch } }
      - contains: { in: validationRemovals, item: { scope: finding, id: f4, reason: anchorAmbiguous } }
      - contains: { in: validationRemovals, item: { scope: finding, id: f11, reason: overCap } }
      - contains: { in: readingModel.findings, item: { id: f1 } }
      - contains: { in: readingModel.findings, item: { id: f10 } }
      - lacks: { in: readingModel.findings, item: { id: f2 } }
      - lacks: { in: readingModel.findings, item: { id: f3 } }
      - lacks: { in: readingModel.findings, item: { id: f4 } }
      - lacks: { in: readingModel.findings, item: { id: f11 } }

  - id: all-withheld
    fixture: defect-swapped-arguments-ts
    provider: { mode: scripted, script: reviewer-all-withheld }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - provider.calls.curator: 1
      - provider.calls.reviewer: 1
      - provider.calls: 2
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
      - removals.count: 2
      - response.readingModel.review.status: ran
      - response.readingModel.review.recommendation: noDefectsConfirmed
      - response.readingModel.review.withheldCount: 2
      - response.readingModel.findings: []

  - id: explicit-empty
    fixture: defect-swapped-arguments-ts
    provider: { mode: scripted, script: reviewer-empty }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - provider.calls.curator: 1
      - provider.calls.reviewer: 1
      - provider.calls: 2
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
      - removals.count: 0
      - response.readingModel.review.status: ran
      - response.readingModel.review.recommendation: noDefectsFound
      - response.readingModel.review.withheldCount: 0
      - response.readingModel.findings: []
      - lacks: { in: readingModel.assurances, item: { kind: reviewFailed } }

  - id: unreadable-object
    fixture: defect-swapped-arguments-ts
    provider: { mode: scripted, script: reviewer-unreadable-object }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completedWithLimitations
      - provider.calls.curator: 1
      - provider.calls.reviewer: 1
      - provider.calls: 2
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
      - response.readingModel.thesis.text: Selection labels reuse the range formatter, and a plural helper is added.
      - response.readingModel.areas.0.id: committed-change
      - response.readingModel.review.status: failed
      - response.readingModel.review.recommendation: null
      - response.readingModel.findings: []
      - contains: { in: readingModel.assurances, item: { kind: reviewFailed }, count: 1 }

  - id: unreadable-array
    fixture: defect-swapped-arguments-ts
    provider: { mode: scripted, script: reviewer-unreadable-array }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completedWithLimitations
      - provider.calls.curator: 1
      - provider.calls.reviewer: 1
      - provider.calls: 2
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
      - response.readingModel.thesis.text: Selection labels reuse the range formatter, and a plural helper is added.
      - response.readingModel.areas.0.id: committed-change
      - response.readingModel.review.status: failed
      - response.readingModel.review.recommendation: null
      - response.readingModel.findings: []
      - contains: { in: readingModel.assurances, item: { kind: reviewFailed }, count: 1 }

  - id: provider-fault
    fixture: defect-swapped-arguments-ts
    provider: { mode: scripted, script: reviewer-fault }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completedWithLimitations
      - provider.calls.curator: 1
      - provider.calls.reviewer: 1
      - provider.calls: 2
      - captured_paths: oracle
      - citations: resolve
      - repo_unchanged: true
      - response.readingModel.thesis.text: Selection labels reuse the range formatter, and a plural helper is added.
      - response.readingModel.areas.0.id: committed-change
      - response.readingModel.review.status: failed
      - response.readingModel.review.recommendation: null
      - response.readingModel.findings: []
      - contains: { in: readingModel.assurances, item: { kind: reviewFailed }, count: 1 }

review:
  areas:
    - src/engine/ChangeLens.Core/Analysis/Review
    - src/engine/ChangeLens.Core/Analysis/FindingValidation
    - src/engine/ChangeLens.Core/Analysis/Publication/Helpers/FindingPublisher.cs
    - src/engine/ChangeLens.Core/Analysis/Publication/Helpers/ReadingModelBuilder.cs
  focus: >-
    Does every published finding cite only disclosed evidence with an exact, unique anchor; does a failed or
    unreadable review still publish the explanation and end completed with limitations; and does a review whose
    findings were all withheld read noDefectsConfirmed rather than a clean review?
```
