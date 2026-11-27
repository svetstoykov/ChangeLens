use serde::{Deserialize, Serialize};

/// Defines the categories of an operation error, mirroring the engine's error types.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
pub enum OperationErrorType {
    /// The requested resource does not exist.
    NotFound,
    /// The input failed validation.
    Validation,
    /// The input could not be read.
    MalformedInput,
    /// The input is well formed but cannot be processed, for example because it is too large.
    UnprocessableInput,
    /// The input conflicts with the current state.
    Conflict,
    /// The action is not valid in the current state.
    InvalidOperation,
    /// The action is not permitted.
    Unauthorized,
    /// The action exceeded its allowed time.
    Timeout,
    /// A dependency such as Git or a model provider failed.
    ExternalDependencyFailure,
    /// An unexpected internal failure.
    InternalError,
}
