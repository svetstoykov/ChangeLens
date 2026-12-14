use crate::analysis::models::validation::deserialize_count;
use serde::{Deserialize, Serialize};

/// Represents the published finding counts of one analysis run grouped by severity.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisFindingCounts {
    /// The number of critical findings.
    #[serde(deserialize_with = "deserialize_count")]
    pub critical: u32,
    /// The number of warning findings.
    #[serde(deserialize_with = "deserialize_count")]
    pub warning: u32,
    /// The number of informational findings presented as open questions.
    #[serde(deserialize_with = "deserialize_count")]
    pub question: u32,
}
