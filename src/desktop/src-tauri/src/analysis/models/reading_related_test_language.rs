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
    #[serde(rename = "java")]
    Java,
    #[serde(rename = "kotlin")]
    Kotlin,
    #[serde(rename = "c")]
    C,
    #[serde(rename = "cpp")]
    Cpp,
    #[serde(rename = "php")]
    Php,
    #[serde(rename = "ruby")]
    Ruby,
    #[serde(rename = "scala")]
    Scala,
    #[serde(rename = "bash")]
    Bash,
    #[serde(rename = "powershell")]
    PowerShell,
    #[serde(rename = "fsharp")]
    FSharp,
}
