//! The ChangeLens desktop shell: Tauri commands that forward user actions to the local analysis engine.

/// Analysis-run commands and their engine client.
pub mod analysis;
/// Comparison target, preparation, freshness, and remote-baseline commands.
pub mod comparisons;
/// Editor-link commands for opening files in an external editor.
pub mod editor_links;
/// The engine process, its line-delimited protocol, and shared protocol errors.
pub mod engine_protocol;
/// The engine status command.
pub mod engine_status;
/// Color-theme preference commands.
pub mod preferences;
/// AI provider settings commands.
pub mod provider_settings;
/// Repository open, history, and folder-picker commands.
pub mod repositories;

use analysis::{
    AnalysisState, analysis_cancel, analysis_delete_run, analysis_get_active,
    analysis_get_file_content, analysis_get_last, analysis_list_changed_files, analysis_list_runs,
    analysis_poll_run, analysis_start,
};
use comparisons::{
    ComparisonState, comparison_check_freshness, comparison_check_remote_baseline,
    comparison_list_targets, comparison_prepare, comparison_refresh_remote_baseline,
};
use editor_links::{EditorLinkOpenerState, NativeEditorLinkOpener, open_in_vs_code};
use engine_protocol::EngineClient;
use engine_status::{EngineStatusState, engine_check_status};
use preferences::{PreferenceState, preference_get_color_theme, preference_set_color_theme};
use provider_settings::{
    ProviderSettingsState, get_provider_settings, list_provider_models, remove_provider,
    test_and_save_provider,
};
use repositories::{
    NativeRepositoryFolderPicker, RepositoryFolderPickerState, RepositoryState,
    repository_list_recent, repository_open, repository_remove_recent, repository_restore_last,
    select_repository_folder,
};
use std::sync::Arc;
use tauri::Manager;

const PRIMARY_WINDOW_LABEL: &str = "main";

/// Configures the desktop runtime with its explicit commands and injected services.
#[allow(clippy::too_many_arguments)]
pub fn configure_desktop<R: tauri::Runtime>(
    builder: tauri::Builder<R>,
    engine_status_state: EngineStatusState,
    repository_state: RepositoryState,
    repository_folder_picker_state: RepositoryFolderPickerState,
    comparison_state: ComparisonState,
    analysis_state: AnalysisState,
    preference_state: PreferenceState,
    provider_settings_state: ProviderSettingsState,
    editor_link_opener_state: EditorLinkOpenerState,
) -> tauri::Builder<R> {
    builder
        .manage(engine_status_state)
        .manage(repository_state)
        .manage(repository_folder_picker_state)
        .manage(comparison_state)
        .manage(analysis_state)
        .manage(preference_state)
        .manage(provider_settings_state)
        .manage(editor_link_opener_state)
        .invoke_handler(tauri::generate_handler![
            engine_check_status,
            select_repository_folder,
            repository_open,
            repository_restore_last,
            repository_list_recent,
            repository_remove_recent,
            preference_get_color_theme,
            preference_set_color_theme,
            comparison_list_targets,
            comparison_prepare,
            comparison_check_freshness,
            comparison_check_remote_baseline,
            comparison_refresh_remote_baseline,
            analysis_start,
            analysis_get_active,
            analysis_get_last,
            analysis_poll_run,
            analysis_list_changed_files,
            analysis_get_file_content,
            analysis_cancel,
            analysis_list_runs,
            analysis_delete_run,
            get_provider_settings,
            list_provider_models,
            test_and_save_provider,
            remove_provider,
            open_in_vs_code,
        ])
}

/// Handles desktop lifecycle events that affect the Engine process.
#[doc(hidden)]
pub fn handle_desktop_run_event(engine_client: &EngineClient, event: &tauri::RunEvent) {
    if matches!(event, tauri::RunEvent::ExitRequested { .. }) {
        engine_client.shutdown();
    }
}

fn focus_primary_window<R: tauri::Runtime>(app_handle: &tauri::AppHandle<R>) {
    let Some(window) = app_handle.get_webview_window(PRIMARY_WINDOW_LABEL) else {
        return;
    };

    let _ = window.unminimize();
    let _ = window.set_focus();
}

/// Builds and runs the desktop application until it exits.
#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    let engine_client = Arc::new(EngineClient::new());

    let app = configure_desktop(
        tauri::Builder::default().plugin(tauri_plugin_single_instance::init(
            |app_handle, _arguments, _working_directory| {
                focus_primary_window(app_handle);
            },
        )),
        EngineStatusState::new(engine_client.clone()),
        RepositoryState::new(engine_client.clone()),
        RepositoryFolderPickerState::new(Arc::new(NativeRepositoryFolderPicker)),
        ComparisonState::new(engine_client.clone()),
        AnalysisState::new(engine_client.clone()),
        PreferenceState::new(engine_client.clone()),
        ProviderSettingsState::new(engine_client.clone()),
        EditorLinkOpenerState::new(Arc::new(NativeEditorLinkOpener)),
    )
    .build(tauri::generate_context!())
    .expect("the ChangeLens desktop runtime could not be started");

    app.run(move |_app_handle, event| handle_desktop_run_event(&engine_client, &event));
}
