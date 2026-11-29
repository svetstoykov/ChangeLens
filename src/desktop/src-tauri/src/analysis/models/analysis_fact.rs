use super::validation::{deserialize_count, deserialize_required_optional};
use serde::de::Error;
use serde::{Deserialize, Serialize};

/// Represents one bounded discovered-fact summary.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisFact {
    /// The kind of fact.
    #[serde(deserialize_with = "deserialize_kind")]
    pub kind: String,
    /// The number of facts of this kind.
    #[serde(deserialize_with = "deserialize_count")]
    pub count: u32,
    /// The human-readable detail of the fact.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub detail: Option<String>,
}

fn deserialize_kind<'de, D>(deserializer: D) -> Result<String, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = String::deserialize(deserializer)?;

    if value.trim().is_empty() || value.chars().count() > 64 {
        return Err(D::Error::custom(
            "the fact kind must be a nonblank value of at most 64 characters",
        ));
    }

    Ok(value)
}
