using Twain.Core.Parse.Templates;

namespace Twain.Core.Parse.References;

/// <summary>
/// Provides configurable recognition rules for
/// template-based reference lists.
/// </summary>
public sealed record ReferenceListTemplateOptions
{
    /// <summary>
    /// Wiki-specific template name normalization rules.
    /// </summary>
    public TemplateNameResolutionOptions NameResolutionOptions
    {
        get;
        init;
    } = new();

    /// <summary>
    /// Reference-list templates recognized by the analyzer.
    /// </summary>
    public IReadOnlyList<ReferenceListTemplateDefinition>
        Definitions
    {
        get;
        init;
    } = Array.AsReadOnly(
        new[]
        {
            new ReferenceListTemplateDefinition("Reflist")
        });
}