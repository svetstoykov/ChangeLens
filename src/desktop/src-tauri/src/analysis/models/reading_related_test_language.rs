use serde::{Deserialize, Serialize};

/// Identifies the language of a linked test file.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
pub enum ReadingRelatedTestLanguage {
    #[serde(rename = "csharp")]
    CSharp,
    #[serde(rename = "typescript")]
    TypeScript,
    #[serde(rename = "javascript")]
    JavaScript,
    #[serde(rename = "python")]
    Python,
    #[serde(rename = "go")]
    Go,
    #[serde(rename = "rust")]
    Rust,
}
