from pathlib import Path

import pytest

from changelens_review import paths
from changelens_review.cli import main
from changelens_review.errors import SpecError
from changelens_review.fixtures.spec import CloneSpec
from changelens_review.jsonio import write_json
from changelens_review.paths import PLANS_ROOT
from changelens_review.plans.parser import load_plan, load_plans, resolve_plan_path

VALID_BLOCK = """
id: sample
engine: working-tree
defaults:
  provider: { mode: scripted, script: curator-valid-mixed-change }
  config: { Analysis.Checker.Enabled: false }
cases:
  - id: mixed-change-lifecycle
    fixture: mixed-committed-change
    steps:
      - open: { repository: $fixture }
      - prepare: { target: main }
      - analyze: { await: terminal }
    expect:
      - outcome: completed
      - captured_paths: oracle
      - provider.calls: 1
  - id: inline-dirty
    fixture:
      base: mixed-committed-change
      uncommitted:
        - write: { path: scratch.txt, text: "marker-inline\\n" }
      markers: [marker-inline]
    steps:
      - open
      - prepare: {}
      - analyze: {}
      - raw: { action: analysis.pollRun, parameters: { runId: $run_id } }
    expect:
      - no_marker_in: [payload]
      - response.readingModel.areas.0.shape: participantMap
review:
  areas: [src/engine/ChangeLens.Core/Analysis/DraftValidation]
  focus: Are removal scopes mapped?
"""


def plan_file(tmp_path: Path, block: str) -> Path:
    path = tmp_path / "sample.md"
    path.write_text(f"# Sample\n\n**Status:** Draft\n\n```yaml review-plan\n{block}```\n", encoding="utf-8")
    return path


def issues_for(tmp_path: Path, old: str, new: str) -> list[str]:
    assert old in VALID_BLOCK
    with pytest.raises(SpecError) as caught:
        load_plan(str(plan_file(tmp_path, VALID_BLOCK.replace(old, new, 1))))
    return caught.value.issues


def test_valid_plan_parses(tmp_path: Path) -> None:
    plan = load_plan(str(plan_file(tmp_path, VALID_BLOCK)))

    assert plan.id == "sample"
    assert plan.block == VALID_BLOCK
    first, second = plan.cases
    assert first.config == {"Analysis.Checker.Enabled": False}
    assert first.provider.script == "curator-valid-mixed-change"
    assert first.deadlines.protocol_seconds == 10.0 and first.deadlines.run_seconds == 60.0
    assert [step.kind for step in first.steps] == ["open", "prepare", "analyze"]
    assert first.steps[2].await_mode == "terminal"
    assert [e.name for e in first.expectations] == ["outcome", "captured_paths", "provider.calls"]
    assert second.source.id == "inline-inline-dirty"
    assert second.steps[3].parameters == {"runId": "$run_id"}
    assert plan.review is not None and plan.review.focus == "Are removal scopes mapped?"


def test_review_settings_are_configurable(tmp_path: Path) -> None:
    review = "Analysis.Review.Enabled: false, Analysis.Review.MaximumOutputTokens: 1000"
    block = VALID_BLOCK.replace("Analysis.Checker.Enabled: false", f"Analysis.Checker.Enabled: false, {review}", 1)

    plan = load_plan(str(plan_file(tmp_path, block)))

    assert plan.cases[0].config == {
        "Analysis.Checker.Enabled": False,
        "Analysis.Review.Enabled": False,
        "Analysis.Review.MaximumOutputTokens": 1000,
    }
    assert "unknown config key" in " ".join(issues_for(tmp_path, "Analysis.Checker.Enabled", "Analysis.Review.Enabeld"))


@pytest.mark.parametrize(
    ("old", "new", "message"),
    [
        ("fixture: mixed-committed-change", "fixture: F99", "not in the catalog"),
        ("script: curator-valid-mixed-change", "script: curator-missing", "unknown script"),
        ("- open: { repository: $fixture }", "- launch: {}", "unknown step 'launch'"),
        ("- outcome: completed", "- verdict: completed", "unknown check 'verdict'"),
        ("- outcome: completed", "- outcome: finished", "outcome must be"),
        (
            "      - provider.calls: 1\n",
            "      - provider.calls: 1\n      - steps[7].response.state: rejectedStale\n",
            "steps[7] is beyond the case's 3 steps",
        ),
        ("Analysis.Checker.Enabled", "Analysis.Checker.Enabeld", "unknown config key"),
        ("Analysis.Checker.Enabled: false", "Analysis.ModelCompletion.BaseUrl: x", "the harness owns this setting"),
        (
            "mode: scripted, script: curator-valid-mixed-change",
            "mode: live, script: x",
            "a live provider does not take script",
        ),
        ("mode: scripted, script: curator-valid-mixed-change", "mode: live, model: 7", "expected a model name"),
        ("mode: scripted, script: curator-valid-mixed-change", "mode: replay", "needs the id of a stored run"),
        ("mode: scripted, script: curator-valid-mixed-change", "mode: replay, from: no-such-run, case: a", "is not in"),
        ("mode: scripted, script: curator-valid-mixed-change", "mode: replay, from: ../up, case: a", "is not a run id"),
        ("mode: scripted, script: curator-valid-mixed-change", "mode: scripted, from: x", "does not take from"),
        ("id: inline-dirty", "id: mixed-change-lifecycle", "duplicate case id"),
        ("src/engine/ChangeLens.Core/Analysis/DraftValidation", "src/does-not-exist", "does not exist"),
        ("      - prepare: { target: main }\n", "", "analyze needs an earlier prepare step"),
        ("markers: [marker-inline]", "markers: []", "neither the case nor its repository declares markers"),
        ("runId: $run_id", "runId: $unknown", "unknown variable"),
        ("engine: working-tree", "engine: pinned", "only working-tree"),
    ],
)
def test_invalid_plans_report_located_issues(tmp_path: Path, old: str, new: str, message: str) -> None:
    issues = issues_for(tmp_path, old, new)

    assert any(message in issue for issue in issues), issues


def test_step_path_expectations_parse(tmp_path: Path) -> None:
    block = VALID_BLOCK.replace(
        "      - provider.calls: 1\n",
        "      - provider.calls: 1\n      - steps[2].response.state: completed\n",
        1,
    )

    case = load_plan(str(plan_file(tmp_path, block))).cases[0]

    assert case.expectations[3].name == "steps[2].response.state"
    assert case.expectations[3].location == "cases[0].expect[3]"


def test_plan_needs_exactly_one_block(tmp_path: Path) -> None:
    path = tmp_path / "empty.md"
    path.write_text("# No block\n", encoding="utf-8")

    with pytest.raises(SpecError, match="exactly one"):
        load_plan(str(path))


def test_folder_relative_reference_resolves_below_the_plans_folder() -> None:
    assert resolve_plan_path("scenarios/uncommitted-work") == PLANS_ROOT / "scenarios" / "uncommitted-work.md"


def test_flat_id_resolves_wherever_the_plan_sits_in_the_plans_folder() -> None:
    assert resolve_plan_path("uncommitted-work") == PLANS_ROOT / "scenarios" / "uncommitted-work.md"


def plan_in(plans_root: Path, folder: str, plan_id: str, block: str = VALID_BLOCK) -> Path:
    path = plans_root / folder / f"{plan_id}.md"
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(
        f"# Plan\n\n```yaml review-plan\n{block.replace('id: sample', f'id: {plan_id}', 1)}```\n", encoding="utf-8"
    )
    return path


def test_a_folder_reference_loads_every_plan_below_it(tmp_path: Path) -> None:
    plan_in(tmp_path, "scenarios", "first-plan")
    plan_in(tmp_path, "scenarios", "second-plan")

    assert [plan.id for plan in load_plans("scenarios", plans_root=tmp_path)] == ["first-plan", "second-plan"]


def test_duplicate_flat_ids_are_rejected_across_the_plans_folder(tmp_path: Path) -> None:
    plan_in(tmp_path, "scenarios", "same-plan")
    plan_in(tmp_path, "smoke", "same-plan")

    with pytest.raises(SpecError, match="also declared by"):
        load_plans("scenarios", plans_root=tmp_path)


def test_live_provider_is_rejected_in_scenarios_and_smoke(tmp_path: Path) -> None:
    block = VALID_BLOCK.replace(
        "provider: { mode: scripted, script: curator-valid-mixed-change }",
        'provider: { mode: live, model: "vendor/model" }',
        1,
    )
    plan_in(tmp_path, "scenarios", "live-plan", block)

    with pytest.raises(SpecError, match="may not use provider.mode live"):
        load_plans("scenarios", plans_root=tmp_path)


def test_live_provider_is_allowed_in_benchmarks(tmp_path: Path) -> None:
    block = VALID_BLOCK.replace(
        "provider: { mode: scripted, script: curator-valid-mixed-change }",
        'provider: { mode: live, model: "vendor/model" }',
        1,
    )
    plan_in(tmp_path, "benchmarks", "live-plan", block)

    assert [plan.id for plan in load_plans("benchmarks", plans_root=tmp_path)] == ["live-plan"]


def test_check_command_reports_validity(tmp_path: Path, capsys: pytest.CaptureFixture[str]) -> None:
    assert main(["check", str(plan_file(tmp_path, VALID_BLOCK))]) == 0
    assert "plan sample is valid: 2 case(s)" in capsys.readouterr().out

    broken = plan_file(tmp_path, VALID_BLOCK.replace("fixture: mixed-committed-change", "fixture: F99", 1))
    assert main(["check", str(broken)]) == 2
    assert "not in the catalog" in capsys.readouterr().err


def test_case_provider_with_another_mode_replaces_the_default(tmp_path: Path) -> None:
    block = VALID_BLOCK.replace(
        "fixture: mixed-committed-change\n",
        'fixture: mixed-committed-change\n    provider: { mode: live, model: "vendor/model" }\n',
        1,
    )

    plan = load_plan(str(plan_file(tmp_path, block)))

    live, scripted = plan.cases
    assert (live.provider.mode, live.provider.model, live.provider.script) == ("live", "vendor/model", None)
    assert (scripted.provider.mode, scripted.provider.script) == ("scripted", "curator-valid-mixed-change")


def test_replay_provider_names_a_stored_case(tmp_path: Path, monkeypatch: pytest.MonkeyPatch) -> None:
    runs = tmp_path / "runs"
    monkeypatch.setattr(paths, "RUNS_ROOT", runs)
    write_json(
        runs / "run-a" / "cases" / "live-f01" / "provider" / "001-curator.json",
        {"sequence": 1, "role": "curator", "outcome": "live", "response_status": 200, "request": {}, "response": {}},
    )
    block = VALID_BLOCK.replace(
        "mode: scripted, script: curator-valid-mixed-change", "mode: replay, from: run-a, case: live-f01", 1
    )

    plan = load_plan(str(plan_file(tmp_path, block)))

    assert plan.cases[0].provider.replay_run == "run-a"
    assert plan.cases[0].provider.replay_case == "live-f01"
    with pytest.raises(SpecError, match="has no case"):
        load_plan(str(plan_file(tmp_path, block.replace("case: live-f01", "case: other"))))


CLONE_CASE = """
  - id: cloned-pr
    repository:
      clone: https://github.com/example/project.git
      base: 3f2a91c0000000000000000000000000000000aa
      head: 8be07d40000000000000000000000000000000bb
    steps:
      - open: { repository: $fixture }
      - prepare: { target: base }
      - analyze: { await: terminal }
    expect:
      - captured_paths: oracle
"""


def test_a_case_can_use_a_cloned_repository(tmp_path: Path) -> None:
    block = VALID_BLOCK.replace("\nreview:", CLONE_CASE.rstrip("\n") + "\nreview:", 1)

    plan = load_plan(str(plan_file(tmp_path, block)))

    source = plan.cases[2].source
    assert isinstance(source, CloneSpec)
    assert source.origin() == {
        "clone": "https://github.com/example/project.git",
        "base": "3f2a91c0000000000000000000000000000000aa",
        "head": "8be07d40000000000000000000000000000000bb",
    }
    assert plan.cases[2].steps[1].target == "base"


@pytest.mark.parametrize(
    ("old", "new", "message"),
    [
        (
            "    repository:\n",
            "    fixture: mixed-committed-change\n    repository:\n",
            "give exactly one of fixture or repository",
        ),
        ("https://github.com/example/project.git", "ssh://github.com/example/project.git", "https:// or file://"),
        ("8be07d40000000000000000000000000000000bb", "8be07d4", "repository.head: give a full 40-character"),
        (
            "      - captured_paths: oracle\n",
            "      - no_marker_in: [payload]\n",
            "neither the case nor its repository declares markers",
        ),
    ],
)
def test_invalid_cloned_repositories_report_located_issues(tmp_path: Path, old: str, new: str, message: str) -> None:
    block = VALID_BLOCK.replace("\nreview:", CLONE_CASE.replace(old, new, 1).rstrip("\n") + "\nreview:", 1)

    with pytest.raises(SpecError) as caught:
        load_plan(str(plan_file(tmp_path, block)))

    assert any(message in issue and issue.startswith("cases[2]") for issue in caught.value.issues), caught.value.issues


def test_a_case_without_a_repository_source_is_rejected(tmp_path: Path) -> None:
    issues = issues_for(tmp_path, "    fixture: mixed-committed-change\n", "")

    assert "cases[0]: give exactly one of fixture or repository" in issues


def test_judge_and_repeat_are_parsed(tmp_path: Path) -> None:
    block = VALID_BLOCK.replace(
        "      - provider.calls: 1\n",
        "      - provider.calls: 1\n"
        "    repeat: 3\n"
        "    judge:\n"
        "      should_link: { from: src/label.ts, to: src/parse-name.ts }\n"
        "      should_not_flag: [src/decoy.ts]\n",
        1,
    )

    case = load_plan(str(plan_file(tmp_path, block))).cases[0]

    assert case.repeat == 3
    assert [(check.name, check.expected) for check in case.judge] == [
        ("should_link", {"from": "src/label.ts", "to": "src/parse-name.ts"}),
        ("should_not_flag", ["src/decoy.ts"]),
    ]
    assert case.judge[0].location == "cases[0].judge.should_link"


def test_unknown_judge_keys_and_repeats_below_one_are_rejected(tmp_path: Path) -> None:
    issues = issues_for(
        tmp_path,
        "      - provider.calls: 1\n",
        "      - provider.calls: 1\n    repeat: 0\n    judge: { should_explain: [src/label.ts] }\n",
    )

    assert "cases[0].repeat: expected a whole number of runs, at least 1" in issues
    assert any(issue.startswith("cases[0].judge.should_explain: unknown judge check") for issue in issues)
    assert "cases[0].repeat: expected a whole number of runs, at least 1" in issues_for(
        tmp_path, "      - provider.calls: 1\n", "      - provider.calls: 1\n    repeat: true\n"
    )


def test_judge_needs_an_analyze_step(tmp_path: Path) -> None:
    issues = issues_for(
        tmp_path,
        "      - analyze: { await: terminal }\n    expect:\n      - outcome: completed\n"
        "      - captured_paths: oracle\n      - provider.calls: 1\n",
        "    expect:\n      - repo_unchanged: true\n    judge: { should_not_flag: [src/decoy.ts] }\n",
    )

    assert "cases[0].judge: soft checks need an analyze step in the case" in issues


def test_replay_provider_names_a_repeat_of_a_stored_case(tmp_path: Path, monkeypatch: pytest.MonkeyPatch) -> None:
    runs = tmp_path / "runs"
    monkeypatch.setattr(paths, "RUNS_ROOT", runs)
    write_json(
        runs / "run-a" / "cases" / "live-f01" / "repeats" / "2" / "provider" / "001-curator.json",
        {"sequence": 1, "role": "curator", "outcome": "live", "response_status": 200, "request": {}, "response": {}},
    )
    block = VALID_BLOCK.replace(
        "mode: scripted, script: curator-valid-mixed-change", "mode: replay, from: run-a, case: live-f01, repeat: 2", 1
    )

    assert load_plan(str(plan_file(tmp_path, block))).cases[0].provider.replay_repeat == 2
    with pytest.raises(SpecError, match="has no repeat 3"):
        load_plan(str(plan_file(tmp_path, block.replace("repeat: 2", "repeat: 3"))))
    with pytest.raises(SpecError, match="recorded no provider exchanges"):
        load_plan(str(plan_file(tmp_path, block.replace(", repeat: 2", ""))))


def with_case_markers(block: str, markers: str) -> str:
    return block.replace(
        "    fixture: mixed-committed-change\n    steps:",
        f"    fixture: mixed-committed-change\n    markers: {markers}\n    steps:",
        1,
    )


def test_a_case_can_declare_markers(tmp_path: Path) -> None:
    block = with_case_markers(VALID_BLOCK, "[CTX-MARKER-7f3a, second-marker]")

    case = load_plan(str(plan_file(tmp_path, block))).cases[0]

    assert case.markers == ("CTX-MARKER-7f3a", "second-marker")


@pytest.mark.parametrize("markers", ["not-a-list", "{a: b}", "[a, '']", "[a, a]"])
def test_invalid_case_markers_are_reported(tmp_path: Path, markers: str) -> None:
    with pytest.raises(SpecError) as caught:
        load_plan(str(plan_file(tmp_path, with_case_markers(VALID_BLOCK, markers))))

    assert "cases[0].markers: expected a list of distinct non-empty marker strings" in caught.value.issues


def test_no_marker_in_accepts_markers_declared_by_the_case(tmp_path: Path) -> None:
    block = with_case_markers(VALID_BLOCK, "[CTX-MARKER-7f3a]").replace(
        "      - provider.calls: 1\n",
        "      - provider.calls: 1\n      - no_marker_in: [logs, explanation]\n",
        1,
    )

    case = load_plan(str(plan_file(tmp_path, block))).cases[0]

    assert case.markers == ("CTX-MARKER-7f3a",)
    assert case.expectations[-1].name == "no_marker_in"
