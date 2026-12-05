use crate::analysis::models::ReadingRepositoryEcosystem;
use serde::{Deserialize, Serialize};

/// Represents the repository-wide structural profile detected for the run.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingRepositoryProfile {
    /// The detected ecosystems.
    pub ecosystems: Vec<ReadingRepositoryEcosystem>,
    /// The repository root markers that shaped detection.
    pub markers: Vec<String>,
}
