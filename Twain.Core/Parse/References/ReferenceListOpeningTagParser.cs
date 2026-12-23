namespace Twain.Core.Parse.References;

/// <summary>
/// Reads reference-list opening tags without modifying wikitext.
/// </summary>
public static class ReferenceListOpeningTagParser
{
    public static ReferenceListOpeningTag? Parse(
        string text,
        int startIndex = 0)
    {
        var parsed = ReferenceTagParser.Parse(
            text,
            startIndex,
            "references");

        if (parsed is null)
            return null;

        return new ReferenceListOpeningTag(
            parsed.Start,
            parsed.Length,
            parsed.RawText,
            parsed.IsSelfClosing,
            parsed.Attributes);
    }
}