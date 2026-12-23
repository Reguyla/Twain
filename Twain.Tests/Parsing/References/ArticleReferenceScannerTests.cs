using NUnit.Framework;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ArticleReferenceScannerTests
{
    [Test]
    public void Scan_DiscoversMultipleReferences()
    {
        const string input =
            "First<ref name=\"Smith\">Source</ref>" +
            " second<ref details=\"p. 25\" name=\"Smith\"/>" +
            " third<ref>Another source</ref>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.References.Count, Is.EqualTo(3));

        foreach (var reference in result.References)
        {
            Assert.That(
                input.Substring(reference.Start, reference.Length),
                Is.EqualTo(reference.RawText));
        }
    }

    [Test]
    public void Scan_IgnoresCommentedReferences()
    {
        const string input =
            "<!-- <ref>Hidden source</ref> -->" +
            "Visible<ref>Actual source</ref>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.References.Count, Is.EqualTo(1));

        Assert.That(
            result.References[0].Content,
            Is.EqualTo("Actual source"));
    }

    [Test]
    public void Scan_ReportsIncompleteScan()
    {
        const string input =
            "<ref>Valid source</ref>" +
            " Text<ref>Unclosed reference";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.References.Count, Is.EqualTo(1));

        Assert.That(
            result.StoppedAt,
            Is.EqualTo(input.IndexOf(
                "<ref>Unclosed",
                StringComparison.Ordinal)));
    }

    [Test]
    public void Scan_DiscoversSelfClosingReferenceList()
    {
        const string input =
            "Text<ref>Source</ref>\r\n" +
            "==References==\r\n<references/>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.References.Count, Is.EqualTo(1));
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));

        var referenceList = result.ReferenceLists[0];

        Assert.That(referenceList.IsSelfClosing, Is.True);
        Assert.That(referenceList.References, Is.Empty);

        Assert.That(
            result.GetContainingReferenceList(result.References[0]),
            Is.Null);
    }

    [TestCase("<nowiki><ref>Hidden</ref></nowiki>")]
    [TestCase("<pre><ref>Hidden</ref></pre>")]
    [TestCase("<source lang=\"xml\"><ref>Hidden</ref></source>")]
    [TestCase("<syntaxhighlight lang=\"xml\"><ref>Hidden</ref></syntaxhighlight>")]
    [TestCase("<NOWIKI><ref>Hidden</ref></NOWIKI>")]
    [TestCase("<nowiki/>")]
    public void Scan_SkipsProtectedRegions(string protectedText)
    {
        string input =
            "<ref>First source</ref>" +
            protectedText +
            "<ref>Second source</ref>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.References.Count, Is.EqualTo(2));
        Assert.That(result.References[0].Content, Is.EqualTo("First source"));
        Assert.That(result.References[1].Content, Is.EqualTo("Second source"));
    }

    [Test]
    public void Scan_ReportsUnclosedProtectedRegion()
    {
        const string input =
            "<ref>Actual source</ref>" +
            "<nowiki><ref>Hidden</ref>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.References.Count, Is.EqualTo(1));
    }

    [Test]
    public void Scan_DiscoversInlineAndListContainedReferences()
    {
        const string input =
            @"Text<ref name=""Smith""/>" +
            @"<references>" +
            @"<ref name=""Smith"">Example Book</ref>" +
            @"<ref name=""Jones"">Another Book</ref>" +
            @"</references>" +
            @"More text<ref name=""Jones""/>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.References.Count, Is.EqualTo(4));
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));

        var referenceList = result.ReferenceLists[0];

        Assert.That(referenceList.References.Count, Is.EqualTo(2));

        Assert.That(
            result.GetContainingReferenceList(result.References[0]),
            Is.Null);

        Assert.That(
            result.GetContainingReferenceList(result.References[1]),
            Is.SameAs(referenceList));

        Assert.That(
            result.GetContainingReferenceList(result.References[2]),
            Is.SameAs(referenceList));

        Assert.That(
            result.GetContainingReferenceList(result.References[3]),
            Is.Null);

        Assert.That(
            referenceList.References[0],
            Is.SameAs(result.References[1]));

        Assert.That(
            referenceList.References[1],
            Is.SameAs(result.References[2]));
    }

    [Test]
    public void Scan_AssociatesReferencesWithCorrectContainers()
    {
        const string input =
            "<references>" +
            @"<ref name=""Smith"">Example Book</ref>" +
            "</references>" +
            @"<references group=""note"">" +
            @"<ref name=""Smith"">Example Note</ref>" +
            "</references>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(2));
        Assert.That(result.References.Count, Is.EqualTo(2));

        Assert.That(
            result.GetContainingReferenceList(result.References[0]),
            Is.SameAs(result.ReferenceLists[0]));

        Assert.That(
            result.GetContainingReferenceList(result.References[1]),
            Is.SameAs(result.ReferenceLists[1]));

        Assert.That(
            result.ReferenceLists[1].OpeningTag.Attributes[0].Value,
            Is.EqualTo("note"));
    }

    [Test]
    public void Scan_PreservesReferenceListSourcePositions()
    {
        const string input =
            "Article text\n" +
            "<references>\n" +
            @"<ref name=""Smith"">Example Book</ref>" +
            "\n</references>\n" +
            "Additional article text";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);

        var referenceList = result.ReferenceLists[0];
        var reference = result.References[0];

        Assert.That(
            input.Substring(
                referenceList.Start,
                referenceList.Length),
            Is.EqualTo(referenceList.RawText));

        Assert.That(
            input.Substring(
                reference.Start,
                reference.Length),
            Is.EqualTo(reference.RawText));

        Assert.That(
            reference.Start,
            Is.EqualTo(
                input.IndexOf("<ref name", StringComparison.Ordinal)));

        Assert.That(
            reference.End,
            Is.LessThanOrEqualTo(
                referenceList.ClosingTagStart!.Value));
    }

    [Test]
    public void Scan_PreservesReferenceDiscoveryOrder()
    {
        const string input =
            "<ref>First</ref>" +
            "<references>" +
            "<ref>Second</ref>" +
            "<ref>Third</ref>" +
            "</references>" +
            "<ref>Fourth</ref>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);

        Assert.That(
            result.References.Select(r => r.Content),
            Is.EqualTo(new[]
            {
            "First",
            "Second",
            "Third",
            "Fourth"
            }));
    }

    [TestCase(
    "<!-- <references><ref>Hidden</ref></references> -->")]
    [TestCase(
    "<nowiki><references><ref>Hidden</ref></references></nowiki>")]
    [TestCase(
    "<pre><references><ref>Hidden</ref></references></pre>")]
    [TestCase(
    "<source><references><ref>Hidden</ref></references></source>")]
    [TestCase(
    "<syntaxhighlight><references><ref>Hidden</ref></references></syntaxhighlight>")]
    public void Scan_IgnoresHiddenReferenceLists(
    string hiddenText)
    {
        string input =
            hiddenText +
            "<references><ref>Visible</ref></references>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));
        Assert.That(result.References.Count, Is.EqualTo(1));

        Assert.That(
            result.References[0].Content,
            Is.EqualTo("Visible"));
    }

    [Test]
    public void Scan_IgnoresHiddenReferencesWithinReferenceLists()
    {
        const string input =
            "<references>" +
            "<!-- <ref>Hidden comment</ref> -->" +
            "<nowiki><ref>Hidden nowiki</ref></nowiki>" +
            "<ref>Visible source</ref>" +
            "</references>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));
        Assert.That(result.References.Count, Is.EqualTo(1));

        Assert.That(
            result.ReferenceLists[0].References.Count,
            Is.EqualTo(1));

        Assert.That(
            result.References[0].Content,
            Is.EqualTo("Visible source"));
    }

    [TestCase("<references>")]
    [TestCase("<references><ref>Unclosed</references>")]
    [TestCase("<references><references/></references>")]
    [TestCase("<references group=>")]
    [TestCase("<references><!-- Unclosed comment")]
    public void Scan_ReportsIncompleteReferenceList(
    string malformedList)
    {
        const string prefix = "<ref>Valid source</ref>";

        string input = prefix + malformedList;

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.StoppedAt, Is.EqualTo(prefix.Length));
        Assert.That(result.References.Count, Is.EqualTo(1));
        Assert.That(result.ReferenceLists, Is.Empty);
    }

    [Test]
    public void Scan_PreservesCompletedReferenceListsOnFailure()
    {
        const string validList =
            "<references><ref>Valid source</ref></references>";

        const string malformedList =
            "<references><ref>Unclosed source";

        string input = validList + malformedList;

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.StoppedAt, Is.EqualTo(validList.Length));
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));
        Assert.That(result.References.Count, Is.EqualTo(1));

        Assert.That(
            result.ReferenceLists[0].RawText,
            Is.EqualTo(validList));
    }

    [Test]
    public void Scan_ReportsUnmatchedReferenceListClosingTag()
    {
        const string prefix = "<ref>Valid source</ref>";

        string input = prefix + "</references>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.StoppedAt, Is.EqualTo(prefix.Length));
        Assert.That(result.References.Count, Is.EqualTo(1));
    }
}