using Twain.Core.Parse.Templates;

namespace Twain.Core.Parse.References;

/// <summary>
/// Associates an existing reference occurrence with
/// a reference-list template parameter.
/// </summary>
/// <remarks>
/// An association represents source containment only.
/// It does not establish that the reference will be
/// rendered or expanded by the wiki.
/// </remarks>
public sealed record ReferenceTemplateAssociation(
    ReferenceOccurrence Reference,
    AnalyzedReferenceListTemplate ReferenceList,
    TemplateParameter Parameter)
{
    public int Start => Reference.Start;

    public int End => Reference.End;

    public bool HasAmbiguousParameters =>
        ReferenceList.HasAmbiguousParameters;
}