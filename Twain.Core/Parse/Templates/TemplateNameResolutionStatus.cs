namespace Twain.Core.Parse.Templates;

/// <summary>
/// Describes the outcome of local template name resolution.
/// </summary>
public enum TemplateNameResolutionStatus
{
    Resolved,

    Empty,

    Dynamic,

    Unsupported
}