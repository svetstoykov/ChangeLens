use serde::{Deserialize, Serialize};

/// Classifies the kind of a symbol the reading model cites.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "lowercase")]
pub enum ReadingSymbolKind {
    Type,
    Interface,
    Method,
    Function,
    Property,
    Field,
    Module,
    Constant,
}
