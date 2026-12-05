namespace Twain.Core.Reporting;

/// <summary>
/// Generates formatted issue reports for submission
/// through supported reporting channels.
/// </summary>
public static class IssueReportBuilder
{
    /// <summary>
    /// Generates a formatted title appropriate for
    /// the selected report type.
    /// </summary>
    public static string BuildTitle(IssueReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        string prefix = report.ReportType switch
        {
            IssueReportType.Bug => "[Bug]: ",
            IssueReportType.Enhancement => "[Enhancement]: ",
            _ => throw new ArgumentOutOfRangeException(
                nameof(report.ReportType))
        };

        string title = report.Title.Trim();

        return title.StartsWith(
            prefix.TrimEnd(),
            StringComparison.OrdinalIgnoreCase)
                ? title
                : prefix + title;
    }

    /// <summary>
    /// Generates a Markdown-formatted report containing
    /// the supplied feedback and optional environment information.
    /// </summary>
    public static string BuildBody(IssueReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var builder = new StringBuilder();

        AppendSection(
            builder,
            "Summary",
            report.Summary);

        switch (report.ReportType)
        {
            case IssueReportType.Bug:
                AppendBugSections(builder, report);
                break;

            case IssueReportType.Enhancement:
                AppendEnhancementSections(builder, report);
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(report.ReportType));
        }

        if (report.IncludeEnvironmentInformation)
        {
            AppendEnvironmentSection(builder, report);
        }

        AppendSection(
            builder,
            "Additional Notes",
            report.AdditionalNotes);

        return builder.ToString().TrimEnd();
    }

    /// <summary>
    /// Generates a complete report containing both
    /// the title and formatted body.
    /// </summary>
    public static string BuildReport(IssueReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        return $"# {BuildTitle(report)}" +
               Environment.NewLine +
               Environment.NewLine +
               BuildBody(report);
    }

    /// <summary>
    /// Appends sections specific to bug reports.
    /// </summary>
    private static void AppendBugSections(
        StringBuilder builder,
        IssueReport report)
    {
        AppendSection(
            builder,
            "Expected Behavior",
            report.ExpectedBehavior);

        AppendSection(
            builder,
            "Actual Behavior",
            report.ActualBehavior);

        AppendSection(
            builder,
            "Steps to Reproduce",
            report.StepsToReproduce);
    }

    /// <summary>
    /// Appends sections specific to enhancement requests.
    /// </summary>
    private static void AppendEnhancementSections(
        StringBuilder builder,
        IssueReport report)
    {
        AppendSection(
            builder,
            "Proposed Solution",
            report.ProposedSolution);
    }

    /// <summary>
    /// Appends available application and environment information.
    /// </summary>
    private static void AppendEnvironmentSection(
        StringBuilder builder,
        IssueReport report)
    {
        var environment = new StringBuilder();

        AppendEnvironmentValue(
            environment,
            "Twain version",
            report.ApplicationVersion);

        AppendEnvironmentValue(
            environment,
            ".NET version",
            report.DotNetVersion);

        AppendEnvironmentValue(
            environment,
            "Operating system",
            report.OperatingSystem);

        AppendEnvironmentValue(
            environment,
            "Wiki project",
            report.WikiProject);

        AppendEnvironmentValue(
            environment,
            "Branch",
            report.GitBranch);

        AppendEnvironmentValue(
            environment,
            "Commit",
            report.GitCommit);

        AppendSection(
            builder,
            "Environment",
            environment.ToString());
    }

    /// <summary>
    /// Appends an environment value when information
    /// is available.
    /// </summary>
    private static void AppendEnvironmentValue(
        StringBuilder builder,
        string name,
        string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        builder.AppendLine($"- {name}: {value.Trim()}");
    }

    /// <summary>
    /// Appends a Markdown section when content
    /// has been supplied.
    /// </summary>
    private static void AppendSection(
        StringBuilder builder,
        string heading,
        string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return;
        }

        builder.AppendLine($"## {heading}");
        builder.AppendLine();
        builder.AppendLine(content.Trim());
        builder.AppendLine();
    }
}