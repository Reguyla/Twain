using Avalonia.Interactivity;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Twain.Core.Controls;
using Twain.Core.Reporting;
using Twain.Core.Versioning;
using Twain.UI.Reporting;
using Twain.UI.Shell;
using Twain.UI.Updates;

namespace Twain.UI.About;

/// <summary>
/// Displays version, environment, licensing, and historical project
/// information for Twain.
/// </summary>
public partial class AboutBoxWindow : Avalonia.Controls.Window
{
    private ShellViewModel? _subscribedShellViewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="AboutBoxWindow"/> class.
    /// </summary>
    public AboutBoxWindow()
    {
        InitializeComponent();

        DataContextChanged += AboutBoxWindow_DataContextChanged;
        Closing += AboutBoxWindow_Closing;
        Closed += AboutBoxWindow_Closed;

        Assembly assembly =
            typeof(AboutBoxWindow).Assembly;

        VersionText.Text =
            $"Version {ApplicationVersionInfo.ReleaseVersion}";

        EnvironmentText.Text =
            $"""
        .NET version: {Environment.Version}
        Operating system: {Environment.OSVersion}
        Build version: {ApplicationVersionInfo.BuildVersion}
        Build configuration: {ApplicationVersionInfo.BuildConfiguration}
        Git commit: {ApplicationVersionInfo.GitCommitIdShort}
        """;

        DetailsText.Text =
            AboutInformation.GetDetailedMessage(
                assembly);
    }

    /// <summary>
    /// Connects the update confirmation callback to the active
    /// shell view model.
    /// </summary>
    private void AboutBoxWindow_DataContextChanged(
        object? sender,
        EventArgs e)
    {
        DetachUpdateConfirmation();

        _subscribedShellViewModel =
            DataContext as ShellViewModel;

        if (_subscribedShellViewModel != null)
        {
            _subscribedShellViewModel.ConfirmUpdateRestartRequested =
                ConfirmUpdateRestartAsync;
        }
    }

    /// <summary>
    /// Prevents the About window from closing while an update
    /// operation is in progress.
    /// </summary>
    private void AboutBoxWindow_Closing(
        object? sender,
        Avalonia.Controls.WindowClosingEventArgs e)
    {
        if (_subscribedShellViewModel?.IsUpdateInProgress == true)
        {
            e.Cancel = true;
        }
    }

    /// <summary>
    /// Releases the update confirmation callback when the
    /// About window closes.
    /// </summary>
    private void AboutBoxWindow_Closed(
        object? sender,
        EventArgs e)
    {
        DetachUpdateConfirmation();
    }

    /// <summary>
    /// Removes the update confirmation callback from the
    /// previously subscribed shell view model.
    /// </summary>
    private void DetachUpdateConfirmation()
    {
        if (_subscribedShellViewModel != null)
        {
            if (_subscribedShellViewModel.ConfirmUpdateRestartRequested ==
                ConfirmUpdateRestartAsync)
            {
                _subscribedShellViewModel.ConfirmUpdateRestartRequested =
                    null;
            }

            _subscribedShellViewModel = null;
        }
    }

    /// <summary>
    /// Requests explicit confirmation before installing an update
    /// and restarting Twain.
    /// </summary>
    private async Task<bool> ConfirmUpdateRestartAsync()
    {
        var window = new UpdateConfirmationWindow();

        return await window.ShowDialog<bool>(this);
    }

    /// <summary>
    /// Displays the release notes associated with the currently
    /// available application update.
    /// </summary>
    private async void ViewReleaseNotesButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        var viewModel = _subscribedShellViewModel;

        if (viewModel == null ||
            !viewModel.CanViewReleaseNotes ||
            viewModel.AvailableUpdate is not { } update)
        {
            return;
        }

        var window = new ReleaseNotesWindow(update);

        await window.ShowDialog(this);
    }

    private void OkButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        Close();
    }

    private void AutoWikiBrowserButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenExternalLink(
            "https://en.wikipedia.org/wiki/Wikipedia:AutoWikiBrowser");
    }

    private void EmailButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenExternalLink(
            "mailto:twainwiki@gmail.com");
    }

    private void DiscordButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenExternalLink(
            "https://discord.gg/WXhnu388g");
    }

    /// <summary>
    /// Opens an external link using the operating system's
    /// registered application.
    /// </summary>
    /// <param name="address">
    /// The external web or email address to open.
    /// </param>
    private static void OpenExternalLink(string address)
    {
        try
        {
            Process.Start(
                new ProcessStartInfo
                {
                    FileName = address,
                    UseShellExecute = true
                });
        }
        catch (Exception ex)
        {
            Debug.WriteLine(
                $"Unable to open external link: {ex}");
        }
    }

    /// <summary>
    /// Opens the bug reporting window.
    /// </summary>
    private async void ReportBugButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        await OpenIssueReportAsync(IssueReportType.Bug);
    }

    /// <summary>
    /// Opens the enhancement request window.
    /// </summary>
    private async void RequestEnhancementButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        await OpenIssueReportAsync(IssueReportType.Enhancement);
    }

    /// <summary>
    /// Opens the reporting window for the specified report type.
    /// </summary>
    private async Task OpenIssueReportAsync(
        IssueReportType reportType)
    {
        var window = new IssueReportWindow(reportType);

        await window.ShowDialog(this);
    }

    /// <summary>
    /// Displays the bundled release notes for the installed version.
    /// </summary>
    private async void InstalledReleaseNotesButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        try
        {
            string version =
                ApplicationVersionInfo.ReleaseVersion;

            string notesPath = Path.Combine(
                AppContext.BaseDirectory,
                "ReleaseNotes",
                $"{version}.md");

            string notes = File.Exists(notesPath)
                ? await File.ReadAllTextAsync(notesPath)
                : "Release notes are not bundled with this version of Twain.";

            var window = new ReleaseNotesWindow(
                version,
                notes);

            await window.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Twain.Core.ErrorHandler.HandleException(ex);
        }
    }
}