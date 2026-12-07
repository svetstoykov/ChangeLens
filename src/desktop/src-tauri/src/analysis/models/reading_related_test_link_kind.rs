use serde::{Deserialize, Serialize};

/// Classifies why a test file is linked to the changed files.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum ReadingRelatedTestLinkKind {
    Changed,
    SymbolReference,
    FilenameMatch,
}
