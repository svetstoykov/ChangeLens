# Engine protocol contracts

This directory is the source of truth for implemented ChangeLens.Engine wire shapes.

Version 1 requests use an action envelope containing `protocolVersion`, `requestId`, and `action`. Rust owns the
protocol version, request identifier, and fixed action name; React does not create protocol messages directly.

Version 1 implements these actions:

| Capability | Actions |
| --- | --- |
| Engine status | `engine.checkStatus` |
| Repositories | `repositories.open`, `repositories.restoreLast`, `repositories.listRecent`, `repositories.removeRecent` |
| Preferences | `preferences.getColorTheme`, `preferences.setColorTheme` |
| Comparisons | `comparisons.listTargets`, `comparisons.prepare`, `comparisons.checkFreshness`, `comparisons.checkRemoteBaseline`, `comparisons.refreshRemoteBaseline` |
| Analysis | `analysis.start`, `analysis.getActive`, `analysis.getLast`, `analysis.pollRun`, `analysis.cancel`, `analysis.listChangedFiles`, `analysis.getFileContent`, `analysis.listRuns`, `analysis.deleteRun` |
| Provider settings | `providerSettings.get`, `providerSettings.models`, `providerSettings.testAndSave`, `providerSettings.remove` |

Actions without input ignore an optional `parameters` value.
Actions with input require a strict capability-specific `parameters` object.

The `repositories.open` result describes a repository and its current head. Its `head` is a strict tagged union: a
branch head has `kind: "branch"`, a non-empty branch name, and a lowercase 40- or 64-character revision; a detached
head has `kind: "detached"` and the same revision shape without a branch name.

Comparison target discovery returns only local and cached remote-tracking refs. Continuation requests pair `after`
with the exact `targetSetToken`; neither field may appear alone. Complete target-list response envelopes are measured
with the production serializer and remain at or below 48 KiB.

`comparisons.prepare`, `comparisons.checkFreshness`, and `analysis.start` accept an optional `source` full reference
name alongside `target`. When `source` is omitted, the checked-out `HEAD` is analyzed and behavior is unchanged. When
`source` is supplied, the engine resolves that local or remote-tracking branch and analyzes its committed tip without
touching the checkout; working-tree facts are excluded and freshness follows the source revision.

Comparison preparation returns repository identity, the exact target and merge base, aggregate commit and file
counts, a strict `ready`, `empty`, or `conflicts` readiness union, and a 64-character lowercase freshness token. It
carries an optional `source` target-shaped object only when the request supplied one. Freshness checks return only the
strict `current` or `stale` state union.

`providerSettings.get` returns `absent`, a configured profile summary, or `unreadable` with a SHA-256 recovery revision.
The summary carries the provider, connection, model, declared limits, whether a key is saved, and the fixed route
destination; it never carries the key. `providerSettings.models` lists only bundled catalog models for one provider and
performs no network request.

`providerSettings.testAndSave` refuses while any repository has an active or pending run, rejects a stale expected
revision, validates the profile with the shared model validator, and probes the draft through the same route and adapter
selection analyses use before one replace writes the proposed revision. Probe failures use the fixed
`providerSettings.test.*` codes and never expose provider text. `providerSettings.remove` applies the same busy and
revision checks and deletes the profile without contacting a provider. A storage failure uses
`providerSettings.storageFailed`.

`analysis.start` accepts an optional `providerRevision`. A desktop engine requires it, refuses an absent, unreadable,
stale, or unavailable saved profile before creating a run, and pins the accepted revision for every outstanding desktop
run. A standalone engine ignores the field and keeps its configured key file.

`analysis.getLast` returns the lightweight identity of the most recently completed run for the repository, or `none`
when the repository has no completed run.

`analysis.listRuns` returns every terminal run of the repository in descending request order. Each entry carries its
run identifier, requested and terminal timestamps, terminal state, target, optional source reference, optional stored
failure code, optional finding counts, excluded uncommitted total, and a `current`, `stale`, or `unknown` freshness.
`analysis.deleteRun` deletes one terminal run and its dependent rows, returning `state: "deleted"`; it fails with
`analysis.unknownRun` for an unknown identifier and `analysis.runNotFinished` while the run is still active.

The analysis run summary returned by `analysis.pollRun` and `analysis.getActive` carries `changeContextProvided`, a boolean
that is true when the run was started with non-blank change context. Its `comparison` object carries an optional
`source` reference name when the run analyzed a source branch instead of the checked-out `HEAD`; `repository.head` then
holds the analyzed source revision. A published reading model's `review` always carries
`failureReason`: one of `outputLimit`, `emptyReply`, `parseFailure`, `timeout`, or `providerError` when `review.status` is
`failed`, and `null` otherwise. A stored `failed` review from before the field existed reads back with `failureReason: null`.

Every accepted request envelope receives exactly one correlated response. Successful actions return either a typed result or the
canonical payload-free `result: null`. Expected failures after envelope acceptance return the request identifier and a non-empty,
ordered `errors` collection so error identity and precedence remain stable across boundaries.

Input rejected before the strict common envelope is accepted returns an error with `requestId: null`. A client with one in-flight
exchange must surface that ordered Engine error without treating the missing identifier as a correlation mismatch. A different
non-null response identifier remains a correlation failure.

`analysis.listChangedFiles` returns one entry per manifest row of a completed run with its `previousPath`, change `status`, a
`withheld` flag set when the path rules exclude either path, and a `kind` (`code`, `test`, or `benchmark`) derived from the path. `analysis.getFileContent` returns one side of one file per call.
The `before` side of a renamed file is addressed by its `previousPath`, and the manifest's `after` path is also accepted. A
`state` of `available` carries redacted `text`; every other state (`absent`, `withheld`, `binary`, `tooLarge`, `unavailable`)
carries `text: null`. `changedLines` is present only for an available `after` side. `exceededAnalysisBlobLimit` is `true` when the
blob is larger than the analysis bound, and a side above 512 KiB, or whose serialized reply would exceed 1.5 MiB, returns
`tooLarge`. Both actions fail with `analysis.unknownRun` or `analysis.runNotCompleted`; a path outside the run fails with
`analysis.fileNotInRun`.

Each version directory contains strict action schemas, shared response schemas, and canonical fixtures reused by
.NET and Rust tests. When a wire shape changes, update its schema, fixtures, boundary models, and tests together.
