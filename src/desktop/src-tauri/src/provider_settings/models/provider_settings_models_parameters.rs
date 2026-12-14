use serde::Serialize;

/// Parameters for listing the bundled models of one provider.
#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ProviderSettingsModelsParameters<'a> {
    pub(crate) provider: &'a str,
}
