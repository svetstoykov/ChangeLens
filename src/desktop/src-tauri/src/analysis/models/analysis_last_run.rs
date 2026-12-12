use crate::analysis::models::validation::deserialize_run_id;
use serde::{Deserialize, Serialize};

/// Represents the lightweight identity of the most recently completed analysis run.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisLastRun {
    /// The analysis run identifier.
    #[serde(deserialize_with = "deserialize_run_id")]
    pub run_id: String,
    /// The accepted comparison target reference.
    pub target: String,
    /// The time the run completed, in UTC.
    pub completed_at: u64,
}
