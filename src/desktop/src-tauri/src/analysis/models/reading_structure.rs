use super::validation::deserialize_count;
use crate::analysis::models::{
    ReadingCitationSymbol, ReadingRelatedTests, ReadingRepositoryProfile, ReadingStructureStatus,
};
use serde::{Deserialize, Serialize};

/// Represents the structural analysis section of the reading model.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingStructure {
    /// How much of the changed repository the structural analysis covered.
    pub status: ReadingStructureStatus,
    /// The number of changed files no supported language covers.
    #[serde(deserialize_with = "deserialize_count")]
    pub unsupported_changed_file_count: u32,
    /// The repository-wide structural profile.
    pub repository_profile: ReadingRepositoryProfile,
    /// The symbols the reading model cites.
    pub citation_symbols: Vec<ReadingCitationSymbol>,
    /// The test files linked to the changed files.
    pub related_tests: ReadingRelatedTests,
}
