use super::validation::{deserialize_line, deserialize_required_optional};
use crate::analysis::models::ReadingSymbolKind;
use serde::{Deserialize, Serialize};

/// Represents a symbol the reading model cites at a source location.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingCitationSymbol {
    /// The identifier of the claim this symbol supports.
    pub claim_id: String,
    /// The identifier of the cited evidence node.
    pub node_id: String,
    /// The symbol name.
    pub name: String,
    /// The name of the symbol's container, when it is nested.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub container_name: Option<String>,
    /// The kind of symbol.
    pub kind: ReadingSymbolKind,
    /// The first line of the symbol, one-based.
    #[serde(deserialize_with = "deserialize_line")]
    pub start_line: u32,
    /// The last line of the symbol, one-based.
    #[serde(deserialize_with = "deserialize_line")]
    pub end_line: u32,
}
