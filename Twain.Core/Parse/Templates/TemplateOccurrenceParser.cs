using Twain.Core.Parse.Shared;

namespace Twain.Core.Parse.Templates;

/// <summary>
/// Parses individual template invocations while preserving
/// their original text and absolute source positions.
/// </summary>
/// <remarks>
/// Supports nested templates, template arguments, HTML
/// comments and recognized protected regions.
/// Unsupported or ambiguous structures return null.
/// Parsing does not modify the original wikitext.
/// </remarks>
public static class TemplateOccurrenceParser
{
    private enum StructureKind
    {
        Template,
        Argument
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

            // Comments and protected regions may contain
            // literal braces, pipes and equals signs.
            // Preserve their content without interpreting
            // those characters as template delimiters.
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

                // Other tag-based markup will be supported
                // in subsequent parser improvements.
                return null;
            }

            // Recognize nested template and argument openings.
            if (current == '{')
            {
                int braceCount = CountBraces(index, '{');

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

                // Longer opening brace sequences require
                // additional MediaWiki-specific interpretation.
                return null;
            }

            if (current == '}')
            {
                int braceCount = CountBraces(index, '}');

                if (structures.Count > 0)
                {
                    int requiredBraces =
                        structures.Peek() == StructureKind.Argument
                            ? 3
                            : 2;

                    if (braceCount < requiredBraces)
                    {
                        return null;
                    }

                    structures.Pop();

                    index += requiredBraces;
                    continue;
                }

                // With no nested structures remaining,
                // a closing brace pair completes the outer template.
                if (braceCount < 2)
                {
                    return null;
                }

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

            // Links require separate structural handling.
            if (current is '[' or ']')
            {
                return null;
            }

            // Pipes and equals signs inside nested structures
            // do not delimit parameters of the outer template.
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

        // The outer template or a nested structure
        // has no matching closing braces.
        return null;

        int CountBraces(int start, char brace)
        {
            int end = start;

            while (end < text.Length &&
                   text[end] == brace)
            {
                end++;
            }

            return end - start;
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