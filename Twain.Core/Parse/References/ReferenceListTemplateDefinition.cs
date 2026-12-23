namespace Twain.Core.Parse.References;

/// <summary>
/// Defines a recognized reference-list template and
/// the parameters used to configure its references.
/// </summary>
public sealed record ReferenceListTemplateDefinition(
    string TemplateName)
{
    /// <summary>
    /// Additional explicitly recognized template names.
    /// </summary>
    public IReadOnlyList<string> Aliases { get; init; } =
        Array.Empty<string>();

    /// <summary>
    /// Parameter containing list-defined references.
    /// A null value indicates that the parameter
    /// is not supported by this definition.
    /// </summary>
    public string? ReferencesParameterName { get; init; } =
        "refs";

    /// <summary>
    /// Parameter specifying the reference group.
    /// A null value indicates that the parameter
    /// is not supported by this definition.
    /// </summary>
    public string? GroupParameterName { get; init; } =
        "group";
}