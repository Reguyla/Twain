namespace Twain.Core.Parse.Templates;

/// <summary>
/// Represents an individual parameter within a template
/// invocation, preserving its original text and source positions.
/// </summary>
/// <remarks>
/// Parameter positions are absolute offsets within the
/// original wikitext. Duplicate parameters are preserved.
/// </remarks>
public sealed record TemplateParameter(
    string? RawName,
    string RawValue,
    string RawText,
    int Start,
    int? NameStart,
    int ValueStart,
    int Ordinal)
{
    /// <summary>
    /// Gets the length of the complete parameter,
    /// including its leading pipe.
    /// </summary>
    public int Length => RawText.Length;

    public int End => Start + Length;

    /// <summary>
    /// Indicates whether the parameter has an explicit name.
    /// </summary>
    public bool IsNamed => RawName is not null;

    public bool IsPositional => !IsNamed;

    /// <summary>
    /// Gets the parameter name with surrounding
    /// whitespace removed.
    /// </summary>
    public string? Name => RawName?.Trim();

    public int NameLength => RawName?.Length ?? 0;

    public int ValueLength => RawValue.Length;

    public int ValueEnd => ValueStart + ValueLength;
}