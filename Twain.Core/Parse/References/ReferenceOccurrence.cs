namespace Twain.Core.Parse.References;

/// <summary>
/// Represents a complete reference occurrence within wikitext,
/// preserving its original content and source positions.
/// </summary>
public sealed record ReferenceOccurrence(
    ReferenceOpeningTag OpeningTag,
    string RawText,
    string Content,
    int? ClosingTagStart)
{
    public int Start => OpeningTag.Start;

    public int Length => RawText.Length;

    public int End => Start + Length;

    public bool IsSelfClosing => OpeningTag.IsSelfClosing;

    public int? ContentStart =>
        IsSelfClosing ? null : OpeningTag.End;

    public int ContentLength => Content.Length;

    public int ClosingTagLength =>
        ClosingTagStart.HasValue
            ? End - ClosingTagStart.Value
            : 0;
}