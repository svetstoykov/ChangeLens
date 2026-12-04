use crate::editor_links::{EditorLinkOpenerState, build_vs_code_file_url};
use crate::engine_protocol::{
    EngineActionError, await_action_task, report_rust_originated_failure,
};
use tauri::State;

#[tauri::command(rename_all = "camelCase")]
pub(crate) async fn open_in_vs_code(
    state: State<'_, EditorLinkOpenerState>,
    repository_path: String,
    path: String,
    line: u32,
) -> Result<(), EngineActionError> {
    let url = match build_vs_code_file_url(&repository_path, &path, line) {
        Ok(url) => url,
        Err(error) => {
            let result = Err(error);
            report_rust_originated_failure(&result);
            return result;
        }
    };

    let opener = state.opener();
    let result = await_action_task(move || opener.open_url(&url)).await;
    report_rust_originated_failure(&result);
    result
}
