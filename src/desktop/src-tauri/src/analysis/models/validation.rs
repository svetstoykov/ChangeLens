use crate::analysis::models::{ReadingArea, ReadingCitation, ReadingEvidence, ReadingFinding};
use crate::engine_protocol::validation::is_lowercase_guid;
use serde::Deserialize;
use serde::de::Error;

pub(super) use crate::engine_protocol::validation::{
    deserialize_count, deserialize_line, deserialize_non_blank, deserialize_optional_ref_name,
    deserialize_ref_name, deserialize_repository_id, deserialize_required_optional,
    deserialize_revision, deserialize_token,
};

const MAX_AREAS: usize = 20;
const MAX_CITATIONS: usize = 4_000;
const MAX_EVIDENCE: usize = 120;
const MAX_FINDINGS: usize = 10;
const MAX_REPOSITORY_PATH_LENGTH: usize = 4_096;

pub(super) fn deserialize_findings<'de, D>(deserializer: D) -> Result<Vec<ReadingFinding>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let findings = Vec::<ReadingFinding>::deserialize(deserializer)?;

    if findings.len() > MAX_FINDINGS {
        return Err(D::Error::custom(
            "a reading model carries at most 10 findings",
        ));
    }

    Ok(findings)
}

pub(super) fn deserialize_run_id<'de, D>(deserializer: D) -> Result<String, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = String::deserialize(deserializer)?;
    let bytes = value.as_bytes();
    let is_version_four = bytes.get(14) == Some(&b'4');
    let has_valid_variant = matches!(bytes.get(19), Some(b'8' | b'9' | b'a' | b'b'));

    if !is_lowercase_guid(&value) || !is_version_four || !has_valid_variant {
        return Err(D::Error::custom(
            "the run id must be a canonical lowercase version-4 UUID",
        ));
    }

    Ok(value)
}

pub(super) fn deserialize_optional_guid<'de, D>(deserializer: D) -> Result<Option<String>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = Option::<String>::deserialize(deserializer)?;

    if value
        .as_deref()
        .is_some_and(|candidate| !is_lowercase_guid(candidate))
    {
        return Err(D::Error::custom(
            "the snapshot id must be a lowercase hyphenated GUID",
        ));
    }

    Ok(value)
}

pub(super) fn deserialize_repository_path<'de, D>(deserializer: D) -> Result<String, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = String::deserialize(deserializer)?;

    if value.is_empty() || value.chars().count() > MAX_REPOSITORY_PATH_LENGTH {
        return Err(D::Error::custom(
            "a repository path must be nonempty and at most 4096 characters",
        ));
    }

    Ok(value)
}

pub(super) fn deserialize_optional_repository_path<'de, D>(
    deserializer: D,
) -> Result<Option<String>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = Option::<String>::deserialize(deserializer)?;

    if value
        .as_deref()
        .is_some_and(|path| path.is_empty() || path.chars().count() > MAX_REPOSITORY_PATH_LENGTH)
    {
        return Err(D::Error::custom(
            "a repository path must be nonempty and at most 4096 characters",
        ));
    }

    Ok(value)
}

pub(super) fn deserialize_failure_code<'de, D>(deserializer: D) -> Result<String, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = String::deserialize(deserializer)?;

    if value.trim().is_empty() || value.chars().count() > 128 {
        return Err(D::Error::custom(
            "the failure code must be a nonblank value of at most 128 characters",
        ));
    }

    Ok(value)
}

pub(super) fn deserialize_areas<'de, D>(deserializer: D) -> Result<Vec<ReadingArea>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    deserialize_at_most(
        deserializer,
        MAX_AREAS,
        "a reading model carries at most 20 areas",
    )
}

pub(super) fn deserialize_citations<'de, D>(
    deserializer: D,
) -> Result<Vec<ReadingCitation>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    deserialize_at_most(
        deserializer,
        MAX_CITATIONS,
        "a reading model carries at most 4000 citations",
    )
}

pub(super) fn deserialize_evidence<'de, D>(
    deserializer: D,
) -> Result<Vec<ReadingEvidence>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    deserialize_at_most(
        deserializer,
        MAX_EVIDENCE,
        "a reading model carries at most 120 evidence items",
    )
}

fn deserialize_at_most<'de, D, T>(
    deserializer: D,
    maximum: usize,
    message: &'static str,
) -> Result<Vec<T>, D::Error>
where
    D: serde::Deserializer<'de>,
    T: Deserialize<'de>,
{
    let items = Vec::<T>::deserialize(deserializer)?;

    if items.len() > maximum {
        return Err(D::Error::custom(message));
    }

    Ok(items)
}
