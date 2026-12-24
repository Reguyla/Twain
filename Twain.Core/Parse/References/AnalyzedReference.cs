namespace Twain.Core.Parse.References;

/// <summary>
/// Represents the non-destructive analysis of an
/// individual reference occurrence.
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
    public bool IsSelfClosing =>
        Occurrence.IsSelfClosing;

    public bool HasDuplicateAttributes =>
        DuplicateAttributeNames.Count > 0;

    public bool HasUnknownAttributes =>
        UnknownAttributes.Count > 0;

    /// <summary>
    /// Native references element containing this reference.
    /// </summary>
    public ReferenceListOccurrence? ContainingReferenceList
    {
        get;
        init;
    }

    /// <summary>
    /// Template-based group resolution, when requested.
    /// </summary>
    public ReferenceTemplateGroupResolution? TemplateGroupResolution
    {
        get;
        init;
    }

    /// <summary>
    /// Group inherited from a native references element.
    /// </summary>
    public string? InheritedGroup
    {
        get;
        init;
    }

    public bool HasAmbiguousGroup
    {
        get;
        init;
    }

    public bool IsNativeListContained =>
        ContainingReferenceList is not null;

    public bool IsTemplateListContained =>
        TemplateGroupResolution?.Association is not null;

    public bool IsListContained =>
        IsNativeListContained ||
        IsTemplateListContained;

    public bool HasUnresolvedTemplateGroup =>
        TemplateGroupResolution?.Status ==
        ReferenceTemplateGroupStatus.Unresolved;

    public bool HasAmbiguousTemplateGroup =>
        TemplateGroupResolution?.Status ==
        ReferenceTemplateGroupStatus.Ambiguous;

    /// <summary>
    /// Indicates whether the effective group cannot
    /// be determined confidently.
    /// </summary>
    public bool HasUnresolvedGroup =>
        HasAmbiguousGroup ||
        HasAmbiguousTemplateGroup ||
        HasUnresolvedTemplateGroup;

    /// <summary>
    /// Returns the inherited group from the applicable
    /// reference-list container.
    /// </summary>
    public string? EffectiveInheritedGroup
    {
        get
        {
            if (HasUnresolvedGroup)
                return null;

            if (TemplateGroupResolution?.IsResolved == true)
            {
                return TemplateGroupResolution.InheritedGroup;
            }

            return InheritedGroup;
        }
    }

    public bool IsGroupInherited =>
        !HasUnresolvedGroup &&
        ExplicitGroup is null &&
        EffectiveInheritedGroup is not null;

    /// <summary>
    /// Returns the locally determined effective group.
    /// </summary>
    /// <remarks>
    /// A null value can represent either the default group
    /// or an unresolved group. Consumers must also check
    /// HasUnresolvedGroup.
    /// </remarks>
    public string? EffectiveGroup =>
        HasUnresolvedGroup
            ? null
            : ExplicitGroup ?? EffectiveInheritedGroup;
}