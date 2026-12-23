using System.Diagnostics.CodeAnalysis;

namespace Twain.Core.Parse.References;

/// <summary>
/// Contains the reference analysis results for an article.
/// </summary>
public sealed record ArticleReferenceAnalysis(
    ArticleReferenceScanResult ScanResult,
    IReadOnlyList<AnalyzedReference> References)
{
    public bool IsComplete => ScanResult.IsComplete;

    /// <summary>
    /// Collects locally reserved reference names from
    /// all successfully scanned reference occurrences.
    /// </summary>
    /// <remarks>
    /// Names from ambiguous and unsupported attributes
    /// are included as a safety precaution.
    /// </remarks>
    public bool TryGetReservedReferenceNames(
        [NotNullWhen(true)] out IReadOnlySet<string>? names)
    {
        names = null;

        // Do not report a complete inventory when part
        // of the article could not be scanned.
        if (!IsComplete)
            return false;

        HashSet<string> reserved =
            new(StringComparer.OrdinalIgnoreCase);

        foreach (var occurrence in ScanResult.References)
        {
            foreach (var attribute in occurrence.OpeningTag.Attributes)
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

                // Conservatively reserve the trimmed form as well.
                reserved.Add(attribute.Value.Trim());
            }
        }

        names = reserved;
        return true;
    }
}