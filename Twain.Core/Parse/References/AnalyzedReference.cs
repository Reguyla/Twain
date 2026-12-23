namespace Twain.Core.Parse.References;

/// <summary>
/// Represents the attributed characteristics and structural
/// context of a reference occurrence.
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
    /// <summary>
    /// Gets the reference-list container associated with
    /// this reference, when one was discovered.
    /// </summary>
    public ReferenceListOccurrence? ContainingReferenceList
    {
        get;
        init;
    }

    /// <summary>
    /// Gets the group declared by the containing
    /// reference-list container.
    /// </summary>
    public string? InheritedGroup
    {
        get;
        init;
    }

    /// <summary>
    /// Indicates whether the reference group cannot
    /// be reliably determined.
    /// </summary>
    public bool HasAmbiguousGroup
    {
        get;
        init;
    }

    /// <summary>
    /// Indicates whether the reference occurs within
    /// a discovered reference-list container.
    /// </summary>
    public bool IsListContained =>
        ContainingReferenceList is not null;

    /// <summary>
    /// Indicates whether the effective group originates
    /// from the containing reference list.
    /// </summary>
    public bool IsGroupInherited =>
        !HasAmbiguousGroup &&
        ExplicitGroup is null &&
        InheritedGroup is not null;

    /// <summary>
    /// Gets the effective reference group determined
    /// from explicit and inherited group declarations.
    /// </summary>
    /// <remarks>
    /// A null value represents either the default group
    /// or an unresolved group when HasAmbiguousGroup is true.
    /// </remarks>
    public string? EffectiveGroup =>
        HasAmbiguousGroup
            ? null
            : ExplicitGroup ?? InheritedGroup;

    public bool IsSelfClosing => Occurrence.IsSelfClosing;

    public bool HasDuplicateAttributes =>
        DuplicateAttributeNames.Count > 0;

    public bool HasUnknownAttributes =>
        UnknownAttributes.Count > 0;
}