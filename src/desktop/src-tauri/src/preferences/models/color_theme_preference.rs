use super::ColorTheme;
use crate::engine_protocol::validation::deserialize_required_optional;
use serde::{Deserialize, Serialize};

/// Represents the optional explicit color-theme preference.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ColorThemePreference {
    /// The explicit theme, or `None` to follow the operating system.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub color_theme: Option<ColorTheme>,
}

#[cfg(test)]
mod tests {
    use super::{ColorTheme, ColorThemePreference};

    const FIXTURE: &str = include_str!(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../contracts/engine-protocol/v1/fixtures/preferences-get-color-theme.result.json"
    ));

    #[test]
    fn parses_the_shared_color_theme_fixture_strictly() {
        let envelope: serde_json::Value = serde_json::from_str(FIXTURE).unwrap();
        let preference: ColorThemePreference =
            serde_json::from_value(envelope["result"].clone()).unwrap();
        assert_eq!(preference.color_theme, Some(ColorTheme::Dark));

        let system_preference: ColorThemePreference =
            serde_json::from_str(r#"{"colorTheme":null}"#).unwrap();
        assert_eq!(system_preference.color_theme, None);

        serde_json::from_str::<ColorThemePreference>(r#"{}"#)
            .expect_err("a missing colorTheme key must be rejected");
        serde_json::from_str::<ColorThemePreference>(r#"{"colorTheme":"system"}"#)
            .expect_err("unknown themes must be rejected");
    }
}
