using Twain.Core.Parse.Templates;

namespace Twain.Core.Parse.References;

/// <summary>
/// Represents a recognized template-based reference list
/// and its relevant parameters.
/// </summary>
public sealed record AnalyzedReferenceListTemplate(
    TemplateDiscovery Discovery,
    TemplateNameResolution NameResolution,
    ReferenceListTemplateDefinition Definition,
    IReadOnlyList<TemplateParameter> ReferencesParameters,
    IReadOnlyList<TemplateParameter> GroupParameters)
{
    public TemplateOccurrence Occurrence =>
        Discovery.Occurrence;

    public int Start => Occurrence.Start;

    public int End => Occurrence.End;

    public bool IsNested => Discovery.IsNested;

    public bool HasReferencesParameter =>
        ReferencesParameters.Count > 0;

    public bool HasGroupParameter =>
        GroupParameters.Count > 0;

    public bool HasDuplicateReferencesParameters =>
        ReferencesParameters.Count > 1;

    public bool HasDuplicateGroupParameters =>
        GroupParameters.Count > 1;

    public bool HasAmbiguousParameters =>
        HasDuplicateReferencesParameters ||
        HasDuplicateGroupParameters;

    /// <summary>
    /// Returns the references parameter when its
    /// identity is unambiguous.
    /// </summary>
    public TemplateParameter? ReferencesParameter =>
        ReferencesParameters.Count == 1
            ? ReferencesParameters[0]
            : null;

    /// <summary>
    /// Returns the group parameter when its
    /// identity is unambiguous.
    /// </summary>
    public TemplateParameter? GroupParameter =>
        GroupParameters.Count == 1
            ? GroupParameters[0]
            : null;

    /// <summary>
    /// Preserves the original reference group value.
    /// </summary>
    public string? RawGroup =>
        GroupParameter?.RawValue;

    /// <summary>
    /// Preserves the original list-defined reference content.
    /// </summary>
    public string? RawReferences =>
        ReferencesParameter?.RawValue;

    public bool HasReferenceContent =>
        !string.IsNullOrWhiteSpace(RawReferences);
}