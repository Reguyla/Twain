using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Collections.Generic;

namespace Twain.UI.Wikilinks;

/// <summary>
/// Manages wikilink information for the current article.
/// </summary>
public sealed class WikilinkManagementViewModel : ObservableObject
{
    /// <summary>
    /// Gets the duplicate wikilinks detected in the current article.
    /// </summary>
    public ObservableCollection<string> DuplicateWikilinks { get; } = [];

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
    /// Updates the duplicate wikilinks for the current article.
    /// </summary>
    public void UpdateDuplicateWikilinks(
        IEnumerable<string> duplicateWikilinks)
    {
        ArgumentNullException.ThrowIfNull(duplicateWikilinks);

        DuplicateWikilinks.Clear();

        foreach (string duplicateWikilink in duplicateWikilinks)
        {
            DuplicateWikilinks.Add(duplicateWikilink);
        }
    }

    /// <summary>
    /// Clears the wikilink information for the current article.
    /// </summary>
    public void Clear()
    {
        DuplicateWikilinks.Clear();
    }
}