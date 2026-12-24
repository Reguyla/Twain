namespace Twain.Core.Parse.References;

/// <summary>
/// Associates existing reference occurrences with
/// recognized template-based reference-list parameters.
/// </summary>
/// <remarks>
/// Associations are based on absolute source positions.
/// Reference occurrences are not reparsed or modified.
/// </remarks>
public static class ReferenceTemplateAssociationAnalyzer
{
    /// <summary>
    /// Analyzes reference and template associations
    /// in the supplied article text.
    /// </summary>
    public static ReferenceTemplateAssociationAnalysis Analyze(
        string text,
        ReferenceListTemplateOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        var referenceScan =
            ArticleReferenceScanner.Scan(text);

        var templateAnalysis =
            ReferenceListTemplateAnalyzer.Analyze(
                text,
                options);

        return Analyze(
            referenceScan,
            templateAnalysis);
    }

    /// <summary>
    /// Associates references using existing scan results.
    /// </summary>
    /// <remarks>
    /// Both supplied results must originate from the
    /// same unchanged article text.
    /// </remarks>
    public static ReferenceTemplateAssociationAnalysis Analyze(
        ArticleReferenceScanResult referenceScan,
        ReferenceListTemplateAnalysis templateAnalysis)
    {
        ArgumentNullException.ThrowIfNull(referenceScan);
        ArgumentNullException.ThrowIfNull(templateAnalysis);

        List<ReferenceTemplateAssociation> associations =
            new();

        foreach (var reference in referenceScan.References)
        {
            foreach (var referenceList in
                     templateAnalysis.ReferenceLists)
            {
                // Reject templates that do not contain
                // the complete reference occurrence.
                if (reference.Start < referenceList.Start ||
                    reference.End > referenceList.End)
                {
                    continue;
                }

                // Preserve all matching parameters,
                // including duplicate refs parameters.
                foreach (var parameter in
                         referenceList.ReferencesParameters)
                {
                    if (reference.Start <
                        parameter.ValueStart)
                    {
                        continue;
                    }

                    if (reference.End >
                        parameter.ValueEnd)
                    {
                        continue;
                    }

                    associations.Add(
                        new ReferenceTemplateAssociation(
                            reference,
                            referenceList,
                            parameter));
                }
            }
        }

        return new ReferenceTemplateAssociationAnalysis(
            referenceScan,
            templateAnalysis,
            associations.AsReadOnly());
    }
}