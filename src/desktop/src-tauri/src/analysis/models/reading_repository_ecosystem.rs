use serde::{Deserialize, Serialize};

/// Represents one detected repository ecosystem in the structural profile.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingRepositoryEcosystem {
    /// The ecosystem name.
    pub name: String,
    /// The detected runtimes.
    pub runtimes: Vec<String>,
    /// The repository-relative manifest paths.
    pub manifest_paths: Vec<String>,
    /// The detected frameworks.
    pub frameworks: Vec<String>,
    /// The detected test frameworks.
    pub test_frameworks: Vec<String>,
    /// The notable packages the ecosystem depends on.
    pub notable_packages: Vec<String>,
}
