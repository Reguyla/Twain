using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Globalization;
using Twain.Core.Parse;

namespace Twain.UI.Wikilinks;

/// <summary>
/// Manages wikilink information for the current article.
/// </summary>
public sealed class WikilinkManagementViewModel : ObservableObject
{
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
    /// Converts a legacy formatted duplicate wikilink entry
    /// into a structured item.
    /// </summary>
    private static DuplicateWikilinkItem? ParseDuplicateWikilink(
        string entry)
    {
        if (string.IsNullOrWhiteSpace(entry))
            return null;

        int countIndex = entry.LastIndexOf(
            " (", StringComparison.Ordinal);

        if (countIndex <= 0 ||
            !entry.EndsWith(")", StringComparison.Ordinal))
        {
            return null;
        }

        string targetTitle = entry[..countIndex];

        string countText = entry[(countIndex + 2)..^1];

        if (string.IsNullOrWhiteSpace(targetTitle))
            return null;

        if (!int.TryParse(
                countText,
                NumberStyles.Integer,
                CultureInfo.CurrentCulture,
                out int occurrenceCount) ||
            occurrenceCount < 2)
        {
            return null;
        }

        return new DuplicateWikilinkItem(
            targetTitle,
            occurrenceCount);
    }

    /// <summary>
    /// Clears the wikilink information for the current article.
    /// </summary>
    public void Clear()
    {
        DuplicateWikilinks.Clear();
    }
}