#[path = "../support/mod.rs"]
mod support;

use changelens_desktop_lib::analysis::{
    AnalysisComparison, AnalysisDeleteRunResult, AnalysisFileContentResult,
    AnalysisFileContentStatus, AnalysisFileSide, AnalysisFileState, AnalysisGetActiveResult,
    AnalysisGetLastResult, AnalysisListChangedFilesResult, AnalysisListRunsResult,
    AnalysisRepository, AnalysisRunDeletionState, AnalysisRunState, AnalysisRunSummary,
    AnalysisService, AnalysisStartResult, AnalysisState,
};
use changelens_desktop_lib::configure_desktop;
use changelens_desktop_lib::editor_links::EditorLinkOpenerState;
use changelens_desktop_lib::engine_protocol::{
    ActionErrorDetail, ActionErrorKind, EngineActionError, EngineClient, OperationErrorType,
};
use changelens_desktop_lib::engine_status::EngineStatusState;
use changelens_desktop_lib::preferences::PreferenceState;
use changelens_desktop_lib::repositories::{RepositoryFolderPickerState, RepositoryState};
use std::process::Command;
use std::sync::{Arc, Mutex};
use std::thread::ThreadId;
use support::{
    SuccessfulEngineStatusService, UnusedComparisonService, UnusedEditorLinkOpener,
    UnusedRepositoryFolderPicker, UnusedRepositoryService,
};
use tauri::test::{INVOKE_KEY, get_ipc_response, mock_builder, mock_context, noop_assets};

const REPOSITORY_PATH: &str = "/projects/change_lens";
const TARGET: &str = "refs/remotes/origin/main";
const FRESHNESS_TOKEN: &str = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
const RUN_ID: &str = "0198a1b2-3c4d-4e5f-8a9b-0123456789ab";
const LIST_CHANGED_FILES_FIXTURE: &str = include_str!(concat!(
    env!("CARGO_MANIFEST_DIR"),
    "/../../../contracts/engine-protocol/v1/fixtures/analysis-list-changed-files.result.json"
));
const DIAGNOSTIC_CHILD_ENVIRONMENT_VARIABLE: &str = "CHANGELENS_ANALYSIS_COMMAND_DIAGNOSTIC_CHILD";

struct FixedAnalysisService {
    calls: Arc<Mutex<Vec<AnalysisCall>>>,
    start_result: Result<AnalysisStartResult, EngineActionError>,
    get_active_result: Result<AnalysisGetActiveResult, EngineActionError>,
    get_last_result: Result<AnalysisGetLastResult, EngineActionError>,
    list_runs_result: Result<AnalysisListRunsResult, EngineActionError>,
    delete_run_result: Result<AnalysisDeleteRunResult, EngineActionError>,
    poll_result: Result<AnalysisRunSummary, EngineActionError>,
    list_changed_files_result: Result<AnalysisListChangedFilesResult, EngineActionError>,
    get_file_content_result: Result<AnalysisFileContentResult, EngineActionError>,
    cancel_result: Result<(), EngineActionError>,
}

impl AnalysisService for FixedAnalysisService {
    fn start(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
        freshness_token: &str,
        change_context: Option<&str>,
        provider_revision: &str,
    ) -> Result<AnalysisStartResult, EngineActionError> {
        self.record(AnalysisCall::Start {
            path: path.to_owned(),
            target: target.to_owned(),
            source: source.map(str::to_owned),
            freshness_token: freshness_token.to_owned(),
            change_context: change_context.map(str::to_owned),
            provider_revision: provider_revision.to_owned(),
            thread_id: std::thread::current().id(),
        });
        self.start_result.clone()
    }

    fn get_active(&self, path: &str) -> Result<AnalysisGetActiveResult, EngineActionError> {
        self.record(AnalysisCall::GetActive {
            path: path.to_owned(),
            thread_id: std::thread::current().id(),
        });
        self.get_active_result.clone()
    }

    fn get_last(&self, path: &str) -> Result<AnalysisGetLastResult, EngineActionError> {
        self.record(AnalysisCall::GetLast {
            path: path.to_owned(),
            thread_id: std::thread::current().id(),
        });
        self.get_last_result.clone()
    }

    fn list_runs(&self, path: &str) -> Result<AnalysisListRunsResult, EngineActionError> {
        self.record(AnalysisCall::ListRuns {
            path: path.to_owned(),
            thread_id: std::thread::current().id(),
        });
        self.list_runs_result.clone()
    }

    fn delete_run(&self, run_id: &str) -> Result<AnalysisDeleteRunResult, EngineActionError> {
        self.record(AnalysisCall::DeleteRun {
            run_id: run_id.to_owned(),
            thread_id: std::thread::current().id(),
        });
        self.delete_run_result.clone()
    }

    fn poll_run(&self, run_id: &str) -> Result<AnalysisRunSummary, EngineActionError> {
        self.record(AnalysisCall::Poll {
            run_id: run_id.to_owned(),
            thread_id: std::thread::current().id(),
        });
        self.poll_result.clone()
    }

    fn list_changed_files(
        &self,
        run_id: &str,
    ) -> Result<AnalysisListChangedFilesResult, EngineActionError> {
        self.record(AnalysisCall::ListChangedFiles {
            run_id: run_id.to_owned(),
            thread_id: std::thread::current().id(),
        });
        self.list_changed_files_result.clone()
    }

    fn get_file_content(
        &self,
        run_id: &str,
        path: &str,
        side: AnalysisFileSide,
    ) -> Result<AnalysisFileContentResult, EngineActionError> {
        self.record(AnalysisCall::GetFileContent {
            run_id: run_id.to_owned(),
            path: path.to_owned(),
            side,
            thread_id: std::thread::current().id(),
        });
        self.get_file_content_result.clone()
    }

    fn cancel(&self, run_id: &str) -> Result<(), EngineActionError> {
        self.record(AnalysisCall::Cancel {
            run_id: run_id.to_owned(),
            thread_id: std::thread::current().id(),
        });
        self.cancel_result.clone()
    }
}

impl FixedAnalysisService {
    fn record(&self, call: AnalysisCall) {
        self.calls
            .lock()
            .expect("the recorded analysis calls should be available")
            .push(call);
    }
}

enum AnalysisCall {
    Start {
        path: String,
        target: String,
        source: Option<String>,
        freshness_token: String,
        change_context: Option<String>,
        provider_revision: String,
        thread_id: ThreadId,
    },
    GetActive {
        path: String,
        thread_id: ThreadId,
    },
    GetLast {
        path: String,
        thread_id: ThreadId,
    },
    ListRuns {
        path: String,
        thread_id: ThreadId,
    },
    DeleteRun {
        run_id: String,
        thread_id: ThreadId,
    },
    Poll {
        run_id: String,
        thread_id: ThreadId,
    },
    ListChangedFiles {
        run_id: String,
        thread_id: ThreadId,
    },
    GetFileContent {
        run_id: String,
        path: String,
        side: AnalysisFileSide,
        thread_id: ThreadId,
    },
    Cancel {
        run_id: String,
        thread_id: ThreadId,
    },
}

#[test]
fn analysis_start_forwards_exact_camel_case_arguments_and_success_shape() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "analysis_start",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "path": REPOSITORY_PATH,
            "target": TARGET,
            "freshnessToken": FRESHNESS_TOKEN,
            "changeContext": null,
            "providerRevision": "rev-local-0123456789",
        })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the accepted analysis result should be returned");

    assert_eq!(
        response,
        serde_json::json!({
            "state": "accepted",
            "runId": RUN_ID,
            "requestedAt": 1_000,
        })
    );
    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [AnalysisCall::Start {
            path,
            target,
            freshness_token,
            change_context: None,
            provider_revision,
            ..
        }] if path == REPOSITORY_PATH
            && target == TARGET
            && freshness_token == FRESHNESS_TOKEN
            && provider_revision == "rev-local-0123456789"
    ));
}

#[test]
fn analysis_start_forwards_the_optional_source_reference() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    invoke_command(
        "analysis_start",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "path": REPOSITORY_PATH,
            "target": TARGET,
            "source": "refs/heads/feature",
            "freshnessToken": FRESHNESS_TOKEN,
            "changeContext": null,
            "providerRevision": "rev-local-0123456789",
        })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the accepted analysis result should be returned");

    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [AnalysisCall::Start {
            source: Some(source),
            ..
        }] if source == "refs/heads/feature"
    ));
}

#[test]
fn analysis_get_active_forwards_path_and_success_shape() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "analysis_get_active",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "path": REPOSITORY_PATH })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the active analysis result should be returned");

    assert_eq!(response, serde_json::json!({ "state": "none" }));
    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [AnalysisCall::GetActive { path, .. }] if path == REPOSITORY_PATH
    ));
}

#[test]
fn analysis_get_last_forwards_path_and_success_shape() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "analysis_get_last",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "path": REPOSITORY_PATH })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the last analysis result should be returned");

    assert_eq!(response, serde_json::json!({ "state": "none" }));
    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [AnalysisCall::GetLast { path, .. }] if path == REPOSITORY_PATH
    ));
}

#[test]
fn analysis_list_runs_forwards_path_and_success_shape() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "analysis_list_runs",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "path": REPOSITORY_PATH })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the analysis run history should be returned");

    assert_eq!(response, serde_json::json!({ "runs": [] }));
    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [AnalysisCall::ListRuns { path, .. }] if path == REPOSITORY_PATH
    ));
}

#[test]
fn analysis_delete_run_forwards_run_id_and_success_shape() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "analysis_delete_run",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "runId": RUN_ID })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the deleted analysis run result should be returned");

    assert_eq!(response, serde_json::json!({ "state": "deleted" }));
    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [AnalysisCall::DeleteRun { run_id, .. }] if run_id == RUN_ID
    ));
}

#[test]
fn analysis_list_runs_reports_the_engine_operation_error() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let error = invoke_command(
        "analysis_list_runs",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "path": REPOSITORY_PATH })),
        analysis_service(Arc::clone(&calls), Err(())),
    )
    .expect_err("the operation error should reach the command boundary");

    assert_eq!(error["kind"], "operation");
    assert_eq!(error["requestId"], "desktop-51");
    assert_eq!(error["errors"][0]["code"], "analysis.unknownRun");
    assert_eq!(error["errors"][0]["type"], "NotFound");
}

#[test]
fn analysis_delete_run_reports_the_engine_operation_error() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let error = invoke_command(
        "analysis_delete_run",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "runId": RUN_ID })),
        analysis_service(Arc::clone(&calls), Err(())),
    )
    .expect_err("the operation error should reach the command boundary");

    assert_eq!(error["kind"], "operation");
    assert_eq!(error["requestId"], "desktop-51");
    assert_eq!(error["errors"][0]["code"], "analysis.unknownRun");
    assert_eq!(error["errors"][0]["type"], "NotFound");
}

#[test]
fn analysis_poll_run_forwards_run_id_and_success_shape() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "analysis_poll_run",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "runId": RUN_ID })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the analysis summary should be returned");

    assert_eq!(response["runId"], RUN_ID);
    assert_eq!(response["state"], "pendingCapture");
    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [AnalysisCall::Poll { run_id, .. }] if run_id == RUN_ID
    ));
}

#[test]
fn analysis_list_changed_files_forwards_run_id_and_success_shape() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "analysis_list_changed_files",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "runId": RUN_ID })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the changed-file list should be returned");

    let expected: serde_json::Value =
        serde_json::from_str(LIST_CHANGED_FILES_FIXTURE).expect("the shared fixture should parse");
    assert_eq!(response, expected["result"]);
    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [AnalysisCall::ListChangedFiles { run_id, .. }] if run_id == RUN_ID
    ));
}

#[test]
fn analysis_get_file_content_forwards_arguments_and_success_shape() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "analysis_get_file_content",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "runId": RUN_ID,
            "path": "src/Renamed.cs",
            "side": "before",
        })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the file content should be returned");

    assert_eq!(
        response,
        serde_json::json!({
            "path": "src/Renamed.cs",
            "previousPath": null,
            "status": "modified",
            "side": "before",
            "state": "available",
            "text": "class Renamed {}",
            "redactedLineCount": 0,
            "changedLines": null,
            "exceededAnalysisBlobLimit": false,
        })
    );
    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [AnalysisCall::GetFileContent { run_id, path, side: AnalysisFileSide::Before, .. }]
            if run_id == RUN_ID && path == "src/Renamed.cs"
    ));
}

#[test]
fn analysis_get_file_content_rejects_an_unknown_side() {
    let calls = Arc::new(Mutex::new(Vec::new()));

    invoke_command(
        "analysis_get_file_content",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "runId": RUN_ID,
            "path": "src/Renamed.cs",
            "side": "middle",
        })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect_err("an unknown side must be rejected before reaching the service");

    assert!(
        calls
            .lock()
            .expect("the recorded analysis calls should be available")
            .is_empty()
    );
}

#[test]
fn analysis_cancel_forwards_run_id_and_returns_null() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "analysis_cancel",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "runId": RUN_ID })),
        analysis_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the analysis cancellation should succeed");

    assert_eq!(response, serde_json::Value::Null);
    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [AnalysisCall::Cancel { run_id, .. }] if run_id == RUN_ID
    ));
}

#[test]
fn analysis_commands_run_on_blocking_workers() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let calling_thread = std::thread::current().id();
    let service = analysis_service(Arc::clone(&calls), Ok(()));

    invoke_command(
        "analysis_start",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "path": REPOSITORY_PATH,
            "target": TARGET,
            "freshnessToken": FRESHNESS_TOKEN,
            "providerRevision": "rev-local-0123456789",
        })),
        Arc::clone(&service),
    )
    .expect("the analysis start command should be registered");
    invoke_command(
        "analysis_get_active",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "path": REPOSITORY_PATH })),
        Arc::clone(&service),
    )
    .expect("the active lookup command should be registered");
    invoke_command(
        "analysis_get_last",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "path": REPOSITORY_PATH })),
        Arc::clone(&service),
    )
    .expect("the last analysis command should be registered");
    invoke_command(
        "analysis_poll_run",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "runId": RUN_ID })),
        Arc::clone(&service),
    )
    .expect("the poll command should be registered");
    invoke_command(
        "analysis_list_changed_files",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "runId": RUN_ID })),
        Arc::clone(&service),
    )
    .expect("the changed-file list command should be registered");
    invoke_command(
        "analysis_get_file_content",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "runId": RUN_ID,
            "path": "src/Renamed.cs",
            "side": "after",
        })),
        Arc::clone(&service),
    )
    .expect("the file content command should be registered");
    invoke_command(
        "analysis_list_runs",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "path": REPOSITORY_PATH })),
        Arc::clone(&service),
    )
    .expect("the run history command should be registered");
    invoke_command(
        "analysis_delete_run",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "runId": RUN_ID })),
        Arc::clone(&service),
    )
    .expect("the run deletion command should be registered");
    invoke_command(
        "analysis_cancel",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "runId": RUN_ID })),
        service,
    )
    .expect("the cancel command should be registered");

    let calls = calls
        .lock()
        .expect("the recorded analysis calls should be available");
    assert_eq!(calls.len(), 9);
    assert!(calls.iter().all(|call| call.thread_id() != calling_thread));
    assert!(calls.iter().any(|call| matches!(
        call,
        AnalysisCall::ListRuns { path, .. } if path == REPOSITORY_PATH
    )));
    assert!(calls.iter().any(|call| matches!(
        call,
        AnalysisCall::DeleteRun { run_id, .. } if run_id == RUN_ID
    )));
}

#[test]
fn configured_application_exposes_every_analysis_command_and_no_generic_action_command() {
    let service = analysis_service(Arc::new(Mutex::new(Vec::new())), Ok(()));

    let response = invoke_command(
        "engine_action",
        tauri::ipc::InvokeBody::Json(serde_json::json!({})),
        service,
    )
    .expect_err("the application must not expose a generic engine action command");

    assert!(response.to_string().contains("engine_action"));
}

#[test]
fn analysis_operation_errors_are_not_written_to_diagnostics() {
    let output = Command::new(
        std::env::current_exe().expect("the analysis command test executable should be available"),
    )
    .args([
        "--exact",
        "analysis_diagnostic_child_process",
        "--nocapture",
        "--test-threads=1",
    ])
    .env(DIAGNOSTIC_CHILD_ENVIRONMENT_VARIABLE, "1")
    .output()
    .expect("the diagnostic child process should run");

    assert!(
        output.status.success(),
        "the diagnostic child process should pass: {}",
        String::from_utf8_lossy(&output.stderr)
    );
    let standard_error = String::from_utf8(output.stderr)
        .expect("the diagnostic child process should write UTF-8 diagnostics");
    assert!(!standard_error.contains("analysis.unknownRun"));
    assert!(!standard_error.contains("engine.actionFailed"));
}

#[test]
fn analysis_diagnostic_child_process() {
    if std::env::var_os(DIAGNOSTIC_CHILD_ENVIRONMENT_VARIABLE).is_none() {
        return;
    }

    let calls = Arc::new(Mutex::new(Vec::new()));
    invoke_command(
        "analysis_poll_run",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "runId": RUN_ID })),
        analysis_service(calls, Err(())),
    )
    .expect_err("the operation error should reach the analysis command boundary");
}

impl AnalysisCall {
    fn thread_id(&self) -> ThreadId {
        match self {
            Self::Start { thread_id, .. }
            | Self::GetActive { thread_id, .. }
            | Self::GetLast { thread_id, .. }
            | Self::ListRuns { thread_id, .. }
            | Self::DeleteRun { thread_id, .. }
            | Self::Poll { thread_id, .. }
            | Self::ListChangedFiles { thread_id, .. }
            | Self::GetFileContent { thread_id, .. }
            | Self::Cancel { thread_id, .. } => *thread_id,
        }
    }
}

fn invoke_command(
    command: &str,
    body: tauri::ipc::InvokeBody,
    analysis_service: Arc<dyn AnalysisService>,
) -> Result<serde_json::Value, serde_json::Value> {
    let app = configure_desktop(
        mock_builder(),
        EngineStatusState::new(Arc::new(SuccessfulEngineStatusService)),
        RepositoryState::new(Arc::new(UnusedRepositoryService)),
        RepositoryFolderPickerState::new(Arc::new(UnusedRepositoryFolderPicker)),
        changelens_desktop_lib::comparisons::ComparisonState::new(Arc::new(
            UnusedComparisonService,
        )),
        AnalysisState::new(analysis_service),
        PreferenceState::new(Arc::new(EngineClient::new())),
        changelens_desktop_lib::provider_settings::ProviderSettingsState::new(Arc::new(
            EngineClient::new(),
        )),
        EditorLinkOpenerState::new(Arc::new(UnusedEditorLinkOpener)),
    )
    .build(mock_context(noop_assets()))
    .expect("the test desktop application should build");
    let webview = tauri::WebviewWindowBuilder::new(&app, "main", Default::default())
        .build()
        .expect("the test webview should build");
    let request = tauri::webview::InvokeRequest {
        cmd: command.into(),
        callback: tauri::ipc::CallbackFn(0),
        error: tauri::ipc::CallbackFn(1),
        url: if cfg!(any(windows, target_os = "android")) {
            "http://tauri.localhost"
        } else {
            "tauri://localhost"
        }
        .parse()
        .expect("the test IPC URL should be valid"),
        body,
        headers: Default::default(),
        invoke_key: INVOKE_KEY.to_string(),
    };

    get_ipc_response(&webview, request)
        .map(|body| body.deserialize().expect("the success body should be JSON"))
}

fn analysis_service(
    calls: Arc<Mutex<Vec<AnalysisCall>>>,
    error: Result<(), ()>,
) -> Arc<dyn AnalysisService> {
    let operation_error = error.err().map(|_| EngineActionError {
        kind: ActionErrorKind::Operation,
        request_id: Some("desktop-51".into()),
        errors: vec![ActionErrorDetail {
            error_type: OperationErrorType::NotFound,
            code: "analysis.unknownRun".into(),
            message: "No analysis run matches the supplied identifier.".into(),
        }],
    });
    let poll_result = match operation_error.clone() {
        Some(error) => Err(error),
        None => Ok(summary()),
    };
    let list_runs_result = match operation_error.clone() {
        Some(error) => Err(error),
        None => Ok(AnalysisListRunsResult { runs: Vec::new() }),
    };
    let delete_run_result = match operation_error.clone() {
        Some(error) => Err(error),
        None => Ok(AnalysisDeleteRunResult {
            state: AnalysisRunDeletionState::Deleted,
        }),
    };
    let cancel_result = match operation_error {
        Some(error) => Err(error),
        None => Ok(()),
    };
    Arc::new(FixedAnalysisService {
        calls,
        start_result: Ok(AnalysisStartResult::Accepted {
            run_id: RUN_ID.into(),
            requested_at: 1_000,
        }),
        get_active_result: Ok(AnalysisGetActiveResult::None),
        get_last_result: Ok(AnalysisGetLastResult::None),
        list_runs_result,
        delete_run_result,
        poll_result,
        list_changed_files_result: Ok(list_changed_files_fixture_result()),
        get_file_content_result: Ok(AnalysisFileContentResult {
            path: "src/Renamed.cs".into(),
            previous_path: None,
            status: AnalysisFileContentStatus::Modified,
            side: AnalysisFileSide::Before,
            state: AnalysisFileState::Available,
            text: Some("class Renamed {}".into()),
            redacted_line_count: 0,
            changed_lines: None,
            exceeded_analysis_blob_limit: false,
        }),
        cancel_result,
    })
}

fn list_changed_files_fixture_result() -> AnalysisListChangedFilesResult {
    let envelope: serde_json::Value = serde_json::from_str(LIST_CHANGED_FILES_FIXTURE)
        .expect("the shared changed-file list fixture should be JSON");
    serde_json::from_value(envelope["result"].clone())
        .expect("the shared changed-file list fixture should deserialize")
}

fn summary() -> AnalysisRunSummary {
    AnalysisRunSummary {
        run_id: RUN_ID.into(),
        state: AnalysisRunState::PendingCapture,
        repository: AnalysisRepository {
            repository_id: "5298a1b2-3c4d-4e5f-8a9b-0123456789ab".into(),
            display_name: "change_lens".into(),
            canonical_path: REPOSITORY_PATH.into(),
            head: "0123456789abcdef0123456789abcdef01234567".into(),
        },
        comparison: AnalysisComparison {
            target: TARGET.into(),
            source: None,
            target_revision: "89abcdef0123456789abcdef0123456789abcdef".into(),
            freshness_token: FRESHNESS_TOKEN.into(),
        },
        requested_at: 1_000,
        capture_started_at: None,
        captured_at: None,
        snapshot_id: None,
        cancellation_requested: false,
        change_context_provided: false,
        facts: Vec::new(),
        terminal: None,
        interrupted_at: None,
        interruption_reason: None,
        reading_model: None,
        validation_removals: None,
    }
}
