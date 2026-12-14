#[path = "../support/mod.rs"]
mod support;

use changelens_desktop_lib::configure_desktop;
use changelens_desktop_lib::editor_links::EditorLinkOpenerState;
use changelens_desktop_lib::engine_protocol::{
    ActionErrorDetail, ActionErrorKind, EngineActionError, EngineClient, OperationErrorType,
};
use changelens_desktop_lib::engine_status::EngineStatusState;
use changelens_desktop_lib::preferences::PreferenceState;
use changelens_desktop_lib::provider_settings::{
    ProviderModelOption, ProviderModelsResult, ProviderProfileSummary, ProviderSettingsGetResult,
    ProviderSettingsKey, ProviderSettingsRemovedResult, ProviderSettingsRemovedState,
    ProviderSettingsSavedResult, ProviderSettingsSavedState, ProviderSettingsService,
    ProviderSettingsState, ProviderSettingsTestAndSaveRequest,
};
use changelens_desktop_lib::repositories::{RepositoryFolderPickerState, RepositoryState};
use std::sync::{Arc, Mutex};
use support::{
    SuccessfulEngineStatusService, UnusedComparisonService, UnusedEditorLinkOpener,
    UnusedRepositoryFolderPicker, UnusedRepositoryService,
};
use tauri::test::{INVOKE_KEY, get_ipc_response, mock_builder, mock_context, noop_assets};

const REVISION: &str = "rev-local-0123456789";

struct FixedProviderSettingsService {
    calls: Arc<Mutex<Vec<ProviderSettingsCall>>>,
    get_result: Result<ProviderSettingsGetResult, EngineActionError>,
    models_result: Result<ProviderModelsResult, EngineActionError>,
    save_result: Result<ProviderSettingsSavedResult, EngineActionError>,
    remove_result: Result<ProviderSettingsRemovedResult, EngineActionError>,
}

impl ProviderSettingsService for FixedProviderSettingsService {
    fn get_provider_settings(&self) -> Result<ProviderSettingsGetResult, EngineActionError> {
        self.record(ProviderSettingsCall::Get);
        self.get_result.clone()
    }

    fn list_provider_models(
        &self,
        provider: &str,
    ) -> Result<ProviderModelsResult, EngineActionError> {
        self.record(ProviderSettingsCall::ListModels {
            provider: provider.to_owned(),
        });
        self.models_result.clone()
    }

    fn test_and_save_provider(
        &self,
        request: ProviderSettingsTestAndSaveRequest,
    ) -> Result<ProviderSettingsSavedResult, EngineActionError> {
        self.record(ProviderSettingsCall::TestAndSave { request });
        self.save_result.clone()
    }

    fn remove_provider(
        &self,
        expected_revision: &str,
    ) -> Result<ProviderSettingsRemovedResult, EngineActionError> {
        self.record(ProviderSettingsCall::Remove {
            expected_revision: expected_revision.to_owned(),
        });
        self.remove_result.clone()
    }
}

impl FixedProviderSettingsService {
    fn record(&self, call: ProviderSettingsCall) {
        self.calls
            .lock()
            .expect("the recorded provider settings calls should be available")
            .push(call);
    }
}

enum ProviderSettingsCall {
    Get,
    ListModels {
        provider: String,
    },
    TestAndSave {
        request: ProviderSettingsTestAndSaveRequest,
    },
    Remove {
        expected_revision: String,
    },
}

#[test]
fn get_provider_settings_returns_the_absent_state() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "get_provider_settings",
        tauri::ipc::InvokeBody::Json(serde_json::json!({})),
        provider_settings_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the absent provider settings result should be returned");

    assert_eq!(response, serde_json::json!({ "state": "absent" }));
    assert!(matches!(
        calls
            .lock()
            .expect("the recorded provider settings calls should be available")
            .as_slice(),
        [ProviderSettingsCall::Get]
    ));
}

#[test]
fn list_provider_models_forwards_the_camel_case_provider_and_shape() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "list_provider_models",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "provider": "local" })),
        provider_settings_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the provider models result should be returned");

    assert_eq!(
        response,
        serde_json::json!({
            "models": [{
                "id": "qwen2.5-coder",
                "displayName": "Qwen 2.5 Coder",
                "contextWindowTokens": 128000,
                "maxOutputTokens": 8192,
            }],
            "manualEntryAllowed": true,
        })
    );
    let calls = calls
        .lock()
        .expect("the recorded provider settings calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [ProviderSettingsCall::ListModels { provider, .. }] if provider == "local"
    ));
}

#[test]
fn test_and_save_provider_forwards_every_camel_case_field_and_key_mode() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "test_and_save_provider",
        tauri::ipc::InvokeBody::Json(serde_json::json!({
            "request": {
                "expectedRevision": null,
                "proposedRevision": REVISION,
                "provider": "deepseek",
                "connection": "apiKey",
                "model": "deepseek-chat",
                "contextWindowTokens": 128000,
                "maxOutputTokens": 8192,
                "inputLimitTokens": 100000,
                "key": { "mode": "replace", "apiKey": "sk-test-SENTINEL-0007" },
            }
        })),
        provider_settings_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the saved provider settings result should be returned");

    assert_eq!(
        response,
        serde_json::json!({
            "state": "saved",
            "profile": {
                "revision": REVISION,
                "provider": "local",
                "connection": "local",
                "model": "qwen2.5-coder",
                "contextWindowTokens": 128000,
                "maxOutputTokens": 8192,
                "port": 11434,
                "keySaved": false,
                "destination": "http://127.0.0.1:11434/v1",
            }
        })
    );
    let calls = calls
        .lock()
        .expect("the recorded provider settings calls should be available");
    let ProviderSettingsCall::TestAndSave { request, .. } = &calls[0] else {
        panic!("the test-and-save call should be recorded");
    };
    assert_eq!(request.expected_revision, None);
    assert_eq!(request.proposed_revision, REVISION);
    assert_eq!(request.provider, "deepseek");
    assert_eq!(request.connection, "apiKey");
    assert_eq!(request.model, "deepseek-chat");
    assert_eq!(request.context_window_tokens, 128000);
    assert_eq!(request.max_output_tokens, 8192);
    assert_eq!(request.input_limit_tokens, Some(100000));
    assert!(matches!(
        &request.key,
        Some(ProviderSettingsKey::Replace { api_key }) if api_key == "sk-test-SENTINEL-0007"
    ));
}

#[test]
fn remove_provider_forwards_the_expected_revision_and_shape() {
    let calls = Arc::new(Mutex::new(Vec::new()));
    let response = invoke_command(
        "remove_provider",
        tauri::ipc::InvokeBody::Json(serde_json::json!({ "expectedRevision": REVISION })),
        provider_settings_service(Arc::clone(&calls), Ok(())),
    )
    .expect("the removed provider settings result should be returned");

    assert_eq!(response, serde_json::json!({ "state": "removed" }));
    let calls = calls
        .lock()
        .expect("the recorded provider settings calls should be available");
    assert!(matches!(
        calls.as_slice(),
        [ProviderSettingsCall::Remove { expected_revision, .. }] if expected_revision == REVISION
    ));
}

#[test]
fn provider_settings_operation_errors_reach_the_command_boundary() {
    let response = invoke_command(
        "get_provider_settings",
        tauri::ipc::InvokeBody::Json(serde_json::json!({})),
        provider_settings_service(Arc::new(Mutex::new(Vec::new())), Err(())),
    )
    .expect_err("the operation error should reach the provider settings command boundary");

    assert_eq!(response["errors"][0]["code"], "providerSettings.busy");
    assert_eq!(
        response["errors"][0]["message"],
        "An analysis run is active or pending, so the provider settings cannot change."
    );
}

#[test]
fn configured_application_exposes_no_generic_provider_settings_action_command() {
    let response = invoke_command(
        "provider_settings_action",
        tauri::ipc::InvokeBody::Json(serde_json::json!({})),
        provider_settings_service(Arc::new(Mutex::new(Vec::new())), Ok(())),
    )
    .expect_err("the application must not expose a generic provider settings action command");

    assert!(response.to_string().contains("provider_settings_action"));
}

fn invoke_command(
    command: &str,
    body: tauri::ipc::InvokeBody,
    provider_settings_service: Arc<dyn ProviderSettingsService>,
) -> Result<serde_json::Value, serde_json::Value> {
    let app = configure_desktop(
        mock_builder(),
        EngineStatusState::new(Arc::new(SuccessfulEngineStatusService)),
        RepositoryState::new(Arc::new(UnusedRepositoryService)),
        RepositoryFolderPickerState::new(Arc::new(UnusedRepositoryFolderPicker)),
        changelens_desktop_lib::comparisons::ComparisonState::new(Arc::new(
            UnusedComparisonService,
        )),
        changelens_desktop_lib::analysis::AnalysisState::new(Arc::new(EngineClient::new())),
        PreferenceState::new(Arc::new(EngineClient::new())),
        ProviderSettingsState::new(provider_settings_service),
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

fn provider_settings_service(
    calls: Arc<Mutex<Vec<ProviderSettingsCall>>>,
    error: Result<(), ()>,
) -> Arc<dyn ProviderSettingsService> {
    let operation_error = error.err().map(|_| EngineActionError {
        kind: ActionErrorKind::Operation,
        request_id: Some("desktop-51".into()),
        errors: vec![ActionErrorDetail {
            error_type: OperationErrorType::Conflict,
            code: "providerSettings.busy".into(),
            message:
                "An analysis run is active or pending, so the provider settings cannot change."
                    .into(),
        }],
    });
    let get_result = match operation_error.clone() {
        Some(error) => Err(error),
        None => Ok(ProviderSettingsGetResult::Absent),
    };
    let models_result = match operation_error.clone() {
        Some(error) => Err(error),
        None => Ok(ProviderModelsResult {
            models: vec![ProviderModelOption {
                id: "qwen2.5-coder".into(),
                display_name: "Qwen 2.5 Coder".into(),
                context_window_tokens: 128_000,
                max_output_tokens: 8_192,
                input_limit_tokens: None,
            }],
            manual_entry_allowed: true,
        }),
    };
    let save_result = match operation_error.clone() {
        Some(error) => Err(error),
        None => Ok(ProviderSettingsSavedResult {
            state: ProviderSettingsSavedState::Saved,
            profile: local_profile(),
        }),
    };
    let remove_result = match operation_error {
        Some(error) => Err(error),
        None => Ok(ProviderSettingsRemovedResult {
            state: ProviderSettingsRemovedState::Removed,
        }),
    };

    Arc::new(FixedProviderSettingsService {
        calls,
        get_result,
        models_result,
        save_result,
        remove_result,
    })
}

fn local_profile() -> ProviderProfileSummary {
    ProviderProfileSummary {
        revision: REVISION.into(),
        provider: "local".into(),
        connection: "local".into(),
        model: "qwen2.5-coder".into(),
        context_window_tokens: 128_000,
        max_output_tokens: 8_192,
        input_limit_tokens: None,
        port: Some(11434),
        key_saved: false,
        destination: "http://127.0.0.1:11434/v1".into(),
    }
}
