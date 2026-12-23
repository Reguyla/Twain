using Twain.Core.Parse.Templates;

namespace Twain.Core.Parse.References;

/// <summary>
/// Discovers and analyzes recognized template-based
/// reference lists without modifying article text.
/// </summary>
/// <remarks>
/// Template recognition is configurable and uses local
/// template name normalization. Redirects and template
/// expansion are not performed.
/// </remarks>
public static class ReferenceListTemplateAnalyzer
{
    /// <summary>
    /// Discovers and analyzes reference-list templates
    /// in the supplied article text.
    /// </summary>
    public static ReferenceListTemplateAnalysis Analyze(
        string text,
        ReferenceListTemplateOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        var scan = ArticleTemplateScanner.Scan(
            text,
            includeNestedTemplates: true);

        return Analyze(scan, options);
    }

    /// <summary>
    /// Analyzes an existing article template scan.
    /// </summary>
    public static ReferenceListTemplateAnalysis Analyze(
        ArticleTemplateScanResult scan,
        ReferenceListTemplateOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(scan);

        options ??= new ReferenceListTemplateOptions();

        var definitions = BuildDefinitionLookup(options);

        List<AnalyzedReferenceListTemplate> referenceLists =
            new();

        foreach (var discovery in scan.Discoveries)
        {
            var resolution =
                TemplateNameResolver.Resolve(
                    discovery.Occurrence,
                    options.NameResolutionOptions);

            if (!resolution.IsResolved ||
                resolution.NormalizedName is null)
            {
                continue;
            }

            if (!definitions.TryGetValue(
                resolution.NormalizedName,
                out var definition))
            {
                continue;
            }

            var referencesParameters =
                GetParameters(
                    discovery.Occurrence,
                    definition.ReferencesParameterName);

            var groupParameters =
                GetParameters(
                    discovery.Occurrence,
                    definition.GroupParameterName);

            referenceLists.Add(
                new AnalyzedReferenceListTemplate(
                    discovery,
                    resolution,
                    definition,
                    referencesParameters,
                    groupParameters));
        }

        return new ReferenceListTemplateAnalysis(
            scan,
            referenceLists.AsReadOnly());
    }

    private static IReadOnlyList<TemplateParameter>
        GetParameters(
            TemplateOccurrence occurrence,
            string? parameterName)
    {
        if (parameterName is null)
            return Array.Empty<TemplateParameter>();

        return occurrence.GetNamedParameters(parameterName);
    }

    private static Dictionary<
        string,
        ReferenceListTemplateDefinition>
        BuildDefinitionLookup(
            ReferenceListTemplateOptions options)
    {
        Dictionary<string, ReferenceListTemplateDefinition>
            definitions = new(StringComparer.Ordinal);

        foreach (var definition in options.Definitions)
        {
            AddName(
                definition.TemplateName,
                definition);

            foreach (string alias in definition.Aliases)
            {
                AddName(alias, definition);
            }
        }

        return definitions;

        void AddName(
            string name,
            ReferenceListTemplateDefinition definition)
        {
            var resolution =
                TemplateNameResolver.Resolve(
                    name,
                    options.NameResolutionOptions);

            if (!resolution.IsResolved ||
                resolution.NormalizedName is null)
            {
                throw new ArgumentException(
                    $"Invalid reference-list template name: {name}",
                    nameof(options));
            }

            string normalizedName =
                resolution.NormalizedName;

            if (definitions.TryGetValue(
                normalizedName,
                out var existing))
            {
                if (!ReferenceEquals(existing, definition))
                {
                    throw new ArgumentException(
                        $"Conflicting reference-list template " +
                        $"definitions for: {normalizedName}",
                        nameof(options));
                }

                return;
            }

            definitions.Add(
                normalizedName,
                definition);
        }
    }
}