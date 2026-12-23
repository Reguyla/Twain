namespace Twain.Core.Parse.Shared;

/// <summary>
/// Provides shared recognition of wikitext tag prefixes
/// and tag-name boundaries.
/// </summary>
internal static class WikitextTagMatcher
{
    /// <summary>
    /// Determines whether the specified tag prefix occurs
    /// at the given source position with a valid boundary.
    /// </summary>
    public static bool IsTagAt(
        string text,
        int index,
        string prefix)
    {
        if (!text.AsSpan(index).StartsWith(
            prefix,
            StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int end = index + prefix.Length;

        return end == text.Length ||
               char.IsWhiteSpace(text[end]) ||
               text[end] is '>' or '/';
    }
}