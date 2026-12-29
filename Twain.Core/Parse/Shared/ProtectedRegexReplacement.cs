using System.Text.RegularExpressions;

namespace Twain.Core.Parse.Shared;

/// <summary>
/// Applies legacy regular expression replacements while
/// preserving comments and supported protected regions.
/// </summary>
/// <remarks>
/// Provides transitional protection for editing algorithms
/// that have not yet migrated to structured parsing.
/// </remarks>
internal static class ProtectedRegexReplacement
{
    public static string Replace(
        string text,
        string pattern,
        string replacement)
    {
        return Replace(
            text,
            new Regex(pattern),
            replacement);
    }

    public static string Replace(
        string text,
        Regex regex,
        string replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);

        return Replace(
            text,
            regex,
            match => match.Result(replacement));
    }

    public static string Replace(
        string text,
        Regex regex,
        MatchEvaluator evaluator)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(regex);
        ArgumentNullException.ThrowIfNull(evaluator);

        if (!ProtectedSourceRangeScanner.TryScan(
                text, out var ranges))
        {
            return text;
        }

        List<TextModification> modifications = new();

        foreach (Match match in regex.Matches(text))
        {
            // Do not evaluate or modify protected matches.
            if (ranges.Any(range =>
                    range.Overlaps(match.Index, match.Length)))
            {
                continue;
            }

            string replacement = evaluator(match);

            if (string.Equals(
                    match.Value,
                    replacement,
                    StringComparison.Ordinal))
            {
                continue;
            }

            modifications.Add(
                new TextModification(
                    match.Index,
                    match.Value,
                    replacement));
        }

        return TextModificationApplicator.TryApply(
            text,
            modifications,
            out string result)
            ? result
            : text;
    }
}