using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Twain.Core.Editing;

namespace Twain.Tests;

[TestFixture]
public class ArticleSyntaxAnalyzerTests : RequiresInitialization
{
    [Test]
    public void Analyze_EmptyText_ReturnsNoRanges()
    {
        IReadOnlyList<ArticleSyntaxRange> ranges =
            ArticleSyntaxAnalyzer.Analyze(string.Empty);

        Assert.That(ranges, Is.Empty);
    }

    [Test]
    public void Analyze_PlainText_ReturnsNoRanges()
    {
        IReadOnlyList<ArticleSyntaxRange> ranges =
            ArticleSyntaxAnalyzer.Analyze(
                "This is ordinary article text.");

        Assert.That(ranges, Is.Empty);
    }

    [Test]
    public void Analyze_NullText_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => ArticleSyntaxAnalyzer.Analyze(null!));
    }

    [TestCase("<!-- Comment -->", ArticleSyntaxKind.Comment, "<!-- Comment -->")]
    [TestCase("{{Example|value}}", ArticleSyntaxKind.Template, "{{Example|value}}")]
    [TestCase("{{Example|value}}", ArticleSyntaxKind.TemplateName, "Example")]
    [TestCase("[[Example|Label]]", ArticleSyntaxKind.WikiLinkTarget, "Example")]
    [TestCase("[[Example|Label]]", ArticleSyntaxKind.WikiLinkDisplayText, "Label")]
    [TestCase("''Italic''", ArticleSyntaxKind.Italic, "Italic")]
    [TestCase("'''Bold'''", ArticleSyntaxKind.Bold, "Bold")]
    public void Analyze_RecognizedSyntax_ReturnsExpectedRange(
        string articleText,
        ArticleSyntaxKind expectedKind,
        string expectedText)
    {
        IReadOnlyList<ArticleSyntaxRange> ranges =
            ArticleSyntaxAnalyzer.Analyze(articleText);

        int expectedStart =
            articleText.IndexOf(
                expectedText,
                StringComparison.Ordinal);

        Assert.That(expectedStart, Is.GreaterThanOrEqualTo(0));

        Assert.That(
            ranges,
            Does.Contain(
                new ArticleSyntaxRange(
                    expectedStart,
                    expectedText.Length,
                    expectedKind)));
    }

    [Test]
    public void Analyze_TemplateName_PreservesOverlappingRanges()
    {
        const string articleText =
            "Before {{Example|value}} after";

        IReadOnlyList<ArticleSyntaxRange> ranges =
            ArticleSyntaxAnalyzer.Analyze(articleText);

        const string template = "{{Example|value}}";
        const string name = "Example";

        int templateStart =
            articleText.IndexOf(
                template,
                StringComparison.Ordinal);

        int nameStart =
            articleText.IndexOf(
                name,
                StringComparison.Ordinal);

        Assert.That(
            ranges,
            Does.Contain(
                new ArticleSyntaxRange(
                    templateStart,
                    template.Length,
                    ArticleSyntaxKind.Template)));

        Assert.That(
            ranges,
            Does.Contain(
                new ArticleSyntaxRange(
                    nameStart,
                    name.Length,
                    ArticleSyntaxKind.TemplateName)));
    }

    [Test]
    public void Analyze_MultipleComments_ReturnsAllOccurrences()
    {
        const string comment = "<!-- Example -->";

        string articleText =
            comment + "\nOrdinary text\n" + comment;

        ArticleSyntaxRange[] ranges =
            ArticleSyntaxAnalyzer.Analyze(articleText)
                .Where(range =>
                    range.Kind == ArticleSyntaxKind.Comment)
                .ToArray();

        Assert.That(
            ranges,
            Is.EqualTo(
                new[]
                {
                    new ArticleSyntaxRange(
                        0,
                        comment.Length,
                        ArticleSyntaxKind.Comment),

                    new ArticleSyntaxRange(
                        articleText.LastIndexOf(
                            comment,
                            StringComparison.Ordinal),
                        comment.Length,
                        ArticleSyntaxKind.Comment)
                }));
    }

    [Test]
    public void Analyze_UnicodeAndCrLf_PreservesOriginalOffsets()
    {
        const string comment = "<!-- Example -->";

        // A supplementary Unicode character occupies two UTF-16 code units.
        // Preserve both those code units and the original CRLF line ending.
        const string prefix = "Text \U0001F600\r\n";

        string articleText =
            prefix + comment;

        IReadOnlyList<ArticleSyntaxRange> ranges =
            ArticleSyntaxAnalyzer.Analyze(articleText);

        Assert.That(
            ranges,
            Does.Contain(
                new ArticleSyntaxRange(
                    prefix.Length,
                    comment.Length,
                    ArticleSyntaxKind.Comment)));
    }

    [Test]
    public void Analyze_AllRanges_AreNonEmptyAndWithinOriginalText()
    {
        const string articleText =
            "== Heading ==\r\n" +
            "A {{Example|value}} and [[Example|label]].\n" +
            "'''Bold''' and ''italic''.\n" +
            "<ref>Reference text</ref>\n" +
            "<!-- Comment -->";

        IReadOnlyList<ArticleSyntaxRange> ranges =
            ArticleSyntaxAnalyzer.Analyze(articleText);

        Assert.That(ranges, Is.Not.Empty);

        foreach (ArticleSyntaxRange range in ranges)
        {
            Assert.That(
                range.Start,
                Is.GreaterThanOrEqualTo(0));

            Assert.That(
                range.Length,
                Is.GreaterThan(0));

            Assert.That(
                range.Start + range.Length,
                Is.LessThanOrEqualTo(articleText.Length));
        }
    }

    [Test]
    public void Analyze_RepeatedCalls_ReturnIndependentResults()
    {
        IReadOnlyList<ArticleSyntaxRange> first =
            ArticleSyntaxAnalyzer.Analyze("<!-- First -->");

        IReadOnlyList<ArticleSyntaxRange> second =
            ArticleSyntaxAnalyzer.Analyze(string.Empty);

        Assert.That(second, Is.Empty);

        Assert.That(
            first,
            Does.Contain(
                new ArticleSyntaxRange(
                    0,
                    "<!-- First -->".Length,
                    ArticleSyntaxKind.Comment)));
    }
}
