using System.Text;
using Twain.Core.Parse.Shared;

namespace Twain.Core.Parse.Templates;

/// <summary>
/// Performs non-destructive, wiki-configurable
/// normalization of template names.
/// </summary>
/// <remarks>
/// This resolver does not query the wiki, resolve redirects,
/// expand templates or verify template existence.
/// </remarks>
public static class TemplateNameResolver
{
    /// <summary>
    /// Resolves the name of a parsed template occurrence.
    /// </summary>
    public static TemplateNameResolution Resolve(
        TemplateOccurrence occurrence,
        TemplateNameResolutionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(occurrence);

        return Resolve(
            occurrence.RawName,
            options);
    }

    /// <summary>
    /// Resolves a raw template name using the supplied
    /// wiki-specific normalization options.
    /// </summary>
    public static TemplateNameResolution Resolve(
        string rawName,
        TemplateNameResolutionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(rawName);

        options ??= new TemplateNameResolutionOptions();

        if (!TryRemoveComments(
            rawName,
            out string uncommentedName))
        {
            return Unresolved(
                TemplateNameResolutionStatus.Unsupported);
        }

        string normalizedName =
            NormalizeWhitespace(uncommentedName);

        if (normalizedName.Length == 0)
        {
            return Unresolved(
                TemplateNameResolutionStatus.Empty);
        }

        // Dynamic names require template expansion.
        // Do not attempt to infer their identity locally.
        if (normalizedName.Contains('{') ||
            normalizedName.Contains('}'))
        {
            return Unresolved(
                TemplateNameResolutionStatus.Dynamic);
        }

        // Explicit main-namespace transclusion and
        // parser functions are not ordinary template names.
        if (normalizedName.StartsWith(':') ||
            normalizedName.StartsWith('#'))
        {
            return Unresolved(
                TemplateNameResolutionStatus.Unsupported);
        }

        bool hadExplicitTemplateNamespace = false;

        int colonIndex = normalizedName.IndexOf(':');

        if (colonIndex >= 0)
        {
            string prefix = NormalizeWhitespace(
                normalizedName[..colonIndex]);

            bool recognizedNamespace =
                options.TemplateNamespaceAliases.Any(
                    alias => string.Equals(
                        NormalizeWhitespace(alias),
                        prefix,
                        StringComparison.OrdinalIgnoreCase));

            // Unknown prefixes may represent another
            // namespace, interwiki transclusion, magic
            // words or other wiki-specific syntax.
            if (!recognizedNamespace)
            {
                return Unresolved(
                    TemplateNameResolutionStatus.Unsupported);
            }

            hadExplicitTemplateNamespace = true;

            normalizedName = NormalizeWhitespace(
                normalizedName[(colonIndex + 1)..]);
        }

        if (normalizedName.Length == 0)
        {
            return Unresolved(
                TemplateNameResolutionStatus.Empty);
        }

        // Reject characters and structures whose title
        // interpretation is outside this resolver's scope.
        if (normalizedName.Any(
            c => char.IsControl(c) ||
                 c is '[' or ']' or '<' or '>' or
                     '|' or '#' or ':'))
        {
            return Unresolved(
                TemplateNameResolutionStatus.Unsupported);
        }

        if (options.CapitalizeFirstLetter)
        {
            Rune firstRune =
                Rune.GetRuneAt(normalizedName, 0);

            Rune upperRune =
                Rune.ToUpperInvariant(firstRune);

            normalizedName =
                upperRune.ToString() +
                normalizedName[firstRune.Utf16SequenceLength..];
        }

        return new TemplateNameResolution(
            rawName,
            normalizedName,
            TemplateNameResolutionStatus.Resolved)
        {
            HadExplicitTemplateNamespace =
                hadExplicitTemplateNamespace
        };

        TemplateNameResolution Unresolved(
            TemplateNameResolutionStatus status)
        {
            return new TemplateNameResolution(
                rawName,
                null,
                status);
        }
    }

    private static string NormalizeWhitespace(string text)
    {
        StringBuilder result = new(text.Length);

        bool pendingSpace = false;

        foreach (char current in text)
        {
            if (current == '_' || current == ' ')
            {
                if (result.Length > 0)
                    pendingSpace = true;

                continue;
            }

            if (pendingSpace)
            {
                result.Append(' ');
                pendingSpace = false;
            }

            result.Append(current);
        }

        return result.ToString().Trim();
    }

    private static bool TryRemoveComments(
        string text,
        out string result)
    {
        StringBuilder builder = new(text.Length);

        int index = 0;

        while (index < text.Length)
        {
            if (WikitextCommentScanner.IsCommentAt(
                text,
                index))
            {
                if (!WikitextCommentScanner.TrySkip(
                    text,
                    index,
                    out int commentEnd))
                {
                    result = string.Empty;
                    return false;
                }

                index = commentEnd;
                continue;
            }

            builder.Append(text[index]);

            index++;
        }

        result = builder.ToString();

        return true;
    }
}