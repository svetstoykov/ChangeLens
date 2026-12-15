use crate::analysis::models::validation::{
    deserialize_optional_ref_name, deserialize_ref_name, deserialize_run_id,
};
use crate::analysis::models::{AnalysisFindingCounts, AnalysisRunFreshness, AnalysisRunState};
use serde::de::Error;
use serde::{Deserialize, Serialize};

/// Represents one terminal analysis run in a repository history list.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisRunHistoryEntry {
    /// The analysis run identifier.
    #[serde(deserialize_with = "deserialize_run_id")]
    pub run_id: String,
    /// The time the run was requested, in UTC.
    pub requested_at: u64,
    /// The time the run reached its terminal state, in UTC.
    pub terminal_at: u64,
    /// The terminal lifecycle state of the run.
    pub state: AnalysisRunState,
    /// The accepted comparison target reference.
    #[serde(deserialize_with = "deserialize_ref_name")]
    pub target: String,
    /// The analyzed source reference, when the run did not analyze the checked-out HEAD.
    #[serde(
        default,
        deserialize_with = "deserialize_optional_ref_name",
        skip_serializing_if = "Option::is_none"
    )]
    pub source: Option<String>,
    /// The stored terminal failure code, when the run failed.
    #[serde(
        default,
        deserialize_with = "deserialize_optional_failure_code",
        skip_serializing_if = "Option::is_none"
    )]
    pub failure_code: Option<String>,
    /// The published finding counts, when the run stored a reading model.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub finding_counts: Option<AnalysisFindingCounts>,
    /// The recorded number of excluded uncommitted lineages.
    #[serde(deserialize_with = "crate::analysis::models::validation::deserialize_count")]
    pub excluded_uncommitted_total: u32,
    /// Whether the run still matches the repository's current comparison facts.
    pub freshness: AnalysisRunFreshness,
}

fn deserialize_optional_failure_code<'de, D>(deserializer: D) -> Result<Option<String>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = Option::<String>::deserialize(deserializer)?;

    if value
        .as_deref()
        .is_some_and(|code| code.trim().is_empty() || code.chars().count() > 128)
    {
        return Err(D::Error::custom(
            "the failure code must be a nonblank value of at most 128 characters",
        ));
    }

    Ok(value)
}
