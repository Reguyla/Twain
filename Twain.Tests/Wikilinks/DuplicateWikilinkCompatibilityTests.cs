using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using Twain.Core;
using Twain.Core.Parse;
using Twain.Core.Parse.Wikilinks;

namespace Twain.Tests.Wikilinks;

/// <summary>
/// Verifies compatibility between legacy duplicate
/// wikilink detection and structured wikilink analysis.
/// </summary>
[TestFixture]
public sealed class DuplicateWikilinkCompatibilityTests
{
    private static DuplicateWikilinkAnalyzer CreateAnalyzer()
    {
        return new DuplicateWikilinkAnalyzer(
            new WikilinkExtractor());
    }

    #region Detection compatibility

    [TestCase("")]
    [TestCase("Article without wikilinks.")]
    [TestCase("[[Example]]")]
    [TestCase("[[Example]] [[Another]]")]
    [TestCase("[[Example]] [[Example]]")]
    [TestCase("[[Example]] [[Example]] [[Example]]")]
    [TestCase("[[Example]] [[Example|Display text]]")]
    [TestCase("[[Example|First]] [[Example|Second]]")]
    [TestCase("[[Mercury (planet)]] [[Mercury (planet)]]")]
    [TestCase("[[Example (2)]] [[Example (2)]]")]
    [TestCase("[[Zebra]] [[Apple]] [[Zebra]] [[Apple]]")]
    [TestCase("[[example]] [[Example]]")]
    [TestCase("[[Example]] [[EXAMPLE]]")]
    [TestCase("[[ Example ]] [[Example]]")]
    [TestCase("[[Example |Display]] [[Example]]")]
    [TestCase("[[Example#History]] [[Example#History]]")]
    [TestCase("[[Example#History]] [[Example#Geography]]")]
    [TestCase("[[Category:Example]] [[Category:Example]]")]
    [TestCase("[[:Category:Example]] [[:Category:Example]]")]
    [TestCase("[[Category:Example]] [[:Category:Example]]")]
    [TestCase("[[File:Example.jpg]] [[File:Example.jpg]]")]
    [TestCase("[[w:Example]] [[w:Example]]")]
    [TestCase("[[/Example]] [[/Example]]")]
    [TestCase("[[1 May]] [[1 May]]")]
    [TestCase("[[May 1]] [[May 1]]")]
    [TestCase("[[Example]] <!-- [[Example]] -->")]
    [TestCase("[[Example]] <nowiki>[[Example]]</nowiki>")]
    [TestCase("[[Example]] [[Example]] <!-- [[Example]] -->")]
    [TestCase("[[Example]] [[Example]] <nowiki>[[Example]]</nowiki>")]
    [TestCase("[[東京]] [[東京]]")]
    [TestCase("[[Москва]] [[Москва]]")]
    [TestCase("[[العربية]] [[العربية]]")]
    public void Analyze_MatchesLegacyDetection(
        string articleText)
    {
        IReadOnlyList<DuplicateWikilinkResult> legacy =
            Tools.GetDuplicateWikilinks(articleText);

        IReadOnlyList<DuplicateWikilinkResult> structured =
            CreateAnalyzer().Analyze(articleText);

        Assert.That(
            structured.Select(result =>
                (result.TargetTitle, result.OccurrenceCount)),
            Is.EqualTo(
                legacy.Select(result =>
                    (result.TargetTitle, result.OccurrenceCount))));
    }

    #endregion

    #region Location compatibility

    [TestCase("[[Example]] [[Example]]")]
    [TestCase("[[Example]] [[Example|Display]]")]
    [TestCase("Before [[Example]] and [[Example]] after.")]
    [TestCase("[[Mercury (planet)]] [[Mercury (planet)]]")]
    [TestCase("[[Example]] <!-- [[Example]] --> [[Example]]")]
    [TestCase("[[Example]] <nowiki>[[Example]]</nowiki> [[Example]]")]
    [TestCase("[[Example]]\r\n[[Example]]")]
    [TestCase("[[Example]]\n[[Example]]")]
    [TestCase("😀 [[Example]] 😀 [[Example]]")]
    [TestCase("[[東京]] and [[東京]]")]
    public void Analyze_MatchesLegacyLocations(
        string articleText)
    {
        IReadOnlyList<DuplicateWikilinkResult> results =
            CreateAnalyzer().Analyze(articleText);

        Assert.That(results, Has.Count.EqualTo(1));

        foreach (DuplicateWikilinkResult result in results)
        {
            Dictionary<int, int> legacyLocations =
                Tools.GetDuplicateWikiLinkLocations(
                    articleText,
                    result.TargetTitle);

            Assert.Multiple(() =>
            {
                Assert.That(
                    result.Occurrences.Select(occurrence =>
                        (occurrence.StartIndex, occurrence.Length)),
                    Is.EqualTo(
                        legacyLocations
                            .OrderBy(location => location.Key)
                            .Select(location =>
                                (location.Key, location.Value))));

                Assert.That(
                    result.Occurrences,
                    Has.Count.EqualTo(result.OccurrenceCount));
            });
        }
    }

    #endregion

    #region Structured occurrence integrity

    [TestCase("[[Example]] [[Example]]")]
    [TestCase("[[Example|First]] [[Example|Second]]")]
    [TestCase("[[Example]]\r\n[[Example]]")]
    [TestCase("😀 [[Example]] 😀 [[Example]]")]
    [TestCase("[[東京]] [[東京]]")]
    [TestCase("[[Example]] <!-- [[Example]] --> [[Example]]")]
    [TestCase("[[Example]] <nowiki>[[Example]]</nowiki> [[Example]]")]
    [TestCase("[[File:Example.jpg|thumb|[[Example]]]] [[Example]]")]
    public void Analyze_OccurrencesMatchOriginalArticleText(
        string articleText)
    {
        IReadOnlyList<DuplicateWikilinkResult> results =
            CreateAnalyzer().Analyze(articleText);

        Assert.That(results, Is.Not.Empty);

        foreach (DuplicateWikilinkResult result in results)
        {
            Assert.Multiple(() =>
            {
                Assert.That(
                    result.HasOccurrenceDetails,
                    Is.True);

                Assert.That(
                    result.Occurrences,
                    Has.Count.EqualTo(result.OccurrenceCount));

                Assert.That(
                    result.Occurrences.Select(
                        occurrence => occurrence.StartIndex),
                    Is.Ordered);
            });

            foreach (WikilinkOccurrence occurrence
                     in result.Occurrences)
            {
                Assert.That(
                    occurrence.StartIndex,
                    Is.GreaterThanOrEqualTo(0));

                Assert.That(
                    occurrence.Length,
                    Is.GreaterThanOrEqualTo(4));

                Assert.That(
                    occurrence.EndIndex,
                    Is.LessThanOrEqualTo(articleText.Length));

                Assert.That(
                    articleText.Substring(
                        occurrence.StartIndex,
                        occurrence.Length),
                    Is.EqualTo(occurrence.OriginalText));

                Assert.That(
                    articleText.Substring(
                        occurrence.TargetStartIndex,
                        occurrence.TargetLength),
                    Is.EqualTo(occurrence.OriginalTarget));
            }
        }
    }

    #endregion

    #region Structured extraction improvements

    [Test]
    public void Analyze_PreservesNestedWikilinkLocations()
    {
        const string articleText =
            "[[File:Example.jpg|thumb|[[Example]]]] " +
            "[[Example]]";

        DuplicateWikilinkResult result =
            CreateAnalyzer().Analyze(articleText)
                .Single(item => item.TargetTitle == "Example");

        Assert.Multiple(() =>
        {
            Assert.That(
                result.OccurrenceCount,
                Is.EqualTo(2));

            Assert.That(
                result.Occurrences[0].IsNested,
                Is.True);

            Assert.That(
                result.Occurrences[1].IsNested,
                Is.False);

            Assert.That(
                result.Occurrences[0].OriginalText,
                Is.EqualTo("[[Example]]"));

            Assert.That(
                result.Occurrences[1].OriginalText,
                Is.EqualTo("[[Example]]"));

            Assert.That(
                result.Occurrences[0].StartIndex,
                Is.EqualTo(
                    articleText.IndexOf(
                        "[[Example]]",
                        StringComparison.Ordinal)));

            Assert.That(
                result.Occurrences[1].StartIndex,
                Is.EqualTo(
                    articleText.LastIndexOf(
                        "[[Example]]",
                        StringComparison.Ordinal)));
        });
    }

    [TestCase("<source>[[Example]]</source>")]
    [TestCase("<syntaxhighlight>[[Example]]</syntaxhighlight>")]
    [TestCase("<imagemap>[[Example]]</imagemap>")]
    public void Analyze_ExcludesAdditionalProtectedContent(
        string protectedContent)
    {
        string articleText =
            "[[Example]] " + protectedContent;

        Assert.That(
            CreateAnalyzer().Analyze(articleText),
            Is.Empty);
    }

    [Test]
    public void Analyze_PreservesUnprotectedLocations()
    {
        const string articleText =
            "<!-- [[Example]] --> " +
            "[[Example]] " +
            "<nowiki>[[Example]]</nowiki> " +
            "[[Example]]";

        DuplicateWikilinkResult result =
            CreateAnalyzer().Analyze(articleText).Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.OccurrenceCount,
                Is.EqualTo(2));

            Assert.That(
                result.Occurrences[0].StartIndex,
                Is.EqualTo(
                    "<!-- [[Example]] --> ".Length));

            Assert.That(
                result.Occurrences[1].StartIndex,
                Is.EqualTo(
                    articleText.LastIndexOf(
                        "[[Example]]",
                        StringComparison.Ordinal)));
        });
    }

    #endregion
}