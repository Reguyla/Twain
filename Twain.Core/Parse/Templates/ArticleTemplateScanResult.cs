namespace Twain.Core.Parse.Templates;

/// <summary>
/// Represents the result of scanning article wikitext
/// for template occurrences.
/// </summary>
/// <remarks>
/// An incomplete result retains successfully
/// discovered occurrences.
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

    /// <summary>
    /// Contains discovered occurrences and their
    /// template nesting relationships.
    /// </summary>
    public IReadOnlyList<TemplateDiscovery> Discoveries
    {
        get;
        init;
    } = Array.Empty<TemplateDiscovery>();

    /// <summary>
    /// Indicates whether nested template discovery
    /// was requested.
    /// </summary>
    public bool IncludesNestedTemplates { get; init; }

    /// <summary>
    /// Returns the immediate discovered children of
    /// the specified template occurrence.
    /// </summary>
    public IReadOnlyList<TemplateDiscovery> GetChildren(
        TemplateOccurrence parent)
    {
        ArgumentNullException.ThrowIfNull(parent);

        return Discoveries
            .Where(d => d.ParentTemplateStart == parent.Start)
            .ToList()
            .AsReadOnly();
    }
}