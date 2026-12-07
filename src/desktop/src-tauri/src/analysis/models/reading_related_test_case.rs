use super::validation::deserialize_line;
use serde::{Deserialize, Serialize};

/// Represents one test case discovered in a linked test file.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingRelatedTestCase {
    /// The test case name.
    pub name: String,
    /// The line the test case starts on, one-based.
    #[serde(deserialize_with = "deserialize_line")]
    pub line: u32,
}
