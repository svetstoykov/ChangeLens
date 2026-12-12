# Structural evidence

**Status:** Active

**Last updated:** 2026-12-08

**Applies to:** The deterministic structural evidence read from the frozen snapshot: progress stages and facts, the reading model's `structural` section, static test links, and opening linked test files

Runs the real engine, scripted only. The contract: six stages report what they read, the reading model states which changed files a grammar could read, every related test names the static basis that linked it, and a linked unchanged test opens through `analysis.getFileContent` under the same redaction and withholding rules as a changed file. Tests are never executed.

- `static-test-links` (`static-test-links`, `curator-valid-mixed-change`): all six stages succeed and emit their facts; the TypeScript stack comes from `package.json`; citations carry their enclosing symbol; one test file links as `changed`, one as `symbolReference`, one as `filenameMatch`, in that order. A helper with no test case, an unlinked test, and a test on a secret-looking path are not listed. Status is `analyzed`.
- `linked-test-file-access` (`static-test-links`): an unchanged linked test opens as `unchanged` with its secret assignment redacted. The `before` side of that test and any unchanged file that is not a linked test are refused with `analysis.fileNotInRun`.
- `withheld-changed-test` (inline over `static-test-links`): an added test on a secret-looking path is `withheld` with no text and is not listed as a related test.
- `partial-languages` (`mixed-committed-change`): the binary file and text file are counted as unsupported beside the TypeScript files and Bash script.
- `no-supported-languages` (inline Lua fixture, one untracked file): no stack, symbols, or tests are reported, and the capture stage also reports the excluded uncommitted file.
- `tests-not-executed-assurance` (`static-test-links`): a run publishes `testsNotExecuted`, with no `covers` relationship needed.
- `excluded-path-symbol-count` (inline over `static-test-links`): an added test on a secret-looking path is left out of the changed-symbol fact.


```yaml review-plan
id: structural-evidence
engine: working-tree
defaults:
  provider: { mode: scripted, script: curator-valid-mixed-change }
  config: { Analysis.Checker.Enabled: false, Analysis.Review.Enabled: false }
  deadlines: { run: 300 }

cases:
  - id: static-test-links
    fixture: static-test-links
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - completed_stages: [capturing, understandingRepository, collectingEvidence, connectingEvidence, assemblingStory, validatingAndPublishing]
      - captured_paths: oracle
      - citations: resolve
      - no_marker_in: [payload, db, logs]
      - provider.calls: 1
      - repo_unchanged: true
      - contains: { in: facts, item: { kind: changedFilesCaptured, count: 3 } }
      - contains: { in: facts, item: { kind: repositoryStackDetected, count: 1, detail: TypeScript } }
      - contains: { in: facts, item: { kind: changedSymbolsExtracted, count: 2, detail: 3 files (typescript) } }
      - contains: { in: facts, item: { kind: correspondenceCandidates }, count: 1 }
      - contains: { in: facts, item: { kind: relatedTestsLinked, count: 4, detail: 4 tests across 3 files (static) } }
      - contains: { in: facts, item: { kind: disclosedEvidenceNodes }, count: 1 }
      - contains: { in: facts, item: { kind: validationRemovals, count: 0 } }
      - response.readingModel.structural.status: analyzed
      - response.readingModel.structural.unsupportedChangedFileCount: 0
      - contains: { in: readingModel.structural.repositoryProfile.ecosystems, item: { name: TypeScript / JavaScript, manifestPaths: [package.json], testFrameworks: [Vitest] }, count: 1 }
      - contains: { in: readingModel.structural.citationSymbols, item: { claimId: thesis, name: parseName, kind: function, startLine: 1, endLine: 6 } }
      - response.readingModel.structural.relatedTests.totalLinkedFiles: 3
      - response.readingModel.structural.relatedTests.totalLinkedCases: 4
      - response.readingModel.structural.relatedTests.truncated: false
      - response.readingModel.structural.relatedTests.files.0.path: tests/edited.test.ts
      - response.readingModel.structural.relatedTests.files.1.path: tests/consumer.test.ts
      - response.readingModel.structural.relatedTests.files.2.path: tests/label.test.ts
      - contains:
          in: readingModel.structural.relatedTests.files
          item:
            path: tests/edited.test.ts
            linkKinds: [changed]
            linkedChangedPaths: []
            linkedSymbols: []
            areaIds: []
            testCases: [{ name: adds numbers, line: 1 }, { name: adds more numbers, line: 5 }]
      - contains:
          in: readingModel.structural.relatedTests.files
          item:
            path: tests/consumer.test.ts
            linkKinds: [symbolReference]
            linkedChangedPaths: [src/parse-name.ts]
            linkedSymbols: [parseName]
            areaIds: [committed-change]
            testCases: [{ name: trims the name, line: 5 }]
      - contains:
          in: readingModel.structural.relatedTests.files
          item:
            path: tests/label.test.ts
            linkKinds: [filenameMatch]
            linkedChangedPaths: [src/label.ts]
            linkedSymbols: []
            areaIds: [committed-change]
            testCases: [{ name: keeps a blank title, line: 1 }]
      - lacks: { in: readingModel.structural.relatedTests.files, item: { path: tests/helpers.ts } }
      - lacks: { in: readingModel.structural.relatedTests.files, item: { path: tests/unrelated.test.ts } }
      - lacks: { in: readingModel.structural.relatedTests.files, item: { path: tests/secrets.test.ts } }
      - contains: { in: readingModel.assurances, item: { kind: buildNotExecuted }, count: 1 }

  - id: linked-test-file-access
    fixture: static-test-links
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
      - raw: { action: analysis.getFileContent, parameters: { runId: $run_id, path: tests/consumer.test.ts, side: after } }
      - raw: { action: analysis.getFileContent, parameters: { runId: $run_id, path: tests/consumer.test.ts, side: before } }
      - raw: { action: analysis.getFileContent, parameters: { runId: $run_id, path: tests/unrelated.test.ts, side: after } }
      - raw: { action: analysis.getFileContent, parameters: { runId: $run_id, path: tests/helpers.ts, side: after } }
      - raw: { action: analysis.getFileContent, parameters: { runId: $run_id, path: tests/secrets.test.ts, side: after } }
    expect:
      - outcome: completed
      - steps[3].response.status: unchanged
      - steps[3].response.state: available
      - steps[3].response.text: "import { parseName } from '../src/parse-name';\n\n«redacted: secret assignment»\n\nit('trims the name', () => {\n  expect(parseName(' a ')).toBe('a');\n});"
      - steps[3].response.redactedLineCount: 1
      - steps[3].response.changedLines: []
      - steps[4].errors.0.code: analysis.fileNotInRun
      - steps[5].errors.0.code: analysis.fileNotInRun
      - steps[6].errors.0.code: analysis.fileNotInRun
      - steps[7].errors.0.code: analysis.fileNotInRun
      - no_marker_in: [payload, db, logs]
      - repo_unchanged: true

  - id: withheld-changed-test
    fixture:
      base: static-test-links
      commits:
        - branch: feature/review
          message: "fixture: add a test on a secret-looking path"
          date: "2026-01-03T00:00:00+00:00"
          changes:
            - write:
                path: tests/credentials.test.ts
                text: "export function hiddenHelper(): void {}\nit('withheld-test-marker-only', () => hiddenHelper());\n"
      markers:
        - withheld-test-marker-only
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
      - raw: { action: analysis.getFileContent, parameters: { runId: $run_id, path: tests/credentials.test.ts, side: after } }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - steps[3].response.status: added
      - steps[3].response.state: withheld
      - steps[3].response.text: null
      - lacks: { in: readingModel.structural.relatedTests.files, item: { path: tests/credentials.test.ts } }
      - contains: { in: readingModel.limitations, item: { kind: fileNotRead, path: tests/credentials.test.ts } }
      - no_marker_in: [payload, db, logs, explanation]
      - repo_unchanged: true

  - id: partial-languages
    fixture: mixed-committed-change
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - citations: resolve
      - response.readingModel.structural.status: partialLanguages
      - response.readingModel.structural.unsupportedChangedFileCount: 2
      - contains: { in: readingModel.structural.citationSymbols, item: { claimId: thesis, name: parseName, kind: function } }
      - response.readingModel.structural.relatedTests.files: []
      - provider.calls: 1
      - repo_unchanged: true

  - id: no-supported-languages
    provider: { mode: scripted, script: curator-minimal-any }
    fixture:
      target: main
      commits:
        - branch: main
          message: "fixture: base Lua parser"
          date: "2026-01-01T00:00:00+00:00"
          changes:
            - write: { path: lib/parse_name.lua, text: "function parse_name(value)\n  return value:match('%S+')\nend\n" }
            - write: { path: test/parse_name_test.lua, text: "parse_name(' a ')\n" }
        - branch: feature/review
          message: "fixture: accept any value"
          date: "2026-01-02T00:00:00+00:00"
          changes:
            - write: { path: lib/parse_name.lua, text: "function parse_name(value)\n  return tostring(value):match('%S+')\nend\n" }
      uncommitted:
        - write: { path: scratch.txt, text: "lua-untracked-marker-only\n" }
      markers:
        - lua-untracked-marker-only
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completedWithLimitations
      - captured_paths: oracle
      - citations: resolve
      - excluded_counts: oracle
      - contains: { in: facts, item: { kind: excludedUncommittedFiles, count: 1 } }
      - contains: { in: facts, item: { kind: repositoryStackDetected, count: 0, detail: No declared ecosystem detected } }
      - contains: { in: facts, item: { kind: changedSymbolsExtracted, count: 0, detail: 0 supported files } }
      - contains: { in: facts, item: { kind: relatedTestsLinked, count: 0, detail: 0 tests across 0 files (static) } }
      - response.readingModel.structural.status: noSupportedLanguages
      - response.readingModel.structural.unsupportedChangedFileCount: 1
      - response.readingModel.structural.repositoryProfile.ecosystems: []
      - response.readingModel.structural.citationSymbols: []
      - response.readingModel.structural.relatedTests.files: []
      - no_marker_in: [payload, db, logs]
      - provider.calls: 1
      - repo_unchanged: true

  - id: tests-not-executed-assurance
    fixture: static-test-links
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - contains: { in: readingModel.assurances, item: { kind: testsNotExecuted }, count: 1 }

  - id: excluded-path-symbol-count
    fixture:
      base: static-test-links
      commits:
        - branch: feature/review
          message: "fixture: add a test on a secret-looking path"
          date: "2026-01-03T00:00:00+00:00"
          changes:
            - write:
                path: tests/credentials.test.ts
                text: "export function hiddenHelper(): void {}\nit('hidden', () => hiddenHelper());\n"
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - contains: { in: facts, item: { kind: changedSymbolsExtracted, count: 2, detail: 3 files (typescript) } }

review:
  areas:
    - src/engine/ChangeLens.Engine/Analysis/Pipeline/Services/AnalysisPublicationStep.cs
    - src/engine/ChangeLens.Core/Analysis/RelatedTests/Services/RelatedTestDiscoveryService.cs
    - src/engine/ChangeLens.Engine/AnalysisRuns/Handlers/AnalysisGetFileContentHandler.cs
    - src/engine/ChangeLens.Core/AnalysisRuns/Services/RunFileAccessService.cs
  focus: >-
    Does every structural fact come from the frozen snapshot with an honest basis, and can an
    unchanged file be read only when the reading model names it as a linked test?
```
