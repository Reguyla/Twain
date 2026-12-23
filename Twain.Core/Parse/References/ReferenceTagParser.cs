namespace Twain.Core.Parse.References;

/// <summary>
/// Provides shared opening-tag parsing for references
/// and reference-list containers.
/// </summary>
internal static class ReferenceTagParser
{
    internal static ReferenceOpeningTag? Parse(
        string text,
        int startIndex,
        string tagName)
    {
        if (startIndex < 0 || startIndex >= text.Length)
            return null;

        string prefix = "<" + tagName;

        if (!text.AsSpan(startIndex).StartsWith(
            prefix,
            StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        int index = startIndex + prefix.Length;

        List<ReferenceAttribute> attributes = new();

        while (index < text.Length)
        {
            int beforeWhitespace = index;

            SkipWhitespace(text, ref index);

            if (index >= text.Length)
                return null;

            if (text[index] == '>')
                return CreateTag(false, index + 1);

            if (IsSelfClosingEnd(text, index))
                return CreateTag(true, index + 2);

            // Attributes must be separated by whitespace.
            if (index == beforeWhitespace)
                return null;

            int attributeStart = index;

            while (index < text.Length &&
                   IsAttributeNameCharacter(text[index]))
            {
                index++;
            }

            if (index == attributeStart)
                return null;

            string name = text.Substring(
                attributeStart,
                index - attributeStart);

            SkipWhitespace(text, ref index);

            if (index >= text.Length || text[index] != '=')
                return null;

            index++;

            SkipWhitespace(text, ref index);

            if (index >= text.Length)
                return null;

            char? quote = null;
            int valueStart;
            string value;

            if (text[index] is '"' or '\'')
            {
                quote = text[index];
                index++;

                valueStart = index;

                while (index < text.Length &&
                       text[index] != quote.Value)
                {
                    index++;
                }

                if (index >= text.Length)
                    return null;

                value = text.Substring(
                    valueStart,
                    index - valueStart);

                index++;
            }
            else
            {
                valueStart = index;

                while (index < text.Length &&
                       !char.IsWhiteSpace(text[index]) &&
                       text[index] != '>' &&
                       !IsSelfClosingEnd(text, index))
                {
                    if (text[index] is '<' or '=' or '"' or '\'' or '`')
                        return null;

                    index++;
                }

                if (index == valueStart)
                    return null;

                value = text.Substring(
                    valueStart,
                    index - valueStart);
            }

            attributes.Add(new ReferenceAttribute(
                name,
                value,
                quote,
                attributeStart,
                index - attributeStart,
                valueStart));
        }

        return null;

        ReferenceOpeningTag CreateTag(
            bool isSelfClosing,
            int end)
        {
            int length = end - startIndex;

            return new ReferenceOpeningTag(
                startIndex,
                length,
                text.Substring(startIndex, length),
                isSelfClosing,
                attributes.AsReadOnly());
        }
    }

    private static bool IsAttributeNameCharacter(char character)
    {
        return char.IsLetterOrDigit(character) ||
               character is '-' or '_' or ':' or '.';
    }

    private static bool IsSelfClosingEnd(
        string text,
        int index)
    {
        return index + 1 < text.Length &&
               text[index] == '/' &&
               text[index + 1] == '>';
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