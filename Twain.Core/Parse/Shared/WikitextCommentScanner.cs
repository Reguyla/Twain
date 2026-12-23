namespace Twain.Core.Parse.Shared;

/// <summary>
/// Identifies and skips HTML comments within wikitext
/// without modifying their original content.
/// </summary>
internal static class WikitextCommentScanner
{
    private const string OpeningDelimiter = "<!--";
    private const string ClosingDelimiter = "-->";

    /// <summary>
    /// Determines whether an HTML comment begins at
    /// the specified source position.
    /// </summary>
    public static bool IsCommentAt(
        string text,
        int start)
    {
        return start >= 0 &&
               start < text.Length &&
               text.AsSpan(start).StartsWith(
                   OpeningDelimiter,
                   StringComparison.Ordinal);
    }

    /// <summary>
    /// Attempts to locate the end of a complete HTML comment.
    /// </summary>
    /// <remarks>
    /// The returned end position is exclusive.
    /// </remarks>
    public static bool TrySkip(
        string text,
        int start,
        out int end)
    {
        end = start;

        if (!IsCommentAt(text, start))
            return false;

        int closingStart = text.IndexOf(
            ClosingDelimiter,
            start + OpeningDelimiter.Length,
            StringComparison.Ordinal);

        if (closingStart < 0)
            return false;

        end = closingStart + ClosingDelimiter.Length;

        return true;
    }
}