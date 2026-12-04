use crate::editor_links::EditorLinkOpener;
use std::sync::Arc;

/// Stores the link opener shared by desktop editor-link commands.
pub struct EditorLinkOpenerState(Arc<dyn EditorLinkOpener>);

impl EditorLinkOpenerState {
    /// Creates editor-link opener state backed by `opener`.
    pub fn new(opener: Arc<dyn EditorLinkOpener>) -> Self {
        Self(opener)
    }

    /// Returns the configured editor-link opener.
    pub(crate) fn opener(&self) -> Arc<dyn EditorLinkOpener> {
        Arc::clone(&self.0)
    }
}
