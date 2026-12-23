namespace Twain.Core.Parse.References;

/// <summary>
/// Represents the attributed characteristics of a reference occurrence.
/// </summary>
public sealed record AnalyzedReference(
    ReferenceOccurrence Occurrence,
    string? Name,
    string? ExplicitGroup,
    string? Details,
    string? Follow,
    string? Direction,
    IReadOnlyList<ReferenceAttribute> UnknownAttributes,
    IReadOnlyList<string> DuplicateAttributeNames)
{
    public bool IsSelfClosing => Occurrence.IsSelfClosing;

    public bool HasDuplicateAttributes =>
        DuplicateAttributeNames.Count > 0;

    public bool HasUnknownAttributes =>
        UnknownAttributes.Count > 0;
}