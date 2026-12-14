use serde::{Deserialize, Serialize};

/// Defines whether a finished analysis run still matches the repository's current comparison facts.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum AnalysisRunFreshness {
    /// The stored freshness token still matches the repository.
    Current,
    /// The stored freshness token no longer matches the repository.
    Stale,
    /// The repository's current freshness token could not be computed.
    Unknown,
}
