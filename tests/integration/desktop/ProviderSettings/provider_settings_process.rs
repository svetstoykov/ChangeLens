#[path = "../support/mod.rs"]
mod support;

use changelens_desktop_lib::engine_protocol::{ActionErrorKind, EngineClient};
use changelens_desktop_lib::provider_settings::{
    ProviderModelsResult, ProviderSettingsGetResult, ProviderSettingsKey,
    ProviderSettingsRemovedResult, ProviderSettingsRemovedState, ProviderSettingsSavedResult,
    ProviderSettingsSavedState, ProviderSettingsService, ProviderSettingsTestAndSaveRequest,
};
use support::fixture_engine_client;

const REVISION: &str = "rev-local-0123456789";

#[test]
fn provider_settings_actions_reuse_one_process_and_parse_fixture_results() {
    let client = client_for_mode("provider-settings-configured");

    let get = client
        .get_provider_settings()
        .expect("the configured provider settings result must parse");
    let process_id = client
        .process_id_for_testing()
        .expect("the first provider settings action must start the fixture");
    let models = client
        .list_provider_models("local")
        .expect("the local provider models result must parse");
    let saved = client
        .test_and_save_provider(local_request())
        .expect("the saved provider settings result must parse");
    let removed = client
        .remove_provider(REVISION)
        .expect("the removed provider settings result must parse");

    let ProviderSettingsGetResult::Configured { profile } = get else {
        panic!("the fixture must return a configured profile");
    };
    assert_eq!(profile.revision, REVISION);
    assert_eq!(profile.provider, "local");
    assert_eq!(profile.destination, "http://127.0.0.1:11434/v1");
    assert!(!profile.key_saved);
    assert!(models.models.is_empty());
    assert!(models.manual_entry_allowed);
    assert_eq!(saved.state, ProviderSettingsSavedState::Saved);
    assert_eq!(saved.profile.revision, REVISION);
    assert_eq!(removed.state, ProviderSettingsRemovedState::Removed);
    assert_eq!(client.process_id_for_testing(), Some(process_id));
}

#[test]
fn provider_settings_unreadable_fixture_parses_the_recovery_revision() {
    let client = client_for_mode("provider-settings-unreadable");

    let result = client
        .get_provider_settings()
        .expect("the unreadable provider settings result must parse");

    let ProviderSettingsGetResult::Unreadable { recovery_revision } = result else {
        panic!("the fixture must return an unreadable state");
    };
    assert_eq!(recovery_revision.len(), 64);
}

#[test]
fn provider_settings_storage_failure_is_an_operation_error() {
    let client = client_for_mode("provider-settings-storage-failed");

    let error = client
        .get_provider_settings()
        .expect_err("the fixture must return a storage failure");

    assert_eq!(error.kind, ActionErrorKind::Operation);
    assert_eq!(error.errors[0].code, "providerSettings.storageFailed");
    assert_eq!(
        error.errors[0].message,
        "The provider profile file could not be accessed."
    );
}

#[test]
fn provider_settings_test_failures_preserve_the_safe_code_and_process() {
    let client = client_for_mode("provider-settings-test-bad-credentials-once");

    let error = client
        .test_and_save_provider(local_request())
        .expect_err("the fixture must fail the first connection test");
    let process_id = client
        .process_id_for_testing()
        .expect("operation errors must preserve the fixture process");
    let saved = client
        .test_and_save_provider(local_request())
        .expect("a later explicit action must use the same process");

    assert_eq!(error.kind, ActionErrorKind::Operation);
    assert_eq!(error.errors[0].code, "providerSettings.test.badCredentials");
    assert_eq!(
        error.errors[0].message,
        "The provider rejected the supplied credentials."
    );
    assert_eq!(saved.state, ProviderSettingsSavedState::Saved);
    assert_eq!(client.process_id_for_testing(), Some(process_id));
}

fn client_for_mode(mode: &str) -> EngineClient {
    fixture_engine_client(vec![mode.to_owned()])
}

#[test]
fn shared_get_and_result_fixtures_match_rust_models() {
    let absent: ProviderSettingsGetResult = result_of("provider-settings-get.absent.result.json");
    let configured: ProviderSettingsGetResult =
        result_of("provider-settings-get.configured-local.result.json");
    let unreadable: ProviderSettingsGetResult =
        result_of("provider-settings-get.unreadable.result.json");
    let models: ProviderModelsResult = result_of("provider-settings-models.hosted.result.json");
    let removed: ProviderSettingsRemovedResult = result_of("provider-settings-remove.result.json");
    let saved: ProviderSettingsSavedResult =
        result_of("provider-settings-test-and-save.local.result.json");

    assert!(matches!(absent, ProviderSettingsGetResult::Absent));
    let ProviderSettingsGetResult::Configured { profile } = configured else {
        panic!("the configured fixture must deserialize");
    };
    assert_eq!(profile.revision, REVISION);
    assert_eq!(profile.destination, "http://127.0.0.1:11434/v1");
    let ProviderSettingsGetResult::Unreadable { recovery_revision } = unreadable else {
        panic!("the unreadable fixture must deserialize");
    };
    assert_eq!(recovery_revision.len(), 64);
    assert_eq!(models.models[0].id, "deepseek-chat");
    assert_eq!(removed.state, ProviderSettingsRemovedState::Removed);
    assert_eq!(saved.state, ProviderSettingsSavedState::Saved);
}

#[test]
fn shared_test_and_save_request_fixture_matches_the_rust_request() {
    let fixture = fixture("provider-settings-test-and-save.hosted.request.json");
    let parameters = fixture["parameters"].clone();
    let request: ProviderSettingsTestAndSaveRequest =
        serde_json::from_value(parameters).expect("the hosted request fixture must deserialize");

    assert_eq!(request.proposed_revision, "rev-deepseek-9876543210");
    assert_eq!(request.provider, "deepseek");
    assert!(matches!(
        &request.key,
        Some(ProviderSettingsKey::Replace { api_key }) if api_key == "sk-test-SENTINEL-0007"
    ));
}

fn result_of<TResult: serde::de::DeserializeOwned>(fixture_name: &str) -> TResult {
    serde_json::from_value(fixture(fixture_name)["result"].clone())
        .expect("the shared result fixture must deserialize")
}

fn fixture(fixture_name: &str) -> serde_json::Value {
    let path = std::path::Path::new(env!("CARGO_MANIFEST_DIR"))
        .join("../../../contracts/engine-protocol/v1/fixtures")
        .join(fixture_name);
    serde_json::from_str(
        &std::fs::read_to_string(path).expect("the shared fixture file must be readable"),
    )
    .expect("the shared fixture must contain JSON")
}

fn local_request() -> ProviderSettingsTestAndSaveRequest {
    ProviderSettingsTestAndSaveRequest {
        expected_revision: None,
        proposed_revision: REVISION.into(),
        provider: "local".into(),
        connection: "local".into(),
        model: "qwen2.5-coder".into(),
        context_window_tokens: 32_768,
        max_output_tokens: 8_192,
        input_limit_tokens: None,
        port: Some(11434),
        key: None,
    }
}
