use crate::analysis::{
    AnalysisFileContentResult, AnalysisFileSide, AnalysisGetActiveResult, AnalysisGetLastResult,
    AnalysisListChangedFilesResult, AnalysisRunSummary, AnalysisStartResult,
};
use crate::engine_protocol::EngineActionError;

/// Defines analysis-run actions provided by the local analysis engine.
pub trait AnalysisService: Send + Sync {
    /// Starts an analysis run for a prepared comparison.
    fn start(
        &self,
        path: &str,
        target: &str,
        source: Option<&str>,
        freshness_token: &str,
        change_context: Option<&str>,
    ) -> Result<AnalysisStartResult, EngineActionError>;

    /// Looks up the active analysis run for a repository, if one exists.
    fn get_active(&self, path: &str) -> Result<AnalysisGetActiveResult, EngineActionError>;

    /// Looks up the most recently completed analysis run for a repository, if one exists.
    fn get_last(&self, path: &str) -> Result<AnalysisGetLastResult, EngineActionError>;

    /// Polls the current summary of one analysis run.
    fn poll_run(&self, run_id: &str) -> Result<AnalysisRunSummary, EngineActionError>;

    /// Lists the changed files of a completed analysis run.
    fn list_changed_files(
        &self,
        run_id: &str,
    ) -> Result<AnalysisListChangedFilesResult, EngineActionError>;

    /// Reads one side of one file of a completed analysis run.
    fn get_file_content(
        &self,
        run_id: &str,
        path: &str,
        side: AnalysisFileSide,
    ) -> Result<AnalysisFileContentResult, EngineActionError>;

    /// Requests cancellation of one analysis run.
    fn cancel(&self, run_id: &str) -> Result<(), EngineActionError>;
}
