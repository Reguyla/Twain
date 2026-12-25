using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using Twain.Core.Alerts;

namespace Twain.UI.Alerts;

/// <summary>
/// Manages the presentation state of alerts detected
/// in the current article.
/// </summary>
public sealed partial class ArticleAlertsViewModel : ObservableObject
{
    /// <summary>
    /// Gets the alerts detected in the current article.
    /// </summary>
    public ObservableCollection<DetectedArticleAlert> Alerts { get; } =
        new();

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

        Alerts.Clear();

        foreach (DetectedArticleAlert alert in result.DetectedAlerts)
        {
            Alerts.Add(alert);
        }
    }

    /// <summary>
    /// Clears all displayed article alerts.
    /// </summary>
    public void ClearAlerts()
    {
        Alerts.Clear();
    }
}