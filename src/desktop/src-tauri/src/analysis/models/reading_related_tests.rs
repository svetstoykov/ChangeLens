use super::validation::deserialize_count;
use crate::analysis::models::ReadingRelatedTestFile;
use serde::{Deserialize, Serialize};

/// Represents the bounded set of test files linked to the changed files.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingRelatedTests {
    /// The total number of linked test files.
    #[serde(deserialize_with = "deserialize_count")]
    pub total_linked_files: u32,
    /// The total number of linked test cases.
    #[serde(deserialize_with = "deserialize_count")]
    pub total_linked_cases: u32,
    /// Whether the linked test files were truncated.
    pub truncated: bool,
    /// The linked test files.
    pub files: Vec<ReadingRelatedTestFile>,
}
