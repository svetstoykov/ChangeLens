using System.Security.Cryptography;
using System.Text;

namespace ChangeLens.Core.Analysis.Shared.Helpers;

/// <summary>
///     Computes the content hash recorded for quoted and disclosed evidence text.
/// </summary>
internal static class TextContentHash
{
    /// <summary>
    ///     Computes the <c>sha256:</c>-prefixed lower-case hex SHA-256 hash of the UTF-8 encoded text.
    /// </summary>
    /// <param name="text">The text to hash. Cannot be <see langword="null" />.</param>
    /// <returns>The prefixed content hash.</returns>
    internal static string Compute(string text) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
