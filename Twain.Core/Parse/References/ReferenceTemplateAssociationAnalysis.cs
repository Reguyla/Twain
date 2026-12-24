namespace Twain.Core.Parse.References;

/// <summary>
/// Represents associations between existing reference
/// occurrences and template-based reference lists.
/// </summary>
public sealed record ReferenceTemplateAssociationAnalysis(
    ArticleReferenceScanResult ReferenceScan,
    ReferenceListTemplateAnalysis TemplateAnalysis,
    IReadOnlyList<ReferenceTemplateAssociation> Associations)
{
    /// <summary>
    /// Indicates whether both source scans completed.
    /// </summary>
    public bool IsComplete =>
        ReferenceScan.IsComplete &&
        TemplateAnalysis.IsComplete;

    public bool HasAssociations =>
        Associations.Count > 0;

    /// <summary>
    /// Returns all candidate template associations
    /// for the specified reference occurrence.
    /// </summary>
    public IReadOnlyList<ReferenceTemplateAssociation>
        GetAssociations(ReferenceOccurrence reference)
    {
        ArgumentNullException.ThrowIfNull(reference);

        return Associations
            .Where(a =>
                a.Reference.Start == reference.Start &&
                a.Reference.Length == reference.Length &&
                string.Equals(
                    a.Reference.RawText,
                    reference.RawText,
                    StringComparison.Ordinal))
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Returns a template association only when
    /// the source scans and association are unambiguous.
    /// </summary>
    public ReferenceTemplateAssociation?
        GetUnambiguousAssociation(
            ReferenceOccurrence reference)
    {
        ArgumentNullException.ThrowIfNull(reference);

        if (!IsComplete)
            return null;

        var associations = GetAssociations(reference);

        if (associations.Count != 1)
            return null;

        var association = associations[0];

        if (association.HasAmbiguousParameters)
            return null;

        // Do not choose between native and
        // template-based reference containers.
        if (ReferenceScan.GetContainingReferenceList(
                association.Reference) is not null)
        {
            return null;
        }

        return association;
    }
}