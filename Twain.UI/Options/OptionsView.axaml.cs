using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using System.Collections.Generic;
using Twain.Core;
using Twain.Core.Disambiguation;
using Twain.UI.SkipOptions;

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
    private SkipOptionsWindow? _skipOptionsWindow;

    /// <summary>
    /// Initializes the options view.
    /// </summary>
    public OptionsView()
    {
        InitializeComponent();

        WikilinkManagement.DuplicateWikilinkActivated +=
            (_, targetTitle) =>
                DuplicateWikilinkActivated?.Invoke(this, targetTitle);

        WikilinkManagement.DuplicateWikilinkDelinkRequested +=
            (_, _) =>
                DuplicateWikilinkDelinkRequested?.Invoke(
                    this,
                    EventArgs.Empty);

        WikilinkManagement.DuplicateWikilinksBatchDelinkRequested +=
            (_, targets) =>
                DuplicateWikilinksBatchDelinkRequested?.Invoke(
                    this,
                    targets);
    }

    /// <summary>
    /// Raised when the user requests navigation to a duplicate wikilink.
    /// The event argument contains the target page title.
    /// </summary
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
}