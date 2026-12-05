using Avalonia.Controls;
using Avalonia.Interactivity;
using Twain.Core.Updates;
using Twain.Core.Versioning;

namespace Twain.UI.Updates;

/// <summary>
/// Displays release information for an available Twain update.
/// </summary>
public partial class ReleaseNotesWindow : Window
{
    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="ReleaseNotesWindow"/> class.
    /// </summary>
    public ReleaseNotesWindow()
    {
        InitializeComponent();

        InstalledVersionText.Text =
            $"Currently installed: {ApplicationVersionInfo.ReleaseVersion}";

        ReleaseNotesText.Text =
            "No release notes are available.";
    }

    /// <summary>
    /// Initializes the release notes window using information
    /// retrieved from the configured application update source.
    /// </summary>
    /// <param name="update">
    /// The available application update.
    /// </param>
    public ReleaseNotesWindow(UpdateCheckResult update)
        : this()
    {
        ArgumentNullException.ThrowIfNull(update);

        ReleaseVersionText.Text =
            $"Twain {update.Version}";

        Title =
            $"Twain {update.Version} Release Notes";

        ReleaseNotesText.Text =
            string.IsNullOrWhiteSpace(update.ReleaseNotes)
                ? "No release notes are available."
                : update.ReleaseNotes;
    }

    /// <summary>
    /// Closes the release notes window.
    /// </summary>
    private void CloseButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        Close();
    }
}