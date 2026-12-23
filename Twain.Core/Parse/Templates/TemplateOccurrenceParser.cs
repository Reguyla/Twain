using Twain.Core.Parse.References;
using Twain.Core.Parse.Shared;

namespace Twain.Core.Parse.Templates;

/// <summary>
/// Parses individual template invocations while preserving
/// their original text and absolute source positions.
/// </summary>
/// <remarks>
/// Supports nested templates, template arguments, wikilinks,
/// bracketed external links, HTML comments, recognized
/// protected regions and embedded reference occurrences.
/// Unsupported or ambiguous structures return null.
/// Parsing does not modify the original wikitext.
/// </remarks>
public static class TemplateOccurrenceParser
{
    private enum StructureKind
    {
        Template,
        Argument,
        Wikilink,
        ExternalLink
    }

    /// <summary>
    /// Parses a template invocation beginning at the
    /// specified position.
    /// </summary>
    public static TemplateOccurrence? Parse(
        string text,
        int startIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (startIndex < 0 ||
            startIndex >= text.Length)
        {
            return null;
        }

        if (!text.AsSpan(startIndex).StartsWith(
                "{{",
                StringComparison.Ordinal))
        {
            return null;
        }

        // A standalone template argument is not
        // a template invocation.
        if (text.AsSpan(startIndex).StartsWith(
                "{{{",
                StringComparison.Ordinal))
        {
            return null;
        }

        int nameStart = startIndex + 2;
        int index = nameStart;

        string? rawName = null;

        int? parameterStart = null;
        int? equalsIndex = null;

        List<TemplateParameter> parameters = new();

        Stack<StructureKind> structures = new();

        while (index < text.Length)
        {
            char current = text[index];

            // Preserve comments, protected regions and references
            // without interpreting their internal delimiters.
            if (current == '<')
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
                        return null;
                    }

                    index = commentEnd;
                    continue;
                }

                var protectedStatus =
                    ProtectedRegionScanner.Skip(
                        text,
                        index,
                        out int protectedEnd);

                if (protectedStatus ==
                    ProtectedRegionScanStatus.Incomplete)
                {
                    return null;
                }

                if (protectedStatus ==
                    ProtectedRegionScanStatus.Skipped)
                {
                    index = protectedEnd;
                    continue;
                }

                // Preserve complete embedded reference occurrences.
                if (WikitextTagMatcher.IsTagAt(
                    text,
                    index,
                    "<ref"))
                {
                    var reference =
                        ReferenceOccurrenceParser.Parse(
                            text,
                            index);

                    if (reference is null)
                        return null;

                    index = reference.End;
                    continue;
                }

                // Preserve complete reference-list containers.
                if (WikitextTagMatcher.IsTagAt(
                    text,
                    index,
                    "<references"))
                {
                    var referenceList =
                        ReferenceListOccurrenceParser.Parse(
                            text,
                            index);

                    if (referenceList is null)
                        return null;

                    index = referenceList.End;
                    continue;
                }

                // Other tag-based markup remains unsupported.
                return null;
            }

            // Recognize nested template and argument openings.
            if (current == '{')
            {
                int braceCount = CountCharacters(index, '{');

                if (braceCount == 3)
                {
                    structures.Push(StructureKind.Argument);
                    index += 3;
                    continue;
                }

                if (braceCount == 2)
                {
                    structures.Push(StructureKind.Template);
                    index += 2;
                    continue;
                }

                return null;
            }

            // Recognize wikilink and bracketed link openings.
            if (current == '[')
            {
                int bracketCount =
                    CountCharacters(index, '[');

                if (bracketCount == 2)
                {
                    structures.Push(StructureKind.Wikilink);
                    index += 2;
                    continue;
                }

                if (bracketCount == 1)
                {
                    // Single-bracket structures are only
                    // supported when they begin with a
                    // recognized external-link prefix.
                    if (!IsExternalLinkStart(index + 1))
                    {
                        return null;
                    }

                    // External-link delimiters do not
                    // provide the same protection as
                    // wikilinks for template parameters.
                    // Their contents are handled below.
                    structures.Push(StructureKind.ExternalLink);
                    index++;
                    continue;
                }

                return null;
            }

            // Recognize closing link delimiters.
            if (current == ']')
            {
                if (structures.Count == 0)
                    return null;

                StructureKind kind = structures.Peek();

                int requiredBrackets = kind switch
                {
                    StructureKind.Wikilink => 2,
                    StructureKind.ExternalLink => 1,
                    _ => 0
                };

                if (requiredBrackets == 0)
                    return null;

                int bracketCount =
                    CountCharacters(index, ']');

                if (bracketCount < requiredBrackets)
                    return null;

                structures.Pop();

                index += requiredBrackets;
                continue;
            }

            // Recognize closing template and argument braces.
            if (current == '}')
            {
                int braceCount =
                    CountCharacters(index, '}');

                if (structures.Count > 0)
                {
                    int requiredBraces =
                        structures.Peek() switch
                        {
                            StructureKind.Template => 2,
                            StructureKind.Argument => 3,
                            _ => 0
                        };

                    if (requiredBraces == 0 ||
                        braceCount < requiredBraces)
                    {
                        return null;
                    }

                    structures.Pop();

                    index += requiredBraces;
                    continue;
                }

                // With no nested structures remaining,
                // a closing brace pair completes the template.
                if (braceCount < 2)
                    return null;

                if (rawName is null)
                {
                    rawName = text.Substring(
                        nameStart,
                        index - nameStart);
                }

                if (parameterStart.HasValue)
                {
                    AddParameter(index);
                }

                int end = index + 2;

                return new TemplateOccurrence(
                    rawName,
                    text.Substring(
                        startIndex,
                        end - startIndex),
                    startIndex,
                    nameStart,
                    parameters.AsReadOnly());
            }

            // External links do not reliably shield pipes
            // or equals signs from MediaWiki's template
            // parameter interpretation.
            //
            // Reject ambiguous delimiters rather than
            // incorrectly classifying the outer parameters.
            if (structures.Count > 0 &&
                structures.Peek() == StructureKind.ExternalLink &&
                current is '|' or '=')
            {
                return null;
            }

            // Delimiters inside other nested structures
            // do not belong to the outer template.
            if (structures.Count > 0)
            {
                index++;
                continue;
            }

            if (current == '|')
            {
                if (rawName is null)
                {
                    rawName = text.Substring(
                        nameStart,
                        index - nameStart);
                }
                else if (parameterStart.HasValue)
                {
                    AddParameter(index);
                }

                parameterStart = index;
                equalsIndex = null;
            }
            else if (current == '=' &&
                     parameterStart.HasValue &&
                     !equalsIndex.HasValue)
            {
                equalsIndex = index;
            }

            index++;
        }

        // An outer or nested structure was incomplete.
        return null;

        int CountCharacters(int start, char character)
        {
            int end = start;

            while (end < text.Length &&
                   text[end] == character)
            {
                end++;
            }

            return end - start;
        }

        bool IsExternalLinkStart(int start)
        {
            var remaining = text.AsSpan(start);

            return remaining.StartsWith(
                       "https://",
                       StringComparison.OrdinalIgnoreCase) ||
                   remaining.StartsWith(
                       "http://",
                       StringComparison.OrdinalIgnoreCase) ||
                   remaining.StartsWith(
                       "ftp://",
                       StringComparison.OrdinalIgnoreCase) ||
                   remaining.StartsWith(
                       "mailto:",
                       StringComparison.OrdinalIgnoreCase) ||
                   remaining.StartsWith(
                       "//",
                       StringComparison.Ordinal);
        }

        void AddParameter(int end)
        {
            int start = parameterStart!.Value;
            int contentStart = start + 1;

            string? rawParameterName = null;
            int? parameterNameStart = null;

            int valueStart = contentStart;

            if (equalsIndex.HasValue)
            {
                parameterNameStart = contentStart;

                rawParameterName = text.Substring(
                    contentStart,
                    equalsIndex.Value - contentStart);

                valueStart = equalsIndex.Value + 1;
            }

            parameters.Add(
                new TemplateParameter(
                    rawParameterName,
                    text.Substring(
                        valueStart,
                        end - valueStart),
                    text.Substring(
                        start,
                        end - start),
                    start,
                    parameterNameStart,
                    valueStart,
                    parameters.Count + 1));
        }
    }
}