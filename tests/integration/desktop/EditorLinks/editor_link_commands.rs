#[path = "../support/mod.rs"]
mod support;

use changelens_desktop_lib::analysis::AnalysisState;
use changelens_desktop_lib::comparisons::ComparisonState;
use changelens_desktop_lib::configure_desktop;
use changelens_desktop_lib::editor_links::{EditorLinkOpener, EditorLinkOpenerState};
use changelens_desktop_lib::engine_protocol::{
    ActionErrorDetail, ActionErrorKind, EngineActionError, EngineClient, OperationErrorType,
};
use changelens_desktop_lib::engine_status::EngineStatusState;
use changelens_desktop_lib::preferences::PreferenceState;
use changelens_desktop_lib::repositories::{RepositoryFolderPickerState, RepositoryState};
use std::sync::{Arc, Mutex};
use std::thread::ThreadId;
use support::{
    SuccessfulEngineStatusService, UnusedComparisonService, UnusedRepositoryFolderPicker,
    UnusedRepositoryService,
};
use tauri::test::{INVOKE_KEY, get_ipc_response, mock_builder, mock_context, noop_assets};

struct RecordedOpenCall {
    url: String,
    thread_id: ThreadId,
}

struct FixedEditorLinkOpener {
    calls: Arc<Mutex<Vec<RecordedOpenCall>>>,
    result: Result<(), EngineActionError>,
}

impl EditorLinkOpener for FixedEditorLinkOpener {
    fn open_url(&self, url: &str) -> Result<(), EngineActionError> {
        self.calls
            .lock()
            .expect("the recorded editor-link calls should be available")
            .push(RecordedOpenCall {
                url: url.to_owned(),
                thread_id: std::thread::current().id(),
            });

        self.result.clone()
    }
}

#[test]
fn open_in_vs_code_validates_encodes_and_invokes_injected_opener_on_blocking_worker() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let opener: Arc<dyn EditorLinkOpener> = Arc::new(FixedEditorLinkOpener {
        calls: Arc::clone(&calls),
        result: Ok(()),
    });
    let calling_thread = std::thread::current().id();

    let response = invoke_command(
        "open_in_vs_code",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "repositoryPath": "/Users/dev/My Repo",
            "path": "src/Проекти/file #1.ts",
            "line": 42,
        })),
        opener,
    )
    .expect("valid open_in_vs_code arguments should succeed");

    assert_eq!(response, serde_json::Value::Null);

    let recorded = calls
        .lock()
        .expect("the recorded editor-link calls should be available");
    assert_eq!(recorded.len(), 1);
    assert_eq!(
        recorded[0].url,
        "vscode://file/Users/dev/My%20Repo/src/%D0%9F%D1%80%D0%BE%D0%B5%D0%BA%D1%82%D0%B8/file%20%231.ts:42"
    );
    assert_ne!(recorded[0].thread_id, calling_thread);
}

#[test]
fn open_in_vs_code_rejects_invalid_inputs_without_invoking_opener() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let opener: Arc<dyn EditorLinkOpener> = Arc::new(FixedEditorLinkOpener {
        calls: Arc::clone(&calls),
        result: Ok(()),
    });

    let relative_repo_error = invoke_command(
        "open_in_vs_code",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "repositoryPath": "relative/repo",
            "path": "src/lib.rs",
            "line": 10,
        })),
        Arc::clone(&opener),
    )
    .expect_err("a relative repository path should be rejected");
    assert_eq!(
        relative_repo_error,
        serde_json::json!({
            "kind": "transport",
            "errors": [{
                "type": "Validation",
                "code": "editorLink.invalidRepositoryPath",
                "message": "The repository path must be an absolute path.",
            }],
        })
    );

    let traversal_error = invoke_command(
        "open_in_vs_code",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "repositoryPath": "/Users/dev/repo",
            "path": "../secrets.txt",
            "line": 10,
        })),
        Arc::clone(&opener),
    )
    .expect_err("a parent-traversal path should be rejected");
    assert_eq!(
        traversal_error,
        serde_json::json!({
            "kind": "transport",
            "errors": [{
                "type": "Validation",
                "code": "editorLink.invalidPath",
                "message": "The file path must not contain empty, current-directory, or parent-traversal segments.",
            }],
        })
    );

    let zero_line_error = invoke_command(
        "open_in_vs_code",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "repositoryPath": "/Users/dev/repo",
            "path": "src/lib.rs",
            "line": 0,
        })),
        opener,
    )
    .expect_err("line 0 should be rejected");
    assert_eq!(
        zero_line_error,
        serde_json::json!({
            "kind": "transport",
            "errors": [{
                "type": "Validation",
                "code": "editorLink.invalidLine",
                "message": "The line number must be at least 1.",
            }],
        })
    );

    assert!(
        calls
            .lock()
            .expect("the recorded editor-link calls should be available")
            .is_empty(),
        "invalid inputs must never invoke the native opener"
    );
}

#[test]
fn open_in_vs_code_propagates_opener_failure_as_structured_error() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let opener = Arc::new(FixedEditorLinkOpener {
        calls: Arc::clone(&calls),
        result: Err(EngineActionError {
            kind: ActionErrorKind::Transport,
            request_id: None,
            errors: vec![ActionErrorDetail {
                error_type: OperationErrorType::ExternalDependencyFailure,
                code: "desktop.editorLinkOpenFailed".into(),
                message: "Visual Studio Code could not be opened for this file.".into(),
            }],
        }),
    });

    let response = invoke_command(
        "open_in_vs_code",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "repositoryPath": "/Users/dev/repo",
            "path": "src/lib.rs",
            "line": 3,
        })),
        opener,
    )
    .expect_err("an opener failure should reject the command");

    assert_eq!(
        response,
        serde_json::json!({
            "kind": "transport",
            "errors": [{
                "type": "ExternalDependencyFailure",
                "code": "desktop.editorLinkOpenFailed",
                "message": "Visual Studio Code could not be opened for this file.",
            }],
        })
    );
    assert_eq!(
        calls
            .lock()
            .expect("the recorded editor-link calls should be available")
            .len(),
        1
    );
}

#[test]
fn configured_application_does_not_expose_generic_action_or_plugin_opener_commands() {
    let opener: Arc<dyn EditorLinkOpener> = Arc::new(FixedEditorLinkOpener {
        calls: Arc::new(Mutex::new(Vec::new())),
        result: Ok(()),
    });

    let engine_action_response = invoke_command(
        "engine_action",
        tauri::ipc::InvokeBody::Json(serde_json::json!({})),
        Arc::clone(&opener),
    )
    .expect_err("the application must not expose a generic engine action command");
    assert!(engine_action_response.to_string().contains("engine_action"));

    let plugin_opener_response = invoke_command(
        "plugin:opener|open_url",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "url": "https://example.com",
        })),
        opener,
    )
    .expect_err("the application must not expose plugin:opener|open_url to IPC");
    assert!(plugin_opener_response.to_string().contains("opener"));
}

fn invoke_command(
    command: &str,
    body: tauri::ipc::InvokeBody,
    opener: Arc<dyn EditorLinkOpener>,
) -> Result<serde_json::Value, serde_json::Value> {
    let app = configure_desktop(
        mock_builder(),
        EngineStatusState::new(Arc::new(SuccessfulEngineStatusService)),
        RepositoryState::new(Arc::new(UnusedRepositoryService)),
        RepositoryFolderPickerState::new(Arc::new(UnusedRepositoryFolderPicker)),
        ComparisonState::new(Arc::new(UnusedComparisonService)),
        AnalysisState::new(Arc::new(EngineClient::new())),
        PreferenceState::new(Arc::new(EngineClient::new())),
        changelens_desktop_lib::provider_settings::ProviderSettingsState::new(Arc::new(
            EngineClient::new(),
        )),
        EditorLinkOpenerState::new(opener),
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
