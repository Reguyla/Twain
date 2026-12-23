namespace Twain.Core.Parse.Templates;

/// <summary>
/// Defines wiki-specific rules used when normalizing
/// template names.
/// </summary>
public sealed record TemplateNameResolutionOptions
{
    /// <summary>
    /// Recognized template namespace names and aliases.
    /// </summary>
    public IReadOnlyList<string> TemplateNamespaceAliases
    {
        get;
        init;
    } = Array.AsReadOnly(new[] { "Template" });

    /// <summary>
    /// Indicates whether the wiki uses first-letter
    /// capitalization for template titles.
    /// </summary>
    public bool CapitalizeFirstLetter { get; init; } = true;
}