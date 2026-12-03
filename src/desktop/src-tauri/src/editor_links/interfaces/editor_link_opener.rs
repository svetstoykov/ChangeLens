use crate::engine_protocol::EngineActionError;

/// Defines the native URI-opening capability used by editor-link commands.
pub trait EditorLinkOpener: Send + Sync {
    /// Opens `url` through the operating system's registered handler.
    fn open_url(&self, url: &str) -> Result<(), EngineActionError>;
}
