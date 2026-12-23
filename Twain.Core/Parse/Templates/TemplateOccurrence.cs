namespace Twain.Core.Parse.Templates;

/// <summary>
/// Represents an individual template invocation discovered
/// within wikitext.
/// </summary>
/// <remarks>
/// The original template text, parameter order and absolute
/// source positions are preserved without normalization
/// or modification.
/// </remarks>
public sealed record TemplateOccurrence(
    string RawName,
    string RawText,
    int Start,
    int NameStart,
    IReadOnlyList<TemplateParameter> Parameters)
{
    public int Length => RawText.Length;

    public int End => Start + Length;

    public int NameLength => RawName.Length;

    public int NameEnd => NameStart + NameLength;

    /// <summary>
    /// Gets the template name with surrounding whitespace
    /// removed, without applying wiki-specific normalization.
    /// </summary>
    public string Name => RawName.Trim();

    public bool HasParameters => Parameters.Count > 0;

    /// <summary>
    /// Gets the starting position of the closing template braces.
    /// </summary>
    public int ClosingBraceStart => End - 2;

    /// <summary>
    /// Gets all explicitly named parameters matching
    /// the specified name.
    /// </summary>
    /// <remarks>
    /// Duplicate parameters are retained. Parameter names
    /// are compared using ordinal case-sensitive comparison.
    /// </remarks>
    public IReadOnlyList<TemplateParameter> GetNamedParameters(
        string name)
    {
        return Parameters
            .Where(p =>
                p.IsNamed &&
                string.Equals(
                    p.Name,
                    name,
                    StringComparison.Ordinal))
            .ToList()
            .AsReadOnly();
    }
}