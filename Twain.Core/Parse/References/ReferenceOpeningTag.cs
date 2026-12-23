namespace Twain.Core.Parse.References;

/// <summary>
/// Represents a parsed reference opening tag while
/// preserving its original markup and source positions.
/// </summary>
public sealed record ReferenceOpeningTag(
    int Start,
    int Length,
    string RawText,
    bool IsSelfClosing,
    IReadOnlyList<ReferenceAttribute> Attributes)
{
    public int End => Start + Length;
}