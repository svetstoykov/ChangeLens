# ChangeLens runtime review tool

Runs evidence-based runtime reviews against the real ChangeLens engine.

## How a run works

A plan is a Markdown file with a `review-plan` YAML block that lists cases. The engine smoke plan in `plans/smoke/engine-smoke.md` has one:

```yaml
cases:
  - id: mixed-change-lifecycle
    fixture: mixed-committed-change   # the repository to review
    steps: [open, prepare, analyze]
    expect:
      - outcome: completed       # the analysis run finishes
      - captured_paths: oracle   # the engine captures exactly the paths Git says changed
      - citations: resolve       # every citation points at real evidence
      - provider.calls: 1        # the engine makes one AI call
      - repo_unchanged: true     # the engine leaves the repository untouched
```

Besides the built-in checks, an expectation can compare any dotted path: `response.<path>` against the final `analysis.pollRun` result, `state.<column>` against the run's database row, or `steps[N].response.<path>` / `steps[N].errors.<path>` against the response of the step at 0-based index `N` in the case's `steps` list (`steps[N].errors.<path>` reads the errors of an error response).

`provider.calls.curator`, `provider.calls.reviewer`, and `provider.calls.checker` count only the calls of that role, so a plan can pin checker retries separately from the curator call. The reviewer's request carries the same binder payload as the curator's, so the tool tells them apart by the reviewer's fixed system-message line, `You are the ChangeLens reviewer.`

`completed_stages` lists the pipeline stages the engine database records as succeeded for the run, in step order, and passes only on that exact list.

`contains` and `lacks` check membership in a list of the final poll result, so a plan can assert what a live run published without fixing list positions. `in` is a dotted path in which `*` spreads over every member of a list; a mapping `item` matches a member that holds each of its keys with an equal value. `contains` passes on at least one match, or on exactly `count` matches when `count` is given; `lacks` passes on none:

```yaml
- contains: { in: readingModel.limitations, item: { kind: fileNotRead, path: src/flask/app.py } }
- contains: { in: readingModel.assurances, item: { kind: checkerNotRun }, count: 1 }
- lacks: { in: readingModel.areas.*.relationships, item: { trust: checked } }
```

`no_marker_in` searches for markers in the provider `payload`, the engine `db`, the engine `logs`, or the published `explanation`: the reading model without its `evidence` excerpts, so a marker injected into repository source may reach the payload and the evidence but fails the check when the explanation repeats it. Markers come from the repository fixture and from the case's own `markers` list, such as a marker typed into an analyze step's `change_context`.

`review check smoke` only validates the two smoke plans. `review run smoke/engine-smoke` then:

1. Builds the engine from the working tree once and records the commit and a hash of uncommitted changes.
2. For each case, builds the repository. `catalog/fixtures/mixed-committed-change.yaml` becomes a small Git repository whose `feature/review` branch adds a parser guard, a rename, a deletion, a mode change, and a binary edit on top of `main`. A case can clone a public repository instead.
3. Computes the oracle from Git: the paths that changed and how, which `captured_paths: oracle` compares against.
4. Starts the provider proxy in the case's mode (`scripted`, `live`, or `replay`, below) and points the engine at it.
5. Starts the engine and sends each step as a protocol request: `open` is `repositories.open`, `prepare` is `comparisons.prepare`, and `analyze` starts an analysis run and waits for its terminal state.
6. Evaluates each expectation and gives the case a status: `pass`, `fail`, or `error` when the harness itself broke.

Each run is stored in `.changelens-review/runs/<UTC timestamp>-<plan id>/`, with `run.json` for the run and one folder per case:

```text
cases/mixed-change-lifecycle/
  result.json       status, each expectation with its actual value, metrics
  oracle.json       what Git says changed
  protocol.ndjson   every request and response
  provider/         every AI exchange, such as 001-curator.json
  state.json        a read-only snapshot of the engine database
  engine.log        engine stderr
```

After a run, `review show` prints a case's published explanation next to its diff and one line per provider call, `review calls` tabulates every provider call of a run (the upstream that served it, its finish reason, reasoning and reply tokens and characters, time, and cost) with totals per role, `review verdict` records your judgement of it, and `review compare` lines two runs up case by case. A tuning loop runs a plan live, changes a prompt or setting, runs it again, and compares the two runs; `replay` reruns engine-side changes against the earlier recorded answers without calling the model.

## Providers

The engine is built from the working tree for every run and driven over its NDJSON protocol. Fixture repositories are built from `catalog/fixtures`. Every AI call the engine makes goes to a loopback proxy that records each exchange, and a case's `provider.mode` decides how the proxy answers:

- `scripted` serves a catalog script from `catalog/scripts`: `{ mode: scripted, script: <id> }`.
- `live` forwards each request to the real provider: `{ mode: live, model: <optional override> }`. The base URL, model, and API key come from the engine's `appsettings.json`, then its gitignored `appsettings.Development.json`, then `ChangeLens__Analysis__ModelCompletion__*` environment variables. The engine still receives a synthetic key; the proxy adds the real one to outgoing requests only, so the key never reaches the run folder. The engine's request timeout follows the case's run deadline, so give live cases a long one, such as `deadlines: { run: 300 }`.
- `replay` serves the recorded replies of a stored case, in order within each role, with no network: `{ mode: replay, from: <run id>, case: <case id> }`. A request the recording cannot answer makes the case `error`. The engine runs the curator and the reviewer together, so their requests can arrive in either order; each role receives its own replies in recorded order. A recording made before the reviewer existed holds no reviewer reply and never gets one: replay it with `Analysis.Review.Enabled: false` in the plan's `config`, which verifies explanation behavior only. Replaying it with review enabled makes the case `error` when the engine asks the reviewer, so a replay never synthesizes an empty findings reply.

## Cloned repositories

A case can review a public repository instead of a fixture. It replaces `fixture` with `repository`, pinned to full 40-character commit SHAs:

```yaml
  - id: ky-merged-pr
    repository:
      clone: https://github.com/sindresorhus/ky.git
      base: 071a9b97d3d149a576c91e0b92532f11aab456c5  # the comparison target, branch `base`
      head: 0d59458a0a58e1c3d7c6db0ab17ed5c7cd671e47  # checked out as branch `review`
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - captured_paths: oracle
```

- A history range gives `base` and `head`, such as a merged pull request.
- An overlay lists `changes`: fixture operations committed as one commit on top of `head`, or of `base` when `head` is omitted.
- A dirty case lists `uncommitted` operations and their `markers`, as `mixed-change-dirty-worktree` does.

`clone` takes an `https://` or `file://` URL. The first use downloads a full bare clone into `.changelens-review/cache/repos/`, which `clean` never removes; later runs reuse it and fetch only a commit the cache lacks, such as a pull-request head no branch contains. Each case gets its own copy with no remotes, only the `base` and `review` branches, and the same pinned Git settings as fixtures. An unreachable URL or a commit the URL does not serve makes the case `error` with a reason that names it. `run.json` and the case's `result.json` record the URL and both commits.

The `curator-minimal-any` script cites only the binder's first node, so a scripted case can run on any repository. The catalog scripts are curator-only, so a plan that uses them sets `Analysis.Review.Enabled: false`. A script that enables review lists reviewer exchanges beside the curator's; each role's exchanges are served in script order whichever request arrives first, and a call of a role the script does not list, or beyond the last exchange of its role, is rejected.

## Soft checks and repeats

A live explanation changes from run to run, so exact expectations cannot judge it. A case can add a `judge` block of soft checks and a `repeat` count:

```yaml
  - id: mixed-change-quality
    fixture: mixed-committed-change
    provider: { mode: live }
    deadlines: { run: 300 }
    repeat: 3
    steps: [open, prepare, analyze]
    expect:
      - citations: resolve                 # hard: fails the case if any repeat breaks it
      - repo_unchanged: true
    judge:
      should_link: { from: src/label.ts, to: src/parse-name.ts }
      should_flag_related: [src/stable.ts]
      should_not_flag: [src/decoy.ts]      # reported as, for example, "2 of 3 repeats"
```

- Status comes only from `expect`. Soft checks are scored and never change it.
- A path is flagged when the reading model's thesis or an area references an evidence node at that path. Two paths are linked when one area references evidence at both, through its summary, steps, or participants. `should_link` takes one `{from, to}` pair or a list of them.
- Two soft checks score findings, and both need a review that ran. `should_find: { path: src/range.ts, side: after, lines: [12, 14], severity: warning }` passes when a finding at that severity or above has its anchor on the same path and side, with a focus range overlapping those inclusive lines; the result names each finding that matched. The side is required, and only the anchor counts: a supporting citation or the same lines on the other side do not. A list of defects passes only when every one is found; `should_find: { any: [<defect>, <defect>] }` passes when at least one is. Each missed defect names its reason: its lines were not in the recorded reviewer request's evidence, a finding anchored there below the severity, or no finding anchored there. `should_not_warn: true` passes when the run published no Critical or Warning and lists any it did.
- `repeat` runs the case that many times (default 1). Each repeat gets its own repository copy, proxy, engine state, and recorded exchanges under `cases/<case-id>/repeats/<n>/`. A repeated case is `fail` when any repeat failed, else `error` when any repeat errored, else `pass`.
- `result.json` keeps each repeat's expectations and soft-check results in `repeats`, and `judge_tally` counts, per soft check, how many runs passed it out of the runs that scored it. A repeated case's `metrics` total its repeats and count the change once.
- A replay can serve one repeat of a stored case: `{ mode: replay, from: <run id>, case: <case id>, repeat: <n> }`.

Every case also stores the reviewed change as `change.patch`, so `review show` can print the published explanation next to the diff.

## Verdicts

After a run, record your own judgement of a case's explanation:

```sh
uv run --project tests/runtime review verdict <run> <case> good|weak|wrong [--note "why"]
```

The verdict is written to `cases/<case-id>/verdict.json` beside `result.json`, which is never rewritten. A later verdict on the same case replaces the earlier one. `review compare` shows the verdict under the case's tokens and cost.

Judge each published finding separately, per repeat, because finding ids belong to one run:

```sh
uv run --project tests/runtime review finding-verdict <run> <case> <finding> correct|weak|wrong [--repeat N] [--describes-defect | --no-describes-defect] [--note "why"]
```

`correct` is a real problem at the right severity, `weak` is true but low value or the wrong severity, and `wrong` is not a real problem. For a known-defect case, `--describes-defect` records whether the finding describes that defect's trigger and impact. The verdicts are written to `finding-verdicts.json` in the run's own folder (`cases/<case-id>/repeats/<n>/` for a repeated case), keyed by finding id; `review show` prints each finding with its anchor and verdict. The explanation verdict above is separate.

## Review in the browser

`review serve` starts a local server on `127.0.0.1` and opens its page once in your default browser. The page lists every run with its cost, tokens, verdict progress and size on disk, shows a run's cases, compares two runs, and deletes a run or its heavy output after a confirmation. Its case screen puts each repeat's explanation next to the diff: clicking a claim highlights the lines it cites, and the verdict panel records your verdict through the same `verdict.json`. When the review ran, each repeat lists its findings with a verdict row per finding, saved to the same `finding-verdicts.json`.

```sh
uv run --project tests/runtime review serve [<run> [<case>]] [--repeat N] [--port 8765] [--no-open]
```

The run, case and repeat only choose the screen that opens first. A busy port or an unknown run, case or repeat exits 1. The server answers only requests addressed to `127.0.0.1:<port>` or `localhost:<port>`, and writes need the `X-ChangeLens-Review: 1` header. Agents always pass `--no-open`.

## Commands

Run from the repository root:

```sh
uv run --project tests/runtime review check <plan>        # validate a plan, or every plan in a folder
uv run --project tests/runtime review run <plan> [--keep]  # run it; --keep retains heavy output
uv run --project tests/runtime review compare <run-a> <run-b>  # compare two stored runs case by case
uv run --project tests/runtime review show <run> <case> [--repeat N]  # explanation next to the diff
uv run --project tests/runtime review calls <run> [<case>]  # every provider call: upstream, finish reason, tokens, time, cost
uv run --project tests/runtime review verdict <run> <case> <verdict> [--note TEXT]  # record your verdict
uv run --project tests/runtime review finding-verdict <run> <case> <finding> <verdict> [--repeat N]  # judge one finding
uv run --project tests/runtime review serve [<run> [<case>]] [--repeat N] [--no-open]  # browse and judge runs in the browser
uv run --project tests/runtime review clean [--all]        # delete heavy output, or whole runs
```

`<plan>` is a Markdown path anywhere, a folder or plan path under `tests/runtime/plans/` (for example `scenarios` or `scenarios/uncommitted-work`), or a flat plan id such as `uncommitted-work`. A folder runs every plan below it in one shared engine build, each into its own run folder. Plans live in `plans/scenarios/` (engine capabilities), `plans/smoke/` (tool self-checks), and `plans/benchmarks/` (paid, live). Results are written to `.changelens-review/runs/<UTC timestamp>-<plan id>/`.

## Known gaps

The tool cannot yet express these cases; none of them blocks a current plan:

- A hard `kill` step, distinct from the graceful `restart`, so a crash scenario cannot be stated.
- More than one repository per case, so cross-repository queueing and recents ordering stay untested.
- Opening or preparing a derived path (a subdirectory, a trailing-slash spelling, a symlinked parent, a sibling non-Git directory); variable substitution works only on whole strings.
- Bulk fixture generation without listing every operation; `config` overrides that lower the limits are the workaround.
- Merge commits inside committed fixture history (`merge` is currently an uncommitted-only operation); a pinned real pull request stands in.
- Commits made on a fixture's bare remote after the working repository was created, and a `repo_unchanged` check that allows named refs to move.
- A Git executable wrapper that pauses a named command, to create exact pre-capture barriers; a delayed provider reply is an exact barrier for collect only.
- An oracle computed at a chosen step rather than at fixture build, so mid-run mutation cases cannot compare against the pre-mutation state.
- Removing an object from a disposable repository copy, loose or packed.
- Sending a raw-line request that is not a valid envelope, so malformed-JSON and protocol-version scenarios stay with integration tests.
- Equality across repeats or cases after normalization; `review compare` of two runs, read by a person, is the workaround.

`compare` matches cases by id and reports status changes, expectation differences, soft-check tallies, case metrics, verdicts, provider calls, tokens, cost, and latency per role, stage timings, validation removals, and a diff of the published reading models. The duration metrics line ends with each stage's total, and a repeated case keeps a separate per-attempt `stages (ms):` section. Repeats of repeated cases are paired by number.

## Metrics

Every case that gets as far as starting its engine records `metrics` in its `result.json`, and `review run` prints them under the case. Metrics are for analysis only. No check asserts on them, and they never change a case's status.

- `change`: the reviewed change's size from the oracle: changed files by category, text lines added and deleted, and binary files.
- `provider`: calls, prompt and completion tokens, their total, cost, and summed latency. Tokens are what the provider reported. When a provider leaves a count out, the tool fills it with an estimate of one token per four characters of message text and counts that call in `estimated_calls`. Cost is only what providers reported; it is `null` when no call reported one, and `cost_reported_calls` says how many did. Each exchange record also keeps its own `estimated_prompt_tokens` and `estimated_completion_tokens`, so the estimate can be checked against reported counts.
- `duration`: milliseconds from the run's request, and from its analysis start, to its terminal state, read from the engine database. Both are `null` when the run did not finish. `stages` maps each pipeline stage to its elapsed milliseconds in step order, or `null` when the stage lacks a start or finish timestamp; a repeated case sums each stage over its repeats under the same missing-value rule as the totals.

`run.json` keeps `totals` of the change sizes and provider usage over all measured cases.

Exit codes: `0` means every case passed or was skipped, `1` means a case failed or errored, and `2` means the plan is invalid.

## Tests

```sh
uv run --directory tests/runtime pytest            # unit suite
uv run --directory tests/runtime pytest -m engine  # smoke plan against the real engine
uv run --directory tests/runtime ruff format . && uv run --directory tests/runtime ruff check .
```
