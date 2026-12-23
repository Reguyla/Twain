namespace Twain.Core.Parse.Templates;

/// <summary>
/// Represents the locally normalized identity of a
/// template invocation.
/// </summary>
public sealed record TemplateNameResolution(
    string RawName,
    string? NormalizedName,
    TemplateNameResolutionStatus Status)
{
    /// <summary>
    /// Indicates whether a recognized template namespace
    /// prefix was explicitly present.
    /// </summary>
    public bool HadExplicitTemplateNamespace { get; init; }

    /// <summary>
    /// Indicates whether local name normalization succeeded.
    /// </summary>
    public bool IsResolved =>
        Status == TemplateNameResolutionStatus.Resolved;

    /// <summary>
    /// Indicates whether normalization changed the
    /// original template name.
    /// </summary>
    public bool WasNormalized =>
        IsResolved &&
        !string.Equals(
            RawName,
            NormalizedName,
            StringComparison.Ordinal);
}