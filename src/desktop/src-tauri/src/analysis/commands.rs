use crate::analysis::{
    AnalysisDeleteRunResult, AnalysisFileContentResult, AnalysisFileSide, AnalysisGetActiveResult,
    AnalysisGetLastResult, AnalysisListChangedFilesResult, AnalysisListRunsResult,
    AnalysisRunSummary, AnalysisStartResult,
};
use crate::engine_protocol::{
    EngineActionError, await_action_task, report_rust_originated_failure,
};
use tauri::State;

use super::services::AnalysisState;

/// Starts an analysis run for a prepared comparison.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn analysis_start(
    state: State<'_, AnalysisState>,
    path: String,
    target: String,
    source: Option<String>,
    freshness_token: String,
    change_context: Option<String>,
    provider_revision: String,
) -> Result<AnalysisStartResult, EngineActionError> {
    let analysis_service = state.service();
    let result = await_action_task(move || {
        analysis_service.start(
            &path,
            &target,
            source.as_deref(),
            &freshness_token,
            change_context.as_deref(),
            &provider_revision,
        )
    })
    .await;

    report_rust_originated_failure(&result);

    result
}

/// Looks up the active analysis run for a repository, if one exists.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn analysis_get_active(
    state: State<'_, AnalysisState>,
    path: String,
) -> Result<AnalysisGetActiveResult, EngineActionError> {
    let analysis_service = state.service();
    let result = await_action_task(move || analysis_service.get_active(&path)).await;

    report_rust_originated_failure(&result);

    result
}

/// Looks up the most recently completed analysis run for a repository, if one exists.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn analysis_get_last(
    state: State<'_, AnalysisState>,
    path: String,
) -> Result<AnalysisGetLastResult, EngineActionError> {
    let analysis_service = state.service();
    let result = await_action_task(move || analysis_service.get_last(&path)).await;

    report_rust_originated_failure(&result);

    result
}

/// Polls the current summary of one analysis run.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn analysis_poll_run(
    state: State<'_, AnalysisState>,
    run_id: String,
) -> Result<AnalysisRunSummary, EngineActionError> {
    let analysis_service = state.service();
    let result = await_action_task(move || analysis_service.poll_run(&run_id)).await;

    report_rust_originated_failure(&result);

    result
}

/// Lists every terminal analysis run of a repository with its freshness.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn analysis_list_runs(
    state: State<'_, AnalysisState>,
    path: String,
) -> Result<AnalysisListRunsResult, EngineActionError> {
    let analysis_service = state.service();
    let result = await_action_task(move || analysis_service.list_runs(&path)).await;

    report_rust_originated_failure(&result);

    result
}

/// Deletes one terminal analysis run.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn analysis_delete_run(
    state: State<'_, AnalysisState>,
    run_id: String,
) -> Result<AnalysisDeleteRunResult, EngineActionError> {
    let analysis_service = state.service();
    let result = await_action_task(move || analysis_service.delete_run(&run_id)).await;

    report_rust_originated_failure(&result);

    result
}

/// Lists the changed files of a completed analysis run.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn analysis_list_changed_files(
    state: State<'_, AnalysisState>,
    run_id: String,
) -> Result<AnalysisListChangedFilesResult, EngineActionError> {
    let analysis_service = state.service();
    let result = await_action_task(move || analysis_service.list_changed_files(&run_id)).await;

    report_rust_originated_failure(&result);

    result
}

/// Reads one side of one file of a completed analysis run.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn analysis_get_file_content(
    state: State<'_, AnalysisState>,
    run_id: String,
    path: String,
    side: AnalysisFileSide,
) -> Result<AnalysisFileContentResult, EngineActionError> {
    let analysis_service = state.service();
    let result =
        await_action_task(move || analysis_service.get_file_content(&run_id, &path, side)).await;

    report_rust_originated_failure(&result);

    result
}

/// Requests cancellation of one analysis run.
#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn analysis_cancel(
    state: State<'_, AnalysisState>,
    run_id: String,
) -> Result<(), EngineActionError> {
    let analysis_service = state.service();
    let result = await_action_task(move || analysis_service.cancel(&run_id)).await;

    report_rust_originated_failure(&result);

    result
}
