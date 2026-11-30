use super::validation::{deserialize_count, deserialize_required_optional};
use crate::analysis::models::{
    ReadingReviewFailureReason, ReadingReviewRecommendation, ReadingReviewStatus,
};
use serde::{Deserialize, Serialize};

/// Represents the published outcome of the review.
///
/// A review that ran carries a recommendation. Any other status carries none and withholds nothing.
/// Only a failed review can carry a failure reason, and a failed review stored before reasons existed carries none.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(
    rename_all = "camelCase",
    deny_unknown_fields,
    try_from = "ReadingReviewWire"
)]
pub struct ReadingReview {
    /// The review status.
    pub status: ReadingReviewStatus,
    /// The review recommendation, when the review ran.
    pub recommendation: Option<ReadingReviewRecommendation>,
    /// The number of findings withheld.
    pub withheld_count: u32,
    /// Why the review failed, when it failed and the reason is known.
    pub failure_reason: Option<ReadingReviewFailureReason>,
}

#[derive(Deserialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
struct ReadingReviewWire {
    status: ReadingReviewStatus,
    #[serde(deserialize_with = "deserialize_required_optional")]
    recommendation: Option<ReadingReviewRecommendation>,
    #[serde(deserialize_with = "deserialize_count")]
    withheld_count: u32,
    #[serde(deserialize_with = "deserialize_required_optional")]
    failure_reason: Option<ReadingReviewFailureReason>,
}

impl TryFrom<ReadingReviewWire> for ReadingReview {
    type Error = &'static str;

    fn try_from(wire: ReadingReviewWire) -> Result<Self, Self::Error> {
        let ran = wire.status == ReadingReviewStatus::Ran;

        if ran != wire.recommendation.is_some() {
            return Err("a review carries a recommendation exactly when it ran");
        }

        if !ran && wire.withheld_count != 0 {
            return Err("a review that did not run withholds no findings");
        }

        if wire.status != ReadingReviewStatus::Failed && wire.failure_reason.is_some() {
            return Err("only a failed review carries a failure reason");
        }

        Ok(Self {
            status: wire.status,
            recommendation: wire.recommendation,
            withheld_count: wire.withheld_count,
            failure_reason: wire.failure_reason,
        })
    }
}
