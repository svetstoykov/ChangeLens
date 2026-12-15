use crate::analysis::models::AnalysisRunDeletionState;
use serde::{Deserialize, Serialize};

/// Represents the protocol result of deleting one analysis run.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisDeleteRunResult {
    /// The fixed deletion result state.
    pub state: AnalysisRunDeletionState,
}
