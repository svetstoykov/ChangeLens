use serde::{Deserialize, Serialize};

/// Classifies how much of the changed repository the structural analysis covered.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum ReadingStructureStatus {
    Analyzed,
    PartialLanguages,
    NoSupportedLanguages,
    NotAnalyzed,
}
