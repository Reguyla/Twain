namespace Twain.Core.Parse.Templates;

/// <summary>
/// Describes a discovered template occurrence and its
/// relationship to other templates in the source text.
/// </summary>
public sealed record TemplateDiscovery(
    TemplateOccurrence Occurrence,
    int Depth,
    int? ParentTemplateStart)
{
    /// <summary>
    /// Indicates whether this occurrence is contained
    /// within another template.
    /// </summary>
    public bool IsNested => ParentTemplateStart.HasValue;

    /// <summary>
    /// Indicates whether this occurrence has no
    /// containing template.
    /// </summary>
    public bool IsTopLevel => !IsNested;

    public int Start => Occurrence.Start;

    public int End => Occurrence.End;
}