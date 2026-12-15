use super::validation::{deserialize_optional_repository_path, deserialize_repository_path};
use crate::analysis::models::{AnalysisChangedFileKind, AnalysisChangedFileStatus};
use serde::{Deserialize, Serialize};

/// Represents one changed file of a completed analysis run.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisChangedFile {
    /// The repository-relative path of the file.
    #[serde(deserialize_with = "deserialize_repository_path")]
    pub path: String,
    /// The path before a rename, when the file was renamed.
    #[serde(deserialize_with = "deserialize_optional_repository_path")]
    pub previous_path: Option<String>,
    /// How the file changed.
    pub status: AnalysisChangedFileStatus,
    /// Whether the path rules withhold the file content.
    pub withheld: bool,
    /// Whether the file is production code, a test, or a benchmark.
    pub kind: AnalysisChangedFileKind,
}
