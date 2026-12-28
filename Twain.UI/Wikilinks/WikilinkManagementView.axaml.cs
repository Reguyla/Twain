using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using System.Collections.Generic;
using System.Linq;
using Twain.Core.Parse.Wikilinks;

namespace Twain.UI.Wikilinks;

/// <summary>
/// Displays article wikilink management controls.
/// </summary>
public partial class WikilinkManagementView : UserControl
{
    /// <summary>
    /// Initializes the wikilink management view.
    /// </summary>
    public WikilinkManagementView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Raised when navigation to a duplicate wikilink is requested.
    /// </summary>
    public event EventHandler<string>? DuplicateWikilinkActivated;

    /// <summary>
    /// Raised when navigation to an individual structured
    /// wikilink analysis result is requested.
    /// </summary>
    public event EventHandler<WikilinkAnalysisResult>?
        WikilinkOccurrenceActivated;

    /// <summary>
    /// Raised when delinking of the currently navigated
    /// wikilink is requested.
    /// </summary>
    public event EventHandler? DuplicateWikilinkDelinkRequested;

    /// <summary>
    /// Raised when batch delinking of selected duplicate
    /// wikilinks is requested.
    /// </summary>
    public event EventHandler<IReadOnlyList<string>>?
        DuplicateWikilinksBatchDelinkRequested;

    /// <summary>
    /// Requests navigation to the selected duplicate wikilink.
    /// </summary>
    private void DuplicateWikilinksListBox_DoubleTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (DuplicateWikilinksListBox.SelectedItem
            is not DuplicateWikilinkItem selected)
        {
            return;
        }

        DuplicateWikilinkActivated?.Invoke(
            this,
            selected.TargetTitle);
    }

    /// <summary>
    /// Requests navigation to the selected redlink occurrence.
    /// </summary>
    private void RedlinksListBox_DoubleTapped(
        object? sender,
        TappedEventArgs e)
    {
        ActivateWikilinkOccurrence(sender);
    }

    /// <summary>
    /// Requests navigation to the selected redirect occurrence.
    /// </summary>
    private void RedirectsListBox_DoubleTapped(
        object? sender,
        TappedEventArgs e)
    {
        ActivateWikilinkOccurrence(sender);
    }

    /// <summary>
    /// Raises a shared navigation request for an individual
    /// structured wikilink occurrence.
    /// </summary>
    private void ActivateWikilinkOccurrence(object? sender)
    {
        if (sender is not ListBox listBox ||
            listBox.SelectedItem is not WikilinkAnalysisResult selected)
        {
            return;
        }

        WikilinkOccurrenceActivated?.Invoke(
            this,
            selected);
    }

    /// <summary>
    /// Requests delinking of the currently navigated wikilink.
    /// </summary>
    private void RemoveWikilinkButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        DuplicateWikilinkDelinkRequested?.Invoke(
            this,
            EventArgs.Empty);
    }

    /// <summary>
    /// Selects all duplicate wikilink targets.
    /// </summary>
    private void SelectAllDuplicateWikilinks_Click(
        object? sender,
        RoutedEventArgs e)
    {
        DuplicateWikilinksListBox.SelectAll();
    }

    /// <summary>
    /// Clears the duplicate wikilink selection.
    /// </summary>
    private void DeselectAllDuplicateWikilinks_Click(
        object? sender,
        RoutedEventArgs e)
    {
        DuplicateWikilinksListBox.SelectedItems?.Clear();
    }

    /// <summary>
    /// Requests batch delinking of selected duplicate targets.
    /// </summary>
    private void DelinkSelectedWikilinks_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DuplicateWikilinksListBox.SelectedItems is null)
            return;

        string[] targets = DuplicateWikilinksListBox.SelectedItems
            .OfType<DuplicateWikilinkItem>()
            .Select(item => item.TargetTitle)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (targets.Length == 0)
            return;

        DuplicateWikilinksBatchDelinkRequested?.Invoke(
            this,
            targets);
    }
}