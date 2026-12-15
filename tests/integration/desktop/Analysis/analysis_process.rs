#[path = "../support/mod.rs"]
mod support;

use changelens_desktop_lib::analysis::{
    AnalysisChangedFileKind, AnalysisChangedFileStatus, AnalysisFileSide, AnalysisFileState,
    AnalysisRunDeletionState, AnalysisRunState, AnalysisService,
};
use changelens_desktop_lib::engine_protocol::{ActionErrorKind, EngineClient};
use std::time::{Duration, Instant};
use support::fixture_engine_client;

const REPOSITORY_PATH: &str = "/projects/change_lens";
const TARGET: &str = "refs/remotes/origin/main";
const FRESHNESS_TOKEN: &str = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
const RUN_ID: &str = "0198a1b2-3c4d-4e5f-8a9b-0123456789ab";

#[test]
fn start_poll_and_cancel_reuse_one_process() {
    let client = client_for_mode("analysis-success");

    let start = client
        .start(
            REPOSITORY_PATH,
            TARGET,
            None,
            FRESHNESS_TOKEN,
            None,
            "rev-local-0123456789",
        )
        .expect("the start result must parse");
    let process_id = client
        .process_id_for_testing()
        .expect("the start action must start the fixture");
    let active = client
        .get_active(REPOSITORY_PATH)
        .expect("the active-lookup result must parse");
    let poll = client.poll_run(RUN_ID).expect("the poll result must parse");
    let files = client
        .list_changed_files(RUN_ID)
        .expect("the changed-file list must parse");
    let content = client
        .get_file_content(RUN_ID, "src/Renamed.cs", AnalysisFileSide::After)
        .expect("the file content must parse");
    let history = client
        .list_runs(REPOSITORY_PATH)
        .expect("the run history must parse");
    let deleted = client
        .delete_run(RUN_ID)
        .expect("the deletion result must parse");
    client.cancel(RUN_ID).expect("the cancel result must parse");

    assert!(matches!(
        start,
        changelens_desktop_lib::analysis::AnalysisStartResult::Accepted { .. }
    ));
    assert!(matches!(
        active,
        changelens_desktop_lib::analysis::AnalysisGetActiveResult::Active { .. }
    ));
    assert_eq!(poll.state, AnalysisRunState::PendingCapture);
    assert_eq!(files.files.len(), 3);
    assert_eq!(files.files[0].status, AnalysisChangedFileStatus::Renamed);
    assert_eq!(files.files[0].kind, AnalysisChangedFileKind::Code);
    assert_eq!(files.files[1].kind, AnalysisChangedFileKind::Test);
    assert_eq!(files.files[2].kind, AnalysisChangedFileKind::Benchmark);
    assert_eq!(content.state, AnalysisFileState::Available);
    assert_eq!(history.runs.len(), 1);
    assert_eq!(history.runs[0].state, AnalysisRunState::Completed);
    assert_eq!(deleted.state, AnalysisRunDeletionState::Deleted);
    assert_eq!(client.process_id_for_testing(), Some(process_id));
}

#[test]
fn preserves_ordered_operation_errors_without_restarting() {
    let client = client_for_mode("analysis-ordered-error-once");

    let error = client
        .poll_run(RUN_ID)
        .expect_err("the fixture must fail the first analysis action");
    let process_id = client
        .process_id_for_testing()
        .expect("operation errors must preserve the process");
    client
        .poll_run(RUN_ID)
        .expect("the later explicit action must use the same process");

    assert_eq!(error.kind, ActionErrorKind::Operation);
    assert_eq!(error.errors[0].code, "analysis.unknownRun");
    assert_eq!(client.process_id_for_testing(), Some(process_id));
}

#[test]
fn invalid_analysis_result_invalidates_the_process() {
    let client = client_for_mode("analysis-invalid-result-once");

    let first = client
        .poll_run(RUN_ID)
        .expect_err("the malformed run summary must fail");
    assert_eq!(client.process_id_for_testing(), None);
    let second = client
        .poll_run(RUN_ID)
        .expect_err("a later action must restart the malformed fixture");

    for error in [first, second] {
        assert_eq!(error.kind, ActionErrorKind::Protocol);
        assert_eq!(error.errors[0].code, "protocol.invalidResponse");
    }
}

#[test]
fn changed_file_list_rejects_missing_or_unknown_kind() {
    for mode in [
        "analysis-list-changed-files-missing-kind",
        "analysis-list-changed-files-unknown-kind",
    ] {
        let client = client_for_mode(mode);

        let error = client
            .list_changed_files(RUN_ID)
            .expect_err("a changed-file list with missing or unknown kind must fail");

        assert_eq!(error.kind, ActionErrorKind::Protocol);
        assert_eq!(error.errors[0].code, "protocol.invalidResponse");
        assert_eq!(client.process_id_for_testing(), None);
    }
}

#[test]
fn analysis_start_timeout_is_not_replayed_and_later_explicit_action_restarts() {
    let client = client_for_mode("analysis-delay-first");
    let started_at = Instant::now();

    let error = client
        .start_with_timeout_for_testing(
            REPOSITORY_PATH,
            TARGET,
            None,
            FRESHNESS_TOKEN,
            None,
            "rev-local-0123456789",
            Duration::from_millis(50),
        )
        .expect_err("the delayed start response must exceed the test deadline");

    assert!(started_at.elapsed() < Duration::from_secs(2));
    assert_eq!(error.kind, ActionErrorKind::Transport);
    assert_eq!(error.errors[0].code, "engine.responseTimedOut");
    assert_eq!(client.process_id_for_testing(), None);
    client
        .start(
            REPOSITORY_PATH,
            TARGET,
            None,
            FRESHNESS_TOKEN,
            None,
            "rev-local-0123456789",
        )
        .expect("a later explicit action must restart the engine process");
}

fn client_for_mode(mode: &str) -> EngineClient {
    fixture_engine_client(vec![mode.to_owned()])
}
