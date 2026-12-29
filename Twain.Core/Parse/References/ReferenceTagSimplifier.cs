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

    /// <summary>
    /// Removes empty unnamed references using structured
    /// reference parsing and validated source modifications.
    /// </summary>
    /// <remarks>
    /// Named references, references with additional attributes,
    /// and protected content are preserved.
    /// </remarks>
    public static string RemoveEmptyUnnamedReferences(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var scan = ArticleReferenceScanner.Scan(text);

        // Allow narrowly scoped recovery of malformed,
        // completely empty nested unnamed references.
        if (!scan.IsComplete)
            return RemoveEmptyNestedReferences(text);

        List<TextModification> modifications = new();

        foreach (var reference in scan.References)
        {
            // Preserve self-closing references.
            if (reference.IsSelfClosing)
                continue;

            // Preserve named references and references with
            // any other attributes.
            if (reference.OpeningTag.Attributes.Count != 0)
                continue;

            // Preserve references containing actual content.
            if (!string.IsNullOrWhiteSpace(reference.Content))
                continue;

            // Preserve reference-list contents until dedicated
            // reference-list cleanup is implemented.
            if (scan.GetContainingReferenceList(reference) is not null)
                continue;

            modifications.Add(
                new TextModification(
                    reference.Start,
                    reference.RawText,
                    string.Empty));
        }

        return TextModificationApplicator.TryApply(
            text,
            modifications,
            out string result)
            ? result
            : text;
    }

    /// <summary>
    /// Recovers malformed nested unnamed references when
    /// their entire content consists of whitespace and
    /// additional empty unnamed references.
    /// </summary>
    private static string RemoveEmptyNestedReferences(string text)
    {
        if (!ProtectedSourceRangeScanner.TryScan(
                text, out var protectedRanges))
        {
            return text;
        }

        List<TextModification> modifications = new();

        int index = 0;

        while ((index = text.IndexOf(
                    "<ref>",
                    index,
                    StringComparison.Ordinal)) >= 0)
        {
            int start = index;

            // Do not inspect references inside protected regions.
            if (protectedRanges.Any(range => range.Contains(start)))
            {
                index += "<ref>".Length;
                continue;
            }

            int position = start;
            int depth = 0;
            int maximumDepth = 0;
            bool complete = false;

            while (position < text.Length)
            {
                SkipWhitespace(text, ref position);

                if (text.AsSpan(position).StartsWith(
                        "<ref>", StringComparison.Ordinal))
                {
                    depth++;
                    maximumDepth = Math.Max(maximumDepth, depth);

                    position += "<ref>".Length;
                    continue;
                }

                if (depth > 0 &&
                    text.AsSpan(position).StartsWith(
                        "</ref>", StringComparison.Ordinal))
                {
                    depth--;
                    position += "</ref>".Length;

                    if (depth == 0)
                    {
                        complete = true;
                        break;
                    }

                    continue;
                }

                // Any other content makes recovery unsafe.
                break;
            }

            if (complete &&
                maximumDepth > 1 &&
                !protectedRanges.Any(range =>
                    range.Overlaps(start, position - start)))
            {
                modifications.Add(
                    new TextModification(
                        start,
                        text.Substring(start, position - start),
                        string.Empty));

                index = position;
            }
            else
            {
                // Do not attempt recovery inside a rejected
                // reference structure.
                index = Math.Max(
                    start + "<ref>".Length,
                    position);
            }
        }

        if (modifications.Count == 0)
            return text;

        if (!TextModificationApplicator.TryApply(
                text, modifications, out string result))
        {
            return text;
        }

        // Only accept recovery when it resolves the incomplete
        // reference structure.
        if (!ArticleReferenceScanner.Scan(result).IsComplete)
            return text;

        return result;
    }

    /// <summary>
    /// Removes excess ASCII spaces from the beginning
    /// and end of traditional reference content.
    /// </summary>
    /// <remarks>
    /// Preserves reference attributes, internal whitespace,
    /// protected content and original tag formatting.
    /// </remarks>
    public static string TrimReferenceContentWhitespace(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var scan = ArticleReferenceScanner.Scan(text);

        if (!scan.IsComplete)
            return text;

        List<TextModification> modifications = new();

        foreach (var reference in scan.References)
        {
            if (reference.IsSelfClosing ||
                reference.ContentStart is not int contentStart)
            {
                continue;
            }

            // Preserve references with complex attributes
            // until their individual semantics are supported.
            if (reference.OpeningTag.Attributes.Count > 0 &&
                !IsSimpleNamedReference(reference.OpeningTag))
            {
                continue;
            }

            string content = reference.Content;

            // Preserve legacy behavior: trim ordinary spaces,
            // not tabs, line breaks or other whitespace.
            string trimmed = content.Trim(' ');

            if (string.Equals(
                    content,
                    trimmed,
                    StringComparison.Ordinal))
            {
                continue;
            }

            modifications.Add(
                new TextModification(
                    contentStart,
                    content,
                    trimmed));
        }

        return TextModificationApplicator.TryApply(
            text,
            modifications,
            out string result)
            ? result
            : text;
    }

    /// <summary>
    /// Normalizes reference tag capitalization and repairs
    /// supported malformed closing reference tag boundaries.
    /// </summary>
    /// <remarks>
    /// Reference attributes, reference content, comments
    /// and supported protected regions are preserved.
    /// </remarks>
    public static string NormalizeReferenceTagBoundaries(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!ProtectedSourceRangeScanner.TryScan(
                text, out var protectedRanges))
        {
            return text;
        }

        List<TextModification> modifications = new();

        int index = 0;

        while ((index = text.IndexOf('<', index)) >= 0)
        {
            int start = index;

            // Skip protected regions without inspecting
            // their contents.
            var protectedRange = protectedRanges.FirstOrDefault(
                range => range.Contains(start));

            if (protectedRange is not null)
            {
                index = protectedRange.End;
                continue;
            }

            // Recognize supported closing-tag variations.
            if (TryReadEmptyClosingTag(
                    text, start, out int closingEnd))
            {
                string original = text.Substring(
                    start, closingEnd - start);

                if (!original.Equals(
                        "</ref>", StringComparison.Ordinal) &&
                    !protectedRanges.Any(range =>
                        range.Overlaps(start, closingEnd - start)))
                {
                    modifications.Add(
                        new TextModification(
                            start,
                            original,
                            "</ref>"));
                }

                index = closingEnd;
                continue;
            }

            // Recognize the opening tag using the existing
            // structured parser.
            var openingTag =
                ReferenceOpeningTagParser.Parse(text, start);

            if (openingTag is null)
            {
                index++;
                continue;
            }

            // Preserve tags overlapping protected content.
            if (protectedRanges.Any(range =>
                    range.Overlaps(start, openingTag.Length)))
            {
                index = openingTag.End;
                continue;
            }

            // Normalize only the tag name. Do not reconstruct
            // attributes or alter their values.
            string originalName = text.Substring(start + 1, 3);

            if (!originalName.Equals(
                    "ref", StringComparison.Ordinal))
            {
                modifications.Add(
                    new TextModification(
                        start + 1,
                        originalName,
                        "ref"));
            }

            index = openingTag.End;
        }

        return TextModificationApplicator.TryApply(
            text,
            modifications,
            out string result)
            ? result
            : text;
    }
}