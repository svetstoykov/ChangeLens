use crate::analysis::models::validation::{
    deserialize_optional_guid, deserialize_required_optional, deserialize_run_id,
};
use crate::analysis::models::{
    AnalysisComparison, AnalysisFact, AnalysisRepository, AnalysisRunState, AnalysisTerminal,
    ReadingModel, ValidationRemoval,
};
use serde::de::Error;
use serde::{Deserialize, Serialize};

/// Represents the current-state analysis run summary shared by poll and active-lookup results.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisRunSummary {
    /// The analysis run identifier.
    #[serde(deserialize_with = "deserialize_run_id")]
    pub run_id: String,
    /// The lifecycle state of the run.
    pub state: AnalysisRunState,
    /// The repository the run analysed.
    pub repository: AnalysisRepository,
    /// The accepted comparison identity.
    pub comparison: AnalysisComparison,
    /// The time the run was requested, in UTC.
    pub requested_at: u64,
    /// The time snapshot capture started, in UTC.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub capture_started_at: Option<u64>,
    /// The time snapshot capture finished, in UTC.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub captured_at: Option<u64>,
    /// The identifier of the captured snapshot.
    #[serde(deserialize_with = "deserialize_optional_guid")]
    pub snapshot_id: Option<String>,
    /// Whether cancellation has been requested for the run.
    pub cancellation_requested: bool,
    /// Whether the run was started with change context from the user.
    pub change_context_provided: bool,
    /// The deterministic facts collected for the run.
    #[serde(deserialize_with = "deserialize_bounded_facts")]
    pub facts: Vec<AnalysisFact>,
    /// The terminal outcome of the run, when it has ended.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub terminal: Option<AnalysisTerminal>,
    /// The time the run was interrupted, in UTC.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub interrupted_at: Option<u64>,
    /// The reason the run was interrupted.
    #[serde(deserialize_with = "deserialize_interruption_reason")]
    pub interruption_reason: Option<String>,
    /// The published reading model, when the run produced one.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub reading_model: Option<ReadingModel>,
    /// The claims removed during validation.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub validation_removals: Option<Vec<ValidationRemoval>>,
}

fn deserialize_bounded_facts<'de, D>(deserializer: D) -> Result<Vec<AnalysisFact>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let facts = Vec::<AnalysisFact>::deserialize(deserializer)?;

    if facts.len() > 32 {
        return Err(D::Error::custom(
            "the facts collection must contain at most 32 entries",
        ));
    }

    Ok(facts)
}

fn deserialize_interruption_reason<'de, D>(deserializer: D) -> Result<Option<String>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = Option::<String>::deserialize(deserializer)?;

    if value
        .as_deref()
        .is_some_and(|reason| reason != "engineStopped")
    {
        return Err(D::Error::custom(
            "the interruption reason is not a controlled value",
        ));
    }

    Ok(value)
}
