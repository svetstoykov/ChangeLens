use crate::engine_protocol::{
    EngineActionError, await_action_task, report_rust_originated_failure,
};
use crate::provider_settings::{
    ProviderModelsResult, ProviderSettingsGetResult, ProviderSettingsRemovedResult,
    ProviderSettingsSavedResult, ProviderSettingsState, ProviderSettingsTestAndSaveRequest,
};
use tauri::State;

/// Reads the saved provider settings state.
#[tauri::command]
pub(crate) async fn get_provider_settings(
    state: State<'_, ProviderSettingsState>,
) -> Result<ProviderSettingsGetResult, EngineActionError> {
    let service = state.service();
    let result = await_action_task(move || service.get_provider_settings()).await;
    report_rust_originated_failure(&result);
    result
}

/// Lists the bundled models for one provider.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn list_provider_models(
    state: State<'_, ProviderSettingsState>,
    provider: String,
) -> Result<ProviderModelsResult, EngineActionError> {
    let service = state.service();
    let result = await_action_task(move || service.list_provider_models(&provider)).await;
    report_rust_originated_failure(&result);
    result
}

/// Tests and saves one provider profile.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn test_and_save_provider(
    state: State<'_, ProviderSettingsState>,
    request: ProviderSettingsTestAndSaveRequest,
) -> Result<ProviderSettingsSavedResult, EngineActionError> {
    let service = state.service();
    let result = await_action_task(move || service.test_and_save_provider(request)).await;
    report_rust_originated_failure(&result);
    result
}

/// Removes the saved provider profile after revision validation.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn remove_provider(
    state: State<'_, ProviderSettingsState>,
    expected_revision: String,
) -> Result<ProviderSettingsRemovedResult, EngineActionError> {
    let service = state.service();
    let result = await_action_task(move || service.remove_provider(&expected_revision)).await;
    report_rust_originated_failure(&result);
    result
}
