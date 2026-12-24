using Avalonia.Controls;
using Avalonia.Interactivity;
using Twain.UI.Controls;

namespace Twain.UI.FindReplace;

/// <summary>
/// Provides the Avalonia interface for configuring find and replace rules.
/// </summary>
public partial class FindReplaceWindow : Window
{
    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="FindReplaceWindow"/> class.
    /// </summary>
    public FindReplaceWindow()
        : this(new FindReplaceViewModel())
    {
    }

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="FindReplaceWindow"/> class
    /// using the supplied view model.
    /// </summary>
    /// <param name="viewModel">
    /// The working view model used by the window.
    /// </param>
    public FindReplaceWindow(
        FindReplaceViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();

        DataContext = viewModel;
    }

    /// <summary>
    /// Commits any active rule edit and accepts the
    /// configured find and replace rules.
    /// </summary>
    private void OkButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (!ReplacementRulesGrid.CommitEdit())
        {
            return;
        }

        Close(true);
    }

    /// <summary>
    /// Dismisses the window without accepting changes
    /// to the find and replace configuration.
    /// </summary>
    private void CancelButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        Close(false);
    }

    /// <summary>
    /// Requests confirmation before clearing all find and
    /// replace rules.
    /// </summary>
    private async void ClearAllButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not FindReplaceViewModel viewModel ||
            !viewModel.ClearRulesCommand.CanExecute(null))
        {
            return;
        }

        int ruleCount = viewModel.Rows.Count;

        string ruleDescription = ruleCount == 1
            ? "1 Find and Replace rule"
            : $"{ruleCount} Find and Replace rules";

        MessageDialogWindow dialog = new(
            $"This will remove {ruleDescription} from the " +
            "current configuration.\n\n" +
            "Are you sure you want to continue?",
            "Clear all rules",
            true,
            "Clear all",
            "Cancel");

        bool? confirmed = await dialog.ShowDialog<bool?>(this);

        if (confirmed == true &&
            viewModel.ClearRulesCommand.CanExecute(null))
        {
            viewModel.ClearRulesCommand.Execute(null);
        }
    }
}