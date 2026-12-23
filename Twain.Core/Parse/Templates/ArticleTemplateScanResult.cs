namespace Twain.Core.Parse.Templates;

/// <summary>
/// Represents the result of scanning article wikitext
/// for template occurrences.
/// </summary>
/// <remarks>
/// An incomplete result retains all successfully
/// discovered occurrences preceding the stopping position.
/// </remarks>
public sealed record ArticleTemplateScanResult(
    IReadOnlyList<TemplateOccurrence> Templates,
    int? StoppedAt)
{
    /// <summary>
    /// Indicates whether the scanner completed its traversal
    /// without encountering an unsupported or ambiguous structure.
    /// </summary>
    public bool IsComplete => !StoppedAt.HasValue;

    /// <summary>
    /// Indicates whether any template occurrences were discovered.
    /// </summary>
    public bool HasTemplates => Templates.Count > 0;
}