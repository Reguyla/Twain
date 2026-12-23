namespace Twain.Core.Parse.References;

/// <summary>
/// Reads reference opening tags without modifying wikitext.
/// </summary>
public static class ReferenceOpeningTagParser
{
    public static ReferenceOpeningTag? Parse(
        string text,
        int startIndex = 0)
    {
        return ReferenceTagParser.Parse(
            text,
            startIndex,
            "ref");
    }
}