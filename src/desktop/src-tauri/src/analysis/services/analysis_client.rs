use crate::analysis::constants::{
    ANALYSIS_CANCEL_ACTION, ANALYSIS_DELETE_RUN_ACTION, ANALYSIS_GET_ACTIVE_ACTION,
    ANALYSIS_GET_FILE_CONTENT_ACTION, ANALYSIS_GET_FILE_CONTENT_RESPONSE_TIMEOUT,
    ANALYSIS_GET_LAST_ACTION, ANALYSIS_LIST_CHANGED_FILES_ACTION,
    ANALYSIS_LIST_CHANGED_FILES_RESPONSE_TIMEOUT, ANALYSIS_LIST_RUNS_ACTION,
    ANALYSIS_LIST_RUNS_RESPONSE_TIMEOUT, ANALYSIS_OBSERVATION_RESPONSE_TIMEOUT,
    ANALYSIS_POLL_RUN_ACTION, ANALYSIS_START_ACTION, ANALYSIS_START_RESPONSE_TIMEOUT,
};
use crate::analysis::models::{
    AnalysisCancelParameters, AnalysisDeleteRunParameters, AnalysisGetActiveParameters,
    AnalysisGetFileContentParameters, AnalysisGetLastParameters,
    AnalysisListChangedFilesParameters, AnalysisListRunsParameters, AnalysisPollRunParameters,
    AnalysisStartParameters,
};
use crate::analysis::{
    AnalysisDeleteRunResult, AnalysisFileContentResult, AnalysisFileSide, AnalysisGetActiveResult,
    AnalysisGetLastResult, AnalysisListChangedFilesResult, AnalysisListRunsResult,
    AnalysisRunSummary, AnalysisService, AnalysisStartResult,
};
use crate::engine_protocol::{EngineActionError, EngineClient};
use std::time::Duration;

impl AnalysisService for EngineClient {
    fn start(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
        freshness_token: &str,
        change_context: Option<&str>,
        provider_revision: &str,
    ) -> Result<AnalysisStartResult, EngineActionError> {
        self.start_with_timeout_internal(
            path,
            target,
            source,
            freshness_token,
            change_context,
            provider_revision,
            ANALYSIS_START_RESPONSE_TIMEOUT,
        )
    }

    fn get_active(&self, path: &str) -> Result<AnalysisGetActiveResult, EngineActionError> {
        self.execute_action(
            ANALYSIS_GET_ACTIVE_ACTION,
            Some(AnalysisGetActiveParameters { path }),
            ANALYSIS_OBSERVATION_RESPONSE_TIMEOUT,
        )
    }

    fn get_last(&self, path: &str) -> Result<AnalysisGetLastResult, EngineActionError> {
        self.execute_action(
            ANALYSIS_GET_LAST_ACTION,
            Some(AnalysisGetLastParameters { path }),
            ANALYSIS_OBSERVATION_RESPONSE_TIMEOUT,
        )
    }

    fn list_runs(&self, path: &str) -> Result<AnalysisListRunsResult, EngineActionError> {
        self.execute_action(
            ANALYSIS_LIST_RUNS_ACTION,
            Some(AnalysisListRunsParameters { path }),
            ANALYSIS_LIST_RUNS_RESPONSE_TIMEOUT,
        )
    }

    fn delete_run(&self, run_id: &str) -> Result<AnalysisDeleteRunResult, EngineActionError> {
        self.execute_action(
            ANALYSIS_DELETE_RUN_ACTION,
            Some(AnalysisDeleteRunParameters { run_id }),
            ANALYSIS_OBSERVATION_RESPONSE_TIMEOUT,
        )
    }

    fn poll_run(&self, run_id: &str) -> Result<AnalysisRunSummary, EngineActionError> {
        self.execute_action(
            ANALYSIS_POLL_RUN_ACTION,
            Some(AnalysisPollRunParameters { run_id }),
            ANALYSIS_OBSERVATION_RESPONSE_TIMEOUT,
        )
    }

    fn list_changed_files(
        &self,
        run_id: &str,
    ) -> Result<AnalysisListChangedFilesResult, EngineActionError> {
        self.execute_action(
            ANALYSIS_LIST_CHANGED_FILES_ACTION,
            Some(AnalysisListChangedFilesParameters { run_id }),
            ANALYSIS_LIST_CHANGED_FILES_RESPONSE_TIMEOUT,
        )
    }

    fn get_file_content(
        &self,
        run_id: &str,
        path: &str,
        side: AnalysisFileSide,
    ) -> Result<AnalysisFileContentResult, EngineActionError> {
        self.execute_action(
            ANALYSIS_GET_FILE_CONTENT_ACTION,
            Some(AnalysisGetFileContentParameters { run_id, path, side }),
            ANALYSIS_GET_FILE_CONTENT_RESPONSE_TIMEOUT,
        )
    }

    fn cancel(&self, run_id: &str) -> Result<(), EngineActionError> {
        self.execute_action::<_, ()>(
            ANALYSIS_CANCEL_ACTION,
            Some(AnalysisCancelParameters { run_id }),
            ANALYSIS_OBSERVATION_RESPONSE_TIMEOUT,
        )
    }
}

impl EngineClient {
    #[allow(clippy::too_many_arguments)]
    fn start_with_timeout_internal(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
        freshness_token: &str,
        change_context: Option<&str>,
        provider_revision: &str,
        response_timeout: Duration,
    ) -> Result<AnalysisStartResult, EngineActionError> {
        self.execute_action(
            ANALYSIS_START_ACTION,
            Some(AnalysisStartParameters {
                path,
                target,
                source,
                freshness_token,
                change_context,
                provider_revision,
            }),
            response_timeout,
        )
    }

    /// Starts an analysis run with an explicit `response_timeout`.
    #[cfg(feature = "test-support")]
    #[allow(clippy::too_many_arguments)]
    pub fn start_with_timeout_for_testing(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
        freshness_token: &str,
        change_context: Option<&str>,
        provider_revision: &str,
        response_timeout: Duration,
    ) -> Result<AnalysisStartResult, EngineActionError> {
        self.start_with_timeout_internal(
            path,
            target,
            source,
            freshness_token,
            change_context,
            provider_revision,
            response_timeout,
        )
    }
}

#[cfg(test)]
mod tests {
    #[test]
    fn analysis_parameter_types_use_capability_field_names() {
        let start = crate::analysis::models::AnalysisStartParameters {
            path: "/projects/change_lens",
            target: "refs/remotes/origin/main",
            source: None,
            freshness_token: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
            change_context: None,
            provider_revision: "rev-local-0123456789",
        };
        let source_start = crate::analysis::models::AnalysisStartParameters {
            path: "/projects/change_lens",
            target: "refs/remotes/origin/main",
            source: Some("refs/heads/feature"),
            freshness_token: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
            change_context: None,
            provider_revision: "rev-local-0123456789",
        };
        let get_active = crate::analysis::models::AnalysisGetActiveParameters {
            path: "/projects/change_lens",
        };
        let get_last = crate::analysis::models::AnalysisGetLastParameters {
            path: "/projects/change_lens",
        };
        let poll_run = crate::analysis::models::AnalysisPollRunParameters {
            run_id: "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
        };
        let list_files = crate::analysis::models::AnalysisListChangedFilesParameters {
            run_id: "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
        };
        let file_content = crate::analysis::models::AnalysisGetFileContentParameters {
            run_id: "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
            path: "src/Renamed.cs",
            side: crate::analysis::AnalysisFileSide::Before,
        };
        let cancel = crate::analysis::models::AnalysisCancelParameters {
            run_id: "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
        };

        assert_eq!(
            serde_json::to_string(&start).unwrap(),
            r#"{"path":"/projects/change_lens","target":"refs/remotes/origin/main","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef","providerRevision":"rev-local-0123456789"}"#
        );
        assert_eq!(
            serde_json::to_string(&source_start).unwrap(),
            r#"{"path":"/projects/change_lens","target":"refs/remotes/origin/main","source":"refs/heads/feature","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef","providerRevision":"rev-local-0123456789"}"#
        );
        assert_eq!(
            serde_json::to_string(&get_active).unwrap(),
            r#"{"path":"/projects/change_lens"}"#
        );
        assert_eq!(
            serde_json::to_string(&get_last).unwrap(),
            r#"{"path":"/projects/change_lens"}"#
        );
        assert_eq!(
            serde_json::to_string(&poll_run).unwrap(),
            r#"{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab"}"#
        );
        assert_eq!(
            serde_json::to_string(&list_files).unwrap(),
            r#"{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab"}"#
        );
        assert_eq!(
            serde_json::to_string(&file_content).unwrap(),
            r#"{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","path":"src/Renamed.cs","side":"before"}"#
        );
        assert_eq!(
            serde_json::to_string(&cancel).unwrap(),
            r#"{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab"}"#
        );
    }
}

#[cfg(test)]
mod request_fixture_tests {
    use crate::analysis::AnalysisFileSide;
    use crate::analysis::constants::{
        ANALYSIS_CANCEL_ACTION, ANALYSIS_DELETE_RUN_ACTION, ANALYSIS_GET_ACTIVE_ACTION,
        ANALYSIS_GET_FILE_CONTENT_ACTION, ANALYSIS_GET_LAST_ACTION,
        ANALYSIS_LIST_CHANGED_FILES_ACTION, ANALYSIS_LIST_RUNS_ACTION, ANALYSIS_POLL_RUN_ACTION,
        ANALYSIS_START_ACTION,
    };
    use crate::analysis::models::{
        AnalysisCancelParameters, AnalysisDeleteRunParameters, AnalysisGetActiveParameters,
        AnalysisGetFileContentParameters, AnalysisGetLastParameters,
        AnalysisListChangedFilesParameters, AnalysisListRunsParameters, AnalysisPollRunParameters,
        AnalysisStartParameters,
    };
    use crate::engine_protocol::assert_matches_request_fixture;

    #[test]
    fn start_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/analysis-start.provider-revision.request.json"
            )),
            ANALYSIS_START_ACTION,
            Some(AnalysisStartParameters {
                path: "/projects/change_lens",
                target: "refs/heads/feature/comparison",
                source: None,
                freshness_token: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
                change_context: None,
                provider_revision: "rev-local-0123456789",
            }),
        );
    }

    #[test]
    fn source_start_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/analysis-start.source.provider-revision.request.json"
            )),
            ANALYSIS_START_ACTION,
            Some(AnalysisStartParameters {
                path: "/projects/change_lens",
                target: "refs/remotes/origin/main",
                source: Some("refs/heads/feature"),
                freshness_token: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
                change_context: None,
                provider_revision: "rev-local-0123456789",
            }),
        );
    }

    #[test]
    fn get_active_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/analysis-get-active.request.json"
            )),
            ANALYSIS_GET_ACTIVE_ACTION,
            Some(AnalysisGetActiveParameters {
                path: "/projects/change_lens",
            }),
        );
    }

    #[test]
    fn get_last_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/analysis-get-last.request.json"
            )),
            ANALYSIS_GET_LAST_ACTION,
            Some(AnalysisGetLastParameters {
                path: "/projects/change_lens",
            }),
        );
    }

    #[test]
    fn poll_run_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.request.json"
            )),
            ANALYSIS_POLL_RUN_ACTION,
            Some(AnalysisPollRunParameters {
                run_id: "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
            }),
        );
    }

    #[test]
    fn list_changed_files_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/analysis-list-changed-files.request.json"
            )),
            ANALYSIS_LIST_CHANGED_FILES_ACTION,
            Some(AnalysisListChangedFilesParameters {
                run_id: "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
            }),
        );
    }

    #[test]
    fn get_file_content_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/analysis-get-file-content.request.json"
            )),
            ANALYSIS_GET_FILE_CONTENT_ACTION,
            Some(AnalysisGetFileContentParameters {
                run_id: "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
                path: "src/Renamed.cs",
                side: AnalysisFileSide::After,
            }),
        );
    }

    #[test]
    fn cancel_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/analysis-cancel.request.json"
            )),
            ANALYSIS_CANCEL_ACTION,
            Some(AnalysisCancelParameters {
                run_id: "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
            }),
        );
    }

    #[test]
    fn list_runs_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/analysis-list-runs.request.json"
            )),
            ANALYSIS_LIST_RUNS_ACTION,
            Some(AnalysisListRunsParameters {
                path: "/projects/change_lens",
            }),
        );
    }

    #[test]
    fn delete_run_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/analysis-delete-run.request.json"
            )),
            ANALYSIS_DELETE_RUN_ACTION,
            Some(AnalysisDeleteRunParameters {
                run_id: "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
            }),
        );
    }
}
