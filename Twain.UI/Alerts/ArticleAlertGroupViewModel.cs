using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Linq;
using Twain.Core.Alerts;

namespace Twain.UI.Alerts;

/// <summary>
/// Represents a group of detected article alerts
/// sharing the same severity.
/// </summary>
public sealed partial class ArticleAlertGroupViewModel
    : ObservableObject
{
    /// <summary>
    /// Gets the severity represented by this group.
    /// </summary>
    public ArticleAlertSeverity Severity { get; }

    /// <summary>
    /// Gets the alerts belonging to this severity group.
    /// </summary>
    public IReadOnlyList<DetectedArticleAlert> Alerts { get; }

    /// <summary>
    /// Gets the number of detected alert types in the group.
    /// </summary>
    public int Count => Alerts.Count;

    /// <summary>
    /// Gets or sets whether the group is expanded.
    /// </summary>
    [ObservableProperty]
    private bool _isExpanded;

    /// <summary>
    /// Gets the display name for the severity group.
    /// </summary>
    public string DisplayName => Severity switch
    {
        ArticleAlertSeverity.Error => "Errors",
        ArticleAlertSeverity.Warning => "Warnings",
        ArticleAlertSeverity.Information => "Information",
        ArticleAlertSeverity.Hint => "Hints",
        _ => Severity.ToString()
    };

    /// <summary>
    /// Gets the display symbol for the severity group.
    /// </summary>
    public string SeveritySymbol => Severity switch
    {
        ArticleAlertSeverity.Error => "⊗",
        ArticleAlertSeverity.Warning => "⚠",
        ArticleAlertSeverity.Information => "ⓘ",
        ArticleAlertSeverity.Hint => "◇",
        _ => "?"
    };

    public ArticleAlertGroupViewModel(
        ArticleAlertSeverity severity,
        IEnumerable<DetectedArticleAlert> alerts,
        bool isExpanded)
    {
        ArgumentNullException.ThrowIfNull(alerts);

        Severity = severity;
        Alerts = alerts.ToArray();
        IsExpanded = isExpanded;
    }
}