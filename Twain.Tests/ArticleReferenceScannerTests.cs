using NUnit.Framework;
using Twain.Core.Parse;

namespace Twain.Tests;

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
    public void Scan_IgnoresReferenceListTags()
    {
        const string input =
            "Text<ref>Source</ref>\r\n" +
            "==References==\r\n<references/>";

        var result = ArticleReferenceScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.References.Count, Is.EqualTo(1));
    }
}