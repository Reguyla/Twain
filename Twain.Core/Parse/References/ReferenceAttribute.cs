namespace Twain.Core.Parse.References;

/// <summary>
/// Represents an attribute in a reference opening tag.
/// </summary>
public sealed record ReferenceAttribute(
    string Name,
    string Value,
    char? Quote,
    int Start,
    int Length,
    int ValueStart)
{
    public int ValueLength => Value.Length;
}