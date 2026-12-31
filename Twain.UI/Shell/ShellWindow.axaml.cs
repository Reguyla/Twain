using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.Disambiguation;
using Twain.Core.Workspaces.Panes;
using Twain.CustomModules;
using Twain.UI.About;
using Twain.UI.Authentication;
using Twain.UI.BotSettings;
using Twain.UI.Captcha;
using Twain.UI.Controls;
using Twain.UI.Controls.Lists;
using Twain.UI.DBScanner;
using Twain.UI.Disambiguation;
using Twain.UI.Exit;
using Twain.UI.ExternalPrograms;
using Twain.UI.Notifications;
using Twain.UI.Settings;
using Twain.UI.Shell;
using Twain.UI.Talk;
using Twain.UI.Updates;

namespace Twain.UI.Views.Shell;

/// <summary>
/// Hosts the top-level Twain user interface.
/// </summary>
public partial class ShellWindow : Window
{
    /// <summary>
    /// Initializes the shell window.
    /// </summary>
    public ShellWindow()
    {
        InitializeComponent();

        DataContextChanged += ShellWindow_DataContextChanged;
        Closing += ShellWindow_Closing;
        Opened += ShellWindow_Opened;
    }

    private ShellViewModel? _subscribedShellViewModel;

    /// <summary>
    /// Stores pending session notifications in display order.
    /// Accessed exclusively on the UI thread.
    /// </summary>
    private readonly Queue<(
        Session Session,
        SessionNotificationEventArgs Notification)>
        _pendingSessionNotifications = new();

    /// <summary>
    /// Indicates whether session notifications are
    /// currently being displayed.
    /// </summary>
    private bool _displayingSessionNotifications;

    /// <summary>
    /// Tracks the elapsed time since the application shell was created.
    /// </summary>
    private readonly Stopwatch _applicationSessionTimer =
        Stopwatch.StartNew();

    /// <summary>
    /// Indicates whether an exit confirmation dialog is currently open.
    /// </summary>
    private bool _exitConfirmationInProgress;

    /// <summary>
    /// Indicates whether the user has confirmed application exit.
    /// </summary>
    private bool _exitConfirmed;

    private void ShellWindow_DataContextChanged(
        object? sender,
        EventArgs e)
    {
        if (_subscribedShellViewModel is not null)
        {
            _subscribedShellViewModel.Session
                .AuthenticationCodeProvider = null;

            _subscribedShellViewModel.Session.NotificationRequested -=
                Session_NotificationRequested;

            _subscribedShellViewModel.NewTalkMessagesDetected -=
                ShellViewModel_NewTalkMessagesDetected;

            // Unsubscribe from settings-loaded notifications.
            _subscribedShellViewModel.SettingsLoaded -=
                ShellViewModel_SettingsLoaded;

            _subscribedShellViewModel.Workspace
                .NewTalkMessagesNotificationRequested = null;

            _subscribedShellViewModel.Workspace
                .RequestDisambiguationAsync = null;

            _subscribedShellViewModel.Workspace
                .CaptchaVerificationRequested = null;

            _subscribedShellViewModel.Workspace
                .ArticleReadyNotificationRequested -=
                Workspace_ArticleReadyNotificationRequested;
        }

        _subscribedShellViewModel = DataContext as ShellViewModel;

        if (_subscribedShellViewModel is not ShellViewModel viewModel)
        {
            return;
        }

        viewModel.Session.AuthenticationCodeProvider =
            new AvaloniaAuthenticationCodeProvider(() => this);

        viewModel.Session.NotificationRequested +=
            Session_NotificationRequested;

        viewModel.Workspace.ConfirmShutdownRequested =
            ConfirmShutdownAsync;

        viewModel.Workspace.ConfirmSpamFilterRetryRequested =
            ConfirmSpamFilterRetryAsync;

        viewModel.Workspace.RequestDisambiguationAsync =
            ShowDisambiguationAsync;

        viewModel.NewTalkMessagesDetected +=
            ShellViewModel_NewTalkMessagesDetected;

        // Subscribe to settings-loaded notifications.
        viewModel.SettingsLoaded +=
            ShellViewModel_SettingsLoaded;

        viewModel.Workspace.NewTalkMessagesNotificationRequested =
            () => ShellViewModel_NewTalkMessagesDetected(
                viewModel,
                EventArgs.Empty);

        viewModel.Workspace.CaptchaVerificationRequested =
            ShellViewModel_CaptchaVerificationRequested;

        viewModel.Workspace.ArticleReadyNotificationRequested +=
            Workspace_ArticleReadyNotificationRequested;
    }

    /// <summary>
    /// Performs the configured notifications when an article
    /// is ready for manual review and saving.
    /// </summary>
    /// <param name="beep">
    /// Whether to play the system notification sound.
    /// </param>
    /// <param name="flash">
    /// Whether to request attention for the application window.
    /// </param>
    private void Workspace_ArticleReadyNotificationRequested(
        bool beep,
        bool flash)
    {
        var viewModel = _subscribedShellViewModel;

        Dispatcher.UIThread.Post(() =>
        {
            if (viewModel is null ||
                !ReferenceEquals(_subscribedShellViewModel, viewModel) ||
                !IsVisible ||
                !viewModel.Workspace.Options.IsProcessing ||
                viewModel.Workspace.Options.IsProcessingActive)
            {
                return;
            }

            if (beep)
            {
                try
                {
                    SystemNotificationService.PlayNotificationSound();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(
                        $"Unable to play notification sound: {ex}");
                }
            }

            if (flash)
            {
                try
                {
                    var platformHandle = TryGetPlatformHandle();

                    if (platformHandle is not null &&
                        platformHandle.HandleDescriptor == "HWND")
                    {
                        SystemNotificationService.RequestWindowAttention(
                            platformHandle.Handle);
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(
                        $"Unable to request window attention: {ex}");
                }
            }
        });
    }

    /// <summary>
    /// Synchronizes the embedded Preferences controls
    /// and article editor appearance with the newly
    /// loaded settings file.
    /// </summary>
    private async void ShellViewModel_SettingsLoaded(
        object? sender,
        EventArgs e)
    {
        if (sender is not ShellViewModel viewModel ||
            !ReferenceEquals(_subscribedShellViewModel, viewModel))
        {
            return;
        }

        try
        {
            MainWorkspaceView.RefreshLoadedPreferences(
                viewModel.Preferences);

            // Apply the loaded appearance preferences
            // to the active article editor.
            if (viewModel.Workspace.Editor.ApplyAppearanceRequested
                is { } applyAppearance)
            {
                await applyAppearance();
            }

            // Apply the loaded article alert highlighting preference.
            await viewModel.Workspace.RefreshArticleAlertMarkersAsync();

            await viewModel.Workspace.RefreshWikilinkDecorationsAsync();
        }
        catch (Exception ex)
        {
            ErrorHandler.HandleException(ex);
        }
    }

    /// <summary>
    /// Queues a session notification for presentation
    /// on the Avalonia UI thread.
    /// </summary>
    /// <param name="sender">
    /// The session that generated the notification.
    /// </param>
    /// <param name="e">
    /// The notification to display.
    /// </param>
    private void Session_NotificationRequested(
        object? sender,
        SessionNotificationEventArgs e)
    {
        if (sender is not Session session)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(
                    _subscribedShellViewModel?.Session,
                    session))
            {
                return;
            }

            _pendingSessionNotifications.Enqueue((session, e));

            _ = DisplayPendingSessionNotificationsAsync();
        });
    }

    /// <summary>
    /// Displays pending session notifications sequentially.
    /// </summary>
    /// <remarks>
    /// Must be called on the UI thread. Notifications belonging
    /// to a previously active session are discarded.
    /// </remarks>
    private async Task DisplayPendingSessionNotificationsAsync()
    {
        if (_displayingSessionNotifications || !IsVisible)
        {
            return;
        }

        _displayingSessionNotifications = true;

        try
        {
            while (IsVisible &&
                   _pendingSessionNotifications.Count > 0)
            {
                var pending =
                    _pendingSessionNotifications.Dequeue();

                if (!ReferenceEquals(
                        _subscribedShellViewModel?.Session,
                        pending.Session))
                {
                    continue;
                }

                try
                {
                    MessageDialogWindow dialog =
                        new(pending.Notification);

                    await dialog.ShowDialog<bool>(this);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(
                        $"Unable to display session notification: {ex}");
                }
            }
        }
        finally
        {
            _displayingSessionNotifications = false;
        }
    }

    /// <summary>
    /// Checks for updates after the main shell opens.
    /// </summary>
    private async void ShellWindow_Opened(
        object? sender,
        EventArgs e)
    {
        Opened -= ShellWindow_Opened;
        await DisplayPendingSessionNotificationsAsync();

        if (DataContext is not ShellViewModel viewModel)
        {
            return;
        }

        try
        {
            bool updateAvailable =
                await viewModel.CheckForUpdatesOnStartupAsync();

            if (!updateAvailable ||
                !IsVisible ||
                viewModel.AvailableUpdate is not { } update)
            {
                return;
            }

            var notesButton = new Button
            {
                Content = "View release notes",
                IsEnabled = viewModel.CanViewReleaseNotes
            };

            var updateButton = new Button
            {
                Content = "Update",
                MinWidth = 90
            };

            var laterButton = new Button
            {
                Content = "Later",
                MinWidth = 90
            };

            var dialog = new Window
            {
                Title = "Twain Update Available",
                Width = 480,
                SizeToContent = SizeToContent.Height,
                CanResize = false,
                WindowStartupLocation =
                    WindowStartupLocation.CenterOwner,
                Content = new StackPanel
                {
                    Margin = new Avalonia.Thickness(20),
                    Spacing = 16,
                    Children =
                {
                    new TextBlock
                    {
                        Text =
                            $"Twain {update.Version} is available.",
                        TextWrapping =
                            Avalonia.Media.TextWrapping.Wrap
                    },
                    new StackPanel
                    {
                        Orientation =
                            Avalonia.Layout.Orientation.Horizontal,
                        HorizontalAlignment =
                            Avalonia.Layout.HorizontalAlignment.Right,
                        Spacing = 10,
                        Children =
                        {
                            notesButton,
                            updateButton,
                            laterButton
                        }
                    }
                }
                }
            };

            notesButton.Click += async (_, _) =>
            {
                notesButton.IsEnabled = false;

                try
                {
                    var notesWindow = new ReleaseNotesWindow(update);

                    await notesWindow.ShowDialog(dialog);
                }
                catch (Exception ex)
                {
                    ErrorHandler.HandleException(ex);
                }
                finally
                {
                    notesButton.IsEnabled =
                        viewModel.CanViewReleaseNotes;
                }
            };

            updateButton.Click += (_, _) => dialog.Close(true);
            laterButton.Click += (_, _) => dialog.Close(false);

            bool install =
                await dialog.ShowDialog<bool>(this);

            if (!install || !IsVisible)
            {
                return;
            }

            await ShowStartupUpdateInstallationAsync(viewModel);
        }
        catch (Exception ex)
        {
            // Startup update failures must not interrupt normal use.
            Debug.WriteLine(
                $"Unable to display startup update notification: {ex}");
        }
    }

    /// <summary>
    /// Uses the existing About update controls and restart
    /// confirmation to install the startup-discovered update.
    /// </summary>
    private async Task ShowStartupUpdateInstallationAsync(
        ShellViewModel viewModel)
    {
        var aboutWindow = new AboutBoxWindow
        {
            DataContext = viewModel
        };

        aboutWindow.Opened += async (_, _) =>
        {
            try
            {
                if (viewModel.InstallUpdateCommand.CanExecute(null))
                {
                    await viewModel.InstallUpdateCommand.ExecuteAsync(null);
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex);
            }
        };

        await aboutWindow.ShowDialog(this);
    }

    private bool _talkMessageDialogVisible;

    /// <summary>
    /// Indicates whether a CAPTCHA verification dialog
    /// is currently open.
    /// </summary>
    private bool _captchaDialogVisible;

    /// <summary>
    /// Displays the talk-message notification when requested
    /// by the active shell view model.
    /// </summary>
    private async void ShellViewModel_NewTalkMessagesDetected(
        object? sender,
        EventArgs e)
    {
        if (_talkMessageDialogVisible)
        {
            return;
        }

        if (DataContext is not ShellViewModel viewModel ||
            !viewModel.IsLoggedIn)
        {
            return;
        }

        _talkMessageDialogVisible = true;

        try
        {
            // Match legacy AWB behavior: stop processing before
            // allowing the user to view new talk-page messages.
            viewModel.Workspace.StopProcessingCommand.Execute(null);

            Activate();

            TalkMessageWindow dialog = new();

            bool viewMessages =
                await dialog.ShowDialog<bool>(this);

            if (!viewMessages)
            {
                return;
            }

            Tools.OpenUserTalkInBrowser(viewModel.Session.User.Name);

            viewModel.Session.Editor.SynchronousEditor.ClearNewMessages();
        }

        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Unable to display or process talk-message notification: {ex}");

            ErrorHandler.HandleException(ex);
        }
        finally
        {
            _talkMessageDialogVisible = false;
        }
    }

    /// <summary>
    /// Displays the CAPTCHA verification dialog for the
    /// pending article edit in the active workspace.
    /// </summary>
    private async void ShellViewModel_CaptchaVerificationRequested()
    {
        if (_captchaDialogVisible)
        {
            return;
        }

        if (DataContext is not ShellViewModel viewModel)
        {
            return;
        }

        var workspace = viewModel.Workspace;

        var pendingEdit = workspace.PendingCaptchaEdit;

        if (pendingEdit is null)
        {
            return;
        }

        _captchaDialogVisible = true;

        try
        {
            Activate();

            CaptchaViewModel captchaViewModel = new(
                workspace,
                pendingEdit);

            CaptchaWindow dialog = new(
                captchaViewModel);

            bool saved =
                await dialog.ShowDialog<bool>(this);

            // Ensure processing does not remain suspended
            // if the dialog closes without completing verification.
            if (!saved && workspace.IsCaptchaPending)
            {
                workspace.StopProcessingCommand.Execute(null);
            }
        }
        catch (Exception ex)
        {
            // Preserve the article if the verification
            // dialog cannot be displayed or completed.
            workspace.StopProcessingCommand.Execute(null);

            ErrorHandler.HandleException(ex);
        }
        finally
        {
            _captchaDialogVisible = false;
        }
    }

    /// <summary>
    /// Displays the profile login workflow for the active session.
    /// </summary>
    public Task ShowLoginAsync()
    {
        if (DataContext is ShellViewModel viewModel)
        {
            viewModel.Workspace.ShowProfilesCommand.Execute(null);
        }

        return Task.CompletedTask;
    }

    public void NotifyLoginCompleted()
    {
        if (DataContext is ShellViewModel viewModel)
        {
            viewModel.LoginCompleted();
        }
    }

    /// <summary>
    /// Opens Profiles or logs out of the active wiki session.
    /// </summary>
    private async void LoginProfilesMenuItem_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not ShellViewModel viewModel)
        {
            return;
        }

        if (!viewModel.IsLoggedIn)
        {
            await ShowLoginAsync();
            return;
        }

        try
        {
            await viewModel.LogoutAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Unable to log out: {ex}");

            viewModel.LoginCompleted();
        }
    }

    /// <summary>
    /// Handles application exit requests and displays the exit
    /// confirmation dialog when required by the user's preferences.
    /// </summary>
    private async void ShellWindow_Closing(
        object? sender,
        WindowClosingEventArgs e)
    {
        if (_exitConfirmed)
        {
            return;
        }

        if (DataContext is not ShellViewModel viewModel)
        {
            return;
        }

        if (_exitConfirmationInProgress)
        {
            e.Cancel = true;
            return;
        }

        if (!viewModel.AppearanceSettings.AlwaysConfirmExit)
        {
            viewModel.Workspace.StopProcessingCommand.Execute(null);
            return;
        }

        // Cancel the initial closing request while awaiting confirmation.
        e.Cancel = true;

        _exitConfirmationInProgress = true;

        try
        {
            ExitQuestionWindow dialog = new(
                _applicationSessionTimer.Elapsed,
                viewModel.Workspace.TotalEdits,
                string.Empty);

            bool confirmed =
                await dialog.ShowDialog<bool>(this);

            if (!confirmed)
            {
                return;
            }

            if (dialog.CheckBoxDontAskAgain)
            {
                viewModel.AppearanceSettings.AlwaysConfirmExit = false;

                ApplicationAppearanceSettingsStore.Save(
                    viewModel.AppearanceSettings);
            }

            viewModel.Workspace.StopProcessingCommand.Execute(null);

            // Allow the subsequent closing request to proceed
            // without displaying another confirmation dialog.
            _exitConfirmed = true;

            Close();
        }
        catch (Exception ex)
        {
            _exitConfirmed = false;

            ErrorHandler.HandleException(ex);
        }
        finally
        {
            _exitConfirmationInProgress = false;
        }
    }

    /// <summary>
    /// Closes the Twain application window.
    /// </summary>
    public void ExitApplication()
    {
        Close();
    }

    private void ExitMenuItem_Click(
        object? sender,
        RoutedEventArgs e)
    {
        ExitApplication();
    }

    /// <summary>
    /// Opens Custom Modules inside the workspace.
    /// </summary>
    public Task OpenCustomModuleAsync()
    {
        MainWorkspaceView.OpenEmbeddedCustomModules();

        return Task.CompletedTask;
    }

    private async void MakeModuleMenuItem_Click(
        object? sender,
        RoutedEventArgs e)
    {
        await OpenCustomModuleAsync();
    }

    /// <summary>
    /// Opens the external processing window.
    /// </summary>
    public async void OpenExternalProcessing()
    {
        ExternalProgramWindow window = new();
        await window.ShowDialog<bool>(this);
    }

    private void ExternalProcessingMenuItem_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenExternalProcessing();
    }

    /// <summary>
    /// Opens the regular expression tester window.
    /// </summary>
    public async void OpenRegexTester()
    {
        RegexTesterWindow window = new();

        await window.ShowDialog(this);
    }

    private void RegexTesterMenuItem_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenRegexTester();
    }

    /// <summary>
    /// Opens the database scanner using the active workspace.
    /// </summary>
    public async void OpenDatabaseScanner()
    {
        if (DataContext is not ShellViewModel viewModel)
        {
            return;
        }

        DatabaseScannerWindow window = new(
            viewModel.Workspace);

        await window.ShowDialog(this);
    }

    private void DatabaseScannerMenuItem_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenDatabaseScanner();
    }

    /// <summary>
    /// Opens the list comparer window.
    /// </summary>


    public async void OpenListComparer()
    {
        if (DataContext is not ShellViewModel viewModel)
        {
            return;
        }

        var workspace = viewModel.Workspace;
        var articles = workspace.MakeList.Articles.ToList();

        int preference =
            workspace.Preferences.Tool.ListComparerUseCurrentArticleList;

        bool useCurrentList = false;

        switch (preference)
        {
            case 0: // Ask
                if (articles.Count > 0)
                {
                    var yesButton = new Button
                    {
                        Content = "Yes",
                        MinWidth = 90
                    };

                    var noButton = new Button
                    {
                        Content = "No",
                        MinWidth = 90
                    };

                    var dialog = new Window
                    {
                        Title = "Copy Article List?",
                        Width = 440,
                        SizeToContent = SizeToContent.Height,
                        CanResize = false,
                        WindowStartupLocation =
                            WindowStartupLocation.CenterOwner,
                        Content = new StackPanel
                        {
                            Margin = new Avalonia.Thickness(20),
                            Spacing = 16,
                            Children =
                        {
                            new TextBlock
                            {
                                Text =
                                    "Would you like to copy your current " +
                                    "Article List to the List Comparer?",
                                TextWrapping =
                                    Avalonia.Media.TextWrapping.Wrap
                            },
                            new StackPanel
                            {
                                Orientation =
                                    Avalonia.Layout.Orientation.Horizontal,
                                HorizontalAlignment =
                                    Avalonia.Layout.HorizontalAlignment.Right,
                                Spacing = 10,
                                Children =
                                {
                                    yesButton,
                                    noButton
                                }
                            }
                        }
                        }
                    };

                    yesButton.Click += (_, _) => dialog.Close(true);
                    noButton.Click += (_, _) => dialog.Close(false);

                    useCurrentList =
                        await dialog.ShowDialog<bool>(this);
                }
                break;

            case 1: // Always
                useCurrentList = true;
                break;

            case 2: // Never
            default:
                useCurrentList = false;
                break;
        }

        ListComparerWindow window =
            useCurrentList
                ? new ListComparerWindow(
                    workspace.Session,
                    workspace.Preferences,
                    articles)
                : new ListComparerWindow(
                    workspace.Session,
                    workspace.Preferences);

        window.UseListRequested += async (_, selectedArticles) =>
        {
            if (workspace.Options.IsProcessing)
            {
                var okButton = new Button
                {
                    Content = "OK",
                    MinWidth = 90
                };

                var dialog = new Window
                {
                    Title = "Article Processing Active",
                    Width = 440,
                    SizeToContent = SizeToContent.Height,
                    CanResize = false,
                    WindowStartupLocation =
                        WindowStartupLocation.CenterOwner,
                    Content = new StackPanel
                    {
                        Margin = new Avalonia.Thickness(20),
                        Spacing = 16,
                        Children =
                {
                    new TextBlock
                    {
                        Text =
                            "The article list cannot be replaced " +
                            "while Twain is processing articles. " +
                            "Stop processing before using this list.",
                        TextWrapping =
                            Avalonia.Media.TextWrapping.Wrap
                    },
                    new StackPanel
                    {
                        Orientation =
                            Avalonia.Layout.Orientation.Horizontal,
                        HorizontalAlignment =
                            Avalonia.Layout.HorizontalAlignment.Right,
                        Children = { okButton }
                    }
                }
                    }
                };

                okButton.Click += (_, _) => dialog.Close();

                await dialog.ShowDialog(window);
                return;
            }

            workspace.MakeList.ReplaceArticles(selectedArticles);
            window.Close();
        };


        await window.ShowDialog(this);
    }

    private void ListComparerMenuItem_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenListComparer();
    }

    /// <summary>
    /// Opens the list splitter window.
    /// </summary>

    public async void OpenListSplitter()
    {
        if (DataContext is not ShellViewModel viewModel)
            return;

        var workspace = viewModel.Workspace;

        ListSplitterWindow window = new(
            workspace.Session,
            workspace.Preferences);

        await window.ShowDialog(this);
    }


    private void ListSplitterMenuItem_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenListSplitter();
    }

    /// <summary>
    /// Opens the bot processing settings window.
    /// </summary>
    /// <summary>
    /// Opens bot processing settings inside the workspace.
    /// </summary>
    public Task OpenBotSettingsAsync()
    {
        MainWorkspaceView.OpenEmbeddedBotSettings();

        return Task.CompletedTask;
    }

    /// <summary>
    /// Confirms the configured action after article processing completes.
    /// </summary>
    /// <param name="shutdownAction">
    /// The configured action to confirm.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the user confirms the action;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public async Task<bool> ConfirmShutdownAsync(
        BotShutdownAction shutdownAction)
    {
        var window =
            new ShutdownNotificationWindow(
                shutdownAction);

        return await window.ShowDialog<bool>(this);
    }

    /// <summary>
    /// Asks whether to retry an edit rejected by the wiki's
    /// spam blacklist.
    /// </summary>
    public async Task<bool> ConfirmSpamFilterRetryAsync(
        string blockedUrl)
    {
        var retryButton = new Button
        {
            Content = "Retry",
            MinWidth = 90
        };

        var skipButton = new Button
        {
            Content = "Skip Article",
            MinWidth = 90
        };

        var dialog = new Window
        {
            Title = "Spam Blacklist",
            Width = 440,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation =
                WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Avalonia.Thickness(20),
                Spacing = 16,
                Children =
            {
                new TextBlock
                {
                    Text =
                        "The wiki rejected this edit because " +
                        "of its spam blacklist.\n\n" +
                        $"Blocked URL: {blockedUrl}\n\n" +
                        "Would you like to retry the edit?",
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap
                },
                new StackPanel
                {
                    Orientation =
                        Avalonia.Layout.Orientation.Horizontal,
                    HorizontalAlignment =
                        Avalonia.Layout.HorizontalAlignment.Right,
                    Spacing = 10,
                    Children =
                    {
                        retryButton,
                        skipButton
                    }
                }
            }
            }
        };

        retryButton.Click += (_, _) => dialog.Close(true);
        skipButton.Click += (_, _) => dialog.Close(false);

        return await dialog.ShowDialog<bool>(this);
    }

    /// <summary>
    /// Displays the interactive disambiguation dialog
    /// for the supplied article.
    /// </summary>
    /// <returns>
    /// Whether processing was aborted and the resulting article text.
    /// </returns>
    private async Task<(
        bool Abort,
        DisambiguationProcessor.DisambiguationProcessingResult ProcessingResult)>
        ShowDisambiguationAsync(
            Article article,
            DisambiguationProcessor.DisambiguationPreparation preparation)
    {
        var workspace =
            _subscribedShellViewModel?.Workspace
            ?? throw new InvalidOperationException(
                "The workspace is not available.");

        var articleEditorPane = workspace.Panes.Single(
            pane => pane.Id == BuiltInPaneIds.ArticleEditor);

        var (dialogResult, processingResult) =
            await DabWindow.ShowAsync(
                        this,
                article.Name,
                article.ArticleText,
                preparation,
                articleEditorPane.HasWatchlistStatus,
                articleEditorPane.IsArticleWatched,
                workspace.SetArticleWatchStatusAsync);

        return (
            dialogResult == DabDialogResult.Abort,
            processingResult);
    }

    /// <summary>
    /// Opens application preferences inside the workspace.
    /// </summary>
    public void OpenPreferences()
    {
        MainWorkspaceView.OpenEmbeddedPreferences();
    }

    /// <summary>
    /// Opens the application preferences window from the main menu.
    /// </summary>
    private void PreferencesMenuItem_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenPreferences();
    }

    /// <summary>
    /// Opens the About Twain window.
    /// </summary>
    public async void OpenAbout()
    {
        AboutBoxWindow window =
            new()
            {
                DataContext = DataContext
            };

        await window.ShowDialog(this);
    }

    private void AboutMenuItem_Click(
        object? sender,
        RoutedEventArgs e)
    {
        OpenAbout();
    }

    /// <summary>
    /// Opens a compatible XML settings file.
    /// </summary>
    public async Task OpenSettingsAsync()
    {
        if (DataContext is not ShellViewModel viewModel)
        {
            return;
        }

        var files = await StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Open Twain Settings",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("AWB/Twain Settings")
                {
                    Patterns = ["*.xml", "*.awb"]
                }
                ]
            });

        if (files.Count == 0)
        {
            return;
        }

        string? path = files[0].TryGetLocalPath();

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            viewModel.LoadSettings(path);
        }
        catch (Exception ex)
        {
            // Temporary until the shared Avalonia error dialog is wired here.
            System.Diagnostics.Debug.WriteLine(
                $"Unable to open settings: {ex}");
        }
    }

    /// <summary>
    /// Saves the current settings file.
    /// Opens Save As if no settings file has been selected.
    /// </summary>
    public async Task SaveSettingsAsync()
    {
        if (DataContext is not ShellViewModel viewModel)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(viewModel.CurrentSettingsFile))
        {
            await SaveSettingsAsAsync();
            return;
        }

        try
        {
            viewModel.SaveSettings();
        }
        catch (Exception ex)
        {
            // Temporary until the shared Avalonia error dialog is wired here.
            System.Diagnostics.Debug.WriteLine(
                $"Unable to save settings: {ex}");
        }
    }

    /// <summary>
    /// Prompts for a destination and saves the current
    /// Twain-compatible XML settings.
    /// </summary>
    public async Task SaveSettingsAsAsync()
    {
        if (DataContext is not ShellViewModel viewModel)
        {
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(
            new FilePickerSaveOptions
            {
                Title = "Save Twain Settings As",
                SuggestedFileName = "TwainSettings.xml",
                DefaultExtension = "xml",
                FileTypeChoices =
                [
                    new FilePickerFileType("AWB/Twain Settings")
                {
                    Patterns = ["*.xml"]
                }
                ]
            });

        if (file == null)
        {
            return;
        }

        string? path = file.TryGetLocalPath();

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            viewModel.SaveSettingsAs(path);
        }
        catch (Exception ex)
        {
            // Temporary until the shared Avalonia error dialog is wired here.
            System.Diagnostics.Debug.WriteLine(
                $"Unable to save settings: {ex}");
        }
    }

    /// <summary>
    /// Opens the C# expression evaluator window.
    /// </summary>
    public async void OpenCSharpExpressionEvaluator()
    {
        try
        {
            CSharpEvalWindow window = new();

            await window.ShowDialog(this);
        }
        catch (Exception ex)
        {
            ErrorHandler.HandleException(ex);
        }
    }
}