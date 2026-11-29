use super::validation::deserialize_count;
use crate::analysis::models::ReadingOmissionSourceKind;
use serde::{Deserialize, Serialize};

/// Represents a bounded summary of evidence omitted from the reading model.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingOmissionSummary {
    /// The kind of source that was omitted.
    pub source_kind: ReadingOmissionSourceKind,
    /// The reason items were omitted.
    pub reason: String,
    /// The total number of omitted items.
    #[serde(deserialize_with = "deserialize_count")]
    pub total_count: u32,
    /// The number of sampled items.
    #[serde(deserialize_with = "deserialize_count")]
    pub sample_count: u32,
    /// The number of sampled items that resolved.
    #[serde(deserialize_with = "deserialize_count")]
    pub resolved_sample_count: u32,
}
