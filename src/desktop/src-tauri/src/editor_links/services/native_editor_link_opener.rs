use crate::editor_links::EditorLinkOpener;
use crate::engine_protocol::{EngineActionError, OperationErrorType};

/// Opens editor links through the operating system's native URI handler.
pub struct NativeEditorLinkOpener;

impl EditorLinkOpener for NativeEditorLinkOpener {
    fn open_url(&self, url: &str) -> Result<(), EngineActionError> {
        tauri_plugin_opener::open_url(url, None::<&str>).map_err(|_| {
            EngineActionError::transport(
                None,
                "desktop.editorLinkOpenFailed",
                OperationErrorType::ExternalDependencyFailure,
                "Visual Studio Code could not be opened for this file.",
            )
        })
    }
}
