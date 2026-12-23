namespace Twain.Core.Parse.References;

/// <summary>
/// Determines whether reference tags can safely be processed
/// by legacy reference consolidation functions.
/// </summary>
internal static class ReferenceTagSafety
{
    public static bool ContainsOnlySimpleReferences(string text)
    {
        int searchIndex = 0;

        while ((searchIndex = text.IndexOf('<', searchIndex)) >= 0)
        {
            int index = ++searchIndex;

            SkipWhitespace(text, ref index);

            if (!text.AsSpan(index).StartsWith(
                "ref",
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            index += 3;

            // Ignore other tags, including <references>.
            if (index < text.Length &&
                !char.IsWhiteSpace(text[index]) &&
                text[index] is not ('>' or '/'))
            {
                continue;
            }

            SkipWhitespace(text, ref index);

            // An attribute-free reference.
            if (IsTagEnd(text, index))
                continue;

            // Legacy consolidation supports only the name attribute.
            if (!text.AsSpan(index).StartsWith(
                "name",
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            index += 4;

            SkipWhitespace(text, ref index);

            if (index >= text.Length || text[index] != '=')
                return false;

            index++;

            SkipWhitespace(text, ref index);

            if (!TryReadAttributeValue(text, ref index))
                return false;

            SkipWhitespace(text, ref index);

            // Anything remaining other than the tag ending
            // indicates additional or unsupported attributes.
            if (!IsTagEnd(text, index))
                return false;

            searchIndex = index;
        }

        return true;
    }

    private static bool TryReadAttributeValue(
        string text,
        ref int index)
    {
        if (index >= text.Length)
            return false;

        char quote = text[index];

        if (quote is '"' or '\'')
        {
            index++;

            while (index < text.Length && text[index] != quote)
            {
                // The legacy processor cannot reliably handle
                // these characters inside reference names.
                if (text[index] is '<' or '>' or '=')
                    return false;

                index++;
            }

            if (index >= text.Length)
                return false;

            index++;
            return true;
        }

        int start = index;

        while (index < text.Length &&
               !char.IsWhiteSpace(text[index]) &&
               text[index] is not ('<' or '>' or '/' or
                                   '"' or '\'' or '='))
        {
            index++;
        }

        return index > start;
    }

    private static bool IsTagEnd(string text, int index)
    {
        if (index >= text.Length)
            return false;

        if (text[index] == '>')
            return true;

        if (text[index] != '/')
            return false;

        index++;

        SkipWhitespace(text, ref index);

        return index < text.Length && text[index] == '>';
    }

    private static void SkipWhitespace(
        string text,
        ref int index)
    {
        while (index < text.Length &&
               char.IsWhiteSpace(text[index]))
        {
            index++;
        }
    }
}