namespace Twain.Core.Parse.References;

/// <summary>
/// Represents the locally determined group information
/// for a reference contained in a reference-list template.
/// </summary>
/// <remarks>
/// Resolution describes source-level group information.
/// It does not establish MediaWiki expansion behavior.
/// </remarks>
public sealed record ReferenceTemplateGroupResolution(
    ReferenceOccurrence Reference,
    ReferenceTemplateAssociation? Association,
    string? ExplicitGroup,
    string? RawInheritedGroup,
    string? InheritedGroup,
    ReferenceTemplateGroupStatus Status)
{
    public bool IsResolved =>
        Status == ReferenceTemplateGroupStatus.Resolved;

    public bool IsAmbiguous =>
        Status == ReferenceTemplateGroupStatus.Ambiguous;

    public bool IsApplicable =>
        Status != ReferenceTemplateGroupStatus.NotApplicable;

    public bool IsGroupInherited =>
        IsResolved &&
        ExplicitGroup is null &&
        InheritedGroup is not null;

    /// <summary>
    /// Returns the effective group when resolution succeeds.
    /// </summary>
    public string? EffectiveGroup =>
        IsResolved
            ? ExplicitGroup ?? InheritedGroup
            : null;

    /// <summary>
    /// Indicates that resolution succeeded and the
    /// reference belongs to the default group.
    /// </summary>
    public bool IsDefaultGroup =>
        IsResolved &&
        string.IsNullOrEmpty(EffectiveGroup);
}