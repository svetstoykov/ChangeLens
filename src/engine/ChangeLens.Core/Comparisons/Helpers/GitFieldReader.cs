namespace ChangeLens.Core.Comparisons.Helpers;

/// <summary>
///     Walks delimited Git output without allocating intermediate strings.
/// </summary>
internal ref struct GitFieldReader
{
    private readonly ReadOnlySpan<char> _text;
    private int _position;

    /// <summary>
    ///     Initializes a new instance of the <see cref="GitFieldReader" /> struct positioned at the start of the text.
    /// </summary>
    /// <param name="text">The delimited Git output to read.</param>
    internal GitFieldReader(ReadOnlySpan<char> text)
    {
        this._text = text;
        this._position = 0;
    }

    /// <summary>
    ///     Gets a value indicating whether every character has been consumed.
    /// </summary>
    internal readonly bool IsAtEnd => this._position >= this._text.Length;

    /// <summary>
    ///     Gets the unconsumed remainder, which is how trailing fields that may contain the
    ///     delimiter are read.
    /// </summary>
    internal readonly ReadOnlySpan<char> Remainder => this._text[this._position..];

    /// <summary>
    ///     Reads the text up to the next delimiter and consumes the delimiter.
    /// </summary>
    /// <param name="delimiter">The delimiter that terminates the field.</param>
    /// <param name="field">The field text, excluding the delimiter.</param>
    /// <returns><see langword="false" /> when no delimiter remains.</returns>
    internal bool TryRead(char delimiter, out ReadOnlySpan<char> field)
    {
        var offset = this.Remainder.IndexOf(delimiter);
        if (offset < 0)
        {
            field = default;
            return false;
        }

        field = this._text.Slice(this._position, offset);
        this._position += offset + 1;
        return true;
    }

    /// <summary>
    ///     Reads a NUL-terminated field.
    /// </summary>
    /// <param name="field">The field text, excluding the terminator.</param>
    /// <returns><see langword="false" /> when no terminator remains.</returns>
    internal bool TryReadNulField(out ReadOnlySpan<char> field) => this.TryRead('\0', out field);

    /// <summary>
    ///     Reads a nonempty space-terminated field.
    /// </summary>
    /// <param name="field">The field text, excluding the separating space.</param>
    /// <returns><see langword="false" /> when the field is missing or empty.</returns>
    internal bool TryReadWord(out ReadOnlySpan<char> field) =>
        this.TryRead(' ', out field) && !field.IsEmpty;
}
