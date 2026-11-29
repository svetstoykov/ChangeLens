use crate::engine_protocol::{EngineActionError, EngineClient};
use crate::preferences::constants::{
    GET_COLOR_THEME_ACTION, PREFERENCE_RESPONSE_TIMEOUT, SET_COLOR_THEME_ACTION,
};
use crate::preferences::models::SetColorThemeParameters;
use crate::preferences::{ColorTheme, ColorThemePreference, ColorThemePreferenceService};

impl ColorThemePreferenceService for EngineClient {
    fn get_color_theme(&self) -> Result<ColorThemePreference, EngineActionError> {
        self.execute_action::<Option<()>, ColorThemePreference>(
            GET_COLOR_THEME_ACTION,
            None,
            PREFERENCE_RESPONSE_TIMEOUT,
        )
    }

    fn set_color_theme(&self, color_theme: ColorTheme) -> Result<(), EngineActionError> {
        self.execute_action::<_, ()>(
            SET_COLOR_THEME_ACTION,
            Some(SetColorThemeParameters { color_theme }),
            PREFERENCE_RESPONSE_TIMEOUT,
        )
    }
}

#[cfg(test)]
mod request_fixture_tests {
    use crate::engine_protocol::assert_matches_request_fixture;
    use crate::preferences::ColorTheme;
    use crate::preferences::constants::{GET_COLOR_THEME_ACTION, SET_COLOR_THEME_ACTION};
    use crate::preferences::models::SetColorThemeParameters;

    #[test]
    fn get_color_theme_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/preferences-get-color-theme.request.json"
            )),
            GET_COLOR_THEME_ACTION,
            None::<()>,
        );
    }

    #[test]
    fn set_color_theme_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/preferences-set-color-theme.request.json"
            )),
            SET_COLOR_THEME_ACTION,
            Some(SetColorThemeParameters {
                color_theme: ColorTheme::Dark,
            }),
        );
    }
}
