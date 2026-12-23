namespace Twain.Core.Parse.Templates;

/// <summary>
/// Parses individual template invocations while preserving
/// their original text and absolute source positions.
/// </summary>
/// <remarks>
/// Unsupported or ambiguous structures return null.
/// Parsing does not modify the original wikitext.
/// </remarks>
public static class TemplateOccurrenceParser
{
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

        int nameStart = startIndex + 2;
        int index = nameStart;

        string? rawName = null;

        int? parameterStart = null;
        int? equalsIndex = null;

        List<TemplateParameter> parameters = new();

        while (index < text.Length)
        {
            char current = text[index];

            // A closing brace pair completes the template.
            if (current == '}' &&
                index + 1 < text.Length &&
                text[index + 1] == '}')
            {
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

            // Nested templates, template arguments, links
            // and tag-based markup will be supported in
            // subsequent parser improvements.
            //
            // Reject these structures rather than risk
            // incorrectly interpreting their delimiters.
            if (current is '{' or '}' or '[' or ']' or '<')
            {
                return null;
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

        // The template has no closing brace pair.
        return null;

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