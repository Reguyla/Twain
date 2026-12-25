using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Twain.Core.Alerts;

namespace Twain.UI.Alerts;

/// <summary>
/// Manages the presentation state of alerts detected
/// in the current article.
/// </summary>
public sealed partial class ArticleAlertsViewModel
    : ObservableObject
{
    private readonly Dictionary<ArticleAlertSeverity, bool>
        _groupExpansionStates = new();

    /// <summary>
    /// Gets the alerts detected in the current article.
    /// </summary>
    public ObservableCollection<DetectedArticleAlert> Alerts { get; } =
        new();

    /// <summary>
    /// Gets the detected alerts grouped by severity.
    /// </summary>
    public ObservableCollection<ArticleAlertGroupViewModel> Groups
    { get; } = new();

    /// <summary>
    /// Gets the total number of detected alert types.
    /// </summary>
    public int AlertCount => Alerts.Count;

    /// <summary>
    /// Gets whether the current article contains any detected alerts.
    /// </summary>
    public bool HasAlerts => Alerts.Count > 0;

    public ArticleAlertsViewModel()
    {
        Alerts.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(AlertCount));
            OnPropertyChanged(nameof(HasAlerts));
        };
    }

    /// <summary>
    /// Updates the displayed alerts using the latest
    /// article evaluation results.
    /// </summary>
    public void UpdateAlerts(ArticleAlertResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        ClearAlerts();

        foreach (DetectedArticleAlert alert in result.DetectedAlerts)
        {
            Alerts.Add(alert);
        }

        RebuildGroups();
    }

    /// <summary>
    /// Clears all displayed article alerts while retaining
    /// the user's severity group expansion preferences.
    /// </summary>
    public void ClearAlerts()
    {
        RememberGroupExpansionStates();

        Groups.Clear();
        Alerts.Clear();
    }

    /// <summary>
    /// Remembers the expansion state of currently displayed groups.
    /// </summary>
    private void RememberGroupExpansionStates()
    {
        foreach (ArticleAlertGroupViewModel group in Groups)
        {
            _groupExpansionStates[group.Severity] =
                group.IsExpanded;
        }
    }

    /// <summary>
    /// Rebuilds the severity groups using the detected alerts.
    /// </summary>
    private void RebuildGroups()
    {
        foreach (var group in Alerts
                     .GroupBy(alert => alert.Severity)
                     .OrderBy(group => group.Key))
        {
            Groups.Add(
                new ArticleAlertGroupViewModel(
                    group.Key,
                    group.OrderBy(alert => alert.Description),
                    GetGroupExpansionState(group.Key)));
        }
    }

    /// <summary>
    /// Gets the remembered or default expansion state
    /// for the specified severity.
    /// </summary>
    private bool GetGroupExpansionState(
        ArticleAlertSeverity severity)
    {
        if (_groupExpansionStates.TryGetValue(
                severity,
                out bool isExpanded))
        {
            return isExpanded;
        }

        return severity is
            ArticleAlertSeverity.Error or
            ArticleAlertSeverity.Warning;
    }
}