use crate::analysis::models::AnalysisRunHistoryEntry;
use serde::{Deserialize, Serialize};

/// Represents the protocol result of listing a repository's terminal analysis runs.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisListRunsResult {
    /// The terminal runs in descending request order.
    pub runs: Vec<AnalysisRunHistoryEntry>,
}
