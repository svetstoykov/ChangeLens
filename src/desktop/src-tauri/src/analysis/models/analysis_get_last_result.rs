use crate::analysis::models::AnalysisLastRun;
use serde::{Deserialize, Serialize};

/// Represents the tagged last-completed-run lookup union in the engine protocol.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(
    tag = "state",
    rename_all = "camelCase",
    rename_all_fields = "camelCase",
    deny_unknown_fields
)]
pub enum AnalysisGetLastResult {
    None,
    Found { run: Box<AnalysisLastRun> },
}
