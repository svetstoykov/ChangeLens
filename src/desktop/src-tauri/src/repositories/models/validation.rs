pub(super) use crate::engine_protocol::validation::{
    deserialize_non_blank, deserialize_optional_non_blank, deserialize_repository_id,
    deserialize_revision,
};

#[cfg(test)]
mod tests {
    use super::{deserialize_non_blank, deserialize_revision};
    use serde::Deserialize;

    #[derive(Deserialize)]
    struct NonBlankFixture {
        #[serde(deserialize_with = "deserialize_non_blank")]
        value: String,
    }

    #[derive(Deserialize)]
    struct RevisionFixture {
        #[serde(deserialize_with = "deserialize_revision")]
        value: String,
    }

    #[test]
    fn validation_helpers_preserve_valid_values() {
        let nonblank: NonBlankFixture =
            serde_json::from_str(r#"{"value":" value "}"#).expect("the value must deserialize");
        let revision: RevisionFixture =
            serde_json::from_str(r#"{"value":"0123456789abcdef0123456789abcdef01234567"}"#)
                .expect("the revision must deserialize");

        assert_eq!(nonblank.value, " value ");
        assert_eq!(revision.value, "0123456789abcdef0123456789abcdef01234567");
    }
}
