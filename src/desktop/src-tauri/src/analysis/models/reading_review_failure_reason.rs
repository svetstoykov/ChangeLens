use serde::{Deserialize, Serialize};

/// Describes why a review that was attempted did not produce a result.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum ReadingReviewFailureReason {
    OutputLimit,
    EmptyReply,
    ParseFailure,
    Timeout,
    ProviderError,
}
