use crate::engine_protocol::EngineActionError;
use crate::repositories::{RepositoryHistory, RepositoryOpenResult, RepositoryRestoreResult};

/// Defines repository actions provided by the local analysis engine.
pub trait RepositoryService: Send + Sync {
    /// Opens a repository and returns its durable history metadata.
    fn open_repository_record(&self, path: &str)
    -> Result<RepositoryOpenResult, EngineActionError>;

    /// Restores and revalidates the last selected repository.
    fn restore_last_repository(&self) -> Result<RepositoryRestoreResult, EngineActionError>;

    /// Lists retained recent repository metadata without revalidation.
    fn list_recent_repositories(&self) -> Result<RepositoryHistory, EngineActionError>;

    /// Removes one retained repository-history entry.
    fn remove_recent_repository(&self, repository_id: &str) -> Result<(), EngineActionError>;
}
