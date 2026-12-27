using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Twain.Core;
using Twain.Core.Parse.Wikilinks;

namespace Twain.Tests.Wikilinks;

[TestFixture]
public sealed class DuplicateWikilinkDetectionTests
{
    [TestCase("")]
    [TestCase("Article without wikilinks.")]
    [TestCase("[[Example]]")]
    [TestCase("[[Example]] [[Another]]")]
    public void GetDuplicateWikilinks_NoDuplicates_ReturnsEmpty(
        string text)
    {
        Assert.That(
            Tools.GetDuplicateWikilinks(text),
            Is.Empty);
    }

    [Test]
    public void GetDuplicateWikilinks_ReturnsStructuredResult()
    {
        IReadOnlyList<DuplicateWikilinkResult> results =
            Tools.GetDuplicateWikilinks(
                "[[Example]] [[Example]] [[Example]]");

        Assert.That(results, Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                results[0].TargetTitle,
                Is.EqualTo("Example"));

            Assert.That(
                results[0].OccurrenceCount,
                Is.EqualTo(3));

            Assert.That(
                results[0].RedundantOccurrenceCount,
                Is.EqualTo(2));
        });
    }

    [Test]
    public void GetDuplicateWikilinks_GroupsPipedLinks()
    {
        IReadOnlyList<DuplicateWikilinkResult> results =
            Tools.GetDuplicateWikilinks(
                "[[Example]] [[Example|display text]]");

        Assert.That(results, Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                results[0].TargetTitle,
                Is.EqualTo("Example"));

            Assert.That(
                results[0].OccurrenceCount,
                Is.EqualTo(2));
        });
    }

    [Test]
    public void GetDuplicateWikilinks_PreservesParentheses()
    {
        IReadOnlyList<DuplicateWikilinkResult> results =
            Tools.GetDuplicateWikilinks(
                "[[Mercury (planet)]] " +
                "[[Mercury (planet)|Mercury]]");

        Assert.That(results, Has.Count.EqualTo(1));

        Assert.That(
            results[0].TargetTitle,
            Is.EqualTo("Mercury (planet)"));
    }

    [Test]
    public void GetDuplicateWikilinks_PreservesNumericParentheses()
    {
        IReadOnlyList<DuplicateWikilinkResult> results =
            Tools.GetDuplicateWikilinks(
                "[[Example (2)]] [[Example (2)]]");

        Assert.That(results, Has.Count.EqualTo(1));

        Assert.That(
            results[0].TargetTitle,
            Is.EqualTo("Example (2)"));
    }

    [Test]
    public void GetDuplicateWikilinks_ReturnsMultipleTargets()
    {
        IReadOnlyList<DuplicateWikilinkResult> results =
            Tools.GetDuplicateWikilinks(
                "[[Zebra]] [[Apple]] [[Zebra]] " +
                "[[Apple]] [[Apple]]");

        Assert.That(results, Has.Count.EqualTo(2));

        Assert.Multiple(() =>
        {
            Assert.That(
                results[0].TargetTitle,
                Is.EqualTo("Apple"));

            Assert.That(
                results[0].OccurrenceCount,
                Is.EqualTo(3));

            Assert.That(
                results[1].TargetTitle,
                Is.EqualTo("Zebra"));

            Assert.That(
                results[1].OccurrenceCount,
                Is.EqualTo(2));
        });
    }

    [TestCase("[[Example]] <!-- [[Example]] -->")]
    [TestCase("[[Example]] <nowiki>[[Example]]</nowiki>")]
    public void GetDuplicateWikilinks_IgnoresProtectedLinks(
        string text)
    {
        Assert.That(
            Tools.GetDuplicateWikilinks(text),
            Is.Empty);
    }

    [Test]
    public void GetDuplicateWikilinks_CountsOnlyUnprotectedLinks()
    {
        IReadOnlyList<DuplicateWikilinkResult> results =
            Tools.GetDuplicateWikilinks(
                "[[Example]] [[Example]] " +
                "<!-- [[Example]] -->");

        Assert.That(results, Has.Count.EqualTo(1));

        Assert.That(
            results[0].OccurrenceCount,
            Is.EqualTo(2));
    }

    [Test]
    public void GetDuplicateWikilinks_RepeatedCallsAreConsistent()
    {
        const string text =
            "[[Example]] [[Example]] " +
            "<!-- [[Example]] -->";

        for (int index = 0; index < 3; index++)
        {
            IReadOnlyList<DuplicateWikilinkResult> results =
                Tools.GetDuplicateWikilinks(text);

            Assert.That(results, Has.Count.EqualTo(1));

            Assert.That(
                results[0].OccurrenceCount,
                Is.EqualTo(2));
        }
    }

    [Test]
    public void DuplicateWikiLinks_PreservesLegacyFormat()
    {
        List<string> results =
            Tools.DuplicateWikiLinks(
                "[[Mercury (planet)]] " +
                "[[Mercury (planet)]]");

        Assert.That(
            results,
            Is.EqualTo(new[]
            {
                "Mercury (planet) (2)"
            }));
    }

    [Test]
    public void DuplicateWikiLinks_MatchesStructuredResults()
    {
        const string text =
            "[[Apple]] [[Apple]] [[Apple]] " +
            "[[Zebra]] [[Zebra]]";

        string[] expected =
            Tools.GetDuplicateWikilinks(text)
                .Select(result =>
                    $"{result.TargetTitle} ({result.OccurrenceCount})")
                .ToArray();

        Assert.That(
            Tools.DuplicateWikiLinks(text),
            Is.EquivalentTo(expected));
    }

    [Test]
    public void GetDuplicateWikiLinkLocations_SupportsParentheses()
    {
        const string text =
            "[[Mercury (planet)]] and [[Mercury (planet)]]";

        Dictionary<int, int> locations =
            Tools.GetDuplicateWikiLinkLocations(
                text,
                "Mercury (planet)");

        Assert.That(locations, Has.Count.EqualTo(2));
    }

    [Test]
    public void GetDuplicateWikilinks_IncludesOccurrenceDetails()
    {
        const string text =
            "[[Example]] and [[Example|Display]]";

        DuplicateWikilinkResult result =
            Tools.GetDuplicateWikilinks(text).Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.HasOccurrenceDetails,
                Is.True);

            Assert.That(
                result.Occurrences,
                Has.Count.EqualTo(2));

            Assert.That(
                result.Occurrences[0].OriginalText,
                Is.EqualTo("[[Example]]"));

            Assert.That(
                result.Occurrences[1].OriginalText,
                Is.EqualTo("[[Example|Display]]"));
        });
    }

    [Test]
    public void GetDuplicateWikilinks_IncludesNestedOccurrences()
    {
        const string text =
            "[[File:Example.jpg|thumb|[[Example]]]] " +
            "[[Example]]";

        DuplicateWikilinkResult result =
            Tools.GetDuplicateWikilinks(text)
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
        });
    }

    [TestCase("<source>[[Example]]</source>")]
    [TestCase("<syntaxhighlight>[[Example]]</syntaxhighlight>")]
    [TestCase("<imagemap>[[Example]]</imagemap>")]
    public void GetDuplicateWikilinks_ExcludesAdditionalProtectedContent(
        string protectedContent)
    {
        string text = "[[Example]] " + protectedContent;

        Assert.That(
            Tools.GetDuplicateWikilinks(text),
            Is.Empty);
    }

    [Test]
    public void GetDuplicateWikiLinkLocations_IncludesNestedOccurrences()
    {
        const string text =
            "[[File:Example.jpg|thumb|[[Example]]]] " +
            "[[Example]]";

        Dictionary<int, int> locations =
            Tools.GetDuplicateWikiLinkLocations(
                text,
                "Example");

        Assert.Multiple(() =>
        {
            Assert.That(locations, Has.Count.EqualTo(2));

            Assert.That(
                locations.Keys,
                Is.EquivalentTo(new[]
                {
                text.IndexOf(
                    "[[Example]]",
                    System.StringComparison.Ordinal),

                text.LastIndexOf(
                    "[[Example]]",
                    System.StringComparison.Ordinal)
                }));

            Assert.That(
                locations.Values,
                Is.All.EqualTo("[[Example]]".Length));
        });
    }

    [TestCase("<!-- [[Example]] -->")]
    [TestCase("<nowiki>[[Example]]</nowiki>")]
    [TestCase("<source>[[Example]]</source>")]
    [TestCase("<syntaxhighlight>[[Example]]</syntaxhighlight>")]
    [TestCase("<imagemap>[[Example]]</imagemap>")]
    public void GetDuplicateWikiLinkLocations_ExcludesProtectedContent(
        string protectedContent)
    {
        string text =
            "[[Example]] " +
            protectedContent +
            " [[Example]]";

        Dictionary<int, int> locations =
            Tools.GetDuplicateWikiLinkLocations(
                text,
                "Example");

        Assert.Multiple(() =>
        {
            Assert.That(locations, Has.Count.EqualTo(2));

            Assert.That(
                locations.Keys,
                Is.EquivalentTo(new[]
                {
                0,
                text.LastIndexOf(
                    "[[Example]]",
                    System.StringComparison.Ordinal)
                }));
        });
    }

    [TestCase("")]
    [TestCase("Article without wikilinks.")]
    [TestCase("[[Example]]")]
    [TestCase("[[Another]] [[Another]]")]
    public void GetDuplicateWikiLinkLocations_NoMatchingDuplicate_ReturnsEmpty(
        string text)
    {
        Assert.That(
            Tools.GetDuplicateWikiLinkLocations(
                text,
                "Example"),
            Is.Empty);
    }

    [TestCase("")]
    [TestCase(null)]
    public void GetDuplicateWikiLinkLocations_InvalidTarget_ReturnsEmpty(
        string? target)
    {
        Assert.That(
            Tools.GetDuplicateWikiLinkLocations(
                "[[Example]] [[Example]]",
                target!),
            Is.Empty);
    }

    [Test]
    public void GetDuplicateWikiLinkLocations_PreservesUtf16Offsets()
    {
        const string text =
            "😀 [[Example]] and 😀 [[Example|Display]]";

        Dictionary<int, int> locations =
            Tools.GetDuplicateWikiLinkLocations(
                text,
                "Example");

        Assert.That(locations, Has.Count.EqualTo(2));

        string[] extractedLinks =
            locations
                .OrderBy(location => location.Key)
                .Select(location =>
                    text.Substring(
                        location.Key,
                        location.Value))
                .ToArray();

        Assert.That(
            extractedLinks,
            Is.EqualTo(new[]
            {
            "[[Example]]",
            "[[Example|Display]]"
            }));
    }

    [Test]
    public void GetDuplicateWikiLinkLocations_PreservesSectionGrouping()
    {
        const string text =
            "[[Example#History]] " +
            "[[Example#Geography]] " +
            "[[Example#History|History]]";

        Dictionary<int, int> locations =
            Tools.GetDuplicateWikiLinkLocations(
                text,
                "Example#History");

        Assert.That(locations, Has.Count.EqualTo(2));

        Assert.That(
            locations
                .OrderBy(location => location.Key)
                .Select(location =>
                    text.Substring(
                        location.Key,
                        location.Value)),
            Is.EqualTo(new[]
            {
            "[[Example#History]]",
            "[[Example#History|History]]"
            }));
    }
}