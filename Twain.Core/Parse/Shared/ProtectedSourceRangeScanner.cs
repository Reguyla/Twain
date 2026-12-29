namespace Twain.Core.Parse.Shared;

/// <summary>
/// Discovers protected source ranges throughout wikitext
/// without modifying the original text.
/// </summary>
/// <remarks>
/// Uses the shared comment and protected region scanners.
/// Incomplete protected structures prevent successful
/// completion of the scan.
/// </remarks>
internal static class ProtectedSourceRangeScanner
{
    public static bool TryScan(
        string text,
        out IReadOnlyList<ProtectedSourceRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(text);

        List<ProtectedSourceRange> discovered = new();

        ranges = Array.Empty<ProtectedSourceRange>();

        int index = 0;

        while ((index = text.IndexOf('<', index)) >= 0)
        {
            // Discover complete HTML comments.
            if (WikitextCommentScanner.IsCommentAt(
                    text, index))
            {
                if (!WikitextCommentScanner.TrySkip(
                        text, index, out int commentEnd))
                {
                    return false;
                }

                discovered.Add(
                    new ProtectedSourceRange(
                        index,
                        commentEnd - index));

                index = commentEnd;
                continue;
            }

            // Discover supported protected regions.
            var status = ProtectedRegionScanner.Skip(
                text,
                index,
                out int protectedEnd);

            if (status == ProtectedRegionScanStatus.Incomplete)
                return false;

            if (status == ProtectedRegionScanStatus.Skipped)
            {
                discovered.Add(
                    new ProtectedSourceRange(
                        index,
                        protectedEnd - index));

                index = protectedEnd;
                continue;
            }

            index++;
        }

        ranges = discovered.AsReadOnly();

        return true;
    }
}