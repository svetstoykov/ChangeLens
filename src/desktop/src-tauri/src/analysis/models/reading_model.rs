use super::validation::{
    deserialize_areas, deserialize_citations, deserialize_evidence, deserialize_findings,
    deserialize_required_optional,
};
use crate::analysis::models::{
    ReadingArea, ReadingAssurance, ReadingCitation, ReadingEvidence, ReadingFinding,
    ReadingLimitation, ReadingOmissionSummary, ReadingReview, ReadingStatement,
};
use serde::{Deserialize, Serialize};

/// Represents the complete reading model published with an analysis run.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingModel {
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub thesis: Option<ReadingStatement>,
    #[serde(deserialize_with = "deserialize_areas")]
    pub areas: Vec<ReadingArea>,
    #[serde(deserialize_with = "deserialize_citations")]
    pub citations: Vec<ReadingCitation>,
    #[serde(deserialize_with = "deserialize_evidence")]
    pub evidence: Vec<ReadingEvidence>,
    pub limitations: Vec<ReadingLimitation>,
    pub omission_summaries: Vec<ReadingOmissionSummary>,
    pub assurances: Vec<ReadingAssurance>,
    #[serde(deserialize_with = "deserialize_findings")]
    pub findings: Vec<ReadingFinding>,
    pub review: ReadingReview,
}
