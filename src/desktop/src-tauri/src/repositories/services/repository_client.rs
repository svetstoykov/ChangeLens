use crate::engine_protocol::{EngineActionError, EngineClient};
use crate::repositories::constants::{
    REPOSITORY_LIST_RECENT_ACTION, REPOSITORY_OPEN_ACTION, REPOSITORY_REMOVE_RECENT_ACTION,
    REPOSITORY_RESPONSE_TIMEOUT, REPOSITORY_RESTORE_LAST_ACTION,
};
use crate::repositories::{
    RepositoryHistory, RepositoryOpenParameters, RepositoryOpenResult,
    RepositoryRemoveRecentParameters, RepositoryRestoreResult, RepositoryService,
};
use std::time::Duration;

impl RepositoryService for EngineClient {
    fn open_repository_record(
        &self,
        path: &str,
    ) -> Result<RepositoryOpenResult, EngineActionError> {
        self.open_repository_with_timeout(path, REPOSITORY_RESPONSE_TIMEOUT)
    }

    fn restore_last_repository(&self) -> Result<RepositoryRestoreResult, EngineActionError> {
        self.execute_action::<Option<()>, RepositoryRestoreResult>(
            REPOSITORY_RESTORE_LAST_ACTION,
            None,
            REPOSITORY_RESPONSE_TIMEOUT,
        )
    }

    fn list_recent_repositories(&self) -> Result<RepositoryHistory, EngineActionError> {
        self.execute_action::<Option<()>, RepositoryHistory>(
            REPOSITORY_LIST_RECENT_ACTION,
            None,
            REPOSITORY_RESPONSE_TIMEOUT,
        )
    }

    fn remove_recent_repository(&self, repository_id: &str) -> Result<(), EngineActionError> {
        self.execute_action::<_, ()>(
            REPOSITORY_REMOVE_RECENT_ACTION,
            Some(RepositoryRemoveRecentParameters { repository_id }),
            REPOSITORY_RESPONSE_TIMEOUT,
        )
    }
}

impl EngineClient {
    /// Opens a repository with an explicit response `timeout`.
    #[cfg(feature = "test-support")]
    pub fn open_repository_with_timeout_for_testing(
        &self,
        path: &str,
        timeout: Duration,
    ) -> Result<RepositoryOpenResult, EngineActionError> {
        self.open_repository_with_timeout(path, timeout)
    }

    fn open_repository_with_timeout(
        &self,
        path: &str,
        timeout: Duration,
    ) -> Result<RepositoryOpenResult, EngineActionError> {
        self.execute_action::<_, RepositoryOpenResult>(
            REPOSITORY_OPEN_ACTION,
            Some(RepositoryOpenParameters { path }),
            timeout,
        )
    }
}

#[cfg(test)]
mod request_fixture_tests {
    use crate::engine_protocol::assert_matches_request_fixture;
    use crate::repositories::constants::{
        REPOSITORY_LIST_RECENT_ACTION, REPOSITORY_OPEN_ACTION, REPOSITORY_REMOVE_RECENT_ACTION,
        REPOSITORY_RESTORE_LAST_ACTION,
    };
    use crate::repositories::{RepositoryOpenParameters, RepositoryRemoveRecentParameters};

    #[test]
    fn open_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/repositories-open.request.json"
            )),
            REPOSITORY_OPEN_ACTION,
            Some(RepositoryOpenParameters {
                path: "/projects/change_lens",
            }),
        );
    }

    #[test]
    fn restore_last_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/repositories-restore-last.request.json"
            )),
            REPOSITORY_RESTORE_LAST_ACTION,
            None::<()>,
        );
    }

    #[test]
    fn list_recent_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/repositories-list-recent.request.json"
            )),
            REPOSITORY_LIST_RECENT_ACTION,
            None::<()>,
        );
    }

    #[test]
    fn remove_recent_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/repositories-remove-recent.request.json"
            )),
            REPOSITORY_REMOVE_RECENT_ACTION,
            Some(RepositoryRemoveRecentParameters {
                repository_id: "01234567-89ab-cdef-0123-456789abcdef",
            }),
        );
    }
}
