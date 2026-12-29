namespace Twain.Core.Parse.Shared;

/// <summary>
/// Represents a proposed modification to a specific
/// range of the original source text.
/// </summary>
/// <param name="Start">
/// Zero-based position in the original source text.
/// </param>
/// <param name="OriginalText">
/// Expected text at the specified source position.
/// </param>
/// <param name="ReplacementText">
/// Text that will replace the original text.
/// </param>
public sealed record TextModification(
    int Start,
    string OriginalText,
    string ReplacementText)
{
    public int Length => OriginalText.Length;

    public int End => checked(Start + Length);

    public bool IsInsertion =>
        OriginalText.Length == 0 &&
        ReplacementText.Length > 0;

    public bool IsRemoval =>
        OriginalText.Length > 0 &&
        ReplacementText.Length == 0;

    public bool IsReplacement =>
        OriginalText.Length > 0 &&
        ReplacementText.Length > 0 &&
        !IsNoOp;

    public bool IsNoOp =>
        string.Equals(
            OriginalText,
            ReplacementText,
            StringComparison.Ordinal);
}