namespace ChangeLens.Core.Analysis.Review.Models;

/// <summary>Defines why a review that was requested produced no usable result.</summary>
public enum ReviewFailureReason
{
    /// <summary>The provider stopped the reply at the output-token limit before it formed a readable draft.</summary>
    OutputLimit,

    /// <summary>The provider returned a blank reply without reaching the output-token limit.</summary>
    EmptyReply,

    /// <summary>The reply was not a readable reviewer draft.</summary>
    ParseFailure,

    /// <summary>The provider call exceeded its allowed time.</summary>
    Timeout,

    /// <summary>The provider call failed for any other reason.</summary>
    ProviderError,
}
