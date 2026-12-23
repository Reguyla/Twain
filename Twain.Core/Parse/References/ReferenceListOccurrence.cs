namespace Twain.Core.Parse.References;

/// <summary>
/// Represents a complete reference-list occurrence while
/// preserving its original markup and source positions.
/// </summary>
public sealed record ReferenceListOccurrence(
    ReferenceListOpeningTag OpeningTag,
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