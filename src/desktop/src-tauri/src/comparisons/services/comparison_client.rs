use crate::comparisons::constants::{
    COMPARISON_CHECK_FRESHNESS_ACTION, COMPARISON_CHECK_REMOTE_BASELINE_ACTION,
    COMPARISON_LIST_TARGETS_ACTION, COMPARISON_PREPARE_ACTION,
    COMPARISON_REFRESH_REMOTE_BASELINE_ACTION, FRESHNESS_RESPONSE_TIMEOUT,
    PREPARATION_RESPONSE_TIMEOUT, REMOTE_BASELINE_CHECK_RESPONSE_TIMEOUT,
    REMOTE_BASELINE_REFRESH_RESPONSE_TIMEOUT, TARGET_DISCOVERY_RESPONSE_TIMEOUT,
};
use crate::comparisons::models::{
    ComparisonCheckFreshnessParameters, ComparisonCheckRemoteBaselineParameters,
    ComparisonListTargetsParameters, ComparisonPrepareParameters,
    ComparisonRefreshRemoteBaselineParameters,
};
use crate::comparisons::{
    ComparisonFreshness, ComparisonRefreshRemoteBaselineResult, ComparisonRemoteBaseline,
    ComparisonService, ComparisonTargetPage, PreparedComparison,
};
use crate::engine_protocol::{EngineActionError, EngineClient};
use std::time::Duration;

impl ComparisonService for EngineClient {
    fn list_targets(
        &self,
        path: &str,
        query: Option<&str>,
        after: Option<&str>,
        target_set_token: Option<&str>,
    ) -> Result<ComparisonTargetPage, EngineActionError> {
        self.list_targets_with_timeout(
            path,
            query,
            after,
            target_set_token,
            TARGET_DISCOVERY_RESPONSE_TIMEOUT,
        )
    }

    fn prepare(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
    ) -> Result<PreparedComparison, EngineActionError> {
        self.prepare_with_timeout(path, target, source, PREPARATION_RESPONSE_TIMEOUT)
    }

    fn check_freshness(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
        freshness_token: &str,
    ) -> Result<ComparisonFreshness, EngineActionError> {
        self.check_freshness_with_timeout(
            path,
            target,
            source,
            freshness_token,
            FRESHNESS_RESPONSE_TIMEOUT,
        )
    }

    fn check_remote_baseline(
        &self,
        path: &str,
        target: &str,
    ) -> Result<ComparisonRemoteBaseline, EngineActionError> {
        self.check_remote_baseline_with_timeout(
            path,
            target,
            REMOTE_BASELINE_CHECK_RESPONSE_TIMEOUT,
        )
    }

    fn refresh_remote_baseline(
        &self,
        path: &str,
        target: &str,
    ) -> Result<ComparisonRefreshRemoteBaselineResult, EngineActionError> {
        self.refresh_remote_baseline_with_timeout(
            path,
            target,
            REMOTE_BASELINE_REFRESH_RESPONSE_TIMEOUT,
        )
    }
}

impl EngineClient {
    /// Lists comparison targets with an explicit response `timeout`.
    #[cfg(feature = "test-support")]
    pub fn list_targets_with_timeout_for_testing(
        &self,
        path: &str,
        query: Option<&str>,
        after: Option<&str>,
        target_set_token: Option<&str>,
        timeout: Duration,
    ) -> Result<ComparisonTargetPage, EngineActionError> {
        self.list_targets_with_timeout(path, query, after, target_set_token, timeout)
    }

    /// Prepares a comparison with an explicit response `timeout`.
    #[cfg(feature = "test-support")]
    pub fn prepare_with_timeout_for_testing(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
        timeout: Duration,
    ) -> Result<PreparedComparison, EngineActionError> {
        self.prepare_with_timeout(path, target, source, timeout)
    }

    /// Checks comparison freshness with an explicit response `timeout`.
    #[cfg(feature = "test-support")]
    pub fn check_freshness_with_timeout_for_testing(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
        freshness_token: &str,
        timeout: Duration,
    ) -> Result<ComparisonFreshness, EngineActionError> {
        self.check_freshness_with_timeout(path, target, source, freshness_token, timeout)
    }

    fn list_targets_with_timeout(
        &self,
        path: &str,
        query: Option<&str>,
        after: Option<&str>,
        target_set_token: Option<&str>,
        timeout: Duration,
    ) -> Result<ComparisonTargetPage, EngineActionError> {
        self.execute_action(
            COMPARISON_LIST_TARGETS_ACTION,
            Some(ComparisonListTargetsParameters {
                path,
                query,
                after,
                target_set_token,
            }),
            timeout,
        )
    }

    fn prepare_with_timeout(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
        timeout: Duration,
    ) -> Result<PreparedComparison, EngineActionError> {
        self.execute_action(
            COMPARISON_PREPARE_ACTION,
            Some(ComparisonPrepareParameters {
                path,
                target,
                source,
            }),
            timeout,
        )
    }

    fn check_freshness_with_timeout(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
        freshness_token: &str,
        timeout: Duration,
    ) -> Result<ComparisonFreshness, EngineActionError> {
        self.execute_action(
            COMPARISON_CHECK_FRESHNESS_ACTION,
            Some(ComparisonCheckFreshnessParameters {
                path,
                target,
                source,
                freshness_token,
            }),
            timeout,
        )
    }

    fn check_remote_baseline_with_timeout(
        &self,
        path: &str,
        target: &str,
        timeout: Duration,
    ) -> Result<ComparisonRemoteBaseline, EngineActionError> {
        self.execute_action(
            COMPARISON_CHECK_REMOTE_BASELINE_ACTION,
            Some(ComparisonCheckRemoteBaselineParameters { path, target }),
            timeout,
        )
    }

    fn refresh_remote_baseline_with_timeout(
        &self,
        path: &str,
        target: &str,
        timeout: Duration,
    ) -> Result<ComparisonRefreshRemoteBaselineResult, EngineActionError> {
        self.execute_action(
            COMPARISON_REFRESH_REMOTE_BASELINE_ACTION,
            Some(ComparisonRefreshRemoteBaselineParameters { path, target }),
            timeout,
        )
    }
}

#[cfg(test)]
mod tests {
    #[test]
    fn comparison_parameter_types_use_capability_field_names() {
        let list = crate::comparisons::models::ComparisonListTargetsParameters {
            path: "/projects/change_lens",
            query: None,
            after: None,
            target_set_token: None,
        };
        let continued = crate::comparisons::models::ComparisonListTargetsParameters {
            path: "/projects/change_lens",
            query: Some("main"),
            after: Some("refs/heads/release"),
            target_set_token: Some(
                "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
            ),
        };
        let prepare = crate::comparisons::models::ComparisonPrepareParameters {
            path: "/projects/change_lens",
            target: "refs/remotes/origin/main",
            source: None,
        };
        let source_prepare = crate::comparisons::models::ComparisonPrepareParameters {
            path: "/projects/change_lens",
            target: "refs/remotes/origin/main",
            source: Some("refs/heads/feature"),
        };
        let freshness = crate::comparisons::models::ComparisonCheckFreshnessParameters {
            path: "/projects/change_lens",
            target: "refs/remotes/origin/main",
            source: None,
            freshness_token: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
        };
        let source_freshness = crate::comparisons::models::ComparisonCheckFreshnessParameters {
            path: "/projects/change_lens",
            target: "refs/remotes/origin/main",
            source: Some("refs/heads/feature"),
            freshness_token: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
        };
        let check_remote_baseline =
            crate::comparisons::models::ComparisonCheckRemoteBaselineParameters {
                path: "/projects/change_lens",
                target: "refs/remotes/origin/main",
            };
        let refresh_remote_baseline =
            crate::comparisons::models::ComparisonRefreshRemoteBaselineParameters {
                path: "/projects/change_lens",
                target: "refs/remotes/origin/main",
            };

        assert_eq!(
            serde_json::to_string(&list).unwrap(),
            r#"{"path":"/projects/change_lens"}"#
        );
        assert_eq!(
            serde_json::to_string(&continued).unwrap(),
            r#"{"path":"/projects/change_lens","query":"main","after":"refs/heads/release","targetSetToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}"#
        );
        assert_eq!(
            serde_json::to_string(&prepare).unwrap(),
            r#"{"path":"/projects/change_lens","target":"refs/remotes/origin/main"}"#
        );
        assert_eq!(
            serde_json::to_string(&freshness).unwrap(),
            r#"{"path":"/projects/change_lens","target":"refs/remotes/origin/main","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}"#
        );
        assert_eq!(
            serde_json::to_string(&source_prepare).unwrap(),
            r#"{"path":"/projects/change_lens","target":"refs/remotes/origin/main","source":"refs/heads/feature"}"#
        );
        assert_eq!(
            serde_json::to_string(&source_freshness).unwrap(),
            r#"{"path":"/projects/change_lens","target":"refs/remotes/origin/main","source":"refs/heads/feature","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}"#
        );
        assert_eq!(
            serde_json::to_string(&check_remote_baseline).unwrap(),
            r#"{"path":"/projects/change_lens","target":"refs/remotes/origin/main"}"#
        );
        assert_eq!(
            serde_json::to_string(&refresh_remote_baseline).unwrap(),
            r#"{"path":"/projects/change_lens","target":"refs/remotes/origin/main"}"#
        );
    }
}

#[cfg(test)]
mod request_fixture_tests {
    use crate::comparisons::constants::{
        COMPARISON_CHECK_FRESHNESS_ACTION, COMPARISON_CHECK_REMOTE_BASELINE_ACTION,
        COMPARISON_LIST_TARGETS_ACTION, COMPARISON_PREPARE_ACTION,
        COMPARISON_REFRESH_REMOTE_BASELINE_ACTION,
    };
    use crate::comparisons::models::{
        ComparisonCheckFreshnessParameters, ComparisonCheckRemoteBaselineParameters,
        ComparisonListTargetsParameters, ComparisonPrepareParameters,
        ComparisonRefreshRemoteBaselineParameters,
    };
    use crate::engine_protocol::assert_matches_request_fixture;

    #[test]
    fn list_targets_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/comparisons-list-targets.request.json"
            )),
            COMPARISON_LIST_TARGETS_ACTION,
            Some(ComparisonListTargetsParameters {
                path: "/projects/change_lens",
                query: Some("main"),
                after: None,
                target_set_token: None,
            }),
        );
    }

    #[test]
    fn list_targets_next_page_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/comparisons-list-targets.next-page.request.json"
            )),
            COMPARISON_LIST_TARGETS_ACTION,
            Some(ComparisonListTargetsParameters {
                path: "/projects/change_lens",
                query: Some("main"),
                after: Some("refs/heads/release"),
                target_set_token: Some(
                    "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
                ),
            }),
        );
    }

    #[test]
    fn prepare_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/comparisons-prepare.request.json"
            )),
            COMPARISON_PREPARE_ACTION,
            Some(ComparisonPrepareParameters {
                path: "/projects/change_lens",
                target: "refs/remotes/origin/main",
                source: None,
            }),
        );
    }

    #[test]
    fn prepare_source_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/comparisons-prepare.source.request.json"
            )),
            COMPARISON_PREPARE_ACTION,
            Some(ComparisonPrepareParameters {
                path: "/projects/change_lens",
                target: "refs/remotes/origin/main",
                source: Some("refs/heads/feature"),
            }),
        );
    }

    #[test]
    fn check_freshness_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/comparisons-check-freshness.request.json"
            )),
            COMPARISON_CHECK_FRESHNESS_ACTION,
            Some(ComparisonCheckFreshnessParameters {
                path: "/projects/change_lens",
                target: "refs/remotes/origin/main",
                source: None,
                freshness_token: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
            }),
        );
    }

    #[test]
    fn check_freshness_source_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/comparisons-check-freshness.source.request.json"
            )),
            COMPARISON_CHECK_FRESHNESS_ACTION,
            Some(ComparisonCheckFreshnessParameters {
                path: "/projects/change_lens",
                target: "refs/remotes/origin/main",
                source: Some("refs/heads/feature"),
                freshness_token: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
            }),
        );
    }

    #[test]
    fn check_remote_baseline_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/comparisons-check-remote-baseline.request.json"
            )),
            COMPARISON_CHECK_REMOTE_BASELINE_ACTION,
            Some(ComparisonCheckRemoteBaselineParameters {
                path: "/projects/change_lens",
                target: "refs/remotes/origin/dev",
            }),
        );
    }

    #[test]
    fn refresh_remote_baseline_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/comparisons-refresh-remote-baseline.request.json"
            )),
            COMPARISON_REFRESH_REMOTE_BASELINE_ACTION,
            Some(ComparisonRefreshRemoteBaselineParameters {
                path: "/projects/change_lens",
                target: "refs/remotes/origin/dev",
            }),
        );
    }
}
