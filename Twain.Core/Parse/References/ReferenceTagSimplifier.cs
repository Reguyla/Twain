using Twain.Core.Parse.Shared;

namespace Twain.Core.Parse.References;

/// <summary>
/// Simplifies empty traditional named references using
/// structured reference parsing and validated source
/// modifications.
/// </summary>
/// <remarks>
/// Complex references, protected regions and ambiguous
/// reference structures are preserved.
/// </remarks>
public static class ReferenceTagSimplifier
{
    public static string Simplify(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        List<TextModification> modifications = new();

        int index = 0;

        while ((index = text.IndexOf('<', index)) >= 0)
        {
            // Preserve HTML comments.
            if (WikitextCommentScanner.IsCommentAt(text, index))
            {
                if (!WikitextCommentScanner.TrySkip(
                        text, index, out int commentEnd))
                {
                    return text;
                }

                index = commentEnd;
                continue;
            }

            // Preserve protected regions.
            var protectedStatus = ProtectedRegionScanner.Skip(
                text,
                index,
                out int protectedEnd);

            if (protectedStatus ==
                ProtectedRegionScanStatus.Incomplete)
            {
                return text;
            }

            if (protectedStatus ==
                ProtectedRegionScanStatus.Skipped)
            {
                index = protectedEnd;
                continue;
            }

            // Process references within complete native
            // reference-list containers.
            if (WikitextTagMatcher.IsTagAt(
                    text, index, "<references"))
            {
                var referenceList =
                    ReferenceListOccurrenceParser.Parse(
                        text, index);

                if (referenceList is null)
                    return text;

                foreach (var reference in referenceList.References)
                {
                    if (!reference.IsSelfClosing &&
                        string.IsNullOrWhiteSpace(reference.Content))
                    {
                        AddModification(
                            text,
                            reference.OpeningTag,
                            reference.End,
                            modifications);
                    }
                }

                index = referenceList.End;
                continue;
            }

            // Preserve ambiguous reference-list structures.
            if (WikitextTagMatcher.IsTagAt(
                    text, index, "</references"))
            {
                return text;
            }

            if (!WikitextTagMatcher.IsTagAt(
                    text, index, "<ref"))
            {
                index++;
                continue;
            }

            var openingTag =
                ReferenceOpeningTagParser.Parse(text, index);

            if (openingTag is null)
                return text;

            // Handle empty named references and redundant
            // closing tags, including supported legacy
            // malformed closing-tag formats.
            if (IsSimpleNamedReference(openingTag) &&
                TryReadEmptyClosingTag(
                    text,
                    openingTag.End,
                    out int closingEnd))
            {
                AddModification(
                    text,
                    openingTag,
                    closingEnd,
                    modifications);

                index = closingEnd;
                continue;
            }

            // Use the strict occurrence parser for all
            // remaining reference structures.
            var occurrence =
                ReferenceOccurrenceParser.Parse(text, index);

            if (occurrence is null)
                return text;

            index = occurrence.End;
        }

        return TextModificationApplicator.TryApply(
            text,
            modifications,
            out string result)
            ? result
            : text;
    }

    /// <summary>
    /// Determines whether a reference has exactly one
    /// non-empty name attribute.
    /// </summary>
    private static bool IsSimpleNamedReference(
        ReferenceOpeningTag openingTag)
    {
        if (openingTag.Attributes.Count != 1)
            return false;

        var attribute = openingTag.Attributes[0];

        return attribute.Name.Equals(
                   "name",
                   StringComparison.OrdinalIgnoreCase) &&
               !string.IsNullOrWhiteSpace(attribute.Value);
    }

    /// <summary>
    /// Recognizes a closing reference tag immediately
    /// following optional whitespace.
    /// </summary>
    /// <remarks>
    /// Whitespace within the closing tag is tolerated
    /// to preserve supported legacy repair behavior.
    /// This does not change the strict reference parser.
    /// </remarks>
    private static bool TryReadEmptyClosingTag(
        string text,
        int start,
        out int end)
    {
        end = start;

        int index = start;

        SkipWhitespace(text, ref index);

        if (index >= text.Length || text[index] != '<')
            return false;

        index++;

        SkipWhitespace(text, ref index);

        if (index >= text.Length || text[index] != '/')
            return false;

        index++;

        SkipWhitespace(text, ref index);

        if (!text.AsSpan(index).StartsWith(
                "ref",
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        index += 3;

        SkipWhitespace(text, ref index);

        if (index >= text.Length || text[index] != '>')
            return false;

        end = index + 1;

        return true;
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

    /// <summary>
    /// Creates a validated modification while preserving
    /// the original reference name, quoting and attribute
    /// formatting.
    /// </summary>
    private static void AddModification(
        string text,
        ReferenceOpeningTag openingTag,
        int end,
        List<TextModification> modifications)
    {
        if (!IsSimpleNamedReference(openingTag))
            return;

        var attribute = openingTag.Attributes[0];

        // Preserve the complete original attribute,
        // including its original quotation marks.
        int attributeEnd = attribute.Start + attribute.Length;

        string replacement = text.Substring(
            openingTag.Start,
            attributeEnd - openingTag.Start) + " />";

        string original = text.Substring(
            openingTag.Start,
            end - openingTag.Start);

        modifications.Add(
            new TextModification(
                openingTag.Start,
                original,
                replacement));
    }
}