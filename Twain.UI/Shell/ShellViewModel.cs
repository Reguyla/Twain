using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.TwainSettings;
using Twain.Core.Updates;
using Twain.UI.Settings;
using Twain.UI.ViewModels.Workspaces;

namespace Twain.UI.Shell;

/// <summary>
/// Provides presentation state for the Twain application shell.
/// </summary>
public sealed partial class ShellViewModel : ViewModelBase
{
    private readonly IUpdateService? _updateService;

    /// <summary>
    /// Raised when the authenticated user has new talk-page messages.
    /// </summary>
    public event EventHandler? NewTalkMessagesDetected;

    /// <summary>
    /// Raised after a settings file has been successfully loaded
    /// and applied to the active workspace.
    /// </summary>
    public event EventHandler? SettingsLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShellViewModel"/> class.
    /// </summary>
    /// <param name="updateService">
    /// Optional service used to check for, download, and apply Twain updates.
    /// </param>
    public ShellViewModel(
        IUpdateService? updateService = null,
        ApplicationAppearanceSettings? appearanceSettings = null)
    {
        _updateService = updateService;

        AppearanceSettings =
           appearanceSettings ?? new ApplicationAppearanceSettings();

        IsToolbarExpanded =
           AppearanceSettings.ShowProcessingToolbar;

        Session = new Session();

        Session.LoggedOff += _ =>
        {
            Dispatcher.UIThread.Post(LoginCompleted);
        };

        Preferences = new UserPrefs();

        Workspace =
            new WorkspaceViewModel(
                Session,
                Preferences);

        // Restore the saved Options sidebar pin state.
        Workspace.IsOptionsPinned =
            AppearanceSettings.IsOptionsPinned;

        Workspace.IsOptionsVisible =
            AppearanceSettings.IsOptionsPinned;

        // Respond to workspace presentation state changes.
        Workspace.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName ==
                nameof(WorkspaceViewModel.CurrentArticleName))
            {
                OnPropertyChanged(nameof(WindowTitle));
            }
            else if (e.PropertyName ==
                nameof(WorkspaceViewModel.IsOptionsPinned))
            {
                AppearanceSettings.IsOptionsPinned =
                    Workspace.IsOptionsPinned;

                try
                {
                    ApplicationAppearanceSettingsStore.Save(
                        AppearanceSettings);
                }
                catch (Exception ex)
                {
                    ErrorHandler.HandleException(ex);
                }
            }
        };

        // Restore the saved processing toolbar display mode.
        Workspace.Options.DisplayMode =
            AppearanceSettings.DisplayMode;

        // Restore the saved navigation pane display mode.
        Workspace.NavigationDisplayMode =
            AppearanceSettings.NavigationDisplayMode;

        Workspace.Options.IsWikiAuthenticated = IsRegistered;
    }

    /// <summary>
    /// Gets the application-wide appearance settings.
    /// </summary>
    public ApplicationAppearanceSettings AppearanceSettings { get; }

    /// <summary>
    /// Updates application state after the active wiki session
    /// has successfully authenticated.
    /// </summary>

    public void LoginCompleted()
    {
        Workspace.BotSettings.CanUseBotMode =
            IsRegistered &&
            (Session.IsBot || Session.IsSysop);

        if (!Workspace.BotSettings.CanUseBotMode)
        {
            Workspace.BotSettings.AutoSaveEnabled = false;
        }

        Workspace.Options.IsWikiAuthenticated =
            IsRegistered;

        OnPropertyChanged(nameof(IsLoggedIn));
        OnPropertyChanged(nameof(IsRegistered));
        OnPropertyChanged(nameof(LoggedInUsername));
        OnPropertyChanged(nameof(LoginStatusText));
        OnPropertyChanged(nameof(ActiveWikiText));
        OnPropertyChanged(nameof(LoginButtonText));

        if (IsLoggedIn && Session.User.HasMessages)
        {
            NewTalkMessagesDetected?.Invoke(
                this,
                EventArgs.Empty);
        }
    }


    /// <summary>
    /// Gets whether the active wiki session is authenticated.
    /// </summary>
    public bool IsLoggedIn =>
        Session.User.IsLoggedIn;

    /// <summary>
    /// Gets a value indicating whether the current user is authenticated
    /// and has been verified as eligible to edit using Twain.
    /// </summary>
    public bool IsRegistered =>
        IsLoggedIn &&
        Session.Status == WikiStatusResult.Registered;

    /// <summary>
    /// Gets the username of the authenticated wiki user.
    /// </summary>
    public string LoggedInUsername =>
        IsLoggedIn
            ? Session.User.Name
            : string.Empty;

    /// <summary>
    /// Gets the authentication status displayed in the application shell.
    /// </summary>
    public string LoginStatusText =>
        IsLoggedIn
            ? $"Logged in as {LoggedInUsername}"
            : "Not logged in";

    /// <summary>
    /// Gets the label for the authentication button.
    /// </summary>
    public string LoginButtonText =>
        IsLoggedIn ? "Logout" : "Login";

    /// <summary>
    /// Logs out of the active wiki and refreshes authentication status.
    /// </summary>
    public async Task LogoutAsync()
    {
        if (!IsLoggedIn)
        {
            return;
        }

        var editor = Session.Editor;

        if (editor.IsActive)
        {
            await Task.Run(editor.Abort);
        }

        editor.Logout();

        await editor.WaitAsync();

        if (editor.State !=
            Twain.Core.API.AsyncApiEdit.EditState.Ready)
        {
            throw new InvalidOperationException(
                "The wiki logout operation did not complete successfully.");
        }

        if (Session.User.IsLoggedIn)
        {
            throw new InvalidOperationException(
                "The wiki still reports an authenticated session after logout.");
        }

        LoginCompleted();
    }

    /// <summary>
    /// Gets the wiki associated with the authenticated session.
    /// </summary>
    public string ActiveWikiText
    {
        get
        {
            if (!IsLoggedIn)
            {
                return string.Empty;
            }

            string? wikiUrl = Session.Editor?.URL;

            if (string.IsNullOrWhiteSpace(wikiUrl))
            {
                return string.Empty;
            }

            if (Uri.TryCreate(
                    wikiUrl,
                    UriKind.Absolute,
                    out Uri? uri))
            {
                return uri.Authority;
            }

            return wikiUrl;
        }
    }

    /// <summary>
    /// Gets the active wiki session for the application.
    /// </summary>
    public Session Session { get; }

    /// <summary>
    /// Gets the active workspace.
    /// </summary>
    public WorkspaceViewModel Workspace { get; }

    /// <summary>
    /// Gets the active application preferences.
    /// </summary>
    public UserPrefs Preferences { get; }

    /// <summary>
    /// Gets the path of the currently opened or saved settings file.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    private string? _currentSettingsFile;

    /// <summary>
    /// Gets the application window title, including the active settings
    /// filename and current article when available.
    /// </summary>
    public string WindowTitle
    {
        get
        {
            string title = "Twain";

            if (!string.IsNullOrWhiteSpace(CurrentSettingsFile))
            {
                title += $" — {Path.GetFileName(CurrentSettingsFile)}";
            }

            if (!string.IsNullOrWhiteSpace(Workspace.CurrentArticleName))
            {
                title += $" — {Workspace.CurrentArticleName}";
            }

            return title;
        }
    }

    /// <summary>
    /// Loads a Twain-compatible XML settings file into
    /// the existing shared preferences instance.
    /// </summary>
    /// <param name="file">The settings file to load.</param>
    public void LoadSettings(string file)
    {
        UserPrefs loaded = UserPrefs.LoadPrefs(file);

        Preferences.Project = loaded.Project;
        Preferences.LanguageCode = loaded.LanguageCode;
        Preferences.CustomProject = loaded.CustomProject;
        Preferences.Protocol = loaded.Protocol;
        Preferences.LoginDomain = loaded.LoginDomain;

        Preferences.List = loaded.List;
        Preferences.FindAndReplace = loaded.FindAndReplace;
        Preferences.Editprefs = loaded.Editprefs;
        Preferences.General = loaded.General;
        Preferences.SkipOptions = loaded.SkipOptions;
        Preferences.Module = loaded.Module;
        Preferences.ExternalProgram = loaded.ExternalProgram;
        Preferences.Disambiguation = loaded.Disambiguation;
        Preferences.Special = loaded.Special;
        Preferences.Tool = loaded.Tool;
        Preferences.Plugin = loaded.Plugin;

        // Apply the loaded wiki configuration before restoring
        // processing options that depend on the active project.
        ApplySitePreferences();

        // Refresh the workspace controls from the loaded preferences.
        Workspace.ApplyLoadedSettings();

        CurrentSettingsFile = file;

        // Notify interested UI components that settings have changed.
        SettingsLoaded?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Saves the current workspace preferences to the active
    /// Twain-compatible XML settings file.
    /// </summary>
    public void SaveSettings()
    {
        if (string.IsNullOrWhiteSpace(CurrentSettingsFile))
        {
            throw new InvalidOperationException(
                "No settings file is currently selected. Use Save As.");
        }

        SaveSettingsAs(CurrentSettingsFile);
    }

    /// <summary>
    /// Saves the current workspace preferences to the specified
    /// Twain-compatible XML settings file.
    /// </summary>
    /// <param name="file">The destination settings file.</param>
    public void SaveSettingsAs(string file)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(file);

        // Copy the current Avalonia workspace settings into UserPrefs.
        Workspace.UpdatePreferencesForSave();

        // Serialize the shared preferences using the existing Twin format.
        UserPrefs.SavePrefs(Preferences, file);

        // Only update the active filename after saving succeeds.
        CurrentSettingsFile = file;
    }

    /// <summary>
    /// Gets or sets whether an application update is currently available.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallUpdateCommand))]
    [NotifyPropertyChangedFor(nameof(HasAvailableReleaseNotes))]
    [NotifyPropertyChangedFor(nameof(CanViewReleaseNotes))]
    private bool _isUpdateAvailable;

    /// <summary>
    /// Gets or sets whether an update operation is currently in progress.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckForUpdatesCommand))]
    [NotifyCanExecuteChangedFor(nameof(InstallUpdateCommand))]
    [NotifyPropertyChangedFor(nameof(CanViewReleaseNotes))]
    private bool _isUpdateInProgress;

    /// <summary>
    /// Gets or sets the message describing the current update state.
    /// </summary>
    [ObservableProperty]
    private string _updateStatusMessage = string.Empty;

    /// <summary>
    /// Gets or sets the release information associated with the
    /// currently available application update.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvailableReleaseNotes))]
    [NotifyPropertyChangedFor(nameof(CanViewReleaseNotes))]
    private UpdateCheckResult? _availableUpdate;

    /// <summary>
    /// Gets whether the available application update includes
    /// non-empty release notes.
    /// </summary>
    public bool HasAvailableReleaseNotes =>
        IsUpdateAvailable &&
        AvailableUpdate != null &&
        !string.IsNullOrWhiteSpace(AvailableUpdate.ReleaseNotes);

    /// <summary>
    /// Gets whether release notes can currently be viewed.
    /// </summary>
    public bool CanViewReleaseNotes =>
        HasAvailableReleaseNotes &&
        !IsUpdateInProgress;

    /// <summary>
    /// Determines whether an update check can currently be performed.
    /// </summary>
    private bool CanCheckForUpdates() =>
        !IsUpdateInProgress;

    /// <summary>
    /// Determines whether an available update can currently be installed.
    /// </summary>
    private bool CanInstallUpdate() =>
        _updateService != null &&
        IsUpdateAvailable &&
        !IsUpdateInProgress;

    /// <summary>
    /// Determines whether Twain is currently performing an operation
    /// that must not be interrupted by an application update.
    /// </summary>
    private bool IsUpdateRestartBlocked() =>
        Workspace.Options.IsProcessing ||
        Workspace.Options.IsProcessingActive ||
        Workspace.MakeList.IsBusy ||
        Session.IsBusy ||
        Session.Editor.IsActive ||
        Workspace.IsPreviewLoading ||
        Workspace.Options.IsWatchOperationRunning;

    /// <summary>
    /// Gets a value indicating whether the currently loaded article
    /// contains text that differs from its original editing baseline.
    /// </summary>
    /// <remarks>
    /// Modified text may include manual edits or automatic processing
    /// changes. This does not independently confirm whether those
    /// changes have already been saved to the wiki.
    /// </remarks>
    public bool HasPendingArticleChanges =>
        Workspace.CurrentArticle is not null &&
        Workspace.Editor.Document.HasChanges;

    /// <summary>
    /// Requests user confirmation before downloading and installing
    /// an application update.
    /// </summary>
    public Func<Task<bool>>? ConfirmUpdateRestartRequested { get; set; }

    /// <summary>
    /// Clears previously discovered application update information.
    /// </summary>
    private void ClearAvailableUpdate()
    {
        IsUpdateAvailable = false;
        AvailableUpdate = null;
    }

    private bool _startupUpdateCheckCompleted;

    /// <summary>
    /// Checks for updates once during application startup.
    /// Returns true when an update is available.
    /// </summary>
    public async Task<bool> CheckForUpdatesOnStartupAsync()
    {
        if (_startupUpdateCheckCompleted)
        {
            return false;
        }

        _startupUpdateCheckCompleted = true;

        // An existing manual check already covers this startup.
        if (IsUpdateInProgress)
        {
            return false;
        }

        await CheckForUpdatesCoreAsync(silent: true);

        return IsUpdateAvailable;
    }

    /// <summary>
    /// Checks for updates at the user's request.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanCheckForUpdates))]
    private async Task CheckForUpdatesAsync()
    {
        await CheckForUpdatesCoreAsync(silent: false);
    }

    /// <summary>
    /// Checks the release source, keeping routine startup
    /// results and failures quiet.
    /// </summary>
    private async Task CheckForUpdatesCoreAsync(bool silent)
    {
        if (IsUpdateInProgress)
        {
            return;
        }

        if (_updateService is null)
        {
            ClearAvailableUpdate();

            if (!silent)
            {
                UpdateStatusMessage =
                    "Update checking is not available in this application host.";
            }

            return;
        }

        IsUpdateInProgress = true;

        try
        {
            if (!silent)
            {
                UpdateStatusMessage = "Checking for updates...";
            }

            ClearAvailableUpdate();

            UpdateCheckResult? update =
                await _updateService.CheckForUpdatesAsync();

            if (update is null)
            {
                if (!silent)
                {
                    UpdateStatusMessage = "Twain is up to date.";
                }

                return;
            }

            AvailableUpdate = update;

            UpdateStatusMessage =
                $"Twain {update.Version} is available.";

            IsUpdateAvailable = true;
        }
        catch (Exception ex)
        {
            ClearAvailableUpdate();

            if (!silent)
            {
                UpdateStatusMessage =
                    $"Unable to check for updates: {ex.Message}";
            }

            System.Diagnostics.Debug.WriteLine(
                $"Update check failed: {ex}");
        }
        finally
        {
            IsUpdateInProgress = false;
        }
    }

    /// <summary>
    /// Downloads the available update, applies it, and restarts Twain.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanInstallUpdate))]
    private async Task InstallUpdateAsync()
    {
        if (_updateService == null ||
            !IsUpdateAvailable ||
            IsUpdateInProgress)
        {
            return;
        }

        // Do not interrupt active article processing, list generation,
        // or wiki session operations.
        if (IsUpdateRestartBlocked())
        {
            UpdateStatusMessage =
                "Stop article processing and allow any active wiki " +
                "or list generation operations to finish before " +
                "installing the update.";

            return;
        }

        IsUpdateInProgress = true;

        try
        {
            // Require explicit confirmation before installing an update.
            if (ConfirmUpdateRestartRequested == null)
            {
                UpdateStatusMessage =
                    "Update restart confirmation is unavailable.";

                return;
            }

            bool confirmed =
                await ConfirmUpdateRestartRequested();

            if (!confirmed)
            {
                UpdateStatusMessage =
                    "Update installation cancelled.";

                return;
            }

            // Revalidate application state after user confirmation.
            if (IsUpdateRestartBlocked())
            {
                UpdateStatusMessage =
                    "Twain is currently busy. Finish active operations " +
                    "before installing the update.";

                return;
            }

            UpdateStatusMessage = "Downloading update...";

            await _updateService.DownloadUpdateAsync();

            // Revalidate application state after the download completes.
            if (IsUpdateRestartBlocked())
            {
                UpdateStatusMessage =
                    "The update has been downloaded, but Twain is " +
                    "currently busy. Finish active operations before " +
                    "installing the update.";

                return;
            }

            UpdateStatusMessage = "Installing update...";

            _updateService.ApplyUpdateAndRestart();

            ClearAvailableUpdate();
        }
        catch (Exception ex)
        {
            UpdateStatusMessage =
                $"Unable to install the update: {ex.Message}";
        }
        finally
        {
            IsUpdateInProgress = false;
        }
    }

    /// <summary>
    /// Applies the active site preferences to the current wiki session.
    /// </summary>
    public void ApplySitePreferences()
    {
        Variables.LoginDomain =
            Preferences.LoginDomain;

        Variables.SetProject(
            Session,
            Preferences.LanguageCode,
            Preferences.Project,
            Preferences.CustomProject,
            Preferences.Protocol);

        Session.UpdateProject(true);

        Workspace.Options.IsWikiAuthenticated = IsRegistered;

        Workspace.BotSettings.CanUseBotMode =
            IsRegistered &&
            (Session.IsBot || Session.IsSysop);

        if (!Workspace.BotSettings.CanUseBotMode)
        {
            Workspace.BotSettings.AutoSaveEnabled = false;
        }

        OnPropertyChanged(nameof(IsRegistered));
        OnPropertyChanged(nameof(ActiveWikiText));
        OnPropertyChanged(nameof(IsLoggedIn));
        OnPropertyChanged(nameof(LoggedInUsername));
        OnPropertyChanged(nameof(LoginStatusText));
        OnPropertyChanged(nameof(LoginButtonText));
    }

    /// <summary>
    /// Controls the temporary visibility of the six processing buttons.
    /// The Login control is independent of this setting.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToolbarToggleText))]
    private bool _isToolbarExpanded = true;

    /// <summary>
    /// Text for the always-visible toolbar toggle.
    /// </summary>
    public string ToolbarToggleText =>
        IsToolbarExpanded ? "Hide toolbar" : "Show toolbar";

    [RelayCommand]
    private void ToggleToolbar()
    {
        IsToolbarExpanded = !IsToolbarExpanded;
    }
}