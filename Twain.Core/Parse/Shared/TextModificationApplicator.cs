using System.Text;

namespace Twain.Core.Parse.Shared;

/// <summary>
/// Validates and applies source-position-based text
/// modifications without altering unrelated content.
/// </summary>
public static class TextModificationApplicator
{
    /// <summary>
    /// Attempts to apply all modifications to the original
    /// source text.
    ///
    /// All modifications must be valid before any are applied.
    /// If validation fails, the original text is returned
    /// unchanged.
    /// </summary>
    public static bool TryApply(
        string source,
        IEnumerable<TextModification> modifications,
        out string result)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(modifications);

        result = source;

        var ordered = modifications.ToArray();

        if (ordered.Length == 0)
            return true;

        // Validate every modification against the original
        // source before evaluating relationships between edits.
        foreach (var modification in ordered)
        {
            if (modification is null ||
                modification.OriginalText is null ||
                modification.ReplacementText is null)
            {
                return false;
            }

            if (modification.Start < 0 ||
                modification.Start > source.Length)
            {
                return false;
            }

            // Avoid integer overflow when validating ranges.
            if (modification.Length >
                source.Length - modification.Start)
            {
                return false;
            }

            if (!source.AsSpan(
                    modification.Start,
                    modification.Length)
                .SequenceEqual(
                    modification.OriginalText.AsSpan()))
            {
                return false;
            }
        }

        // No-op modifications require validation but do not
        // participate in conflict detection or application.
        ordered = ordered
            .Where(modification => !modification.IsNoOp)
            .OrderBy(modification => modification.Start)
            .ToArray();

        if (ordered.Length == 0)
            return true;

        // Reject overlapping modifications and ambiguous
        // modifications beginning at the same position.
        for (int i = 1; i < ordered.Length; i++)
        {
            var previous = ordered[i - 1];
            var current = ordered[i];

            if (current.Start < previous.End ||
                current.Start == previous.Start)
            {
                return false;
            }
        }

        // Apply modifications in reverse source order so
        // earlier source positions remain valid.
        var builder = new StringBuilder(source);

        for (int i = ordered.Length - 1; i >= 0; i--)
        {
            var modification = ordered[i];

            if (modification.Length > 0)
            {
                builder.Remove(
                    modification.Start,
                    modification.Length);
            }

            if (modification.ReplacementText.Length > 0)
            {
                builder.Insert(
                    modification.Start,
                    modification.ReplacementText);
            }
        }

        result = builder.ToString();

        return true;
    }
}