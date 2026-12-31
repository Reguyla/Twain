using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.Alerts;
using Twain.Core.API;
using Twain.Core.Controls;
using Twain.Core.Editing;
using Twain.Core.Parse;
using Twain.Core.Parse.Wikilinks;
using Twain.Core.TwainSettings;
using Twain.CustomModules;
using Twain.UI.BotSettings;
using Twain.UI.Controls;
using Twain.UI.Editor;
using Twain.UI.FindReplace;
using Twain.UI.Options;
using Twain.UI.ReplaceSpecial;
using Twain.UI.Settings;
using Twain.UI.Shell;
using Twain.UI.Templates;
using Twain.UI.Themes;
using Twain.UI.ViewModels.Workspaces;
using Twain.UI.Views.Shell;

namespace Twain.UI.Views.Workspaces;

/// <summary>
/// Displays the active Twain workspace.
/// </summary>
public partial class WorkspaceView : UserControl
{
    /// <summary>
    /// Holds the active advanced Find and Replace configuration window.
    /// </summary>
    private ReplaceSpecialWindow? _replaceSpecialWindow;

    private BotSettingsViewModel? _editingBotSettings;
    private CustomModule? _customModuleView;
    private WorkspaceViewModel? _navigationViewModel;
    private GridLength _optionsSidebarWidth = new(425);

    // Remember the last administrative action reasons.
    private static string _lastMoveReason = string.Empty;
    private static string _lastDeleteReason = string.Empty;
    private static string _lastProtectReason = string.Empty;

    private string? _lastDuplicateWikilinkTarget;
    private int _duplicateWikilinkIndex;

    private int _selectedDuplicateWikilinkOffset = -1;
    private int _selectedDuplicateWikilinkLength;

    /// <summary>
    /// Opens the application preferences window through the shell.
    /// </summary>
    private void PreferencesButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenEmbeddedPreferences();
    }

    /// <summary>
    /// Refreshes the embedded Preferences controls after
    /// a settings file has been successfully loaded.
    /// </summary>
    public void RefreshLoadedPreferences(UserPrefs preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        PreferencesView.RefreshLoadedPreferences(preferences);
    }

    public WorkspaceView()
    {
        InitializeComponent();

        ThemeManager.ThemeChanged += ThemeManager_ThemeChanged;

        DetachedFromVisualTree += WorkspaceView_DetachedFromVisualTree;
        AttachedToVisualTree += WorkspaceView_AttachedToVisualTree;

        AttachedToVisualTree += (_, _) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (TopLevel.GetTopLevel(this) is not ShellWindow shell ||
                    shell.DataContext is not ShellViewModel shellViewModel)
                {
                    return;
                }

                ApplyEditBarAppearance(
                    shellViewModel.AppearanceSettings);
            }, DispatcherPriority.Loaded);
        };

        ArticleAlertsPanel.AlertActivated += ArticleAlertsPanel_AlertActivated;

        ArticleAlertsPanel.SettingsRequested +=
           ArticleAlertsPanel_SettingsRequested;

        WikilinkManagementPanel.DuplicateWikilinkActivated +=
            WikilinkManagementPanel_DuplicateWikilinkActivated;

        WikilinkManagementPanel.DuplicateWikilinkDelinkRequested +=
            WikilinkManagementPanel_DuplicateWikilinkDelinkRequested;

        WikilinkManagementPanel.DuplicateWikilinksBatchDelinkRequested +=
            WikilinkManagementPanel_DuplicateWikilinksBatchDelinkRequested;

        WikilinkManagementPanel.WikilinkOccurrenceActivated +=
            WikilinkManagementPanel_WikilinkOccurrenceActivated;

        OptionsView.RegexTypoPreferencesRequested +=
            OptionsView_RegexTypoPreferencesRequested;

        OptionsView.GeneralFixesPreferencesRequested +=
            OptionsView_GeneralFixesPreferencesRequested;

        ProfilesView.Completed += ProfilesView_Completed;
        PreferencesView.Completed += PreferencesView_Completed;
        BotSettingsView.Completed += BotSettingsView_Completed;

        PreferencesView.PropertyChanged += PreferencesView_PropertyChanged;
        BotSettingsView.PropertyChanged += BotSettingsView_PropertyChanged;

        DataContextChanged += (_, _) =>
        {
            if (_navigationViewModel is not null)
            {
                _navigationViewModel.PropertyChanged -= Navigation_PropertyChanged;
            }

            _navigationViewModel = DataContext as WorkspaceViewModel;

            if (_navigationViewModel is not null)
            {
                ProfilesView.SetSession(_navigationViewModel.Session);
                _navigationViewModel.PropertyChanged += Navigation_PropertyChanged;

                _navigationViewModel.DeleteCurrentPageRequested =
                    OpenDeleteArticleDialog;

                _navigationViewModel.MoveCurrentPageRequested =
                   OpenMoveArticleDialog;

                _navigationViewModel.ProtectCurrentPageRequested =
                    OpenProtectArticleDialog;
            }

            UpdateNavigationLayout();
            UpdateOptionsSidebarLayout();
        };
    }

    /// <summary>
    /// Opens Preferences directly on the Processing tab.
    /// </summary>
    private void OptionsView_RegexTypoPreferencesRequested(
        object? sender,
        EventArgs e)
    {
        OpenEmbeddedPreferences();

        PreferencesView.SelectProcessingTab();
    }

    /// <summary>
    /// Opens Preferences directly on the General Fixes tab.
    /// </summary>
    private void OptionsView_GeneralFixesPreferencesRequested(
        object? sender,
        EventArgs e)
    {
        OpenEmbeddedPreferences();

        PreferencesView.SelectGeneralFixesTab();
    }

    /// <summary>
    /// Opens Preferences directly on the Alerts tab.
    /// </summary>
    private void ArticleAlertsPanel_SettingsRequested(
        object? sender,
        EventArgs e)
    {
        OpenAlertsPreferences();
    }

    /// <summary>
    /// Reconnects theme notifications when the workspace is attached.
    /// </summary>
    private void WorkspaceView_AttachedToVisualTree(
        object? sender,
        VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.ThemeChanged -= ThemeManager_ThemeChanged;
        ThemeManager.ThemeChanged += ThemeManager_ThemeChanged;

        _ = ApplyCustomModuleThemeAsync();
    }

    /// <summary>
    /// Disconnects theme notifications when the workspace is detached.
    /// </summary>
    private void WorkspaceView_DetachedFromVisualTree(
        object? sender,
        VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.ThemeChanged -= ThemeManager_ThemeChanged;
    }

    /// <summary>
    /// Updates the embedded Custom Modules editor when Twain's theme changes.
    /// </summary>
    private void ThemeManager_ThemeChanged(
        object? sender,
        EventArgs e)
    {
        _ = ApplyCustomModuleThemeAsync();
    }

    /// <summary>
    /// Passes the current application theme to the Custom Modules Monaco editor.
    /// </summary>
    private async Task ApplyCustomModuleThemeAsync()
    {
        if (_customModuleView is null)
        {
            return;
        }

        await _customModuleView.ApplyThemeAsync(
            ThemeManager.CurrentTheme.ToString());
    }

    /// <summary>
    /// Opens the Avalonia Delete dialog for the current article.
    /// </summary>
    private async void OpenDeleteArticleDialog()
    {
        if (DataContext is not WorkspaceViewModel workspace ||
            workspace.CurrentArticle is not { } article ||
            !CanDeleteCurrentArticle(workspace))
        {
            return;
        }

        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
            return;

        string title = article.Name;
        ArticleActionDialogWindow dialog = new(ArticleAction.Delete)
        {
            CurrentPageTitle = title,
            Summary = _lastDeleteReason
        };

        if (!await dialog.ShowDialog<bool>(shell))
            return;

        _lastDeleteReason = dialog.Summary;

        if (!CanDeleteCurrentArticle(workspace, title))
        {
            return;
        }

        var editor = workspace.Session.Editor;
        Exception? operationError = null;

        try
        {
            string summary = GetAdministrativeActionSummary(
                dialog.Summary,
                shell);

            operationError = await ExecuteArticleActionAsync(
                editor,
                "Delete",
                () => editor.Delete(title, summary, dialog.Watch));
        }
        catch (Exception ex)
        {
            await ShowArticleActionErrorAsync(
                shell,
                "Delete",
                $"Unable to delete \"{title}\".\n\n{ex.Message}");

            return;
        }

        if (editor.State != AsyncApiEdit.EditState.Ready || operationError is not null)
        {
            await ShowArticleActionErrorAsync(
                shell,
                "Delete",
                $"Deletion of \"{title}\" failed.\n\n" +
                (operationError?.Message ?? "The API operation did not complete successfully."));

            return;
        }

        RemoveArticleFromList(workspace, title);

        workspace.MakeList.StatusText = $"Deleted {title}.";
    }

    /// <summary>
    /// Opens the Avalonia Move dialog for the current article.
    /// </summary>
    private async void OpenMoveArticleDialog()
    {
        if (DataContext is not WorkspaceViewModel workspace ||
            workspace.CurrentArticle is not { } article ||
            !CanMoveCurrentArticle(workspace))
        {
            return;
        }

        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
            return;

        string originalTitle = article.Name;

        ArticleActionDialogWindow dialog =
            new(ArticleAction.Move)
            {
                CurrentPageTitle = originalTitle,
                NewTitle = originalTitle,
                Summary = _lastMoveReason
            };

        bool confirmed = await dialog.ShowDialog<bool>(shell);

        if (!confirmed)
            return;

        _lastMoveReason = dialog.Summary;
        if (!CanMoveCurrentArticle(workspace, originalTitle))
        {
            return;
        }

        if (string.Equals(
            originalTitle,
            dialog.NewTitle,
            StringComparison.Ordinal))
        {
            return;
        }

        string newTitle = dialog.NewTitle;

        var editor = workspace.Session.Editor;
        Exception? moveError = null;

        try
        {
            string summary = GetAdministrativeActionSummary(
                dialog.Summary,
                shell);

            moveError = await ExecuteArticleActionAsync(
                editor,
                "Move",
                () => editor.Move(
                    originalTitle,
                    newTitle,
                    summary,
                    dialog.DealWithAssocTalkPage,
                    dialog.NoRedirect,
                    dialog.Watch));
        }
        catch (Exception ex)
        {
            await ShowArticleActionErrorAsync(
                shell,
                "Move",
                $"Unable to move \"{originalTitle}\" to \"{newTitle}\".\n\n" +
                ex.Message);

            return;
        }

        bool succeeded =
            editor.State == AsyncApiEdit.EditState.Ready &&
            moveError is null;

        if (!succeeded)
        {
            await ShowArticleActionErrorAsync(
                shell,
                "Move",
                $"The move from \"{originalTitle}\" to \"{newTitle}\" failed.\n\n" +
                (moveError?.Message ?? "The API operation did not complete successfully."));

            return;
        }

        UpdateMovedArticleInList(workspace, originalTitle, newTitle);

        workspace.MakeList.StatusText =
            $"Moved {originalTitle} to {newTitle}.";
    }

    /// <summary>
    /// Opens the Avalonia Protect dialog for the current article.
    /// </summary>
    private async void OpenProtectArticleDialog()
    {
        if (DataContext is not WorkspaceViewModel workspace ||
            workspace.CurrentArticle is not { } article ||
            !CanProtectCurrentArticle(workspace))
        {
            return;
        }

        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
            return;

        string title = article.Name;
        ArticleActionDialogWindow dialog = new(ArticleAction.Protect)
        {
            CurrentPageTitle = title,
            EditProtectionLevel = workspace.Session.Page.EditProtection,
            MoveProtectionLevel = workspace.Session.Page.MoveProtection,
            Summary = _lastProtectReason
        };

        if (!await dialog.ShowDialog<bool>(shell))
            return;

        _lastProtectReason = dialog.Summary;

        if (!CanProtectCurrentArticle(workspace, title))
        {
            return;
        }

        var editor = workspace.Session.Editor;
        Exception? operationError = null;
        try
        {
            string summary = GetAdministrativeActionSummary(
                dialog.Summary,
                shell);

            operationError = await ExecuteArticleActionAsync(
                editor,
                "Protect",
                () => editor.Protect(
                    title,
                    summary,
                    dialog.ProtectExpiry,
                    dialog.EditProtectionLevel,
                    dialog.MoveProtectionLevel,
                    dialog.CascadingProtection,
                    dialog.Watch));
        }
        catch (Exception ex)
        {
            await ShowArticleActionErrorAsync(
                shell,
                "Protect",
                $"Unable to protect \"{title}\".\n\n{ex.Message}");

            return;
        }

        if (editor.State != AsyncApiEdit.EditState.Ready || operationError is not null)
        {
            await ShowArticleActionErrorAsync(
                shell,
                "Protect",
                $"Protection of \"{title}\" failed.\n\n" +
                (operationError?.Message ?? "The API operation did not complete successfully."));

            return;
        }

        workspace.MakeList.StatusText = $"Updated protection for {title}.";
    }

    /// <summary>
    /// Applies the optional application identification tag
    /// to an administrative action summary.
    /// </summary>
    private static string GetAdministrativeActionSummary(
        string summary,
        ShellWindow shell)
    {
        if (shell.DataContext is ShellViewModel shellViewModel &&
            shellViewModel.Preferences.General.AddUsingTwainToActionSummaries)
        {
            return summary + " (" + Variables.SummaryTag.Trim() + ")";
        }

        return summary;
    }

    /// <summary>
    /// Displays an administrative action failure message.
    /// </summary>
    private static async Task ShowArticleActionErrorAsync(
        ShellWindow shell,
        string action,
        string message)
    {
        await new ArticleActionValidationWindow(
            $"{action} failed",
            message)
            .ShowDialog(shell);
    }

    /// <summary>
    /// Executes an administrative API operation and captures
    /// any failure reported by the editor.
    /// </summary>
    private static async Task<Exception?> ExecuteArticleActionAsync(
        AsyncApiEdit editor,
        string operationName,
        Action execute)
    {
        Exception? operationError = null;

        void OnFailed(
            AsyncApiEdit sender,
            string operation,
            Exception exception)
        {
            if (operation == operationName)
                operationError = exception;
        }

        editor.OperationFailed += OnFailed;

        try
        {
            execute();
            await editor.WaitAsync();
        }
        finally
        {
            editor.OperationFailed -= OnFailed;
        }

        return operationError;
    }

    /// <summary>
    /// Determines whether the current article can be deleted.
    /// Also verifies that the article has not changed while
    /// the confirmation dialog was open.
    /// </summary>
    private static bool CanDeleteCurrentArticle(
        WorkspaceViewModel workspace,
        string? expectedTitle = null)
    {
        if (workspace.CurrentArticle is null ||
            !workspace.Options.CanDeleteCurrentPage ||
            workspace.Session.Editor.IsActive ||
            !workspace.Session.Page.Exists ||
            !workspace.Session.User.CanDeletePage(workspace.Session.Page))
        {
            return false;
        }

        return expectedTitle is null ||
            string.Equals(
                workspace.CurrentArticle.Name,
                expectedTitle,
                StringComparison.Ordinal);
    }

    /// <summary>
    /// Removes an article from the workspace article list
    /// after a successful administrative action.
    /// </summary>
    private static void RemoveArticleFromList(
        WorkspaceViewModel workspace,
        string title)
    {
        int index = workspace.MakeList.Articles
            .ToList()
            .FindIndex(article =>
                string.Equals(
                    article.Name,
                    title,
                    StringComparison.Ordinal));

        if (index >= 0)
        {
            workspace.MakeList.Articles.RemoveAt(index);
        }
    }

    /// <summary>
    /// Determines whether the current article can be moved.
    /// Also verifies that the selected article has not changed
    /// while the Move dialog was open.
    /// </summary>
    private static bool CanMoveCurrentArticle(
        WorkspaceViewModel workspace,
        string? expectedTitle = null)
    {
        if (workspace.CurrentArticle is null ||
            workspace.Session.Editor.IsActive ||
            !workspace.Session.Page.Exists ||
            !workspace.Session.User.CanMovePage(workspace.Session.Page))
        {
            return false;
        }

        return expectedTitle is null ||
            string.Equals(
                workspace.CurrentArticle.Name,
                expectedTitle,
                StringComparison.Ordinal);
    }

    /// <summary>
    /// Updates the workspace article list and selection
    /// after a successful page move.
    /// </summary>
    private static void UpdateMovedArticleInList(
        WorkspaceViewModel workspace,
        string originalTitle,
        string newTitle)
    {
        int index = workspace.MakeList.Articles
            .ToList()
            .FindIndex(article =>
                string.Equals(
                    article.Name,
                    originalTitle,
                    StringComparison.Ordinal));

        if (index >= 0)
        {
            Article movedArticle = new(newTitle);

            workspace.MakeList.Articles[index] = movedArticle;
            workspace.MakeList.SelectedArticle = movedArticle;
        }
    }

    /// <summary>
    /// Determines whether the current article can be protected.
    /// Also verifies that the selected article has not changed
    /// while the Protect dialog was open.
    /// </summary>
    private static bool CanProtectCurrentArticle(
        WorkspaceViewModel workspace,
        string? expectedTitle = null)
    {
        if (workspace.CurrentArticle is null ||
            !workspace.Options.CanProtectCurrentPage ||
            workspace.Session.Editor.IsActive ||
            !workspace.Session.Page.Exists ||
            !workspace.Session.User.IsSysop)
        {
            return false;
        }

        return expectedTitle is null ||
            string.Equals(
                workspace.CurrentArticle.Name,
                expectedTitle,
                StringComparison.Ordinal);
    }

    /// <summary>
    /// Removes the currently navigated duplicate wikilink while
    /// preserving its displayed text.
    /// </summary>
    private async void WikilinkManagementPanel_DuplicateWikilinkDelinkRequested(
        object? sender,
        EventArgs e)
    {
        if (DataContext is not WorkspaceViewModel viewModel)
            return;

        if (_selectedDuplicateWikilinkOffset < 0 ||
            _selectedDuplicateWikilinkLength < 4)
            return;

        string originalText =
            viewModel.Editor.Document.CurrentText;

        int offset = _selectedDuplicateWikilinkOffset;
        int length = _selectedDuplicateWikilinkLength;

        if (offset > originalText.Length - length)
            return;

        string selectedLink =
            originalText.Substring(offset, length);

        if (!selectedLink.StartsWith("[[", StringComparison.Ordinal) ||
            !selectedLink.EndsWith("]]", StringComparison.Ordinal))
            return;

        // Ensure the stored occurrence still belongs to the
        // duplicate target selected in Options.
        if (string.IsNullOrEmpty(_lastDuplicateWikilinkTarget))
            return;

        Dictionary<int, int> locations =
            Tools.GetDuplicateWikiLinkLocations(
                originalText,
                _lastDuplicateWikilinkTarget);

        if (!locations.TryGetValue(offset, out int currentLength) ||
            currentLength != length)
            return;

        string processedText =
            Parsers.DelinkSelectedWikiLink(
                originalText,
                offset,
                length);

        ArticleEditorView? editor =
            this.GetVisualDescendants()
                .OfType<ArticleEditorView>()
                .FirstOrDefault();

        if (editor is null)
            return;

        await editor.ApplyProcessedTextAsync(
            originalText,
            processedText);

        _selectedDuplicateWikilinkOffset = -1;
        _selectedDuplicateWikilinkLength = 0;
        _lastDuplicateWikilinkTarget = null;
        _duplicateWikilinkIndex = 0;
    }

    /// <summary>
    /// Delinks redundant occurrences of the selected duplicate
    /// wikilink targets while preserving their first occurrences.
    /// </summary>
    private async void WikilinkManagementPanel_DuplicateWikilinksBatchDelinkRequested(
        object? sender,
        IReadOnlyList<string> targets)
    {
        if (DataContext is not WorkspaceViewModel viewModel ||
            viewModel.CurrentArticle is null ||
            viewModel.Options.IsProcessingActive ||
            targets.Count == 0)
        {
            return;
        }

        try
        {
            string originalText =
                viewModel.Editor.Document.CurrentText;

            string processedText =
                Parsers.DelinkDuplicateWikiLinks(
                    originalText,
                    targets);

            if (string.Equals(
                    originalText,
                    processedText,
                    StringComparison.Ordinal))
            {
                return;
            }

            ArticleEditorView? editor =
                this.GetVisualDescendants()
                    .OfType<ArticleEditorView>()
                    .FirstOrDefault();

            if (editor is null)
                return;

            // Apply all changes through Monaco as one operation.
            await editor.ApplyProcessedTextAsync(
                originalText,
                processedText);

            // Invalidate previously navigated wikilink locations.
            _selectedDuplicateWikilinkOffset = -1;
            _selectedDuplicateWikilinkLength = 0;
            _lastDuplicateWikilinkTarget = null;
            _duplicateWikilinkIndex = 0;
        }
        catch (Exception ex)
        {
            ErrorHandler.HandleException(ex);
        }
    }

    /// <summary>
    /// Navigates to successive detected locations
    /// of an article alert.
    /// </summary>
    private async void ArticleAlertsPanel_AlertActivated(
        object? sender,
        ArticleAlertId alertId)
    {
        if (DataContext is not WorkspaceViewModel viewModel)
        {
            return;
        }

        (int Offset, int Length)? location =
            viewModel.GetNextAlertLocation(alertId);

        if (location is null)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[ArticleAlerts] No navigation location: {alertId}");

            return;
        }

        ArticleEditorView? editor =
            this.GetVisualDescendants()
                .OfType<ArticleEditorView>()
                .FirstOrDefault();

        if (editor is null)
        {
            System.Diagnostics.Debug.WriteLine(
                "[ArticleAlerts] Monaco editor view not found.");

            return;
        }

        await editor.NavigateToIssueAsync(
            location.Value.Offset,
            location.Value.Length);

        System.Diagnostics.Debug.WriteLine(
            $"[ArticleAlerts] Navigated: {alertId}, " +
            $"offset {location.Value.Offset}, " +
            $"length {location.Value.Length}");
    }

    /// <summary>
    /// Navigates to an individual structured wikilink occurrence
    /// within the current article.
    /// </summary>
    private async void WikilinkManagementPanel_WikilinkOccurrenceActivated(
        object? sender,
        WikilinkAnalysisResult result)
    {
        if (DataContext is not WorkspaceViewModel viewModel ||
            viewModel.CurrentArticle is null ||
            viewModel.Options.IsProcessingActive)
        {
            return;
        }

        ArticleWikilinkAnalysis? analysis =
            viewModel.CurrentWikilinkAnalysis;

        string articleText =
            viewModel.Editor.Document.CurrentText;

        // Reject results belonging to an outdated analysis.
        if (analysis is null ||
            !analysis.MatchesArticleText(articleText) ||
            !analysis.Results.Any(
                item => ReferenceEquals(item, result)))
        {
            return;
        }

        WikilinkOccurrence occurrence =
            result.Occurrence;

        int offset = occurrence.StartIndex;
        int length = occurrence.Length;

        // Verify that the stored occurrence remains within
        // the current article boundaries.
        if (offset < 0 ||
            length < 4 ||
            offset > articleText.Length - length)
        {
            return;
        }

        // Verify the exact original wikilink markup.
        if (!string.Equals(
                articleText.Substring(offset, length),
                occurrence.OriginalText,
                StringComparison.Ordinal))
        {
            return;
        }

        ArticleEditorView? editor =
            this.GetVisualDescendants()
                .OfType<ArticleEditorView>()
                .FirstOrDefault();

        if (editor is null)
        {
            return;
        }

        try
        {
            // Invalidate the previous duplicate navigation
            // selection to prevent accidental duplicate delinking.
            _selectedDuplicateWikilinkOffset = -1;
            _selectedDuplicateWikilinkLength = 0;
            _lastDuplicateWikilinkTarget = null;
            _duplicateWikilinkIndex = 0;

            await editor.NavigateToIssueAsync(
                offset,
                length);
        }
        catch (Exception ex)
        {
            ErrorHandler.HandleException(ex);
        }
    }

    /// <summary>
    /// Navigates to successive occurrences of a duplicate wikilink target.
    /// </summary>
    private async void WikilinkManagementPanel_DuplicateWikilinkActivated(
        object? sender,
        string target)
    {
        if (DataContext is not WorkspaceViewModel viewModel ||
            string.IsNullOrWhiteSpace(target))
        {
            return;
        }

        string articleText =
            viewModel.Editor.Document.CurrentText;

        Dictionary<int, int> locations =
            Tools.GetDuplicateWikiLinkLocations(articleText, target);

        if (locations.Count == 0)
            return;

        // Reset the cycle when a different target is selected.
        if (!string.Equals(
                _lastDuplicateWikilinkTarget,
                target,
                StringComparison.Ordinal))
        {
            _lastDuplicateWikilinkTarget = target;
            _duplicateWikilinkIndex = 0;
        }

        KeyValuePair<int, int>[] orderedLocations =
            locations.OrderBy(location => location.Key).ToArray();

        if (_duplicateWikilinkIndex >= orderedLocations.Length)
            _duplicateWikilinkIndex = 0;

        KeyValuePair<int, int> location =
            orderedLocations[_duplicateWikilinkIndex];

        _duplicateWikilinkIndex =
            (_duplicateWikilinkIndex + 1) % orderedLocations.Length;

        ArticleEditorView? editor =
            this.GetVisualDescendants()
                .OfType<ArticleEditorView>()
                .FirstOrDefault();

        if (editor is null)
            return;

        _selectedDuplicateWikilinkOffset = location.Key;
        _selectedDuplicateWikilinkLength = location.Value;

        await editor.NavigateToIssueAsync(
            location.Key,
            location.Value);
    }

    private void Navigation_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WorkspaceViewModel.IsNavigationCollapsed))
        {
            UpdateNavigationLayout();
        }
        else if (e.PropertyName == nameof(WorkspaceViewModel.IsOptionsVisible))
        {
            UpdateOptionsSidebarLayout();
        }
    }

    private void UpdateNavigationLayout()
    {
        bool collapsed =
            _navigationViewModel?.IsNavigationCollapsed == true;

        WorkspaceLayoutGrid.ColumnDefinitions[0].Width =
            new GridLength(collapsed ? 48 : 220);

        NavigationBorder.Padding =
            new Thickness(collapsed ? 4 : 12);
    }

    /// <summary>
    /// Shows or hides the resizable Options column without rebuilding its view.
    /// </summary>
    private void UpdateOptionsSidebarLayout()
    {
        bool visible = _navigationViewModel?.IsOptionsVisible == true;

        if (!visible && OptionsSidebarGrid.ColumnDefinitions[0].Width.Value > 0)
        {
            _optionsSidebarWidth = OptionsSidebarGrid.ColumnDefinitions[0].Width;
        }

        OptionsSidebarGrid.ColumnDefinitions[0].Width =
            visible ? _optionsSidebarWidth : new GridLength(0);

        OptionsSidebarGrid.ColumnDefinitions[1].Width =
            new GridLength(visible ? 8 : 0);
    }

    /// <summary>
    /// Initializes the embedded Custom Modules editor using the
    /// active workspace state, host, and shared preferences.
    /// </summary>
    private void InitializeCustomModules()
    {
        if (_customModuleView is not null)
        {
            return;
        }

        if (DataContext is not WorkspaceViewModel workspace)
        {
            return;
        }

        if (TopLevel.GetTopLevel(this) is not ShellWindow shell ||
            shell.DataContext is not ShellViewModel shellViewModel)
        {
            return;
        }

        _customModuleView = new CustomModule(
            workspace.CustomModuleState,
            workspace.TwainHost,
            shellViewModel.Preferences);

        _customModuleView.CloseRequested += (_, _) =>
        {
            workspace.ShowEditingCommand.Execute(null);
        };

        CustomModulesHost.Content = _customModuleView;

        // Apply the active theme immediately.
        // CustomModule remembers it if Monaco is still loading.
        _ = ApplyCustomModuleThemeAsync();
    }

    /// <summary>
    /// Opens Preferences using the current application settings.
    /// </summary>
    public void OpenEmbeddedPreferences()
    {
        if (DataContext is not WorkspaceViewModel workspace)
        {
            return;
        }

        if (TopLevel.GetTopLevel(this) is not ShellWindow shell ||
            shell.DataContext is not ShellViewModel shellViewModel)
        {
            return;
        }

        PreferencesView.BeginEditing(shellViewModel.Preferences);

        PreferencesView.LoadAppearanceSettings(
            shellViewModel.AppearanceSettings);

        // Load the currently active processing toolbar display mode.
        PreferencesView.LoadProcessingDisplayMode(
            workspace.Options.DisplayMode);

        // Load the currently active navigation display mode.
        PreferencesView.LoadNavigationDisplayMode(
            workspace.NavigationDisplayMode);

        workspace.ShowPreferencesCommand.Execute(null);
    }

    /// <summary>
    /// Opens Preferences directly on the Alerts tab.
    /// </summary>
    private void OpenAlertsPreferences()
    {
        OpenEmbeddedPreferences();

        PreferencesView.SelectAlertsTab();
    }

    /// <summary>
    /// Opens the saved profiles and login window through the shell.
    /// </summary>
    private void ProfilesButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is WorkspaceViewModel viewModel)
        {
            viewModel.ShowProfilesCommand.Execute(null);
        }
    }

    /// <summary>
    /// Applies accepted bot settings or discards canceled changes.
    /// </summary>
    private void BotSettingsView_Completed(
        object? sender,
        bool accepted)
    {
        if (DataContext is not WorkspaceViewModel workspace)
        {
            return;
        }

        if (accepted && _editingBotSettings is not null)
        {
            BotSettingsViewModel source = _editingBotSettings;
            BotSettingsViewModel target = workspace.BotSettings;

            target.AutoSaveEnabled = source.AutoSaveEnabled;
            target.AutoSaveDelay = source.AutoSaveDelay;
            target.MaximumEdits = source.MaximumEdits;
            target.SuppressUsingTwain = source.SuppressUsingTwain;
            target.NudgeEnabled = source.NudgeEnabled;
            target.SkipAfterRepeatedNudge = source.SkipAfterRepeatedNudge;
            target.AutomaticShutdownEnabled = source.AutomaticShutdownEnabled;
            target.ShutdownAction = source.ShutdownAction;
            target.DiffInBotMode = source.DiffInBotMode;
            target.IgnoreNoBots = source.IgnoreNoBots;
        }

        _editingBotSettings = null;
        BotSettingsView.DataContext = null;

        workspace.ShowEditingCommand.Execute(null);
    }

    /// <summary>
    /// Discards unaccepted bot settings when leaving the embedded view.
    /// </summary>
    private void BotSettingsView_PropertyChanged(
        object? sender,
        Avalonia.AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Avalonia.Visual.IsVisibleProperty &&
            !BotSettingsView.IsVisible)
        {
            _editingBotSettings = null;
            BotSettingsView.DataContext = null;
        }
    }

    /// <summary>
    /// Opens an editable copy of the current bot settings.
    /// </summary>
    public void OpenEmbeddedBotSettings()
    {
        if (DataContext is not WorkspaceViewModel workspace)
        {
            return;
        }

        BotSettingsViewModel current = workspace.BotSettings;

        _editingBotSettings = new BotSettingsViewModel
        {
            AutoSaveEnabled = current.AutoSaveEnabled,
            AutoSaveDelay = current.AutoSaveDelay,
            MaximumEdits = current.MaximumEdits,
            SuppressUsingTwain = current.SuppressUsingTwain,
            NudgeEnabled = current.NudgeEnabled,
            SkipAfterRepeatedNudge = current.SkipAfterRepeatedNudge,
            NudgeCount = current.NudgeCount,
            CurrentArticleNudgeCount = current.CurrentArticleNudgeCount,
            AutomaticShutdownEnabled = current.AutomaticShutdownEnabled,
            ShutdownAction = current.ShutdownAction,
            CanUseBotMode = current.CanUseBotMode,
            DiffInBotMode = current.DiffInBotMode,
            IgnoreNoBots = current.IgnoreNoBots
        };

        // Reset the actual processing counters, not just the editable copy.
        BotSettingsViewModel editingSettings = _editingBotSettings;

        editingSettings.ResetLiveNudgeCounters = () =>
        {
            current.ResetNudgeCountCommand.Execute(null);

            editingSettings.NudgeCount = current.NudgeCount;
            editingSettings.CurrentArticleNudgeCount =
                current.CurrentArticleNudgeCount;
        };

        BotSettingsView.DataContext = _editingBotSettings;

        workspace.ShowBotSettingsCommand.Execute(null);
    }

    /// <summary>
    /// Restores the original theme when Preferences is hidden
    /// without the user accepting the changes.
    /// </summary>
    private void PreferencesView_PropertyChanged(
        object? sender,
        AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Visual.IsVisibleProperty &&
            !PreferencesView.IsVisible)
        {
            PreferencesView.CancelChanges();
        }
    }

    /// <summary>
    /// Applies accepted preferences or discards canceled changes.
    /// </summary>
    private async void PreferencesView_Completed(
        object? sender,
        bool accepted)
    {
        if (DataContext is not WorkspaceViewModel workspace)
        {
            return;
        }

        if (TopLevel.GetTopLevel(this) is not ShellWindow shell ||
            shell.DataContext is not ShellViewModel shellViewModel)
        {
            return;
        }

        if (accepted)
        {
            PreferencesView.ApplyPreferences(
                shellViewModel.Preferences);

            workspace.ApplyRegexTypoListPreferences();

            shellViewModel.ApplySitePreferences();

            // Save the accepted application appearance preference.
            bool showToolbar =
                PreferencesView.ShowProcessingToolbar;

            shellViewModel.AppearanceSettings.ShowProcessingToolbar =
                showToolbar;

            // Remember the theme accepted in Preferences.
            shellViewModel.AppearanceSettings.Theme =
                PreferencesView.SelectedTheme;

            // Remember the processing toolbar display mode.
            shellViewModel.AppearanceSettings.DisplayMode =
                PreferencesView.ProcessingDisplayMode;

            // Remember the navigation pane display mode.
            shellViewModel.AppearanceSettings.NavigationDisplayMode =
                PreferencesView.NavigationDisplayMode;

            // Remember the Edit Bar visibility and display mode.
            shellViewModel.AppearanceSettings.ShowEditBar =
                PreferencesView.ShowEditBar;

            shellViewModel.AppearanceSettings.EditBarDisplayMode =
                PreferencesView.EditBarDisplayMode;

            shellViewModel.AppearanceSettings.AlwaysConfirmExit =
               PreferencesView.PrefAskForTerminate;

            // Persist the application appearance preferences.
            ApplicationAppearanceSettingsStore.Save(
                shellViewModel.AppearanceSettings);

            ApplyEditBarAppearance(shellViewModel.AppearanceSettings);

            // Apply the accepted preference to the current shell.
            shellViewModel.IsToolbarExpanded = showToolbar;

            // Apply the accepted processing toolbar display mode.
            workspace.Options.DisplayMode =
                PreferencesView.ProcessingDisplayMode;

            // Apply the accepted navigation display mode.
            workspace.NavigationDisplayMode =
                PreferencesView.NavigationDisplayMode;

            if (workspace.Editor.ApplyAppearanceRequested
                is { } applyAppearance)
            {
                await applyAppearance();
            }

            // Refresh article alert diagnostic highlighting.
            await workspace.RefreshArticleAlertMarkersAsync();

            await workspace.RefreshWikilinkDecorationsAsync();
        }
        else
        {
            PreferencesView.CancelChanges();
        }

        workspace.ShowEditingCommand.Execute(null);
    }

    /// <summary>
    /// Applies the Edit Bar appearance preferences.
    /// </summary>
    private void ApplyEditBarAppearance(
        ApplicationAppearanceSettings settings)
    {
        ArticleEditorView? editor =
            this.GetVisualDescendants()
                .OfType<ArticleEditorView>()
                .FirstOrDefault();

        if (editor is null)
        {
            return;
        }

        editor.SetEditToolbarVisibility(settings.ShowEditBar);

        EditToolbarDisplayMode mode =
            settings.EditBarDisplayMode switch
            {
                Twain.UI.Controls.DisplayMode.IconsOnly =>
                    EditToolbarDisplayMode.Icons,

                Twain.UI.Controls.DisplayMode.TextOnly =>
                    EditToolbarDisplayMode.Text,

                _ => EditToolbarDisplayMode.IconsAndText
            };

        editor.SetEditToolbarDisplayMode(mode);
    }

    private void ProfilesView_Completed(
        object? sender,
        bool loggedIn)
    {
        if (DataContext is not WorkspaceViewModel viewModel)
        {
            return;
        }

        if (loggedIn &&
            TopLevel.GetTopLevel(this) is ShellWindow shell)
        {
            shell.NotifyLoginCompleted();
        }

        viewModel.ShowEditingCommand.Execute(null);
    }

    /// <summary>
    /// Opens the embedded Custom Modules editor.
    /// </summary>
    private void CustomModulesButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenEmbeddedCustomModules();
    }

    /// <summary>
    /// Opens the embedded Custom Modules editor.
    /// </summary>
    public void OpenEmbeddedCustomModules()
    {
        if (DataContext is not WorkspaceViewModel workspace)
        {
            return;
        }

        InitializeCustomModules();

        if (_customModuleView is null)
        {
            return;
        }

        workspace.ShowCustomModulesCommand.Execute(null);
    }

    /// <summary>
    /// Opens the regular expression tester through the shell.
    /// </summary>
    private void RegexTesterButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        shell.OpenRegexTester();
    }

    /// <summary>
    /// Opens the C# expression evaluator through the shell.
    /// </summary>
    private void CSharpExpressionEvaluatorButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        shell.OpenCSharpExpressionEvaluator();
    }

    /// <summary>
    /// Opens the database scanner through the shell.
    /// </summary>
    private void DatabaseScannerButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        shell.OpenDatabaseScanner();
    }

    /// <summary>
    /// Opens the list comparer through the shell.
    /// </summary>
    private void ListComparerButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        shell.OpenListComparer();
    }

    /// <summary>
    /// Opens the list splitter through the shell.
    /// </summary>
    private void ListSplitterButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        shell.OpenListSplitter();
    }

    /// <summary>
    /// Opens the About Twain window through the shell.
    /// </summary>
    private void AboutButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        shell.OpenAbout();
    }

    private async void OpenSettingsButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is ShellWindow shell)
        {
            await shell.OpenSettingsAsync();
        }
    }

    /// <summary>
    /// Saves the current settings through the application shell.
    /// </summary>
    private async void SaveSettingsButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        await shell.SaveSettingsAsync();
    }

    /// <summary>
    /// Opens Save As through the application shell.
    /// </summary>
    private async void SaveSettingsAsButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        await shell.SaveSettingsAsAsync();
    }

    /// <summary>
    /// Opens the external processing window through the shell.
    /// </summary>
    private void ExternalProcessingButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        shell.OpenExternalProcessing();
    }

    /// <summary>
    /// Exits Twain through the application shell.
    /// </summary>
    private void ExitButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        shell.ExitApplication();
    }

    private async void BotSettingsButton_Click(
    object? sender,
    RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not ShellWindow shell)
        {
            return;
        }

        await shell.OpenBotSettingsAsync();
    }

    /// <summary>
    /// Opens the find and replace configuration dialog
    /// using an independent working copy of the active settings.
    /// </summary>
    /// <param name="sender">
    /// The object that raised the event.
    /// </param>
    /// <param name="e">
    /// The event data associated with the click.
    /// </param>
    private async void FindReplaceNormalSettingsButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not WorkspaceViewModel workspace ||
            TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        OptionsViewModel viewModel = workspace.Options;

        FindReplaceViewModel activeSettings =
            viewModel.FindReplace;

        // Create an independent working copy of the configuration.
        FindReplaceViewModel workingSettings = new()
        {
            IgnoreLinks = activeSettings.IgnoreLinks,
            IgnoreMore = activeSettings.IgnoreMore,
            AppendToSummary = activeSettings.AppendToSummary
        };

        workingSettings.LoadRows(
            activeSettings.GetRows());

        FindReplaceWindow window =
            new(workingSettings);

        bool accepted =
            await window.ShowDialog<bool>(owner);

        if (!accepted)
        {
            return;
        }

        // Apply the configuration only after explicit acceptance.
        activeSettings.LoadRows(
            workingSettings.GetRows());

        activeSettings.IgnoreLinks =
            workingSettings.IgnoreLinks;

        activeSettings.IgnoreMore =
            workingSettings.IgnoreMore;

        activeSettings.AppendToSummary =
            workingSettings.AppendToSummary;
    }

    /// <summary>
    /// Shows or hides the Replace Special configuration window.
    /// </summary>
    /// <param name="sender">
    /// The object that raised the event.
    /// </param>
    /// <param name="e">
    /// The event data associated with the click.
    /// </param>
    private void FindReplaceAdvancedSettingsButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not WorkspaceViewModel workspace)
        {
            return;
        }

        OptionsViewModel viewModel = workspace.Options;

        if (_replaceSpecialWindow is null)
        {
            _replaceSpecialWindow = new ReplaceSpecialWindow();

            _replaceSpecialWindow.LoadRules(
                viewModel.AdvancedFindReplaceRules);

            _replaceSpecialWindow.Closed +=
                ReplaceSpecialWindow_Closed;

            _replaceSpecialWindow.Show();
            return;
        }

        if (_replaceSpecialWindow.IsVisible)
        {
            _replaceSpecialWindow.Hide();
            return;
        }

        _replaceSpecialWindow.Show();
    }

    /// <summary>
    /// Saves the advanced Find and Replace rules and clears
    /// the cached configuration window.
    /// </summary>
    private void ReplaceSpecialWindow_Closed(
        object? sender,
        EventArgs e)
    {
        if (_replaceSpecialWindow is not null &&
            DataContext is WorkspaceViewModel workspace)
        {
            workspace.Options.AdvancedFindReplaceRules =
                _replaceSpecialWindow.GetRules();
        }

        _replaceSpecialWindow = null;
    }

    /// <summary>
    /// Opens the template substitution configuration dialog.
    /// </summary>
    /// <param name="sender">
    /// The object that raised the event.
    /// </param>
    /// <param name="e">
    /// The event data associated with the click.
    /// </param>
    private async void TemplateSubstitutionButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not WorkspaceViewModel workspace ||
            TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        OptionsViewModel viewModel = workspace.Options;

        SubstTemplatesWindow window =
            new(
                viewModel.TemplateSubstitutionTemplates,
                viewModel.TemplateSubstitutionExpandRecursively,
                viewModel.TemplateSubstitutionIgnoreUnformatted,
                viewModel.TemplateSubstitutionIncludeComments);

        bool accepted =
            await window.ShowDialog<bool>(owner);

        if (!accepted)
        {
            return;
        }

        viewModel.TemplateSubstitutionTemplates =
            [.. window.TemplateList];

        viewModel.TemplateSubstitutionExpandRecursively =
            window.ExpandRecursively;

        viewModel.TemplateSubstitutionIgnoreUnformatted =
            window.IgnoreUnformatted;

        viewModel.TemplateSubstitutionIncludeComments =
            window.IncludeComments;
    }
}