using Avalonia.Interactivity;

namespace Twain.UI.Updates;

/// <summary>
/// Displays a confirmation dialog before installing an application
/// update and restarting Twain.
/// </summary>
/// <remarks>
/// Reminds the user to preserve any unsaved work before allowing
/// the update installation to proceed.
/// </remarks>
public partial class UpdateConfirmationWindow :
    Avalonia.Controls.Window
{
    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="UpdateConfirmationWindow"/> class.
    /// </summary>
    public UpdateConfirmationWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Confirms the update installation and application restart.
    /// </summary>
    private void InstallButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        Close(true);
    }

    /// <summary>
    /// Cancels the update installation and returns to Twain.
    /// </summary>
    private void GoBackButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        Close(false);
    }
}