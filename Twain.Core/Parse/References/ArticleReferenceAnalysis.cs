using System.Diagnostics.CodeAnalysis;

namespace Twain.Core.Parse.References;

/// <summary>
/// Represents the non-destructive reference analysis
/// of an article.
/// </summary>
public sealed record ArticleReferenceAnalysis(
    ArticleReferenceScanResult ScanResult,
    IReadOnlyList<AnalyzedReference> References)
{
    /// <summary>
    /// Template-based reference container analysis,
    /// when explicitly requested.
    /// </summary>
    public ReferenceTemplateAssociationAnalysis?
        TemplateAssociationAnalysis
    {
        get;
        init;
    }

    /// <summary>
    /// Indicates whether native reference scanning completed.
    /// </summary>
    public bool IsComplete =>
        ScanResult.IsComplete;

    public bool IncludesTemplateAnalysis =>
        TemplateAssociationAnalysis is not null;

    /// <summary>
    /// Indicates whether both reference and template
    /// source scans completed.
    /// </summary>
    public bool IsUnifiedAnalysisComplete =>
        IsComplete &&
        TemplateAssociationAnalysis?.IsComplete == true;

    public bool HasUnresolvedGroups =>
        References.Any(
            reference => reference.HasUnresolvedGroup);

    public bool HasTemplateReferenceAssociations =>
        TemplateAssociationAnalysis?.HasAssociations == true;

    /// <summary>
    /// Attempts to obtain a conservative inventory of
    /// reference names already reserved in the article.
    /// </summary>
    public bool TryGetReservedReferenceNames(
        [NotNullWhen(true)]
        out IReadOnlySet<string>? names)
    {
        names = null;

        if (!IsComplete)
            return false;

        HashSet<string> reserved =
            new(StringComparer.OrdinalIgnoreCase);

        foreach (var occurrence in ScanResult.References)
        {
            foreach (var attribute in
                     occurrence.OpeningTag.Attributes)
            {
                if (!attribute.Name.Equals(
                        "name",
                        StringComparison.OrdinalIgnoreCase) &&
                    !attribute.Name.Equals(
                        "follow",
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(attribute.Value))
                    continue;

                reserved.Add(attribute.Value);
                reserved.Add(attribute.Value.Trim());
            }
        }

        names = reserved;

        return true;
    }
}