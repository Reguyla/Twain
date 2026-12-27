using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Twain.Core.Parse;
using Twain.Core.Parse.Wikilinks;

namespace Twain.Tests.Wikilinks;

/// <summary>
/// Tests structured duplicate wikilink analysis.
/// </summary>
[TestFixture]
public sealed class DuplicateWikilinkAnalyzerTests
{
    private static DuplicateWikilinkAnalyzer CreateAnalyzer()
    {
        return new DuplicateWikilinkAnalyzer(
            new WikilinkExtractor());
    }

    [Test]
    public void Constructor_NullExtractor_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new DuplicateWikilinkAnalyzer(null!));
    }

    [TestCase("")]
    [TestCase("Article without wikilinks.")]
    [TestCase("[[Example]]")]
    [TestCase("[[Example]] [[Another]]")]
    public void Analyze_NoDuplicates_ReturnsEmpty(
        string articleText)
    {
        DuplicateWikilinkAnalyzer analyzer =
            CreateAnalyzer();

        Assert.That(
            analyzer.Analyze(articleText),
            Is.Empty);
    }

    [Test]
    public void Analyze_ReturnsStructuredOccurrences()
    {
        const string text =
            "[[Example]] [[Example|display text]]";

        DuplicateWikilinkResult result =
            CreateAnalyzer().Analyze(text).Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.TargetTitle,
                Is.EqualTo("Example"));

            Assert.That(
                result.OccurrenceCount,
                Is.EqualTo(2));

            Assert.That(
                result.RedundantOccurrenceCount,
                Is.EqualTo(1));

            Assert.That(
                result.HasOccurrenceDetails,
                Is.True);

            Assert.That(
                result.Occurrences[0].OriginalText,
                Is.EqualTo("[[Example]]"));

            Assert.That(
                result.Occurrences[1].OriginalText,
                Is.EqualTo("[[Example|display text]]"));
        });
    }

    [Test]
    public void Analyze_PreservesOriginalPositions()
    {
        const string text =
            "Before [[Example]] and [[Example|text]].";

        DuplicateWikilinkResult result =
            CreateAnalyzer().Analyze(text).Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Occurrences[0].StartIndex,
                Is.EqualTo(7));

            Assert.That(
                result.Occurrences[1].StartIndex,
                Is.EqualTo(23));

            foreach (WikilinkOccurrence occurrence
                     in result.Occurrences)
            {
                Assert.That(
                    text.Substring(
                        occurrence.StartIndex,
                        occurrence.Length),
                    Is.EqualTo(occurrence.OriginalText));
            }
        });
    }

    [Test]
    public void Analyze_GroupsPipedAndUnpipedLinks()
    {
        DuplicateWikilinkResult result =
            CreateAnalyzer().Analyze(
                "[[Example]] [[Example|First]] " +
                "[[Example|Second]]").Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.TargetTitle,
                Is.EqualTo("Example"));

            Assert.That(
                result.OccurrenceCount,
                Is.EqualTo(3));
        });
    }

    [Test]
    public void Analyze_ReturnsMultipleSortedTargets()
    {
        IReadOnlyList<DuplicateWikilinkResult> results =
            CreateAnalyzer().Analyze(
                "[[Zebra]] [[Apple]] [[Zebra]] " +
                "[[Apple]] [[Apple]]");

        Assert.That(
            results.Select(result => result.TargetTitle),
            Is.EqualTo(new[] { "Apple", "Zebra" }));

        Assert.That(
            results.Select(result => result.OccurrenceCount),
            Is.EqualTo(new[] { 3, 2 }));
    }

    [Test]
    public void Analyze_PreservesParentheses()
    {
        DuplicateWikilinkResult result =
            CreateAnalyzer().Analyze(
                "[[Mercury (planet)]] " +
                "[[Mercury (planet)|Mercury]]").Single();

        Assert.That(
            result.TargetTitle,
            Is.EqualTo("Mercury (planet)"));
    }

    [Test]
    public void Analyze_PreservesSectionFragments()
    {
        DuplicateWikilinkResult result =
            CreateAnalyzer().Analyze(
                "[[Example#History]] " +
                "[[Example#Geography]] " +
                "[[Example#History|History]]").Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.TargetTitle,
                Is.EqualTo("Example#History"));

            Assert.That(
                result.OccurrenceCount,
                Is.EqualTo(2));
        });
    }

    [Test]
    public void Analyze_DifferentSectionsAreNotDuplicates()
    {
        Assert.That(
            CreateAnalyzer().Analyze(
                "[[Example#History]] " +
                "[[Example#Geography]]"),
            Is.Empty);
    }

    [Test]
    public void Analyze_PreservesLeadingColon()
    {
        DuplicateWikilinkResult result =
            CreateAnalyzer().Analyze(
                "[[Category:Example]] " +
                "[[:Category:Example]] " +
                "[[:Category:Example|Example]]").Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.TargetTitle,
                Is.EqualTo(":Category:Example"));

            Assert.That(
                result.OccurrenceCount,
                Is.EqualTo(2));
        });
    }

    [TestCase("<!-- [[Example]] -->")]
    [TestCase("<nowiki>[[Example]]</nowiki>")]
    [TestCase("<source>[[Example]]</source>")]
    [TestCase("<syntaxhighlight>[[Example]]</syntaxhighlight>")]
    public void Analyze_IgnoresProtectedOccurrences(
        string protectedText)
    {
        Assert.That(
            CreateAnalyzer().Analyze(
                "[[Example]] " + protectedText),
            Is.Empty);
    }

    [Test]
    public void Analyze_CountsOnlyUnprotectedOccurrences()
    {
        DuplicateWikilinkResult result =
            CreateAnalyzer().Analyze(
                "[[Example]] [[Example]] " +
                "<!-- [[Example]] -->").Single();

        Assert.That(
            result.OccurrenceCount,
            Is.EqualTo(2));
    }

    [TestCase("[[1 May]] [[1 May]]")]
    [TestCase("[[May 1]] [[May 1]]")]
    public void Analyze_IgnoresWikilinkedDates(
        string articleText)
    {
        Assert.That(
            CreateAnalyzer().Analyze(articleText),
            Is.Empty);
    }

    [Test]
    public void AnalyzeOccurrences_ReusesExtractedOccurrences()
    {
        WikilinkExtractor extractor = new();

        IReadOnlyList<WikilinkOccurrence> occurrences =
            extractor.Extract(
                "[[Example]] [[Example|text]]");

        DuplicateWikilinkAnalyzer analyzer =
            new(extractor);

        DuplicateWikilinkResult result =
            analyzer.AnalyzeOccurrences(occurrences).Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Occurrences[0],
                Is.SameAs(occurrences[0]));

            Assert.That(
                result.Occurrences[1],
                Is.SameAs(occurrences[1]));
        });
    }

    [Test]
    public void Analyze_NullArticleText_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => CreateAnalyzer().Analyze(null!));
    }

    [Test]
    public void AnalyzeOccurrences_NullCollection_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => CreateAnalyzer()
                .AnalyzeOccurrences(null!));
    }

    [Test]
    public void AnalyzeOccurrences_NullEntry_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => CreateAnalyzer().AnalyzeOccurrences(
                new WikilinkOccurrence[] { null! }));
    }

    [Test]
    public void Analyze_CancelledToken_Throws()
    {
        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(
            () => CreateAnalyzer().Analyze(
                "[[Example]] [[Example]]",
                cancellation.Token));
    }

    [Test]
    public void AnalyzeOccurrences_CancelledToken_Throws()
    {
        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(
            () => CreateAnalyzer().AnalyzeOccurrences(
                Array.Empty<WikilinkOccurrence>(),
                cancellation.Token));
    }
}