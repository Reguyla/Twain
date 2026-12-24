namespace Twain.Core.Parse.References;

/// <summary>
/// Resolves candidate reference groups inherited from
/// recognized template-based reference-list containers.
/// </summary>
/// <remarks>
/// Resolution is non-destructive and conservative.
/// Dynamic values, ambiguous associations and incomplete
/// scans are not treated as resolved groups.
/// </remarks>
public static class ReferenceTemplateGroupResolver
{
    public static ReferenceTemplateGroupResolution Resolve(
        ReferenceOccurrence reference,
        ReferenceTemplateAssociationAnalysis analysis)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(analysis);

        var explicitGroupAttributes =
            reference.OpeningTag.Attributes
                .Where(attribute =>
                    string.Equals(
                        attribute.Name,
                        "group",
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

        string? explicitGroup =
            explicitGroupAttributes.Count == 1
                ? explicitGroupAttributes[0].Value
                : null;

        ReferenceTemplateAssociation? association = null;

        string? rawInheritedGroup = null;
        string? inheritedGroup = null;

        // An incomplete scan cannot establish whether
        // a template container exists.
        if (!analysis.IsComplete)
        {
            return CreateResult(
                ReferenceTemplateGroupStatus.Unresolved);
        }

        var associations =
            analysis.GetAssociations(reference);

        if (associations.Count == 0)
        {
            return CreateResult(
                ReferenceTemplateGroupStatus.NotApplicable);
        }

        if (associations.Count != 1)
        {
            return CreateResult(
                ReferenceTemplateGroupStatus.Ambiguous);
        }

        association = associations[0];

        rawInheritedGroup =
            association.ReferenceList.RawGroup;

        if (association.HasAmbiguousParameters ||
            explicitGroupAttributes.Count > 1)
        {
            return CreateResult(
                ReferenceTemplateGroupStatus.Ambiguous);
        }

        // Do not choose between native and
        // template-based reference containers.
        if (analysis.ReferenceScan.GetContainingReferenceList(
                association.Reference) is not null)
        {
            return CreateResult(
                ReferenceTemplateGroupStatus.Ambiguous);
        }

        // A nested reference-list template may be
        // conditionally expanded by another template.
        if (association.ReferenceList.IsNested)
        {
            return CreateResult(
                ReferenceTemplateGroupStatus.Unresolved);
        }

        // A template without a configured group parameter
        // does not provide sufficient information about
        // its group behavior.
        if (association.ReferenceList.Definition
                .GroupParameterName is null)
        {
            return CreateResult(
                ReferenceTemplateGroupStatus.Unresolved);
        }

        if (rawInheritedGroup is not null)
        {
            if (!IsSupportedGroupValue(rawInheritedGroup))
            {
                return CreateResult(
                    ReferenceTemplateGroupStatus.Unresolved);
            }

            inheritedGroup = rawInheritedGroup.Trim();
        }

        if (explicitGroup is not null &&
            !IsSupportedGroupValue(explicitGroup))
        {
            return CreateResult(
                ReferenceTemplateGroupStatus.Unresolved);
        }

        // A non-default explicit group must agree with
        // the candidate group of its containing list.
        if (explicitGroup is not null)
        {
            string containerGroup =
                inheritedGroup ?? string.Empty;

            if (!string.Equals(
                explicitGroup,
                containerGroup,
                StringComparison.Ordinal))
            {
                return CreateResult(
                    ReferenceTemplateGroupStatus.Ambiguous);
            }
        }

        return CreateResult(
            ReferenceTemplateGroupStatus.Resolved);

        ReferenceTemplateGroupResolution CreateResult(
            ReferenceTemplateGroupStatus status)
        {
            return new ReferenceTemplateGroupResolution(
                reference,
                association,
                explicitGroup,
                rawInheritedGroup,
                inheritedGroup,
                status);
        }
    }

    /// <summary>
    /// Determines whether a group value can be evaluated
    /// locally without interpreting additional wikitext.
    /// </summary>
    private static bool IsSupportedGroupValue(string value)
    {
        return !value.Any(character =>
            char.IsControl(character) ||
            character is '{' or '}' or
                '[' or ']' or
                '<' or '>' or
                '|' or '&');
    }
}