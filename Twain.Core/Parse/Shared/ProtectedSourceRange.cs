namespace Twain.Core.Parse.Shared;

/// <summary>
/// Represents a protected range within the original
/// wikitext source.
/// </summary>
/// <remarks>
/// Start is inclusive and End is exclusive.
/// </remarks>
internal sealed record ProtectedSourceRange(
    int Start,
    int Length)
{
    public int End => Start + Length;

    /// <summary>
    /// Determines whether the specified source position
    /// is contained within this protected range.
    /// </summary>
    public bool Contains(int position)
    {
        return position >= Start &&
               position < End;
    }

    /// <summary>
    /// Determines whether a proposed source range
    /// overlaps this protected range.
    /// </summary>
    public bool Overlaps(int start, int length)
    {
        if (start < 0 || length < 0)
            return false;

        if (length == 0)
            return Contains(start);

        long end = (long)start + length;

        return start < End &&
               end > Start;
    }
}