using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using Twain.Core.Editing;
using Twain.Core.Parse.Wikilinks;

namespace Twain.UI.Wikilinks;

/// <summary>
/// Manages wikilink information for the current article.
/// </summary>
public sealed class WikilinkManagementViewModel : ObservableObject
{
    private ArticleWikilinkAnalysis? _articleWikilinkAnalysis;

    /// <summary>
    /// Gets the duplicate wikilinks detected in the current article.
    /// </summary>
    public ObservableCollection<DuplicateWikilinkItem>
        DuplicateWikilinks
    { get; } = [];

    /// <summary>
    /// Gets the number of distinct duplicate wikilink targets.
    /// </summary>
    public int DuplicateWikilinkCount =>
        DuplicateWikilinks.Count;

    /// <summary>
    /// Gets whether duplicate wikilinks are available.
    /// </summary>
    public bool HasDuplicateWikilinks =>
        DuplicateWikilinkCount > 0;

    /// <summary>
    /// Initializes the wikilink management view model.
    /// </summary>
    public WikilinkManagementViewModel()
    {
        DuplicateWikilinks.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(DuplicateWikilinkCount));
            OnPropertyChanged(nameof(HasDuplicateWikilinks));
        };
    }

    /// <summary>
    /// Gets the confirmed redlink occurrences from the
    /// current article wikilink analysis.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult> Redlinks =>
        _articleWikilinkAnalysis?.Redlinks
        ?? Array.Empty<WikilinkAnalysisResult>();

    /// <summary>
    /// Gets the number of distinct redlink targets.
    /// </summary>
    public int RedlinkCount =>
        _articleWikilinkAnalysis?.UniqueRedlinkTargetCount ?? 0;

    /// <summary>
    /// Gets the total number of redlink occurrences.
    /// </summary>
    public int RedlinkOccurrenceCount =>
        _articleWikilinkAnalysis?.RedlinkOccurrenceCount ?? 0;

    /// <summary>
    /// Gets whether confirmed redlinks are available.
    /// </summary>
    public bool HasRedlinks =>
        _articleWikilinkAnalysis?.HasRedlinks ?? false;

    /// <summary>
    /// Gets wikilink occurrences with observed redirect mappings.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult> Redirects =>
        _articleWikilinkAnalysis?.Redirects
        ?? Array.Empty<WikilinkAnalysisResult>();

    /// <summary>
    /// Gets the number of distinct redirect source titles.
    /// </summary>
    public int RedirectCount =>
        _articleWikilinkAnalysis?.UniqueRedirectSourceCount ?? 0;

    /// <summary>
    /// Gets the total number of redirected wikilink occurrences.
    /// </summary>
    public int RedirectOccurrenceCount =>
        _articleWikilinkAnalysis?.RedirectOccurrenceCount ?? 0;

    /// <summary>
    /// Gets whether redirect occurrences are available.
    /// </summary>
    public bool HasRedirects =>
        _articleWikilinkAnalysis?.HasRedirects ?? false;

    /// <summary>
    /// Updates the structured wikilink analysis displayed
    /// for the current article.
    /// </summary>
    /// <param name="analysis">
    /// The current article analysis, or null to clear
    /// destination analysis information.
    /// </param>
    public void UpdateWikilinkAnalysis(
        ArticleWikilinkAnalysis? analysis)
    {
        _articleWikilinkAnalysis = analysis;

        // Redlink information
        OnPropertyChanged(nameof(Redlinks));
        OnPropertyChanged(nameof(RedlinkCount));
        OnPropertyChanged(nameof(RedlinkOccurrenceCount));
        OnPropertyChanged(nameof(HasRedlinks));

        // Redirect information
        OnPropertyChanged(nameof(Redirects));
        OnPropertyChanged(nameof(RedirectCount));
        OnPropertyChanged(nameof(RedirectOccurrenceCount));
        OnPropertyChanged(nameof(HasRedirects));
    }

    /// <summary>
    /// Updates the duplicate wikilinks displayed for
    /// the current article using structured Core results.
    /// </summary>
    /// <param name="results">
    /// The duplicate wikilink results calculated by Core.
    /// </param>
    public void UpdateDuplicateWikilinks(
        IEnumerable<DuplicateWikilinkResult> results)
    {
        ArgumentNullException.ThrowIfNull(results);

        List<DuplicateWikilinkItem> items = new();

        foreach (DuplicateWikilinkResult result in results)
        {
            items.Add(
                new DuplicateWikilinkItem(
                    result.TargetTitle,
                    result.OccurrenceCount));
        }

        DuplicateWikilinks.Clear();

        foreach (DuplicateWikilinkItem item in items)
        {
            DuplicateWikilinks.Add(item);
        }
    }

    /// <summary>
    /// Clears the wikilink information for the current article.
    /// </summary>
    public void Clear()
    {
        DuplicateWikilinks.Clear();

        UpdateWikilinkAnalysis(null);
    }
}