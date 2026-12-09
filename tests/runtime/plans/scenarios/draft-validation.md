
# Draft validation

**Status:** Active

**Last updated:** 2026-12-07

**Applies to:** Mechanical validation of a curator draft on `mixed-committed-change`

Runs the real engine, scripted only, with a curator draft that carries prohibited material. The case pins that validation cleans the draft and the run still publishes: the mixed citation, invalid relationship kind, and uncited endpoint each record a removal, while an unknown dropped node id is stripped and counted as an invalid reference without a removal.

- `invalid-draft-publishes` (`mixed-committed-change`, `curator-invalid-mixed`): every prohibited item is removed or counted, and the explanation publishes.
    

```yaml review-plan
id: draft-validation
engine: working-tree
defaults:
  provider: { mode: scripted, script: curator-valid-mixed-change }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: false }

cases:
  - id: invalid-draft-publishes
    fixture: mixed-committed-change
    provider: { mode: scripted, script: curator-invalid-mixed }
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - removals.count: 3
      - provider.calls: 1

review:
  areas:
    - src/engine/ChangeLens.Core/Analysis/DraftValidation
    - src/engine/ChangeLens.Engine/Analysis/Pipeline/Services/AnalysisPipeline.cs
    - src/engine/ChangeLens.Engine/Analysis/ReadingModel/Constants/ReadingModelProtocolConstants.cs
  focus: Are all removal scopes mapped to the protocol?
```
