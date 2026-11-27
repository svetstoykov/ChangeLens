use super::validation::deserialize_count;
use crate::analysis::models::ReadingOmissionSourceKind;
use serde::{Deserialize, Serialize};

/// Represents a bounded summary of evidence omitted from the reading model.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingOmissionSummary {
    pub source_kind: ReadingOmissionSourceKind,
    pub reason: String,
    #[serde(deserialize_with = "deserialize_count")]
    pub total_count: u32,
    #[serde(deserialize_with = "deserialize_count")]
    pub sample_count: u32,
    #[serde(deserialize_with = "deserialize_count")]
    pub resolved_sample_count: u32,
}
