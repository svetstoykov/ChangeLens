//! Strict deserializers for the protocol primitives shared by every capability's response models.

use serde::Deserialize;
use serde::de::Error;

const MAX_REF_SCALARS: usize = 4_096;
const MAX_I32_VALUE: u64 = i32::MAX as u64;
const GUID_HYPHEN_INDEXES: [usize; 4] = [8, 13, 18, 23];

/// Deserializes a string that is not empty or whitespace.
pub(crate) fn deserialize_non_blank<'de, D>(deserializer: D) -> Result<String, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = String::deserialize(deserializer)?;

    if value.trim().is_empty() {
        return Err(D::Error::custom("the value must not be blank"));
    }

    Ok(value)
}

/// Deserializes a required key whose value is `null` or a string that is not empty or whitespace.
pub(crate) fn deserialize_optional_non_blank<'de, D>(
    deserializer: D,
) -> Result<Option<String>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = Option::<String>::deserialize(deserializer)?;

    if value.as_deref().is_some_and(|text| text.trim().is_empty()) {
        return Err(D::Error::custom("the optional value must not be blank"));
    }

    Ok(value)
}

/// Deserializes a full lowercase hexadecimal Git object identifier of 40 or 64 characters.
pub(crate) fn deserialize_revision<'de, D>(deserializer: D) -> Result<String, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = String::deserialize(deserializer)?;

    validate_revision(&value).map_err(D::Error::custom)?;

    Ok(value)
}

/// Validates a full lowercase hexadecimal Git object identifier of 40 or 64 characters.
pub(crate) fn validate_revision(value: &str) -> Result<(), &'static str> {
    let bytes = value.as_bytes();

    if !matches!(bytes.len(), 40 | 64) || !is_lowercase_hex(bytes) {
        return Err("the revision must be a full lowercase hexadecimal object identifier");
    }

    Ok(())
}

/// Deserializes a lowercase hexadecimal SHA-256 token.
pub(crate) fn deserialize_token<'de, D>(deserializer: D) -> Result<String, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = String::deserialize(deserializer)?;
    let bytes = value.as_bytes();

    if bytes.len() != 64 || !is_lowercase_hex(bytes) {
        return Err(D::Error::custom(
            "the token must be a lowercase SHA-256 hexadecimal value",
        ));
    }

    Ok(value)
}

/// Deserializes a nonblank local or remote-tracking full reference name.
pub(crate) fn deserialize_ref_name<'de, D>(deserializer: D) -> Result<String, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = String::deserialize(deserializer)?;

    validate_ref_name(&value).map_err(D::Error::custom)?;

    Ok(value)
}

/// Deserializes a required key whose value is `null` or a reference name accepted by [`deserialize_ref_name`].
pub(crate) fn deserialize_optional_ref_name<'de, D>(
    deserializer: D,
) -> Result<Option<String>, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = Option::<String>::deserialize(deserializer)?;

    if let Some(name) = value.as_deref() {
        validate_ref_name(name).map_err(D::Error::custom)?;
    }

    Ok(value)
}

/// Validates a nonblank local or remote-tracking full reference name of at most 4,096 Unicode scalars.
pub(crate) fn validate_ref_name(value: &str) -> Result<(), &'static str> {
    let suffix = value
        .strip_prefix("refs/heads/")
        .or_else(|| value.strip_prefix("refs/remotes/"));

    if suffix.is_none_or(|name| name.trim().is_empty())
        || value.contains('\0')
        || value.chars().count() > MAX_REF_SCALARS
    {
        return Err("the ref must be a nonblank local or remote-tracking full reference");
    }

    Ok(())
}

/// Deserializes a protocol count from zero through `i32::MAX`.
pub(crate) fn deserialize_count<'de, D>(deserializer: D) -> Result<u32, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = u64::deserialize(deserializer)?;

    validate_count(value).map_err(D::Error::custom)
}

/// Validates a protocol count from zero through `i32::MAX`.
pub(crate) fn validate_count(value: u64) -> Result<u32, &'static str> {
    if value > MAX_I32_VALUE {
        return Err("the count exceeds the protocol maximum");
    }

    Ok(value as u32)
}

/// Deserializes a one-based protocol line number from 1 through `i32::MAX`.
pub(crate) fn deserialize_line<'de, D>(deserializer: D) -> Result<u32, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = u64::deserialize(deserializer)?;

    if value == 0 || value > MAX_I32_VALUE {
        return Err(D::Error::custom(
            "the line must be a one-based protocol line number",
        ));
    }

    Ok(value as u32)
}

/// Deserializes a key the protocol requires to be present even when its value is `null`.
pub(crate) fn deserialize_required_optional<'de, D, T>(
    deserializer: D,
) -> Result<Option<T>, D::Error>
where
    D: serde::Deserializer<'de>,
    T: Deserialize<'de>,
{
    Option::<T>::deserialize(deserializer)
}

/// Deserializes a repository identifier: a lowercase hyphenated GUID.
pub(crate) fn deserialize_repository_id<'de, D>(deserializer: D) -> Result<String, D::Error>
where
    D: serde::Deserializer<'de>,
{
    let value = String::deserialize(deserializer)?;

    if !is_lowercase_guid(&value) {
        return Err(D::Error::custom(
            "repository identifiers must be lowercase hyphenated GUIDs",
        ));
    }

    Ok(value)
}

/// Returns whether `value` is a lowercase hyphenated GUID such as `01234567-89ab-cdef-0123-456789abcdef`.
pub(crate) fn is_lowercase_guid(value: &str) -> bool {
    let bytes = value.as_bytes();

    bytes.len() == 36
        && bytes.iter().enumerate().all(|(index, byte)| {
            if GUID_HYPHEN_INDEXES.contains(&index) {
                *byte == b'-'
            } else {
                matches!(byte, b'0'..=b'9' | b'a'..=b'f')
            }
        })
}

fn is_lowercase_hex(bytes: &[u8]) -> bool {
    bytes
        .iter()
        .all(|byte| matches!(byte, b'0'..=b'9' | b'a'..=b'f'))
}
