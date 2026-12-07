use super::validation::{
    deserialize_areas, deserialize_citations, deserialize_evidence, deserialize_findings,
    deserialize_required_optional,
};
use crate::analysis::models::{
    ReadingArea, ReadingAssurance, ReadingCitation, ReadingEvidence, ReadingFinding,
    ReadingLimitation, ReadingOmissionSummary, ReadingReview, ReadingStatement, ReadingStructure,
};
use serde::{Deserialize, Serialize};

/// Represents the complete reading model published with an analysis run.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingModel {
    /// The overall statement of what the change does.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub thesis: Option<ReadingStatement>,
    /// The areas the change touches.
    #[serde(deserialize_with = "deserialize_areas")]
    pub areas: Vec<ReadingArea>,
    /// The citations that point at evidence.
    #[serde(deserialize_with = "deserialize_citations")]
    pub citations: Vec<ReadingCitation>,
    /// The evidence excerpts backing the claims.
    #[serde(deserialize_with = "deserialize_evidence")]
    pub evidence: Vec<ReadingEvidence>,
    /// The limitations of the reading.
    pub limitations: Vec<ReadingLimitation>,
    /// The summaries of what was omitted.
    pub omission_summaries: Vec<ReadingOmissionSummary>,
    /// The assurances stated about the reading.
    pub assurances: Vec<ReadingAssurance>,
    /// The findings of the review.
    #[serde(deserialize_with = "deserialize_findings")]
    pub findings: Vec<ReadingFinding>,
    /// The published review outcome.
    pub review: ReadingReview,
    /// The structural analysis of the changed repository.
    pub structural: ReadingStructure,
}
