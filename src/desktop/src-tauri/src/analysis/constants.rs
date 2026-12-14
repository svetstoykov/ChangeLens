use std::time::Duration;

pub(crate) const ANALYSIS_START_ACTION: &str = "analysis.start";
pub(crate) const ANALYSIS_GET_ACTIVE_ACTION: &str = "analysis.getActive";
pub(crate) const ANALYSIS_GET_LAST_ACTION: &str = "analysis.getLast";
pub(crate) const ANALYSIS_POLL_RUN_ACTION: &str = "analysis.pollRun";
pub(crate) const ANALYSIS_CANCEL_ACTION: &str = "analysis.cancel";
pub(crate) const ANALYSIS_LIST_CHANGED_FILES_ACTION: &str = "analysis.listChangedFiles";
pub(crate) const ANALYSIS_GET_FILE_CONTENT_ACTION: &str = "analysis.getFileContent";
pub(crate) const ANALYSIS_LIST_RUNS_ACTION: &str = "analysis.listRuns";
pub(crate) const ANALYSIS_DELETE_RUN_ACTION: &str = "analysis.deleteRun";
pub(crate) const ANALYSIS_START_RESPONSE_TIMEOUT: Duration = Duration::from_secs(15);
pub(crate) const ANALYSIS_OBSERVATION_RESPONSE_TIMEOUT: Duration = Duration::from_secs(5);
pub(crate) const ANALYSIS_LIST_CHANGED_FILES_RESPONSE_TIMEOUT: Duration = Duration::from_secs(10);
pub(crate) const ANALYSIS_GET_FILE_CONTENT_RESPONSE_TIMEOUT: Duration = Duration::from_secs(15);
pub(crate) const ANALYSIS_LIST_RUNS_RESPONSE_TIMEOUT: Duration = Duration::from_secs(15);
