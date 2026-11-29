use super::validation::deserialize_required_optional;
use crate::analysis::models::{
    ReadingParticipant, ReadingRelationship, ReadingShape, ReadingStatement,
};
use serde::{Deserialize, Serialize};

/// Represents one reading area, a bounded narrative region of the change.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingArea {
    /// The stable area identifier.
    pub id: String,
    /// The short area title.
    pub title: String,
    /// The short summary.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub summary: Option<ReadingStatement>,
    /// The structural shape used to present the area.
    pub shape: ReadingShape,
    /// The participants in the area.
    pub participants: Vec<ReadingParticipant>,
    /// The relationships between participants.
    pub relationships: Vec<ReadingRelationship>,
    /// The ordered steps of the area, when it describes a sequence.
    pub ordered_steps: Vec<ReadingStatement>,
    /// The purposes the area serves.
    pub purposes: Vec<ReadingStatement>,
}
