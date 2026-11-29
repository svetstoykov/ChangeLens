use super::validation::deserialize_required_optional;
use crate::analysis::models::ReadingFindingSeverity;
use serde::{Deserialize, Serialize};

/// Represents one published defect finding. Its citations use the claim id `finding:{id}`.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingFinding {
    /// The stable finding identifier.
    pub id: String,
    /// The severity of the finding.
    pub severity: ReadingFindingSeverity,
    /// The short finding title.
    pub title: String,
    /// What triggers the problem.
    pub trigger: String,
    /// The impact of the problem.
    pub impact: String,
    /// The suggested fix.
    pub fix: String,
    /// The identifier of the area the finding belongs to.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub area_id: Option<String>,
}
