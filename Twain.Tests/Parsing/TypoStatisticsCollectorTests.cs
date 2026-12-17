using System;
using System.Linq;
using NUnit.Framework;
using Twain.Core.Parse;

namespace Twain.Tests.Parse;

[TestFixture]
public class TypoStatisticsCollectorTests
{
    /// <summary>
    /// Creates statistics for an individual typo rule.
    /// </summary>
    private static TypoStat CreateStatistic(
        string find = "teh",
        string replace = "the",
        int total = 1,
        int selfMatches = 0,
        int falsePositives = 0)
    {
        return new TypoStat(find, replace)
        {
            Total = total,
            SelfMatches = selfMatches,
            FalsePositives = falsePositives
        };
    }

    [Test]
    public void NewCollector_HasEmptyStatistics()
    {
        TypoStatisticsCollector collector = new();

        Assert.Multiple(() =>
        {
            Assert.That(
                collector.CurrentArticleStatistics,
                Is.Empty);

            Assert.That(
                collector.OverallStatistics,
                Is.Empty);

            Assert.That(collector.Pages, Is.Zero);
            Assert.That(collector.Saves, Is.Zero);
            Assert.That(collector.SkippedPages, Is.Zero);
            Assert.That(collector.TotalTypos, Is.Zero);
            Assert.That(collector.SelfMatches, Is.Zero);
            Assert.That(collector.FalsePositives, Is.Zero);
            Assert.That(collector.SkippedCorrections, Is.Zero);
            Assert.That(collector.SavedCorrections, Is.Zero);
            Assert.That(collector.TyposPerSave, Is.Zero);
        });
    }

    [Test]
    public void RecordArticle_RecordsSavedArticle()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [CreateStatistic(total: 3)],
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(collector.Pages, Is.EqualTo(1));
            Assert.That(collector.Saves, Is.EqualTo(1));
            Assert.That(collector.SkippedPages, Is.Zero);
            Assert.That(collector.TotalTypos, Is.EqualTo(3));
            Assert.That(collector.SavedCorrections, Is.EqualTo(3));
            Assert.That(collector.TyposPerSave, Is.EqualTo(3.0));

            Assert.That(
                collector.CurrentArticleStatistics,
                Has.Count.EqualTo(1));

            Assert.That(
                collector.OverallStatistics,
                Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void RecordArticle_RecordsSkippedArticle()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [CreateStatistic(total: 3)],
            saved: false,
            skipped: true);

        Assert.Multiple(() =>
        {
            Assert.That(collector.Pages, Is.EqualTo(1));
            Assert.That(collector.Saves, Is.Zero);
            Assert.That(collector.SkippedPages, Is.EqualTo(1));
            Assert.That(collector.TotalTypos, Is.EqualTo(3));
            Assert.That(collector.SkippedCorrections, Is.EqualTo(3));
            Assert.That(collector.FalsePositives, Is.Zero);
            Assert.That(collector.SavedCorrections, Is.Zero);
            Assert.That(collector.TyposPerSave, Is.Zero);
        });
    }

    [Test]
    public void RecordArticle_AccumulatesMatchingRules()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [CreateStatistic(total: 2)],
            saved: true,
            skipped: false);

        collector.RecordArticle(
            [CreateStatistic(total: 3)],
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(
                collector.OverallStatistics,
                Has.Count.EqualTo(1));

            Assert.That(
                collector.OverallStatistics.Single().Total,
                Is.EqualTo(5));

            Assert.That(collector.Pages, Is.EqualTo(2));
            Assert.That(collector.Saves, Is.EqualTo(2));
            Assert.That(collector.TotalTypos, Is.EqualTo(5));
            Assert.That(collector.TyposPerSave, Is.EqualTo(2.5));
        });
    }

    [Test]
    public void RecordArticle_GroupsDuplicateRulesWithinArticle()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [
                CreateStatistic(total: 2),
                CreateStatistic(total: 3)
            ],
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(
                collector.CurrentArticleStatistics,
                Has.Count.EqualTo(1));

            Assert.That(
                collector.CurrentArticleStatistics.Single().Total,
                Is.EqualTo(5));

            Assert.That(
                collector.OverallStatistics,
                Has.Count.EqualTo(1));

            Assert.That(collector.TotalTypos, Is.EqualTo(5));
            Assert.That(collector.Pages, Is.EqualTo(1));
        });
    }

    [Test]
    public void RecordArticle_DifferentFindPatternsRemainSeparate()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [
                CreateStatistic("teh", "the"),
                CreateStatistic("hte", "the")
            ],
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(
                collector.OverallStatistics,
                Has.Count.EqualTo(2));

            Assert.That(collector.TotalTypos, Is.EqualTo(2));
        });
    }

    [Test]
    public void RecordArticle_DifferentReplacementsRemainSeparate()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [
                CreateStatistic("example", "first"),
                CreateStatistic("example", "second")
            ],
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(
                collector.OverallStatistics,
                Has.Count.EqualTo(2));

            Assert.That(collector.TotalTypos, Is.EqualTo(2));
        });
    }

    [Test]
    public void RecordArticle_ReplacesCurrentArticleStatistics()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [CreateStatistic("teh", "the")],
            saved: true,
            skipped: false);

        collector.RecordArticle(
            [CreateStatistic("recieve", "receive")],
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(
                collector.CurrentArticleStatistics,
                Has.Count.EqualTo(1));

            Assert.That(
                collector.CurrentArticleStatistics.Single().Find,
                Is.EqualTo("recieve"));

            Assert.That(
                collector.OverallStatistics,
                Has.Count.EqualTo(2));
        });
    }

    [Test]
    public void RecordArticle_AccountsForSelfMatches()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [
                CreateStatistic(
                    total: 5,
                    selfMatches: 2)
            ],
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(collector.TotalTypos, Is.EqualTo(5));
            Assert.That(collector.SelfMatches, Is.EqualTo(2));
            Assert.That(collector.SavedCorrections, Is.EqualTo(3));
            Assert.That(collector.TyposPerSave, Is.EqualTo(3.0));
        });
    }

    [Test]
    public void RecordArticle_AccountsForFalsePositives()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [
                CreateStatistic(
                    total: 5,
                    selfMatches: 1,
                    falsePositives: 2)
            ],
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(collector.TotalTypos, Is.EqualTo(5));
            Assert.That(collector.SelfMatches, Is.EqualTo(1));
            Assert.That(collector.FalsePositives, Is.EqualTo(2));
            Assert.That(collector.SavedCorrections, Is.EqualTo(2));
            Assert.That(collector.TyposPerSave, Is.EqualTo(2.0));
        });
    }

    [Test]
    public void RecordArticle_SkippedCorrectionsExcludeSelfMatchesAndFalsePositives()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [
                CreateStatistic(
                    total: 6,
                    selfMatches: 2,
                    falsePositives: 1)
            ],
            saved: false,
            skipped: true);

        Assert.Multiple(() =>
        {
            Assert.That(collector.TotalTypos, Is.EqualTo(6));
            Assert.That(collector.SelfMatches, Is.EqualTo(2));
            Assert.That(collector.FalsePositives, Is.EqualTo(1));
            Assert.That(collector.SkippedCorrections, Is.EqualTo(3));
            Assert.That(collector.SavedCorrections, Is.Zero);
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public void RecordArticle_SkippedStatisticsAreIndependentOfRecordingOrder(
        bool skipFirst)
    {
        TypoStatisticsCollector collector = new();

        if (skipFirst)
        {
            collector.RecordArticle(
                [CreateStatistic(total: 3)],
                saved: false,
                skipped: true);

            collector.RecordArticle(
                [CreateStatistic(total: 2)],
                saved: true,
                skipped: false);
        }
        else
        {
            collector.RecordArticle(
                [CreateStatistic(total: 2)],
                saved: true,
                skipped: false);

            collector.RecordArticle(
                [CreateStatistic(total: 3)],
                saved: false,
                skipped: true);
        }

        Assert.Multiple(() =>
        {
            Assert.That(collector.Pages, Is.EqualTo(2));
            Assert.That(collector.Saves, Is.EqualTo(1));
            Assert.That(collector.SkippedPages, Is.EqualTo(1));
            Assert.That(collector.TotalTypos, Is.EqualTo(5));
            Assert.That(collector.SkippedCorrections, Is.EqualTo(3));
            Assert.That(collector.SavedCorrections, Is.EqualTo(2));
            Assert.That(collector.FalsePositives, Is.Zero);
            Assert.That(collector.TyposPerSave, Is.EqualTo(2.0));
        });
    }

    [Test]
    public void RecordArticle_DoesNotModifyInputStatistics()
    {
        TypoStatisticsCollector collector = new();

        TypoStat statistic = CreateStatistic(
            total: 5,
            selfMatches: 1,
            falsePositives: 1);

        collector.RecordArticle(
            [statistic],
            saved: false,
            skipped: true);

        collector.RecordArticle(
            [CreateStatistic(total: 2)],
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(statistic.Total, Is.EqualTo(5));
            Assert.That(statistic.SelfMatches, Is.EqualTo(1));
            Assert.That(statistic.FalsePositives, Is.EqualTo(1));
        });
    }

    [Test]
    public void RecordArticle_InputChangesDoNotAffectCollectedStatistics()
    {
        TypoStatisticsCollector collector = new();

        TypoStat statistic = CreateStatistic(total: 3);

        collector.RecordArticle(
            [statistic],
            saved: true,
            skipped: false);

        statistic.Total = 100;
        statistic.SelfMatches = 50;
        statistic.FalsePositives = 25;

        Assert.Multiple(() =>
        {
            Assert.That(collector.TotalTypos, Is.EqualTo(3));
            Assert.That(collector.SelfMatches, Is.Zero);
            Assert.That(collector.FalsePositives, Is.Zero);
            Assert.That(collector.SavedCorrections, Is.EqualTo(3));
        });
    }

    [Test]
    public void OverallStatistics_PreviousSnapshotRemainsUnchanged()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [CreateStatistic(total: 2)],
            saved: true,
            skipped: false);

        var snapshot = collector.OverallStatistics;

        collector.RecordArticle(
            [CreateStatistic(total: 3)],
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(
                snapshot.Single().Total,
                Is.EqualTo(2));

            Assert.That(
                collector.OverallStatistics.Single().Total,
                Is.EqualTo(5));
        });
    }

    [Test]
    public void RecordArticle_NullStatisticsAreNotCounted()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [CreateStatistic()],
            saved: true,
            skipped: false);

        collector.RecordArticle(
            null,
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(
                collector.CurrentArticleStatistics,
                Is.Empty);

            Assert.That(
                collector.OverallStatistics,
                Has.Count.EqualTo(1));

            Assert.That(collector.Pages, Is.EqualTo(1));
            Assert.That(collector.Saves, Is.EqualTo(1));
            Assert.That(collector.TotalTypos, Is.EqualTo(1));
        });
    }

    [Test]
    public void RecordArticle_EmptyStatisticsStillCountProcessedArticle()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            Array.Empty<TypoStat>(),
            saved: true,
            skipped: false);

        Assert.Multiple(() =>
        {
            Assert.That(collector.Pages, Is.EqualTo(1));
            Assert.That(collector.Saves, Is.EqualTo(1));
            Assert.That(collector.TotalTypos, Is.Zero);
            Assert.That(collector.TyposPerSave, Is.Zero);

            Assert.That(
                collector.OverallStatistics,
                Is.Empty);
        });
    }

    [TestCase(true, true)]
    [TestCase(false, false)]
    public void RecordArticle_RejectsInvalidCompletionState(
        bool saved,
        bool skipped)
    {
        TypoStatisticsCollector collector = new();

        Assert.Throws<ArgumentException>(() =>
            collector.RecordArticle(
                [CreateStatistic()],
                saved,
                skipped));

        Assert.That(collector.Pages, Is.Zero);
    }

    [TestCase(3, 3, true)]
    [TestCase(3, 2, false)]
    [TestCase(3, 0, false)]
    [TestCase(0, 0, false)]
    public void TypoRuleStatistics_IdentifiesSelfMatchOnlyRules(
        int total,
        int selfMatches,
        bool expected)
    {
        TypoRuleStatistics statistic = new(
            "example",
            "example",
            total,
            selfMatches,
            0,
            0);

        Assert.That(
            statistic.IsSelfMatchOnly,
            Is.EqualTo(expected));
    }

    [Test]
    public void ClearCurrentArticle_PreservesOverallStatistics()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [CreateStatistic(total: 3)],
            saved: true,
            skipped: false);

        collector.ClearCurrentArticle();

        Assert.Multiple(() =>
        {
            Assert.That(
                collector.CurrentArticleStatistics,
                Is.Empty);

            Assert.That(
                collector.OverallStatistics,
                Has.Count.EqualTo(1));

            Assert.That(collector.Pages, Is.EqualTo(1));
            Assert.That(collector.Saves, Is.EqualTo(1));
            Assert.That(collector.TotalTypos, Is.EqualTo(3));
        });
    }

    [Test]
    public void Clear_ResetsAllStatistics()
    {
        TypoStatisticsCollector collector = new();

        collector.RecordArticle(
            [
                CreateStatistic(
                    total: 5,
                    selfMatches: 1,
                    falsePositives: 1)
            ],
            saved: true,
            skipped: false);

        collector.RecordArticle(
            [CreateStatistic(total: 2)],
            saved: false,
            skipped: true);

        collector.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(
                collector.CurrentArticleStatistics,
                Is.Empty);

            Assert.That(
                collector.OverallStatistics,
                Is.Empty);

            Assert.That(collector.Pages, Is.Zero);
            Assert.That(collector.Saves, Is.Zero);
            Assert.That(collector.SkippedPages, Is.Zero);
            Assert.That(collector.TotalTypos, Is.Zero);
            Assert.That(collector.SelfMatches, Is.Zero);
            Assert.That(collector.FalsePositives, Is.Zero);
            Assert.That(collector.SkippedCorrections, Is.Zero);
            Assert.That(collector.SavedCorrections, Is.Zero);
            Assert.That(collector.TyposPerSave, Is.Zero);
        });
    }
}