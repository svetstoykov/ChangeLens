mod analysis_cancel_parameters;
mod analysis_changed_file;
mod analysis_changed_file_kind;
mod analysis_changed_file_status;
mod analysis_comparison;
mod analysis_delete_run_parameters;
mod analysis_delete_run_result;
mod analysis_fact;
mod analysis_file_content_result;
mod analysis_file_content_status;
mod analysis_file_side;
mod analysis_file_state;
mod analysis_finding_counts;
mod analysis_get_active_parameters;
mod analysis_get_active_result;
mod analysis_get_file_content_parameters;
mod analysis_get_last_parameters;
mod analysis_get_last_result;
mod analysis_last_run;
mod analysis_line_range;
mod analysis_list_changed_files_parameters;
mod analysis_list_changed_files_result;
mod analysis_list_runs_parameters;
mod analysis_list_runs_result;
mod analysis_poll_run_parameters;
mod analysis_repository;
mod analysis_run_deletion_state;
mod analysis_run_freshness;
mod analysis_run_history_entry;
mod analysis_run_state;
mod analysis_run_summary;
mod analysis_start_parameters;
mod analysis_start_result;
mod analysis_terminal;
mod reading_area;
mod reading_assurance;
mod reading_assurance_kind;
mod reading_citation;
mod reading_citation_symbol;
mod reading_evidence;
mod reading_finding;
mod reading_finding_severity;
mod reading_focus_range;
mod reading_limitation;
mod reading_limitation_kind;
mod reading_model;
mod reading_omission_source_kind;
mod reading_omission_summary;
mod reading_participant;
mod reading_related_test_case;
mod reading_related_test_file;
mod reading_related_test_language;
mod reading_related_test_link_kind;
mod reading_related_tests;
mod reading_relationship;
mod reading_repository_ecosystem;
mod reading_repository_profile;
mod reading_review;
mod reading_review_failure_reason;
mod reading_review_recommendation;
mod reading_review_status;
mod reading_shape;
mod reading_side;
mod reading_statement;
mod reading_structure;
mod reading_structure_status;
mod reading_symbol_kind;
mod reading_test_framework;
mod reading_trust;
mod validation;
mod validation_removal;
mod validation_removal_scope;

pub(crate) use analysis_cancel_parameters::AnalysisCancelParameters;
pub use analysis_changed_file::AnalysisChangedFile;
pub use analysis_changed_file_kind::AnalysisChangedFileKind;
pub use analysis_changed_file_status::AnalysisChangedFileStatus;
pub use analysis_comparison::AnalysisComparison;
pub(crate) use analysis_delete_run_parameters::AnalysisDeleteRunParameters;
pub use analysis_delete_run_result::AnalysisDeleteRunResult;
pub use analysis_fact::AnalysisFact;
pub use analysis_file_content_result::AnalysisFileContentResult;
pub use analysis_file_content_status::AnalysisFileContentStatus;
pub use analysis_file_side::AnalysisFileSide;
pub use analysis_file_state::AnalysisFileState;
pub use analysis_finding_counts::AnalysisFindingCounts;
pub(crate) use analysis_get_active_parameters::AnalysisGetActiveParameters;
pub use analysis_get_active_result::AnalysisGetActiveResult;
pub(crate) use analysis_get_file_content_parameters::AnalysisGetFileContentParameters;
pub(crate) use analysis_get_last_parameters::AnalysisGetLastParameters;
pub use analysis_get_last_result::AnalysisGetLastResult;
pub use analysis_last_run::AnalysisLastRun;
pub use analysis_line_range::AnalysisLineRange;
pub(crate) use analysis_list_changed_files_parameters::AnalysisListChangedFilesParameters;
pub use analysis_list_changed_files_result::AnalysisListChangedFilesResult;
pub(crate) use analysis_list_runs_parameters::AnalysisListRunsParameters;
pub use analysis_list_runs_result::AnalysisListRunsResult;
pub(crate) use analysis_poll_run_parameters::AnalysisPollRunParameters;
pub use analysis_repository::AnalysisRepository;
pub use analysis_run_deletion_state::AnalysisRunDeletionState;
pub use analysis_run_freshness::AnalysisRunFreshness;
pub use analysis_run_history_entry::AnalysisRunHistoryEntry;
pub use analysis_run_state::AnalysisRunState;
pub use analysis_run_summary::AnalysisRunSummary;
pub(crate) use analysis_start_parameters::AnalysisStartParameters;
pub use analysis_start_result::AnalysisStartResult;
pub use analysis_terminal::AnalysisTerminal;
pub use reading_area::ReadingArea;
pub use reading_assurance::ReadingAssurance;
pub use reading_assurance_kind::ReadingAssuranceKind;
pub use reading_citation::ReadingCitation;
pub use reading_citation_symbol::ReadingCitationSymbol;
pub use reading_evidence::ReadingEvidence;
pub use reading_finding::ReadingFinding;
pub use reading_finding_severity::ReadingFindingSeverity;
pub use reading_focus_range::ReadingFocusRange;
pub use reading_limitation::ReadingLimitation;
pub use reading_limitation_kind::ReadingLimitationKind;
pub use reading_model::ReadingModel;
pub use reading_omission_source_kind::ReadingOmissionSourceKind;
pub use reading_omission_summary::ReadingOmissionSummary;
pub use reading_participant::ReadingParticipant;
pub use reading_related_test_case::ReadingRelatedTestCase;
pub use reading_related_test_file::ReadingRelatedTestFile;
pub use reading_related_test_language::ReadingRelatedTestLanguage;
pub use reading_related_test_link_kind::ReadingRelatedTestLinkKind;
pub use reading_related_tests::ReadingRelatedTests;
pub use reading_relationship::ReadingRelationship;
pub use reading_repository_ecosystem::ReadingRepositoryEcosystem;
pub use reading_repository_profile::ReadingRepositoryProfile;
pub use reading_review::ReadingReview;
pub use reading_review_failure_reason::ReadingReviewFailureReason;
pub use reading_review_recommendation::ReadingReviewRecommendation;
pub use reading_review_status::ReadingReviewStatus;
pub use reading_shape::ReadingShape;
pub use reading_side::ReadingSide;
pub use reading_statement::ReadingStatement;
pub use reading_structure::ReadingStructure;
pub use reading_structure_status::ReadingStructureStatus;
pub use reading_symbol_kind::ReadingSymbolKind;
pub use reading_test_framework::ReadingTestFramework;
pub use reading_trust::ReadingTrust;
pub use validation_removal::ValidationRemoval;
pub use validation_removal_scope::ValidationRemovalScope;

#[cfg(test)]
mod file_access_tests;

#[cfg(test)]
mod tests {
    use super::{
        AnalysisDeleteRunResult, AnalysisGetActiveResult, AnalysisGetLastResult,
        AnalysisListRunsResult, AnalysisRunDeletionState, AnalysisRunFreshness,
        AnalysisRunHistoryEntry, AnalysisRunState, AnalysisRunSummary, AnalysisStartResult,
        ReadingAssuranceKind, ReadingFindingSeverity, ReadingLimitationKind, ReadingModel,
        ReadingRelatedTestFile, ReadingRelatedTestLanguage, ReadingRelatedTestLinkKind,
        ReadingReviewFailureReason, ReadingReviewRecommendation, ReadingReviewStatus,
        ReadingStructureStatus, ReadingSymbolKind, ReadingTestFramework, ValidationRemovalScope,
    };

    const ACCEPTED_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-start.accepted.result.json"
    ));
    const REJECTED_STALE_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-start.rejected-stale.result.json"
    ));
    const REJECTED_ACTIVE_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-start.rejected-active.result.json"
    ));
    const PENDING_CAPTURE_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.pending-capture.result.json"
    ));
    const CAPTURING_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.capturing.result.json"
    ));
    const UNDERSTANDING_REPOSITORY_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.understanding-repository.result.json"
    ));
    const COLLECTING_EVIDENCE_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.collecting-evidence.result.json"
    ));
    const CONNECTING_EVIDENCE_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.connecting-evidence.result.json"
    ));
    const ASSEMBLING_STORY_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.assembling-story.result.json"
    ));
    const VALIDATING_AND_PUBLISHING_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.validating-and-publishing.result.json"
    ));
    const COMPLETED_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.completed.result.json"
    ));
    const SOURCE_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.source.result.json"
    ));
    const COMPLETED_WITH_LIMITATIONS_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.completed-with-limitations.result.json"
    ));
    const COMPLETED_WITH_READING_MODEL_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.completed-with-reading-model.result.json"
    ));
    const COMPLETED_WITH_FINDINGS_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.completed-with-findings.result.json"
    ));
    const POLYGLOT_TESTS_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.polyglot-tests.result.json"
    ));
    const REVIEW_CLEAN_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.review-clean.result.json"
    ));
    const REVIEW_NO_DEFECTS_CONFIRMED_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.review-no-defects-confirmed.result.json"
    ));
    const REVIEW_FAILED_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.review-failed.result.json"
    ));
    const REVIEW_TOO_LARGE_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.review-too-large.result.json"
    ));
    const CANCELLED_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.cancelled.result.json"
    ));
    const FAILED_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.failed.result.json"
    ));
    const INTERRUPTED_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.interrupted.result.json"
    ));
    const GET_ACTIVE_NONE_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-get-active.none.result.json"
    ));
    const GET_ACTIVE_ACTIVE_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-get-active.active.result.json"
    ));
    const GET_LAST_NONE_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-get-last.none.result.json"
    ));
    const GET_LAST_FOUND_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-get-last.found.result.json"
    ));
    const LIST_RUNS_RESULT_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-list-runs.result.json"
    ));
    const LIST_RUNS_EMPTY_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-list-runs.empty.result.json"
    ));
    const DELETE_RUN_RESULT_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-delete-run.result.json"
    ));
    const CAPTURED_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.captured.result.json"
    ));
    const STRUCTURAL_PARTIAL_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.structural-partial.result.json"
    ));
    const STRUCTURAL_UNSUPPORTED_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.structural-unsupported.result.json"
    ));
    const STRUCTURAL_NOT_ANALYZED_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.structural-not-analyzed.result.json"
    ));
    const STRUCTURAL_TRUNCATED_TESTS_FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.structural-truncated-tests.result.json"
    ));

    #[test]
    fn deserializes_every_shared_analysis_fixture() {
        let accepted: AnalysisStartResult = result_from_fixture(ACCEPTED_FIXTURE);
        let rejected_stale: AnalysisStartResult = result_from_fixture(REJECTED_STALE_FIXTURE);
        let rejected_active: AnalysisStartResult = result_from_fixture(REJECTED_ACTIVE_FIXTURE);
        let pending_capture: AnalysisRunSummary = result_from_fixture(PENDING_CAPTURE_FIXTURE);
        let capturing: AnalysisRunSummary = result_from_fixture(CAPTURING_FIXTURE);
        let understanding_repository: AnalysisRunSummary =
            result_from_fixture(UNDERSTANDING_REPOSITORY_FIXTURE);
        let collecting_evidence: AnalysisRunSummary =
            result_from_fixture(COLLECTING_EVIDENCE_FIXTURE);
        let connecting_evidence: AnalysisRunSummary =
            result_from_fixture(CONNECTING_EVIDENCE_FIXTURE);
        let assembling_story: AnalysisRunSummary = result_from_fixture(ASSEMBLING_STORY_FIXTURE);
        let validating_and_publishing: AnalysisRunSummary =
            result_from_fixture(VALIDATING_AND_PUBLISHING_FIXTURE);
        let completed: AnalysisRunSummary = result_from_fixture(COMPLETED_FIXTURE);
        let source: AnalysisRunSummary = result_from_fixture(SOURCE_FIXTURE);
        let completed_with_limitations: AnalysisRunSummary =
            result_from_fixture(COMPLETED_WITH_LIMITATIONS_FIXTURE);
        let cancelled: AnalysisRunSummary = result_from_fixture(CANCELLED_FIXTURE);
        let failed: AnalysisRunSummary = result_from_fixture(FAILED_FIXTURE);
        let interrupted: AnalysisRunSummary = result_from_fixture(INTERRUPTED_FIXTURE);
        let get_active_none: AnalysisGetActiveResult = result_from_fixture(GET_ACTIVE_NONE_FIXTURE);
        let get_active_active: AnalysisGetActiveResult =
            result_from_fixture(GET_ACTIVE_ACTIVE_FIXTURE);
        let get_last_none: AnalysisGetLastResult = result_from_fixture(GET_LAST_NONE_FIXTURE);
        let get_last_found: AnalysisGetLastResult = result_from_fixture(GET_LAST_FOUND_FIXTURE);
        let list_runs: AnalysisListRunsResult = result_from_fixture(LIST_RUNS_RESULT_FIXTURE);
        let list_runs_empty: AnalysisListRunsResult = result_from_fixture(LIST_RUNS_EMPTY_FIXTURE);
        let delete_run: AnalysisDeleteRunResult = result_from_fixture(DELETE_RUN_RESULT_FIXTURE);
        let captured: AnalysisRunSummary = result_from_fixture(CAPTURED_FIXTURE);

        assert!(matches!(accepted, AnalysisStartResult::Accepted { .. }));
        assert!(matches!(rejected_stale, AnalysisStartResult::RejectedStale));
        assert!(matches!(
            rejected_active,
            AnalysisStartResult::RejectedActive { .. }
        ));
        assert_eq!(pending_capture.state, AnalysisRunState::PendingCapture);
        assert_eq!(capturing.state, AnalysisRunState::Capturing);
        assert_eq!(
            understanding_repository.state,
            AnalysisRunState::UnderstandingRepository
        );
        assert_eq!(
            collecting_evidence.state,
            AnalysisRunState::CollectingEvidence
        );
        assert_eq!(
            connecting_evidence.state,
            AnalysisRunState::ConnectingEvidence
        );
        assert_eq!(assembling_story.state, AnalysisRunState::AssemblingStory);
        assert_eq!(
            validating_and_publishing.state,
            AnalysisRunState::ValidatingAndPublishing
        );
        assert_eq!(completed.state, AnalysisRunState::Completed);
        assert!(completed.comparison.source.is_none());
        assert_eq!(source.state, AnalysisRunState::Completed);
        assert_eq!(
            source.comparison.source.as_deref(),
            Some("refs/heads/feature")
        );
        assert_eq!(
            source.repository.head,
            "11223344556677889900aabbccddeeff00112233"
        );
        assert_eq!(
            completed_with_limitations.state,
            AnalysisRunState::CompletedWithLimitations
        );
        assert!(!completed_with_limitations.facts.is_empty());
        assert_eq!(cancelled.state, AnalysisRunState::Cancelled);
        assert_eq!(failed.state, AnalysisRunState::Failed);
        assert_eq!(interrupted.state, AnalysisRunState::Interrupted);
        assert_eq!(
            interrupted.interruption_reason.as_deref(),
            Some("engineStopped")
        );
        assert!(matches!(get_active_none, AnalysisGetActiveResult::None));
        assert!(matches!(
            get_active_active,
            AnalysisGetActiveResult::Active { .. }
        ));
        if let AnalysisGetActiveResult::Active { run } = &get_active_active {
            assert!(run.reading_model.is_none());
            assert!(run.validation_removals.is_none());
        }
        assert!(matches!(get_last_none, AnalysisGetLastResult::None));
        if let AnalysisGetLastResult::Found { run } = &get_last_found {
            assert_eq!(run.target, "refs/remotes/origin/dev");
            assert_eq!(run.completed_at, 1_720_000_000_000);
        } else {
            panic!("expected a found last analysis run");
        }
        assert_eq!(list_runs.runs.len(), 4);
        assert_eq!(list_runs.runs[0].state, AnalysisRunState::Completed);
        assert_eq!(
            list_runs.runs[0].source.as_deref(),
            Some("refs/heads/feature")
        );
        assert!(list_runs.runs[0].failure_code.is_none());
        let counts = list_runs.runs[0]
            .finding_counts
            .expect("the completed run must carry finding counts");
        assert_eq!(
            (counts.critical, counts.warning, counts.question),
            (1, 2, 3)
        );
        assert_eq!(list_runs.runs[0].freshness, AnalysisRunFreshness::Current);
        assert_eq!(list_runs.runs[1].state, AnalysisRunState::Failed);
        assert!(list_runs.runs[1].finding_counts.is_none());
        assert_eq!(list_runs.runs[2].freshness, AnalysisRunFreshness::Unknown);
        assert!(list_runs_empty.runs.is_empty());
        assert_eq!(delete_run.state, AnalysisRunDeletionState::Deleted);
        assert_eq!(
            captured.snapshot_id.as_deref(),
            Some("7198a1b2-3c4d-4e5f-8a9b-0123456789ab")
        );
        assert_eq!(captured.captured_at, Some(1_720_000_000_300));
        assert_eq!(captured.facts.len(), 2);
        assert_eq!(captured.facts[0].kind, "changedFilesCaptured");
        assert_eq!(captured.facts[1].count, 3);
    }

    #[test]
    fn deserializes_completed_fixture_with_a_populated_reading_model() {
        let summary: AnalysisRunSummary = result_from_fixture(COMPLETED_WITH_READING_MODEL_FIXTURE);
        let reading_model = summary
            .reading_model
            .as_ref()
            .expect("the fixture must carry a reading model");

        let citation = reading_model
            .citations
            .first()
            .expect("the reading model must carry a citation");
        assert_eq!(citation.focus.len(), 2);
        assert_eq!(
            (citation.focus[0].start_line, citation.focus[0].end_line),
            (12, 12)
        );
        assert_eq!(
            (citation.focus[1].start_line, citation.focus[1].end_line),
            (16, 17)
        );

        assert_eq!(reading_model.omission_summaries.len(), 1);
        let omission = &reading_model.omission_summaries[0];
        assert_eq!(
            (
                omission.total_count,
                omission.sample_count,
                omission.resolved_sample_count
            ),
            (1, 1, 1)
        );

        assert!(
            reading_model
                .limitations
                .iter()
                .any(|limitation| limitation.path.as_deref() == Some("assets/blob.bin"))
        );
        assert!(reading_model.limitations.iter().any(|limitation| {
            limitation.kind == ReadingLimitationKind::UncommittedWorkExcluded
                && limitation.path.is_none()
        }));

        let removals = summary
            .validation_removals
            .as_ref()
            .expect("the fixture must carry validation removals");
        assert_eq!(removals.len(), 1);
        assert_eq!(removals[0].scope, ValidationRemovalScope::Statement);
        assert_eq!(removals[0].id, "thesis");
    }

    #[test]
    fn deserializes_the_structural_partial_fixture() {
        let reading_model = reading_model_from_fixture(STRUCTURAL_PARTIAL_FIXTURE);
        let structural = &reading_model.structural;

        assert_eq!(structural.status, ReadingStructureStatus::PartialLanguages);
        assert_eq!(structural.unsupported_changed_file_count, 1);

        let ecosystem = structural
            .repository_profile
            .ecosystems
            .first()
            .expect("the fixture must carry an ecosystem");
        assert_eq!(ecosystem.name, "C# (.NET)");
        assert_eq!(ecosystem.runtimes, ["net10.0"]);
        assert_eq!(ecosystem.manifest_paths, ["src/Api/Api.csproj"]);
        assert_eq!(ecosystem.frameworks, ["ASP.NET Core"]);
        assert_eq!(ecosystem.test_frameworks, ["xUnit"]);
        assert_eq!(ecosystem.notable_packages, ["RabbitMQ.Client"]);
        assert_eq!(structural.repository_profile.markers, ["Dockerfile"]);

        let symbol = structural
            .citation_symbols
            .first()
            .expect("the fixture must carry a citation symbol");
        assert_eq!(symbol.claim_id, "track:parse:step:0");
        assert_eq!(symbol.node_id, "n1");
        assert_eq!(symbol.name, "Parse");
        assert_eq!(symbol.container_name.as_deref(), Some("Name"));
        assert_eq!(symbol.kind, ReadingSymbolKind::Method);
        assert_eq!((symbol.start_line, symbol.end_line), (10, 18));

        let related_tests = &structural.related_tests;
        assert_eq!(related_tests.total_linked_files, 4);
        assert_eq!(related_tests.total_linked_cases, 12);
        assert!(!related_tests.truncated);

        let file = related_tests
            .files
            .first()
            .expect("the fixture must carry a related test file");
        assert_eq!(file.path, "tests/NameTests.cs");
        assert_eq!(file.object_id, "0123456789abcdef0123456789abcdef01234567");
        assert_eq!(file.language, ReadingRelatedTestLanguage::CSharp);
        assert_eq!(file.test_framework, Some(ReadingTestFramework::XUnit));
        assert_eq!(
            file.link_kinds,
            [
                ReadingRelatedTestLinkKind::Changed,
                ReadingRelatedTestLinkKind::SymbolReference
            ]
        );
        assert_eq!(file.linked_changed_paths, ["src/Name.cs"]);
        assert_eq!(file.linked_symbols, ["Parse"]);
        assert_eq!(file.area_ids, ["parse"]);
        assert_eq!(file.test_cases.len(), 2);
        assert_eq!(file.test_cases[0].name, "Parse_RejectsEmptyName");
        assert_eq!(file.test_cases[0].line, 12);
        assert_eq!(file.test_cases[1].name, "Parse_TrimsValue");
        assert_eq!(file.test_cases[1].line, 20);
    }

    #[test]
    fn round_trips_the_shared_polyglot_run_fixture() {
        let value = fixture_result(POLYGLOT_TESTS_FIXTURE);
        let summary: AnalysisRunSummary =
            serde_json::from_value(value.clone()).expect("the polyglot run must deserialize");

        assert_eq!(
            serde_json::to_value(summary).expect("the polyglot run must serialize"),
            value
        );
    }

    #[test]
    fn round_trips_additional_related_test_language_and_framework_values() {
        let fixture = fixture_result(POLYGLOT_TESTS_FIXTURE);
        let fixture_file = &fixture["readingModel"]["structural"]["relatedTests"]["files"][0];

        for (field, wire_value) in [
            ("language", "c"),
            ("language", "php"),
            ("language", "scala"),
            ("language", "bash"),
            ("language", "fsharp"),
            ("testFramework", "TestNG"),
            ("testFramework", "Catch2"),
            ("testFramework", "Unity"),
            ("testFramework", "Check"),
            ("testFramework", "PHPUnit"),
            ("testFramework", "Pest"),
            ("testFramework", "Minitest"),
            ("testFramework", "ScalaTest"),
            ("testFramework", "MUnit"),
            ("testFramework", "Bats"),
            ("testFramework", "Expecto"),
        ] {
            let mut value = fixture_file.clone();
            value[field] = serde_json::json!(wire_value);
            let file: ReadingRelatedTestFile = serde_json::from_value(value.clone())
                .unwrap_or_else(|error| {
                    panic!("could not deserialize {field} {wire_value:?}: {error}")
                });

            assert_eq!(
                serde_json::to_value(file).expect("the related test file must serialize"),
                value,
                "round trip changed the related test file with {field} {wire_value:?}"
            );
        }
    }

    #[test]
    fn deserializes_the_structural_unsupported_fixture() {
        let reading_model = reading_model_from_fixture(STRUCTURAL_UNSUPPORTED_FIXTURE);
        let structural = &reading_model.structural;

        assert_eq!(
            structural.status,
            ReadingStructureStatus::NoSupportedLanguages
        );
        assert_eq!(structural.unsupported_changed_file_count, 2);
        assert!(structural.repository_profile.ecosystems.is_empty());
        assert!(structural.repository_profile.markers.is_empty());
        assert!(structural.citation_symbols.is_empty());
        assert_eq!(structural.related_tests.total_linked_files, 0);
        assert_eq!(structural.related_tests.total_linked_cases, 0);
        assert!(!structural.related_tests.truncated);
        assert!(structural.related_tests.files.is_empty());
    }

    #[test]
    fn deserializes_the_structural_not_analyzed_fixture() {
        let reading_model = reading_model_from_fixture(STRUCTURAL_NOT_ANALYZED_FIXTURE);
        let structural = &reading_model.structural;

        assert_eq!(structural.status, ReadingStructureStatus::NotAnalyzed);
        assert_eq!(structural.unsupported_changed_file_count, 0);
        assert!(structural.repository_profile.ecosystems.is_empty());
        assert!(structural.repository_profile.markers.is_empty());
        assert!(structural.citation_symbols.is_empty());
        assert_eq!(structural.related_tests.total_linked_files, 0);
        assert_eq!(structural.related_tests.total_linked_cases, 0);
        assert!(!structural.related_tests.truncated);
        assert!(structural.related_tests.files.is_empty());
    }

    #[test]
    fn deserializes_the_structural_truncated_tests_fixture() {
        let reading_model = reading_model_from_fixture(STRUCTURAL_TRUNCATED_TESTS_FIXTURE);
        let structural = &reading_model.structural;

        assert_eq!(structural.status, ReadingStructureStatus::Analyzed);
        assert!(structural.related_tests.truncated);
        assert_eq!(structural.related_tests.total_linked_files, 5);
        assert_eq!(structural.related_tests.total_linked_cases, 40);
        assert_eq!(structural.related_tests.files.len(), 1);
    }

    #[test]
    fn rejects_a_reading_model_missing_structural() {
        let mut value = fixture_result(STRUCTURAL_PARTIAL_FIXTURE);
        value["readingModel"]
            .as_object_mut()
            .expect("the reading model must be an object")
            .remove("structural");

        serde_json::from_value::<AnalysisRunSummary>(value)
            .expect_err("a reading model missing the structural section must be rejected");
    }

    #[test]
    fn rejects_unknown_structural_values_and_fields() {
        let mutations: [fn(&mut serde_json::Value); 5] = [
            |model| model["structural"]["status"] = serde_json::json!("mostlyAnalyzed"),
            |model| model["structural"]["citationSymbols"][0]["kind"] = serde_json::json!("lambda"),
            |model| {
                model["structural"]["relatedTests"]["files"][0]["linkKinds"][0] =
                    serde_json::json!("guessed")
            },
            |model| model["structural"]["extra"] = serde_json::json!(true),
            |model| {
                model["structural"]["relatedTests"]["files"][0]["extra"] = serde_json::json!(true)
            },
        ];

        for mutate in mutations {
            let mut value = fixture_result(STRUCTURAL_PARTIAL_FIXTURE);
            mutate(&mut value["readingModel"]);

            serde_json::from_value::<AnalysisRunSummary>(value)
                .expect_err("a malformed structural section must be rejected");
        }
    }

    #[test]
    fn rejects_an_unknown_related_test_language_in_the_polyglot_fixture() {
        let mut value = fixture_result(POLYGLOT_TESTS_FIXTURE);
        value["readingModel"]["structural"]["relatedTests"]["files"][0]["language"] =
            serde_json::json!("unknown-test-language");

        let error = serde_json::from_value::<AnalysisRunSummary>(value)
            .expect_err("an unknown related test language must be rejected");

        assert!(
            error
                .to_string()
                .contains("unknown variant `unknown-test-language`")
        );
    }

    #[test]
    fn deserializes_the_completed_fixture_with_findings_and_a_nonzero_withheld_count() {
        let reading_model = reading_model_from_fixture(COMPLETED_WITH_FINDINGS_FIXTURE);

        assert_eq!(reading_model.findings.len(), 2);
        assert_eq!(reading_model.findings[0].id, "f1");
        assert_eq!(
            reading_model.findings[0].severity,
            ReadingFindingSeverity::Warning
        );
        assert_eq!(reading_model.findings[0].area_id.as_deref(), Some("parse"));
        assert_eq!(
            reading_model.findings[1].severity,
            ReadingFindingSeverity::Info
        );
        assert!(reading_model.findings[1].area_id.is_none());
        assert_eq!(reading_model.review.status, ReadingReviewStatus::Ran);
        assert_eq!(
            reading_model.review.recommendation,
            Some(ReadingReviewRecommendation::IssuesWorthAddressing)
        );
        assert_eq!(reading_model.review.withheld_count, 2);
        assert!(
            reading_model
                .citations
                .iter()
                .any(|citation| citation.claim_id == "finding:f1")
        );
    }

    #[test]
    fn deserializes_the_clean_and_no_defects_confirmed_fixtures() {
        let clean = reading_model_from_fixture(REVIEW_CLEAN_FIXTURE);
        let confirmed = reading_model_from_fixture(REVIEW_NO_DEFECTS_CONFIRMED_FIXTURE);

        assert!(clean.findings.is_empty());
        assert_eq!(
            clean.review.recommendation,
            Some(ReadingReviewRecommendation::NoDefectsFound)
        );
        assert_eq!(clean.review.withheld_count, 0);
        assert!(confirmed.findings.is_empty());
        assert_eq!(
            confirmed.review.recommendation,
            Some(ReadingReviewRecommendation::NoDefectsConfirmed)
        );
        assert_eq!(confirmed.review.withheld_count, 2);
    }

    #[test]
    fn deserializes_the_failed_and_too_large_review_fixtures_without_a_recommendation() {
        let failed = reading_model_from_fixture(REVIEW_FAILED_FIXTURE);
        let too_large = reading_model_from_fixture(REVIEW_TOO_LARGE_FIXTURE);

        assert_eq!(failed.review.status, ReadingReviewStatus::Failed);
        assert_eq!(
            failed.review.failure_reason,
            Some(ReadingReviewFailureReason::OutputLimit)
        );
        assert_eq!(too_large.review.status, ReadingReviewStatus::TooLarge);
        assert_eq!(too_large.review.failure_reason, None);
        for model in [&failed, &too_large] {
            assert!(model.findings.is_empty());
            assert!(model.review.recommendation.is_none());
            assert_eq!(model.review.withheld_count, 0);
        }
        assert!(
            failed
                .assurances
                .iter()
                .any(|assurance| assurance.kind == ReadingAssuranceKind::ReviewFailed)
        );
        assert!(
            too_large
                .assurances
                .iter()
                .any(|assurance| assurance.kind == ReadingAssuranceKind::ReviewTooLarge)
        );
    }

    #[test]
    fn a_failed_review_without_a_reason_deserializes_for_legacy_stored_runs() {
        let legacy = reading_model_from_fixture(include_str!(concat!(
            env!("CARGO_MANIFEST_DIR"),
            "/../../../contracts/engine-protocol/v1/fixtures/analysis-poll-run.review-failed-legacy.result.json"
        )));

        assert_eq!(legacy.review.status, ReadingReviewStatus::Failed);
        assert_eq!(legacy.review.failure_reason, None);
    }

    #[test]
    fn the_run_summary_carries_the_change_context_flag() {
        let with_context: AnalysisRunSummary = result_from_fixture(COMPLETED_WITH_FINDINGS_FIXTURE);
        let without_context: AnalysisRunSummary = result_from_fixture(COMPLETED_FIXTURE);

        assert!(with_context.change_context_provided);
        assert!(!without_context.change_context_provided);

        let mut missing = fixture_result(COMPLETED_FIXTURE);
        missing
            .as_object_mut()
            .expect("the summary must be an object")
            .remove("changeContextProvided");
        serde_json::from_value::<AnalysisRunSummary>(missing)
            .expect_err("a summary without the change context flag must be rejected");
    }

    #[test]
    fn the_populated_reading_model_fixture_carries_a_review_that_was_not_run() {
        let reading_model = reading_model_from_fixture(COMPLETED_WITH_READING_MODEL_FIXTURE);

        assert!(reading_model.findings.is_empty());
        assert_eq!(reading_model.review.status, ReadingReviewStatus::NotRun);
        assert!(
            reading_model
                .assurances
                .iter()
                .any(|assurance| assurance.kind == ReadingAssuranceKind::ReviewNotRun)
        );
    }

    #[test]
    fn deserializes_the_finding_removal_scope() {
        let value: ValidationRemovalScope = serde_json::from_str("\"finding\"")
            .expect("the finding removal scope must deserialize");

        assert_eq!(value, ValidationRemovalScope::Finding);
    }

    #[test]
    fn rejects_a_reading_model_missing_findings_or_review() {
        for missing in ["findings", "review"] {
            let mut value = fixture_result(COMPLETED_WITH_FINDINGS_FIXTURE);
            value["readingModel"]
                .as_object_mut()
                .expect("the reading model must be an object")
                .remove(missing);

            serde_json::from_value::<AnalysisRunSummary>(value)
                .expect_err("a reading model missing findings or review must be rejected");
        }
    }

    #[test]
    fn rejects_malformed_findings_and_reviews() {
        let mutations: [fn(&mut serde_json::Value); 9] = [
            |model| model["findings"][0]["severity"] = serde_json::json!("question"),
            |model| model["findings"][0]["extra"] = serde_json::json!(true),
            |model| {
                let finding = model["findings"][0].clone();
                model["findings"] = serde_json::Value::Array(vec![finding; 11]);
            },
            |model| model["review"]["recommendation"] = serde_json::Value::Null,
            |model| {
                model["review"] = serde_json::json!({
                    "status": "failed", "recommendation": "noDefectsFound", "withheldCount": 0,
                    "failureReason": null
                });
            },
            |model| {
                model["review"] = serde_json::json!({
                    "status": "tooLarge", "recommendation": null, "withheldCount": 1,
                    "failureReason": null
                });
            },
            |model| model["review"]["failureReason"] = serde_json::json!("timeout"),
            |model| {
                model["review"] = serde_json::json!({
                    "status": "failed", "recommendation": null, "withheldCount": 0,
                    "failureReason": "unknownReason"
                });
            },
            |model| {
                model["review"] = serde_json::json!({
                    "status": "failed", "recommendation": null, "withheldCount": 0
                });
            },
        ];

        for mutate in mutations {
            let mut value = fixture_result(COMPLETED_WITH_FINDINGS_FIXTURE);
            mutate(&mut value["readingModel"]);

            serde_json::from_value::<AnalysisRunSummary>(value)
                .expect_err("a malformed finding or review must be rejected");
        }
    }

    #[test]
    fn null_reading_model_fixtures_deserialize_without_a_reading_model() {
        for fixture in [
            PENDING_CAPTURE_FIXTURE,
            CAPTURING_FIXTURE,
            UNDERSTANDING_REPOSITORY_FIXTURE,
            COLLECTING_EVIDENCE_FIXTURE,
            CONNECTING_EVIDENCE_FIXTURE,
            ASSEMBLING_STORY_FIXTURE,
            VALIDATING_AND_PUBLISHING_FIXTURE,
            COMPLETED_FIXTURE,
            COMPLETED_WITH_LIMITATIONS_FIXTURE,
            CANCELLED_FIXTURE,
            FAILED_FIXTURE,
            INTERRUPTED_FIXTURE,
            CAPTURED_FIXTURE,
        ] {
            let summary: AnalysisRunSummary = result_from_fixture(fixture);

            assert!(summary.reading_model.is_none());
            assert!(summary.validation_removals.is_none());
        }
    }

    #[test]
    fn rejects_unknown_reading_area_shape_rather_than_defaulting() {
        let mut value = fixture_result(COMPLETED_WITH_READING_MODEL_FIXTURE);
        value["readingModel"]["areas"][0]["shape"] = serde_json::json!("spiral");

        serde_json::from_value::<AnalysisRunSummary>(value)
            .expect_err("an unknown reading area shape must be rejected, not defaulted");
    }

    #[test]
    fn rejects_poll_result_missing_the_required_reading_model_key() {
        let mut value = fixture_result(COMPLETED_FIXTURE);
        value
            .as_object_mut()
            .expect("the poll result must be an object")
            .remove("readingModel");

        serde_json::from_value::<AnalysisRunSummary>(value)
            .expect_err("a missing required readingModel key must be rejected");
    }

    #[test]
    fn rejects_unknown_state_discriminant_rather_than_defaulting() {
        let malformed =
            COMPLETED_FIXTURE.replace("\"state\":\"completed\"", "\"state\":\"unknownState\"");
        let value = fixture_result(&malformed);

        serde_json::from_value::<AnalysisRunSummary>(value)
            .expect_err("an unknown state discriminant must be rejected, not defaulted");
    }

    #[test]
    fn rejects_malformed_run_id_and_out_of_range_limitation_count() {
        let bad_run_id = ACCEPTED_FIXTURE.replace(
            "\"runId\":\"0198a1b2-3c4d-4e5f-8a9b-0123456789ab\"",
            "\"runId\":\"not-a-uuid\"",
        );
        serde_json::from_value::<AnalysisStartResult>(fixture_result(&bad_run_id))
            .expect_err("a malformed run id must be rejected");

        let negative_limitation = COMPLETED_WITH_LIMITATIONS_FIXTURE
            .replace("\"limitationCount\":2", "\"limitationCount\":-1");
        serde_json::from_value::<AnalysisRunSummary>(fixture_result(&negative_limitation))
            .expect_err("a negative limitation count must be rejected");
    }

    #[test]
    fn rejects_a_malformed_comparison_source_reference() {
        let malformed = SOURCE_FIXTURE.replace(
            "\"source\":\"refs/heads/feature\"",
            "\"source\":\"feature\"",
        );

        serde_json::from_value::<AnalysisRunSummary>(fixture_result(&malformed))
            .expect_err("a malformed comparison source must be rejected");
    }

    #[test]
    fn rejects_malformed_snapshot_id() {
        let malformed = CAPTURED_FIXTURE.replace(
            "\"snapshotId\":\"7198a1b2-3c4d-4e5f-8a9b-0123456789ab\"",
            "\"snapshotId\":\"snapshot-1\"",
        );

        serde_json::from_value::<AnalysisRunSummary>(fixture_result(&malformed))
            .expect_err("a malformed snapshot id must be rejected");
    }

    #[test]
    fn serializes_history_entry_without_absent_optional_fields() {
        let entry = AnalysisRunHistoryEntry {
            run_id: "0198a1b2-3c4d-4e5f-8a9b-0123456789ab".into(),
            requested_at: 1,
            terminal_at: 2,
            state: AnalysisRunState::Completed,
            target: "refs/heads/main".into(),
            source: None,
            failure_code: None,
            finding_counts: None,
            excluded_uncommitted_total: 0,
            freshness: AnalysisRunFreshness::Stale,
        };

        let serialized = serde_json::to_value(entry).expect("the history entry must serialize");

        assert!(serialized.get("source").is_none());
        assert!(serialized.get("failureCode").is_none());
        assert!(serialized.get("findingCounts").is_none());
        assert_eq!(serialized["freshness"], "stale");
        assert_eq!(serialized["excludedUncommittedTotal"], 0);
    }

    #[test]
    fn rejects_malformed_history_entry_facts() {
        let mut unknown_field = fixture_result(LIST_RUNS_RESULT_FIXTURE);
        unknown_field["runs"][0]
            .as_object_mut()
            .expect("the fixture run must be an object")
            .insert("extra".into(), true.into());
        let mut malformed_target = fixture_result(LIST_RUNS_RESULT_FIXTURE);
        malformed_target["runs"][0]["target"] = "main".into();
        let mut malformed_freshness = fixture_result(LIST_RUNS_RESULT_FIXTURE);
        malformed_freshness["runs"][0]["freshness"] = "expired".into();
        let mut missing_excluded_total = fixture_result(LIST_RUNS_RESULT_FIXTURE);
        missing_excluded_total["runs"][0]
            .as_object_mut()
            .expect("the fixture run must be an object")
            .remove("excludedUncommittedTotal");

        for document in [
            unknown_field,
            malformed_target,
            malformed_freshness,
            missing_excluded_total,
        ] {
            serde_json::from_value::<AnalysisListRunsResult>(document)
                .expect_err("a malformed history entry must be rejected");
        }
    }

    fn reading_model_from_fixture(fixture: &str) -> ReadingModel {
        let summary: AnalysisRunSummary = result_from_fixture(fixture);

        summary
            .reading_model
            .expect("the fixture must carry a reading model")
    }

    fn result_from_fixture<T: serde::de::DeserializeOwned>(fixture: &str) -> T {
        serde_json::from_value(fixture_result(fixture))
            .expect("the canonical shared analysis fixture must deserialize")
    }

    fn fixture_result(fixture: &str) -> serde_json::Value {
        let envelope: serde_json::Value =
            serde_json::from_str(fixture).expect("the shared analysis fixture must be JSON");
        envelope["result"].clone()
    }
}
