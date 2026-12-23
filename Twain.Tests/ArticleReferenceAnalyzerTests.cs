using NUnit.Framework;
using Twain.Core.Parse.References;

namespace Twain.Tests;

[TestFixture]
public class ArticleReferenceAnalyzerTests
{
    [Test]
    public void Analyze_IdentifiesKnownAttributes()
    {
        const string input =
            @"<ref details=""p. 25"" group=""note"" " +
            @"name=""Smith"" dir=""rtl"" custom=""value""/>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.References.Count, Is.EqualTo(1));

        var reference = result.References[0];

        Assert.That(reference.Name, Is.EqualTo("Smith"));
        Assert.That(reference.ExplicitGroup, Is.EqualTo("note"));
        Assert.That(reference.Details, Is.EqualTo("p. 25"));
        Assert.That(reference.Direction, Is.EqualTo("rtl"));
        Assert.That(reference.IsSelfClosing, Is.True);

        Assert.That(reference.HasUnknownAttributes, Is.True);
        Assert.That(reference.UnknownAttributes.Count, Is.EqualTo(1));
        Assert.That(reference.UnknownAttributes[0].Name, Is.EqualTo("custom"));
    }

    [Test]
    public void Analyze_IdentifiesReferenceContinuation()
    {
        const string input =
            @"<ref follow=""Smith"">Continued source</ref>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(result.References.Count, Is.EqualTo(1));
        Assert.That(result.References[0].Follow, Is.EqualTo("Smith"));
        Assert.That(result.References[0].Name, Is.Null);
    }

    [Test]
    public void Analyze_IdentifiesDuplicateAttributes()
    {
        const string input =
            @"<ref name=""First"" name=""Second""/>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        var reference = result.References[0];

        Assert.That(reference.HasDuplicateAttributes, Is.True);
        Assert.That(reference.DuplicateAttributeNames, Does.Contain("name"));
        Assert.That(reference.Name, Is.Null);
        Assert.That(reference.Occurrence.OpeningTag.Attributes.Count,
            Is.EqualTo(2));
    }

    [Test]
    public void Analyze_PreservesIncompleteScanStatus()
    {
        const string input =
            "<ref>Valid source</ref><ref>Unclosed reference";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.References.Count, Is.EqualTo(1));
    }

    [Test]
    public void TryGetReservedReferenceNames_IncludesComplexReferences()
    {
        const string input =
            @"<ref details=""p. 25"" name=""Smith 2020""/>" +
            @"<ref custom=""value"" name=""CustomSource""/>" +
            @"<ref name=""First"" name=""Second""/>" +
            @"<ref follow=""ContinuedSource"">Continued text</ref>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        bool success = result.TryGetReservedReferenceNames(out var names);

        Assert.That(success, Is.True);
        Assert.That(names, Is.Not.Null);

        Assert.That(names!.Contains("Smith 2020"), Is.True);
        Assert.That(names.Contains("CustomSource"), Is.True);
        Assert.That(names.Contains("First"), Is.True);
        Assert.That(names.Contains("Second"), Is.True);
        Assert.That(names.Contains("ContinuedSource"), Is.True);
    }

    [Test]
    public void TryGetReservedReferenceNames_IsCaseInsensitive()
    {
        const string input = @"<ref name=""Smith""/>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(
            result.TryGetReservedReferenceNames(out var names),
            Is.True);

        Assert.That(names!.Contains("smith"), Is.True);
        Assert.That(names.Contains("SMITH"), Is.True);
    }

    [Test]
    public void TryGetReservedReferenceNames_RejectsIncompleteScan()
    {
        const string input =
            @"<ref name=""Smith""/>" +
            "<ref>Unclosed reference";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        bool success = result.TryGetReservedReferenceNames(out var names);

        Assert.That(success, Is.False);
        Assert.That(names, Is.Null);
    }
}