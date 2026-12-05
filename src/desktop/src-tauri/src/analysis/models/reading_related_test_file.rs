use super::validation::{deserialize_required_optional, deserialize_revision};
use crate::analysis::models::{
    ReadingRelatedTestCase, ReadingRelatedTestLanguage, ReadingRelatedTestLinkKind,
    ReadingTestFramework,
};
use serde::{Deserialize, Serialize};

/// Represents one test file linked to the changed files.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingRelatedTestFile {
    /// The repository-relative path of the test file.
    pub path: String,
    /// The Git object identifier of the test file.
    #[serde(deserialize_with = "deserialize_revision")]
    pub object_id: String,
    /// The language of the test file.
    pub language: ReadingRelatedTestLanguage,
    /// The detected test framework, when one was recognised.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub test_framework: Option<ReadingTestFramework>,
    /// The reasons the test file is linked.
    pub link_kinds: Vec<ReadingRelatedTestLinkKind>,
    /// The changed repository-relative paths the test file links to.
    pub linked_changed_paths: Vec<String>,
    /// The changed symbols the test file references.
    pub linked_symbols: Vec<String>,
    /// The identifiers of the areas the test file supports.
    pub area_ids: Vec<String>,
    /// The test cases discovered in the file.
    pub test_cases: Vec<ReadingRelatedTestCase>,
}
