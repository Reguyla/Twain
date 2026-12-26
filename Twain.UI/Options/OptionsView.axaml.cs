using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using System.Collections.Generic;
using System.Linq;
using Twain.Core;
using Twain.Core.Disambiguation;
using Twain.UI.FindReplace;
using Twain.UI.ReplaceSpecial;
using Twain.UI.SkipOptions;
using Twain.UI.Templates;

namespace Twain.UI.Options;

/// <summary>
/// Displays configurable options for the active editing workspace.
/// </summary>
/// <remarks>
/// The initial implementation presents temporary option controls. Future
/// implementations will bind these controls to persistent settings and
/// processing services supplied by Twain.Core.
/// </remarks>
public partial class OptionsView : UserControl
{
    private ReplaceSpecialWindow? _replaceSpecialWindow;

    private SkipOptionsWindow? _skipOptionsWindow;

    /// <summary>
    /// Initializes the options view.
    /// </summary>
    public OptionsView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Raised when the user requests navigation to a duplicate wikilink.
    /// </summary>
    public event EventHandler<string>? DuplicateWikilinkActivated;

    /// <summary>
    /// Raised when the user requests removal of the selected duplicate wikilink.
    /// </summary>
    public event EventHandler? DuplicateWikilinkDelinkRequested;

    /// <summary>
    /// Requests batch delinking of the selected duplicate wikilinks.
    /// </summary>
    public event EventHandler<IReadOnlyList<string>>?
        DuplicateWikilinksBatchDelinkRequested;

    /// <summary>
    /// Raised when the user requests regex typo fixing preferences.
    /// </summary>
    public event EventHandler? RegexTypoPreferencesRequested;

    /// <summary>
    /// Requests navigation to the regex typo fixing preferences.
    /// </summary>
    private void RegexTypoPreferencesButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        RegexTypoPreferencesRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Raised when the user requests General Fixes preferences.
    /// </summary>
    public event EventHandler? GeneralFixesPreferencesRequested;

    /// <summary>
    /// Requests navigation to the General Fixes preferences.
    /// </summary>
    private void GeneralFixesPreferencesButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        GeneralFixesPreferencesRequested?.Invoke(
            this,
            EventArgs.Empty);
    }

    /// <summary>
    /// Displays the additional skip options.
    /// </summary>
    /// <param name="sender">
    /// The object that raised the event.
    /// </param>
    /// <param name="e">
    /// The event data associated with the click.
    /// </param>
    /// <summary>
    /// Opens the automatic-change skip options window.
    /// </summary>
    private void AutoChangesSkipOptionsButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not OptionsViewModel viewModel)
        {
            return;
        }

        if (_skipOptionsWindow is null)
        {
            _skipOptionsWindow = new SkipOptionsWindow();

            _skipOptionsWindow.SelectedItems =
                [.. viewModel.SelectedAutoChangeSkipOptions];

            _skipOptionsWindow.OptionsDismissed +=
                SkipOptionsWindow_OptionsDismissed;
        }

        if (_skipOptionsWindow.IsVisible)
        {
            _skipOptionsWindow.Activate();
            return;
        }

        // Refresh selections from the active view model.
        _skipOptionsWindow.SelectedItems =
            [.. viewModel.SelectedAutoChangeSkipOptions];

        _skipOptionsWindow.Show();
        _skipOptionsWindow.Activate();
    }

    /// <summary>
    /// Saves the selected automatic-change skip options
    /// to the active workspace settings.
    /// </summary>
    private void SkipOptionsWindow_OptionsDismissed(
        object? sender,
        EventArgs e)
    {
        if (_skipOptionsWindow is null ||
            DataContext is not OptionsViewModel viewModel)
        {
            return;
        }

        viewModel.SelectedAutoChangeSkipOptions =
            [.. _skipOptionsWindow.SelectedItems];
    }

    /// <summary>
    /// Opens the find and replace configuration dialog
    /// using an independent working copy of the active settings.
    /// </summary>
    /// <param name="sender">
    /// The object that raised the event.
    /// </param>
    /// <param name="e">
    /// The event data associated with the click.
    /// </param>
    private async void FindReplaceNormalSettingsButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not OptionsViewModel viewModel ||
            TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        FindReplaceViewModel activeSettings =
            viewModel.FindReplace;

        // Create an independent working copy of the configuration.
        FindReplaceViewModel workingSettings = new()
        {
            IgnoreLinks = activeSettings.IgnoreLinks,
            IgnoreMore = activeSettings.IgnoreMore,
            AppendToSummary = activeSettings.AppendToSummary
        };

        workingSettings.LoadRows(
            activeSettings.GetRows());

        FindReplaceWindow window =
            new(workingSettings);

        bool accepted =
            await window.ShowDialog<bool>(owner);

        if (!accepted)
        {
            return;
        }

        // Apply the configuration only after explicit acceptance.
        activeSettings.LoadRows(
            workingSettings.GetRows());

        activeSettings.IgnoreLinks =
            workingSettings.IgnoreLinks;

        activeSettings.IgnoreMore =
            workingSettings.IgnoreMore;

        activeSettings.AppendToSummary =
            workingSettings.AppendToSummary;
    }

    /// <summary>
    /// Shows or hides the Replace Special configuration window.
    /// </summary>
    /// <param name="sender">
    /// The object that raised the event.
    /// </param>
    /// <param name="e">
    /// The event data associated with the click.
    /// </param>
    private void FindReplaceAdvancedSettingsButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not OptionsViewModel viewModel)
        {
            return;
        }

        if (_replaceSpecialWindow is null)
        {
            _replaceSpecialWindow = new ReplaceSpecialWindow();

            _replaceSpecialWindow.LoadRules(
                viewModel.AdvancedFindReplaceRules);

            _replaceSpecialWindow.Closed +=
                ReplaceSpecialWindow_Closed;

            _replaceSpecialWindow.Show();
            return;
        }

        if (_replaceSpecialWindow.IsVisible)
        {
            _replaceSpecialWindow.Hide();
            return;
        }

        _replaceSpecialWindow.Show();
    }

    /// <summary>
    /// Clears the cached Replace Special window after it is closed.
    /// </summary>
    private void ReplaceSpecialWindow_Closed(
        object? sender,
        EventArgs e)
    {
        if (_replaceSpecialWindow is not null &&
            DataContext is OptionsViewModel viewModel)
        {
            viewModel.AdvancedFindReplaceRules =
                _replaceSpecialWindow.GetRules();
        }

        _replaceSpecialWindow = null;
    }


    /// <summary>
    /// Opens the template substitution configuration dialog.
    /// </summary>
    /// <param name="sender">
    /// The object that raised the event.
    /// </param>
    /// <param name="e">
    /// The event data associated with the click.
    /// </param>
    private async void TemplateSubstitutionButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not OptionsViewModel viewModel ||
            TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        SubstTemplatesWindow window =
            new(
                viewModel.TemplateSubstitutionTemplates,
                viewModel.TemplateSubstitutionExpandRecursively,
                viewModel.TemplateSubstitutionIgnoreUnformatted,
                viewModel.TemplateSubstitutionIncludeComments);

        bool accepted =
            await window.ShowDialog<bool>(owner);

        if (!accepted)
        {
            return;
        }

        viewModel.TemplateSubstitutionTemplates =
            [.. window.TemplateList];

        viewModel.TemplateSubstitutionExpandRecursively =
            window.ExpandRecursively;

        viewModel.TemplateSubstitutionIgnoreUnformatted =
            window.IgnoreUnformatted;

        viewModel.TemplateSubstitutionIncludeComments =
            window.IncludeComments;
    }

    /// <summary>
    /// Loads the available variants for the configured disambiguation page.
    /// </summary>
    private void LoadDisambiguationLinksButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not OptionsViewModel viewModel)
        {
            return;
        }

        try
        {
            Twain.Core.Session? session =
                viewModel.DisambiguationSessionProvider?.Invoke();

            if (session is null)
            {
                throw new InvalidOperationException(
                    "An active wiki session is required to load disambiguation links.");
            }

            viewModel.DisambiguationVariants =
                DisambiguationLinkHelper.LoadVariantsText(
                    viewModel.DisambiguationLink,
                    session);
        }
        catch (Exception ex)
        {
            ErrorHandler.HandleException(ex);
        }
    }

    /// <summary>
    /// Loads disambiguation variants when Enter is pressed in the
    /// disambiguation page field.
    /// </summary>
    private void DisambiguationLinkTextBox_KeyDown(
        object? sender,
        KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        e.Handled = true;

        LoadDisambiguationLinksButton_Click(
            LoadDisambiguationLinksButton,
            new RoutedEventArgs());
    }

    /// <summary>
    /// Initializes an empty disambiguation link from the current Make List source.
    /// </summary>
    private void DisambiguationLinkTextBox_GotFocus(
        object? sender,
        FocusChangedEventArgs e)
    {
        if (DataContext is OptionsViewModel viewModel)
        {
            viewModel.PopulateDisambiguationLinkFromSource();
        }
    }

    private void PageExistenceRadioButton_IsCheckedChanged(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not OptionsViewModel viewModel
            || sender is not RadioButton radioButton
            || radioButton.IsChecked != true
            || radioButton.Tag is not string tag
            || !int.TryParse(tag, out int value))
        {
            return;
        }

        viewModel.PageExistenceSkip = value;
    }

    /// <summary>
    /// Requests navigation to the selected duplicate wikilink.
    /// </summary>
    private void DuplicateWikilinksListBox_DoubleTapped(
        object? sender,
        Avalonia.Input.TappedEventArgs e)
    {
        if (DuplicateWikilinksListBox.SelectedItem is not string selected)
            return;

        DuplicateWikilinkActivated?.Invoke(this, selected);
    }

    /// <summary>
    /// Requests delinking of the currently navigated duplicate wikilink.
    /// </summary>
    private void RemoveWikilinkButton_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        DuplicateWikilinkDelinkRequested?.Invoke(this, EventArgs.Empty);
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
    /// Requests batch delinking of the selected duplicate targets.
    /// </summary>
    private void DelinkSelectedWikilinks_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DuplicateWikilinksListBox.SelectedItems is null)
            return;

        string[] targets = DuplicateWikilinksListBox.SelectedItems
            .OfType<string>()
            .Select(entry =>
            {
                int countIndex = entry.LastIndexOf(
                    " (", StringComparison.Ordinal);

                return countIndex > 0
                    ? entry[..countIndex]
                    : entry;
            })
            .Where(target => !string.IsNullOrWhiteSpace(target))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (targets.Length == 0)
            return;

        DuplicateWikilinksBatchDelinkRequested?.Invoke(
            this,
            targets);
    }
}