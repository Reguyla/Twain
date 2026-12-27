using NUnit.Framework;
using Twain.Core;

namespace Twain.Tests.Wikilinks;

[TestFixture]
public sealed class ArticleStatisticsWikilinkTests
{
    [Test]
    public void ArticleStatistics_DefaultDuplicateResults_AreEmpty()
    {
        ArticleStatistics statistics = new();

        Assert.That(
            statistics.DuplicateWikilinks,
            Is.Empty);
    }

    [Test]
    public void Calculate_ReturnsStructuredDuplicateWikilinks()
    {
        ArticleStatistics statistics =
            ArticleStatisticsCalculator.Calculate(
                "[[Mercury (planet)]] " +
                "[[Mercury (planet)|Mercury]]");

        Assert.That(
            statistics.DuplicateWikilinks,
            Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                statistics.DuplicateWikilinks[0].TargetTitle,
                Is.EqualTo("Mercury (planet)"));

            Assert.That(
                statistics.DuplicateWikilinks[0].OccurrenceCount,
                Is.EqualTo(2));

            Assert.That(
                statistics.DuplicateWikilinks[0].RedundantOccurrenceCount,
                Is.EqualTo(1));
        });
    }

    [Test]
    public void Calculate_NoDuplicateWikilinks_ReturnsEmptyResults()
    {
        ArticleStatistics statistics =
            ArticleStatisticsCalculator.Calculate(
                "[[Example]] [[Another]]");

        Assert.That(
            statistics.DuplicateWikilinks,
            Is.Empty);
    }
}