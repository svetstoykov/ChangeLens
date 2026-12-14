use serde::Serialize;

/// Parameters for removing the saved provider profile.
#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ProviderSettingsRemoveParameters<'a> {
    pub(crate) expected_revision: &'a str,
}
