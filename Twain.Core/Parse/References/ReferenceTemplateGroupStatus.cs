namespace Twain.Core.Parse.References;

/// <summary>
/// Describes the outcome of template-based reference
/// group resolution.
/// </summary>
public enum ReferenceTemplateGroupStatus
{
    /// <summary>
    /// No template-based reference container was discovered.
    /// </summary>
    NotApplicable,

    /// <summary>
    /// A candidate effective group was determined.
    /// </summary>
    Resolved,

    /// <summary>
    /// Conflicting or ambiguous group information exists.
    /// </summary>
    Ambiguous,

    /// <summary>
    /// The available source information is insufficient
    /// to determine the effective group.
    /// </summary>
    Unresolved
}
