using System;
using System.Collections.Generic;
using System.Linq;

namespace Twain.Core.Parse;

/// <summary>
/// Represents an immutable snapshot of statistics for an individual
/// regular-expression typo correction rule.
/// </summary>
/// <param name="Find">The regular-expression search pattern.</param>
/// <param name="Replace">The replacement expression.</param>
/// <param name="Total">The total number of matches.</param>
/// <param name="SelfMatches">The number of matches producing no change.</param>
/// <param name="FalsePositives">The number of identified false positives.</param>
/// <param name="SkippedCorrections">
/// The number of otherwise applicable corrections on skipped articles.
/// </param>
public sealed record TypoRuleStatistics(
    string Find,
    string Replace,
    int Total,
    int SelfMatches,
    int FalsePositives,
    int SkippedCorrections)
{
    /// <summary>
    /// Gets the number of applicable corrections before accounting
    /// for skipped articles.
    /// </summary>
    public int ApplicableCorrections =>
        Math.Max(
            0,
            Total - SelfMatches - FalsePositives);

    /// <summary>
    /// Gets the number of applicable corrections associated with
    /// saved articles.
    /// </summary>
    public int SavedCorrections =>
        Math.Max(
            0,
            ApplicableCorrections - SkippedCorrections);

    /// <summary>
    /// Indicates whether every match produced no text change.
    /// </summary>
    public bool IsSelfMatchOnly =>
        Total > 0 &&
        Total == SelfMatches;
}

/// <summary>
/// Collects per-article and cumulative regular-expression typo
/// correction statistics independently of the user interface.
/// </summary>
/// <remarks>
/// Statistics are grouped by both the search pattern and replacement
/// expression. Input statistics are copied into immutable records
/// rather than modified or retained by reference.
///
/// The caller is responsible for recording each article once after
/// its final save or skip outcome has been determined.
///
/// This collector is intended to be owned by a single processing
/// session and accessed serially.
/// </remarks>
public sealed class TypoStatisticsCollector
{
    private readonly Dictionary<
        (string Find, string Replace),
        TypoRuleStatistics> _overallStatistics = new();

    private IReadOnlyList<TypoRuleStatistics> _currentArticleStatistics =
        Array.Empty<TypoRuleStatistics>();

    /// <summary>
    /// Gets the statistics for the most recently recorded article.
    /// </summary>
    public IReadOnlyList<TypoRuleStatistics> CurrentArticleStatistics =>
        _currentArticleStatistics;

    /// <summary>
    /// Gets a snapshot of the cumulative statistics for all
    /// recorded articles.
    /// </summary>
    public IReadOnlyList<TypoRuleStatistics> OverallStatistics =>
        _overallStatistics.Values.ToList().AsReadOnly();

    /// <summary>
    /// Gets the number of articles for which typo processing
    /// statistics have been recorded.
    /// </summary>
    public int Pages { get; private set; }

    /// <summary>
    /// Gets the number of recorded articles successfully saved.
    /// </summary>
    public int Saves { get; private set; }

    /// <summary>
    /// Gets the number of recorded articles that were skipped.
    /// </summary>
    public int SkippedPages { get; private set; }

    /// <summary>
    /// Gets the total number of typo-rule matches.
    /// </summary>
    public int TotalTypos =>
        _overallStatistics.Values.Sum(
            statistic => statistic.Total);

    /// <summary>
    /// Gets the number of matches that produced no text change.
    /// </summary>
    public int SelfMatches =>
        _overallStatistics.Values.Sum(
            statistic => statistic.SelfMatches);

    /// <summary>
    /// Gets the number of identified false positives.
    /// </summary>
    public int FalsePositives =>
        _overallStatistics.Values.Sum(
            statistic => statistic.FalsePositives);

    /// <summary>
    /// Gets the number of applicable corrections on skipped articles.
    /// </summary>
    public int SkippedCorrections =>
        _overallStatistics.Values.Sum(
            statistic => statistic.SkippedCorrections);

    /// <summary>
    /// Gets the number of applicable corrections associated with
    /// successfully saved articles.
    /// </summary>
    public int SavedCorrections =>
        _overallStatistics.Values.Sum(
            statistic => statistic.SavedCorrections);

    /// <summary>
    /// Gets the average number of applicable typo corrections
    /// per successfully saved article.
    /// </summary>
    public double TyposPerSave =>
        Saves == 0
            ? 0.0
            : (double)SavedCorrections / Saves;

    /// <summary>
    /// Records the typo statistics and final processing outcome
    /// for an article.
    /// </summary>
    /// <param name="statistics">
    /// The statistics produced by typo processing. A null value
    /// indicates that typo processing statistics are unavailable.
    /// An empty collection indicates that no typo matches were found.
    /// </param>
    /// <param name="saved">
    /// Whether the article was successfully saved.
    /// </param>
    /// <param name="skipped">
    /// Whether the article was skipped.
    /// </param>
    public void RecordArticle(
        IEnumerable<TypoStat>? statistics,
        bool saved,
        bool skipped)
    {
        if (saved == skipped)
        {
            throw new ArgumentException(
                "The article must be either saved or skipped.");
        }

        if (statistics is null)
        {
            ClearCurrentArticle();
            return;
        }

        Dictionary<
            (string Find, string Replace),
            TypoRuleStatistics> articleStatistics = new();

        foreach (TypoStat statistic in statistics)
        {
            int skippedCorrections =
                skipped
                    ? Math.Max(
                        0,
                        statistic.Total -
                        statistic.SelfMatches -
                        statistic.FalsePositives)
                    : 0;

            TypoRuleStatistics snapshot = new(
                statistic.Find,
                statistic.Replace,
                statistic.Total,
                statistic.SelfMatches,
                statistic.FalsePositives,
                skippedCorrections);

            AddStatistics(
                articleStatistics,
                snapshot);
        }

        _currentArticleStatistics =
            articleStatistics.Values.ToList().AsReadOnly();

        foreach (TypoRuleStatistics statistic in
            _currentArticleStatistics)
        {
            AddStatistics(
                _overallStatistics,
                statistic);
        }

        Pages++;

        if (saved)
            Saves++;

        if (skipped)
            SkippedPages++;
    }

    /// <summary>
    /// Adds or accumulates statistics for a typo rule.
    /// </summary>
    private static void AddStatistics(
        Dictionary<
            (string Find, string Replace),
            TypoRuleStatistics> destination,
        TypoRuleStatistics statistic)
    {
        var key = (
            statistic.Find,
            statistic.Replace);

        if (destination.TryGetValue(
                key,
                out TypoRuleStatistics? existing))
        {
            destination[key] = existing with
            {
                Total =
                    existing.Total +
                    statistic.Total,

                SelfMatches =
                    existing.SelfMatches +
                    statistic.SelfMatches,

                FalsePositives =
                    existing.FalsePositives +
                    statistic.FalsePositives,

                SkippedCorrections =
                    existing.SkippedCorrections +
                    statistic.SkippedCorrections
            };
        }
        else
        {
            destination.Add(
                key,
                statistic);
        }
    }

    /// <summary>
    /// Clears the current article statistics without affecting
    /// the cumulative processing statistics.
    /// </summary>
    public void ClearCurrentArticle()
    {
        _currentArticleStatistics =
            Array.Empty<TypoRuleStatistics>();
    }

    /// <summary>
    /// Clears all current article and cumulative processing statistics.
    /// </summary>
    public void Clear()
    {
        ClearCurrentArticle();

        _overallStatistics.Clear();

        Pages = 0;
        Saves = 0;
        SkippedPages = 0;
    }
}