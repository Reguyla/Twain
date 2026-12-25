using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Twain.UI.Editor;

/// <summary>
/// Provides direct access to the native editor
/// search and replacement actions.
/// </summary>
public partial class EditorSearchControl : UserControl
{
    /// <summary>
    /// Requests execution of an editor search action.
    /// </summary>
    public event EventHandler<string>? SearchRequested;

    public EditorSearchControl()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Requests the action associated with the selected button.
    /// </summary>
    private void SearchButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (sender is Button button &&
            button.Tag is string actionId)
        {
            SearchRequested?.Invoke(this, actionId);
        }
    }
}