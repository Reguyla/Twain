using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using System.Diagnostics;
using Twain.Core.Reporting;
using Twain.Core.Versioning;

namespace Twain.UI.Reporting;

/// <summary>
/// Provides a user interface for reporting bugs
/// and requesting enhancements to Twain.
/// </summary>
public partial class IssueReportWindow : Window
{
    private readonly IssueReport _report;

    private const string GitHubIssueUrl =
    "https://github.com/Reguyla/Twain/issues/new";

    private const string ReportEmailAddress =
    "twainwiki@gmail.com";

    /// <summary>
    /// Initializes the reporting window with the
    /// default report type.
    /// </summary>
    public IssueReportWindow()
        : this(IssueReportType.Bug)
    {
    }

    /// <summary>
    /// Initializes the reporting window for the
    /// specified report type.
    /// </summary>
    public IssueReportWindow(IssueReportType reportType)
    {
        InitializeComponent();

        _report = new IssueReport
        {
            ReportType = reportType
        };

        ApplyReportType();
        PopulateEnvironmentInformation();
    }

    /// <summary>
    /// Initializes a bug report using information
    /// captured by the application error handler.
    /// </summary>
    public IssueReportWindow(
        string subject,
        string summary,
        string details)
        : this(IssueReportType.Bug)
    {
        ReportTitleText.Text = subject;
        SummaryText.Text = summary;
        AdditionalNotesText.Text = details;
    }

    /// <summary>
    /// Configures the window for the selected report type.
    /// </summary>
    private void ApplyReportType()
    {
        bool isBug =
            _report.ReportType == IssueReportType.Bug;

        Title = isBug
            ? "Twain - Report a bug"
            : "Twain - Request an enhancement";

        ReportHeadingText.Text = isBug
            ? "Report a bug"
            : "Request an enhancement";

        ReportDescriptionText.Text = isBug
            ? "Help improve Twain by reporting a problem."
            : "Help improve Twain by suggesting a new feature or improvement.";

        BugReportPanel.IsVisible = isBug;
        EnhancementReportPanel.IsVisible = !isBug;

        ReportTitleText.PlaceholderText = isBug
            ? "Briefly describe the problem"
            : "Briefly describe the requested enhancement";

        AdditionalNotesText.PlaceholderText = isBug
            ? "Any other relevant information"
            : "Any other relevant information, such as how this " +
              "would improve your experience or alternatives " +
              "you have considered.";

        AdditionalNotesText.MinHeight = isBug ? 100 : 140;
    }

    /// <summary>
    /// Collects application version, build identification,
    /// and environment information for the issue report.
    /// </summary>
    private void PopulateEnvironmentInformation()
    {
        _report.ApplicationVersion =
            ApplicationVersionInfo.InformationalVersion;

        _report.GitCommit =
            ApplicationVersionInfo.GitCommitId;

        _report.DotNetVersion =
            Environment.Version.ToString();

        _report.OperatingSystem =
            Environment.OSVersion.ToString();

        EnvironmentInformationText.Text =
            $"""
        Twain version: {_report.ApplicationVersion}
        .NET version: {_report.DotNetVersion}
        Operating system: {_report.OperatingSystem}
        Git commit: {_report.GitCommit}
        """;
    }

    /// <summary>
    /// Closes the reporting window without submitting a report.
    /// </summary>
    private void CancelButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        Close();
    }

    /// <summary>
    /// Collects the report information entered by the user.
    /// </summary>
    private void CollectReportInformation()
    {
        _report.Title =
            ReportTitleText.Text?.Trim() ?? string.Empty;

        _report.Summary =
            SummaryText.Text?.Trim() ?? string.Empty;

        _report.ExpectedBehavior =
            ExpectedBehaviorText.Text?.Trim() ?? string.Empty;

        _report.ActualBehavior =
            ActualBehaviorText.Text?.Trim() ?? string.Empty;

        _report.StepsToReproduce =
            StepsToReproduceText.Text?.Trim() ?? string.Empty;

        _report.ProposedSolution =
            ProposedSolutionText.Text?.Trim() ?? string.Empty;

        _report.AdditionalNotes =
            AdditionalNotesText.Text?.Trim() ?? string.Empty;

        _report.IncludeEnvironmentInformation =
            IncludeEnvironmentCheckBox.IsChecked == true;
    }

    /// <summary>
    /// Validates the required report information.
    /// </summary>
    private bool ValidateReport()
    {
        StatusText.Text = string.Empty;

        if (string.IsNullOrWhiteSpace(_report.Title))
        {
            StatusText.Text = "Please enter a report title.";
            ReportTitleText.Focus();

            return false;
        }

        if (string.IsNullOrWhiteSpace(_report.Summary))
        {
            StatusText.Text = "Please enter a report summary.";
            SummaryText.Focus();

            return false;
        }

        return true;
    }

    /// <summary>
    /// Copies the complete formatted report to the clipboard.
    /// </summary>
    private async void CopyReportButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        CollectReportInformation();

        if (!ValidateReport())
        {
            return;
        }

        try
        {
            var clipboard = Clipboard;

            if (clipboard is null)
            {
                StatusText.Text = "The clipboard is unavailable.";
                return;
            }

            string report =
                IssueReportBuilder.BuildReport(_report);

            await clipboard.SetTextAsync(report);

            StatusText.Text = "Report copied to clipboard.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Unable to copy the report.";

            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    /// <summary>
    /// Opens GitHub with a prepopulated issue containing
    /// the formatted report information.
    /// </summary>
    private void GitHubReportButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        CollectReportInformation();

        if (!ValidateReport())
        {
            return;
        }

        try
        {
            string title =
                IssueReportBuilder.BuildTitle(_report);

            string body =
                IssueReportBuilder.BuildBody(_report);

            string label = _report.ReportType switch
            {
                IssueReportType.Bug => "bug",
                IssueReportType.Enhancement => "enhancement",
                _ => throw new ArgumentOutOfRangeException(
                    nameof(_report.ReportType))
            };

            string url =
                $"{GitHubIssueUrl}" +
                $"?title={Uri.EscapeDataString(title)}" +
                $"&body={Uri.EscapeDataString(body)}" +
                $"&labels={Uri.EscapeDataString(label)}";

            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });

            StatusText.Text =
                "Review and submit your report on GitHub.";
        }
        catch (Exception ex)
        {
            StatusText.Text =
                "Unable to open GitHub. You can copy the report instead.";

            Debug.WriteLine(ex);
        }
    }

    /// <summary>
    /// Continues with the selected report delivery method.
    /// </summary>
    private void ContinueButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (GitHubRadioButton.IsChecked == true)
        {
            GitHubReportButton_Click(sender, e);
        }
        else if (EmailRadioButton.IsChecked == true)
        {
            EmailReportButton_Click(sender, e);
        }
    }

    /// <summary>
    /// Opens the selected email application or webmail
    /// service with a prepopulated issue report.
    /// </summary>
    private void EmailReportButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        CollectReportInformation();

        if (!ValidateReport())
        {
            return;
        }

        try
        {
            string subject =
                IssueReportBuilder.BuildTitle(_report);

            string body =
                IssueReportBuilder.BuildBody(_report);

            string address =
                BuildEmailReportAddress(subject, body);

            Process.Start(new ProcessStartInfo
            {
                FileName = address,
                UseShellExecute = true
            });

            StatusText.Text =
                "Review and send your report using " +
                "your selected email service.";
        }
        catch (Exception ex)
        {
            StatusText.Text =
                "Unable to open the selected email service. " +
                "You can copy the report and email it to " +
                ReportEmailAddress + ".";

            Debug.WriteLine(ex);
        }
    }

    /// <summary>
    /// Generates a prepopulated email composition address
    /// for the selected email provider.
    /// </summary>
    private string BuildEmailReportAddress(
        string subject,
        string body)
    {
        string recipient =
            Uri.EscapeDataString(ReportEmailAddress);

        string encodedSubject =
            Uri.EscapeDataString(subject);

        string encodedBody =
            Uri.EscapeDataString(body);

        return EmailProviderComboBox.SelectedIndex switch
        {
            // Gmail web interface.
            1 => "https://mail.google.com/mail/" +
                 "?view=cm&fs=1" +
                 $"&to={recipient}" +
                 $"&su={encodedSubject}" +
                 $"&body={encodedBody}",

            // Outlook web interface.
            2 => "https://outlook.live.com/mail/0/deeplink/compose" +
                 $"?to={recipient}" +
                 $"&subject={encodedSubject}" +
                 $"&body={encodedBody}",

            // Default email application.
            _ => $"mailto:{ReportEmailAddress}" +
                 $"?subject={encodedSubject}" +
                 $"&body={encodedBody}"
        };
    }
}