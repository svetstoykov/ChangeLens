use super::validation::{
    deserialize_count, deserialize_optional_repository_path, deserialize_repository_path,
    deserialize_required_optional,
};
use crate::analysis::models::{
    AnalysisFileContentStatus, AnalysisFileSide, AnalysisFileState, AnalysisLineRange,
};
use serde::{Deserialize, Serialize};

/// Represents one side of one file of a completed analysis run.
///
/// Text and changed lines exist only for an available file. Changed lines exist only for the after side.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(
    rename_all = "camelCase",
    deny_unknown_fields,
    try_from = "AnalysisFileContentWire"
)]
pub struct AnalysisFileContentResult {
    /// The repository-relative path of the file.
    pub path: String,
    /// The path before a rename, when the file was renamed.
    pub previous_path: Option<String>,
    /// How the file relates to the change.
    pub status: AnalysisFileContentStatus,
    /// The side that was read.
    pub side: AnalysisFileSide,
    /// Whether the side could be read.
    pub state: AnalysisFileState,
    /// The file text, when the state is available.
    pub text: Option<String>,
    /// The number of lines replaced by redaction markers.
    pub redacted_line_count: u32,
    /// The changed line ranges of the after side, when the state is available.
    pub changed_lines: Option<Vec<AnalysisLineRange>>,
    /// Whether the file exceeded the analysis blob limit.
    pub exceeded_analysis_blob_limit: bool,
}

#[derive(Deserialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
struct AnalysisFileContentWire {
    #[serde(deserialize_with = "deserialize_repository_path")]
    path: String,
    #[serde(deserialize_with = "deserialize_optional_repository_path")]
    previous_path: Option<String>,
    status: AnalysisFileContentStatus,
    side: AnalysisFileSide,
    state: AnalysisFileState,
    #[serde(deserialize_with = "deserialize_required_optional")]
    text: Option<String>,
    #[serde(deserialize_with = "deserialize_count")]
    redacted_line_count: u32,
    #[serde(deserialize_with = "deserialize_required_optional")]
    changed_lines: Option<Vec<AnalysisLineRange>>,
    exceeded_analysis_blob_limit: bool,
}

impl TryFrom<AnalysisFileContentWire> for AnalysisFileContentResult {
    type Error = &'static str;

    fn try_from(wire: AnalysisFileContentWire) -> Result<Self, Self::Error> {
        let available = wire.state == AnalysisFileState::Available;

        if available != wire.text.is_some() {
            return Err("a file carries text exactly when it is available");
        }

        if !available && (wire.changed_lines.is_some() || wire.redacted_line_count != 0) {
            return Err("a file that is not available carries no changed lines or redactions");
        }

        if wire.side == AnalysisFileSide::Before && wire.changed_lines.is_some() {
            return Err("the before side carries no changed lines");
        }

        if wire.side == AnalysisFileSide::After && available && wire.changed_lines.is_none() {
            return Err("an available after side carries changed lines");
        }

        Ok(Self {
            path: wire.path,
            previous_path: wire.previous_path,
            status: wire.status,
            side: wire.side,
            state: wire.state,
            text: wire.text,
            redacted_line_count: wire.redacted_line_count,
            changed_lines: wire.changed_lines,
            exceeded_analysis_blob_limit: wire.exceeded_analysis_blob_limit,
        })
    }
}
