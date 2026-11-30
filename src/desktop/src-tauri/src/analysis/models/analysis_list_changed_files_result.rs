use crate::analysis::models::AnalysisChangedFile;
use serde::{Deserialize, Serialize};

/// Represents the changed files of a completed analysis run.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisListChangedFilesResult {
    /// The changed files, one per manifest row.
    pub files: Vec<AnalysisChangedFile>,
}
