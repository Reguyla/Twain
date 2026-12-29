using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.Alerts;
using Twain.Core.API;
using Twain.Core.API.Capabilities;
using Twain.Core.API.Captcha;
using Twain.Core.Background;
using Twain.Core.CustomModules;
using Twain.Core.Disambiguation;
using Twain.Core.Editing;
using Twain.Core.EditSummaries;
using Twain.Core.Parse;
using Twain.Core.Plugin;
using Twain.Core.Processing;
using Twain.Core.TwainSettings;
using Twain.Core.Workspaces;
using Twain.Core.Workspaces.Layouts;
using Twain.Core.Workspaces.Panes;
using Twain.UI.Alerts;
using Twain.UI.BotSettings;
using Twain.UI.Controls;
using Twain.UI.Diff;
using Twain.UI.Editor;
using Twain.UI.Options;
using Twain.UI.ViewModels.Lists;
using Twain.UI.Wikilinks;

namespace Twain.UI.ViewModels.Workspaces;

/// <summary>
/// Provides presentation state and commands for the active workspace.
/// </summary>
public partial class WorkspaceViewModel : ObservableObject
{
    /// <summary>
    /// Gets or sets the title of the article currently loaded in the workspace.
    /// </summary>
    [ObservableProperty]
    private string _currentArticleName = string.Empty;

    /// <summary>
    /// Whether navigation is using its compact layout.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNavigationExpanded))]
    [NotifyPropertyChangedFor(nameof(ShowNavigationIcons))]
    [NotifyPropertyChangedFor(nameof(ShowNavigationText))]
    private bool _isNavigationCollapsed;

    private RegExTypoFix? _regexTypos;

    /// <summary>
    /// Indicates whether regex typo rules are currently being loaded.
    /// </summary>
    private bool _loadingTypos;

    /// <summary>
    /// The source URL associated with the current regex typo rules.
    /// </summary>
    private string? _loadedTypoListSource;

    /// <summary>
    /// Gets or sets the current workspace processing status message.
    /// </summary>
    [ObservableProperty]
    private string _processingStatusMessage = string.Empty;

    /// <summary>
    /// Indicates whether processing can proceed without waiting
    /// for regex typo rules to finish loading.
    /// </summary>
    private bool IsRegexTypoProcessingReady =>
        !_loadingTypos &&
        (!Options.EnableTypoCorrection ||
         _regexTypos?.TyposLoaded == true);

    /// <summary>
    /// Identifies the most recently navigated alert type.
    /// </summary>
    private ArticleAlertId? _lastNavigatedAlert;

    private int _lastAlertLocationIndex = -1;

    private string? _alertEvaluatedText;

    /// <summary>
    /// Identifies the article associated with the current
    /// wikilink analysis.
    /// </summary>
    private Article? _wikilinkAnalyzedArticle;

    /// <summary>
    /// Identifies the authenticated API editor used to
    /// produce the current wikilink analysis.
    /// </summary>
    private AsyncApiEdit? _wikilinkAnalysisEditor;

    /// <summary>
    /// Identifies the current wikilink analysis generation.
    /// Incremented whenever existing analysis is invalidated.
    /// </summary>
    private long _wikilinkAnalysisGeneration;

    /// <summary>
    /// Requests a notification when an article is ready
    /// for manual review and saving.
    /// </summary>
    /// <remarks>
    /// The parameters indicate whether to play a notification
    /// sound and whether to request window attention.
    /// </remarks>
    public event Action<bool, bool>? ArticleReadyNotificationRequested;

    /// <summary>
    /// Requests the shell to display the new talk-message notification.
    /// </summary>
    public Action? NewTalkMessagesNotificationRequested { get; set; }

    /// <summary>
    /// Requests the shell to display verification controls
    /// for the pending CAPTCHA challenge.
    /// </summary>
    public Action? CaptchaVerificationRequested { get; set; }

    /// <summary>
    /// Identifies how an article completed processing.
    /// </summary>
    private enum ArticleCompletionKind
    {
        Saved,
        Skipped,
        PreparseRetained,
        PreparseRemoved,
        PreparseError
    }

    /// <summary>
    /// Resets alert navigation when the article or its
    /// detected issues change.
    /// </summary>
    private void ResetAlertNavigation()
    {
        _lastNavigatedAlert = null;
        _lastAlertLocationIndex = -1;
    }


    /// <summary>
    /// Whether navigation is currently expanded.
    /// </summary>
    public bool IsNavigationExpanded => !IsNavigationCollapsed;

    /// <summary>
    /// Controls how navigation items display icons and text.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowNavigationIcons))]
    [NotifyPropertyChangedFor(nameof(ShowNavigationText))]
    private DisplayMode _navigationDisplayMode =
        DisplayMode.IconsAndText;

    /// <summary>
    /// Whether navigation icons should be visible.
    /// Collapsed navigation always displays icons.
    /// </summary>
    public bool ShowNavigationIcons =>
        IsNavigationCollapsed ||
        NavigationDisplayMode != DisplayMode.TextOnly;

    /// <summary>
    /// Whether navigation labels should be visible.
    /// Collapsed navigation always hides labels.
    /// </summary>
    public bool ShowNavigationText =>
        !IsNavigationCollapsed &&
        NavigationDisplayMode != DisplayMode.IconsOnly;

    [RelayCommand]
    private void ToggleNavigation()
    {
        IsNavigationCollapsed = !IsNavigationCollapsed;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditingVisible))]
    [NotifyPropertyChangedFor(nameof(IsEditingSelected))]
    private bool _isCustomModulesVisible;

    /// <summary>
    /// Gets or sets the edit summary used when saving the current article.
    /// </summary>
    [ObservableProperty]
    private string _editSummary = string.Empty;

    /// <summary>
    /// Gets the most recent article alert evaluation,
    /// including detected issue locations.
    /// </summary>
    public ArticleAlertResult? CurrentAlertResult { get; private set; }

    /// <summary>
    /// Gets the most recent wikilink analysis for the
    /// current article and its evaluated text.
    /// </summary>
    public ArticleWikilinkAnalysis? CurrentWikilinkAnalysis
    {
        get;
        private set;
    }

    /// <summary>
    /// Gets the view model responsible for presenting
    /// alerts detected in the current article.
    /// </summary>
    public ArticleAlertsViewModel ArticleAlerts { get; } = new();

    /// <summary>
    /// Gets the view model responsible for presenting and managing
    /// wikilinks in the current article.
    /// </summary>
    public WikilinkManagementViewModel WikilinkManagement { get; } = new();

    /// <summary>
    /// Gets the number of successfully saved edits in this session.
    /// </summary>
    public int TotalEdits => _sessionCounters.NumberOfEdits;

    /// <summary>
    /// Gets whether the current session is authenticated and
    /// has verified registration for article editing.
    /// </summary>
    private bool CanEditWiki =>
        Session.User.IsLoggedIn &&
        Session.Status == WikiStatusResult.Registered;

    /// <summary>
    /// Gets whether the current registered user is eligible
    /// to operate in bot mode.
    /// </summary>
    private bool CanUseBotMode =>
        CanEditWiki &&
        (Session.IsBot || Session.IsSysop);

    /// <summary>
    /// Gets or sets whether the workspace is displaying its options.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditingVisible))]
    [NotifyPropertyChangedFor(nameof(IsEditingSelected))]
    private bool _isOptionsVisible;

    /// <summary>
    /// Gets or sets whether the Options sidebar remains open
    /// while the primary editing workspace is displayed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditingSelected))]
    private bool _isOptionsPinned;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditingVisible))]
    [NotifyPropertyChangedFor(nameof(IsEditingSelected))]
    private bool _isBotSettingsVisible;

    /// <summary>
    /// Gets or sets whether the workspace is displaying profiles.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditingVisible))]
    [NotifyPropertyChangedFor(nameof(IsEditingSelected))]
    private bool _isProfilesVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditingVisible))]
    [NotifyPropertyChangedFor(nameof(IsEditingSelected))]
    private bool _isPreferencesVisible;

    /// <summary>
    /// Gets whether the primary editing workspace is visible.
    /// </summary>
    public bool IsEditingVisible =>
        !IsProfilesVisible &&
        !IsPreferencesVisible &&
        !IsBotSettingsVisible &&
        !IsCustomModulesVisible;

    /// <summary>
    /// Whether Editing should be highlighted in navigation.
    /// A pinned Options sidebar is part of the editing workspace.
    /// </summary>
    public bool IsEditingSelected =>
        IsEditingVisible &&
        (!IsOptionsVisible || IsOptionsPinned);

    [RelayCommand]
    private void ShowBotSettings()
    {
        IsOptionsVisible = false;
        IsProfilesVisible = false;
        IsPreferencesVisible = false;
        IsBotSettingsVisible = true;
        IsCustomModulesVisible = false;
    }

    /// <summary>
    /// Displays the primary article editing workspace,
    /// retaining the Options sidebar when pinned.
    /// </summary>
    [RelayCommand]
    private void ShowEditing()
    {
        IsOptionsVisible = IsOptionsPinned;
        IsProfilesVisible = false;
        IsPreferencesVisible = false;
        IsBotSettingsVisible = false;
        IsCustomModulesVisible = false;
    }

    /// <summary>
    /// Gets the application preferences shared with the shell.
    /// </summary>
    public UserPrefs Preferences { get; }

    /// <summary>
    /// Displays the article processing options.
    /// </summary>
    [RelayCommand]
    private void ShowOptions()
    {
        IsProfilesVisible = false;
        IsPreferencesVisible = false;
        IsOptionsVisible = true;
        IsBotSettingsVisible = false;
        IsCustomModulesVisible = false;
    }

    /// <summary>
    /// Toggles whether the Options sidebar remains open
    /// while displaying the primary editing workspace.
    /// </summary>
    [RelayCommand]
    private void ToggleOptionsPin()
    {
        IsOptionsPinned = !IsOptionsPinned;

        if (IsOptionsPinned && IsEditingVisible)
        {
            IsOptionsVisible = true;
        }
    }

    /// <summary>
    /// Displays the profiles workspace.
    /// </summary>
    [RelayCommand]
    private void ShowProfiles()
    {
        IsOptionsVisible = false;
        IsPreferencesVisible = false;
        IsProfilesVisible = true;
        IsBotSettingsVisible = false;
        IsCustomModulesVisible = false;
    }

    [RelayCommand]
    private void ShowPreferences()
    {
        IsOptionsVisible = false;
        IsProfilesVisible = false;
        IsPreferencesVisible = true;
        IsBotSettingsVisible = false;
        IsCustomModulesVisible = false;
    }

    /// <summary>
    /// Displays the embedded Custom Modules editor.
    /// </summary>
    [RelayCommand]
    private void ShowCustomModules()
    {
        IsOptionsVisible = false;
        IsProfilesVisible = false;
        IsPreferencesVisible = false;
        IsBotSettingsVisible = false;

        IsCustomModulesVisible = true;
    }

    /// <summary>
    /// Gets the bot processing settings for the current workspace.
    /// </summary>
    public BotSettingsViewModel BotSettings { get; } = new();

    /// <summary>
    /// Gets the active wiki session used by the workspace.
    /// </summary>
    public Session Session { get; }

    /// <summary>
    /// Holds the active custom module and its editor state
    /// for the lifetime of the workspace.
    /// </summary>
    public CustomModuleState CustomModuleState { get; } = new();

    /// <summary>
    /// Gets the current custom module status displayed
    /// in the application toolbar.
    /// </summary>
    public string CustomModuleStatusText
    {
        get
        {
            if (CustomModuleState.CompilationStatus ==
                CustomModuleCompilationStatus.Failed)
            {
                return "Custom module: Compilation failed";
            }

            if (CustomModuleState.Module is null)
            {
                return CustomModuleState.ModuleEnabled
                    ? "Custom module: Not compiled"
                    : "Custom module loaded: None";
            }

            string moduleName =
                CustomModuleState.Module.GetType().Name;

            if (!CustomModuleState.ModuleEnabled)
            {
                return $"Custom module: {moduleName} (Disabled)";
            }

            if (CustomModuleState.CompilationStatus ==
                CustomModuleCompilationStatus.Warning)
            {
                return $"Custom module loaded: {moduleName} (Warnings)";
            }

            return $"Custom module loaded: {moduleName}";
        }
    }

    /// <summary>
    /// Gets the application host exposed to custom modules.
    /// </summary>
    public ITwainHost TwainHost { get; }

    /// <summary>
    /// Gets the view model for the diff pane.
    /// </summary>
    public DiffViewModel Diff { get; }

    /// <summary>
    /// Gets the article currently loaded for processing.
    /// </summary>
    [ObservableProperty]
    private Article? _currentArticle;

    /// <summary>
    /// Cancels a pending delayed automatic save.
    /// </summary>
    private CancellationTokenSource? _autoSaveCancellation;

    private readonly MainProcess _mainProcess;

    /// <summary>
    /// Indicates whether the Core article-processing pipeline
    /// is currently executing or awaiting interactive input.
    /// </summary>
    private bool _isCoreProcessing;

    /// <summary>
    /// Controls cancellation of the active Core article-processing
    /// operation, including normal processing, Reparse, and Preparse.
    /// </summary>
    private CancellationTokenSource? _coreProcessingCancellation;
    private readonly HideText _removeText =
    new(false, true, true);

    private readonly List<string> _noParse = new();

    private readonly List<string> _noRetf = new();

    /// <summary>
    /// Tracks activity completed during the current processing session.
    /// </summary>
    private readonly SessionCounters _sessionCounters = new();

    /// <summary>
    /// The original Make List entry currently being processed.
    /// This may differ from CurrentArticle when a redirect is resolved.
    /// </summary>
    private Article? _activeQueueArticle;

    /// <summary>
    /// Snapshot of the article-list entries scheduled for the
    /// current Preparse run.
    /// </summary>
    private List<Article>? _preparseQueue;

    /// <summary>
    /// Position of the next article in the Preparse snapshot.
    /// </summary>
    private int _preparseQueueIndex;

    /// <summary>
    /// Indicates whether an unattended Preparse run is active.
    /// </summary>
    private bool IsPreparseRunning => _preparseQueue is not null;

    private Article? _pendingSaveArticle;

    /// <summary>
    /// Preserves the submitted edit while CAPTCHA verification
    /// is required by the active wiki.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCaptchaPending))]
    private CaptchaPendingEdit? _pendingCaptchaEdit;

    /// <summary>
    /// Indicates whether CAPTCHA verification is currently
    /// being submitted to the wiki.
    /// </summary>
    [ObservableProperty]
    private bool _isCaptchaRetryInProgress;

    private CancellationTokenSource? _captchaRetryCancellation;

    /// <summary>
    /// Indicates whether the current edit requires CAPTCHA
    /// verification before it can be submitted again.
    /// </summary>
    public bool IsCaptchaPending => PendingCaptchaEdit is not null;

    /// <summary>
    /// Identifies the Save operation associated with the pending article.
    /// </summary>
    private long _pendingSaveOperationId;

    /// <summary>
    /// Cancels the pending nudge timer for the current article.
    /// </summary>
    private CancellationTokenSource? _nudgeCancellation;

    /// <summary>
    /// Requests confirmation before performing the configured
    /// after-processing action.
    /// </summary>
    public Func<BotShutdownAction, Task<bool>>?
        ConfirmShutdownRequested
    { get; set; }

    /// <summary>
    /// Requests confirmation before retrying an edit rejected
    /// by the wiki's spam blacklist.
    /// </summary>
    public Func<string, Task<bool>>?
        ConfirmSpamFilterRetryRequested
    { get; set; }

    /// <summary>
    /// Gets or sets the callback that requests interactive
    /// disambiguation through the application shell.
    /// </summary>
    public Func<
        Article,
        DisambiguationProcessor.DisambiguationPreparation,
        Task<(
            bool Abort,
            DisambiguationProcessor.DisambiguationProcessingResult ProcessingResult)>>?
        RequestDisambiguationAsync
    { get; set; }

    /// <summary>
    /// Gets or sets whether the upper document region
    /// is displaying the rendered article preview.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDiffVisible))]
    private bool _isPreviewVisible;

    /// <summary>
    /// Gets whether the upper document region
    /// should display the diff viewer.
    /// </summary>
    public bool IsDiffVisible => !IsPreviewVisible;

    /// <summary>
    /// Switches the upper document region to the diff viewer.
    /// </summary>
    [RelayCommand]
    private void ShowDiff()
    {
        IsPreviewVisible = false;
    }

    /// <summary>
    /// Gets or sets the rendered HTML returned by the
    /// MediaWiki preview API.
    /// </summary>
    [ObservableProperty]
    private string _previewHtml = string.Empty;

    /// <summary>
    /// Gets or sets whether a preview request is running.
    /// </summary>
    [ObservableProperty]
    private bool _isPreviewLoading;

    /// <summary>
    /// Gets or sets a message describing a preview failure.
    /// </summary>
    [ObservableProperty]
    private string _previewError = string.Empty;

    /// <summary>
    /// Gets the number of articles skipped during this session.
    /// </summary>
    public int SkippedArticles => _sessionCounters.NumberOfIgnoredEdits;

    /// <summary>
    /// Gets the number of pages processed during the last minute.
    /// </summary>
    public int PagesPerMinute =>
        _sessionCounters.NumberOfPagesPerMinute;

    /// <summary>
    /// Gets the number of edits completed during the last minute.
    /// </summary>
    public int EditsPerMinute =>
        _sessionCounters.NumberOfEditsPerMinute;

    /// <summary>
    /// Updates the displayed session rates once per minute.
    /// </summary>
    private readonly DispatcherTimer _statisticsTimer = new();

    /// <summary>
    /// Requests a rendered preview of the current editor contents.
    /// </summary>
    [RelayCommand]
    private void ShowPreview()
    {
        if (CurrentArticle is null ||
            Session.Editor.IsActive ||
            IsPreviewLoading)
        {
            return;
        }

        PreviewError = string.Empty;
        PreviewHtml = string.Empty;
        IsPreviewLoading = true;

        Session.Editor.Preview(
            CurrentArticle.Name,
            Editor.Document.CurrentText);
    }

    /// <summary>
    /// Reprocesses the current editor contents using the active
    /// article-processing options without advancing the article list.
    /// </summary>
    [RelayCommand]
    private async Task ReparseProcessingAsync()
    {
        if (_isCoreProcessing ||
            !IsRegexTypoProcessingReady ||
            CurrentArticle is null ||
            !Options.IsProcessing ||
            Options.IsProcessingActive ||
            Session.IsBusy ||
            Session.Editor.IsActive ||
            _pendingSaveArticle is not null ||
            IsCaptchaPending)
        {
            return;
        }

        using CancellationTokenSource cancellation = new();

        _coreProcessingCancellation = cancellation;
        _isCoreProcessing = true;

        try
        {
            Article article = CurrentArticle;

            string editorText = Editor.Document.CurrentText;

            // Preserve manual edits before running the processing pipeline.
            article.TwainChangeArticleText(
                "Reparse",
                editorText,
                false);

            MainProcessOptions options =
                Options.CreateMainProcessOptions(Preferences);

            MainProcessDependencies dependencies =
                CreateMainProcessDependencies();

            MainProcessCallbacks callbacks =
                CreateMainProcessCallbacks();

            // Reparse uses the shared processing pipeline but does not
            // advance the article list or save the article.
            ArticleProcessingResult result =
                await _mainProcess.ProcessPageWithResultAsync(
                    article,
                    false,
                    options,
                    Session,
                    dependencies,
                    callbacks,
                    cancellation.Token);

            // Processing may have been aborted by a callback.
            if (!Options.IsProcessing ||
                !ReferenceEquals(CurrentArticle, article))
            {
                return;
            }

            // Cancelled processing must not update the editor.
            if (result.WasCancelled ||
                cancellation.IsCancellationRequested)
            {
                return;
            }

            // Do not update the editor with an incomplete or failed result.
            if (!result.Completed ||
                result.Outcome == ArticleProcessingOutcome.Failed)
            {
                return;
            }

            // Update the editor without resetting its original-text baseline.
            Editor.Document.CurrentText = article.ArticleText;

            UpdateArticleAlerts();

            await AnalyzeCurrentWikilinksAsync(
                cancellation.Token);

            if (cancellation.IsCancellationRequested ||
                !Options.IsProcessing ||
                !ReferenceEquals(CurrentArticle, article))
            {
                return;
            }

            // Refresh the calculated edit summary after reprocessing.
            UpdateCalculatedEditSummary();
        }
        catch (OperationCanceledException)
        when (cancellation.IsCancellationRequested)
        {
            // Processing was intentionally cancelled.
        }
        finally
        {
            _coreProcessingCancellation = null;
            _isCoreProcessing = false;
        }
    }

    /// <summary>
    /// Initializes the standard Twain editing workspace.
    /// </summary>
    public WorkspaceViewModel(
        Session session,
        UserPrefs preferences,
        bool enableStatisticsTimer = true)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(preferences);

        Session = session;
        Preferences = preferences;

        CustomModuleState.PropertyChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(CustomModuleStatusText));
        };

        _mainProcess = new MainProcess(new Parsers());

        ArticleEditingSession editingSession = new(
            """
    This is the original article text.

    Edit this text to produce an updated version.
    """);

        ArticleDocumentViewModel document = new(editingSession);

        Editor = new ArticleEditorViewModel(
            document,
            Preferences);

        Diff = new DiffViewModel(document);

        MakeList = new MakeListViewModel(Session);
        Options = new OptionsViewModel();

        Options.RegexTypoFixEnabledChanged =
           OnRegexTypoFixEnabledChanged;

        BotSettings.AutoSaveEnabledChanged =
            OnAutoSaveEnabledChanged;

        TwainHost = new TwainHost(
            Session,
            () => Options.IsProcessing,
            () => StopProcessing(),
            message => System.Diagnostics.Debug.WriteLine(message));

        WorkspaceLayout layout =
            BuiltInWorkspaceLayouts.CreateDefaultEditing();

        Panes = CreateWorkspacePanes(layout);

        InitializeProcessing();
        InitializeEditor(document);
        InitializeWorkspaceOptions();
        if (enableStatisticsTimer)
        {
            InitializeStatisticsTimer();
        }
        ConfigureWorkspacePanes();
    }

    private void InitializeProcessing()
    {

        BotSettings.CanUseBotMode = CanUseBotMode;

        Session.OpenComplete += Editor_OpenComplete;

        Session.Editor.SaveCompletedWithId +=
            Editor_SaveCompletedWithId;

        Session.PreviewComplete +=
            Editor_PreviewComplete;

        Session.ExceptionCaught +=
            Editor_ExceptionCaught;

        Session.Editor.SaveFailedWithId +=
            Editor_SaveFailedWithId;
    }

    private void InitializeWorkspaceOptions()
    {
        MakeList.Articles.CollectionChanged +=
            MakeListArticles_CollectionChanged;

        Options.CanStartProcessing =
            MakeList.ArticleCount > 0;

        Options.DisambiguationSourceProvider =
            () => MakeList.SourceText;

        Options.DisambiguationSessionProvider =
            () => Session;

        Options.ToggleArticleWatchRequested =
            ToggleArticleWatchAsync;

        Options.StartProcessingRequested =
            StartProcessing;

        Options.DeleteCurrentPageRequested =
            RequestDeleteCurrentPage;

        Options.MoveCurrentPageRequested =
           RequestMoveCurrentPage;

        Options.ProtectCurrentPageRequested =
            RequestProtectCurrentPage;

        Options.ReparseProcessingRequested =
            () => ReparseProcessingCommand.Execute(null);

        Options.SaveProcessingRequested =
            () => _ = SaveProcessing();

        Options.StopProcessingRequested =
            StopProcessing;

        Options.SkipProcessingRequested =
            SkipProcessing;

        Options.ShowPreviewRequested =
            ShowPreview;

        Options.ShowDiffRequested =
            ShowDiff;
    }

    /// <summary>
    /// Resolves the regex typo list source selected
    /// in the application preferences.
    /// </summary>
    /// <returns>
    /// The configured typo list URL, or null if no
    /// valid source is configured.
    /// </returns>
    private string? ResolveRegexTypoListSource()
    {
        if (Preferences.General.UseWikipediaTypoList)
        {
            return TyposDownloader.EnglishWikipediaTypoListUrl;
        }

        if (Preferences.General.UseCustomTypoList)
        {
            if (Uri.TryCreate(
                    Preferences.General.CustomTypoListUrl?.Trim(),
                    UriKind.Absolute,
                    out Uri? uri) &&
                (uri.Scheme == Uri.UriSchemeHttp ||
                 uri.Scheme == Uri.UriSchemeHttps) &&
                !string.IsNullOrWhiteSpace(uri.Host))
            {
                return uri.AbsoluteUri;
            }
        }

        return null;
    }

    /// <summary>
    /// Invalidates regex typo rules when the configured
    /// source changes.
    /// </summary>
    public void ApplyRegexTypoListPreferences()
    {
        string? sourceUrl = ResolveRegexTypoListSource();

        if (sourceUrl is not null &&
            string.Equals(
                _loadedTypoListSource,
                sourceUrl,
                StringComparison.Ordinal))
        {
            return;
        }

        bool wasEnabled = Options.EnableTypoCorrection;

        Options.EnableTypoCorrection = false;
        Options.SkipIfNoRegexTypo = false;

        // Allow an active download to finish before
        // discarding its results.
        if (!_loadingTypos)
        {
            _regexTypos = null;
            _loadedTypoListSource = null;
        }

        if (wasEnabled)
        {
            ProcessingStatusMessage = sourceUrl is null
                ? "No typo list configured."
                : "Typo list source changed. Re-enable regex typo fixing to load the new rules.";
        }
    }

    /// <summary>
    /// Applies processing restrictions when automatic
    /// saving is enabled or disabled.
    /// </summary>
    private void OnAutoSaveEnabledChanged(bool enabled)
    {
        if (!enabled)
        {
            _autoSaveCancellation?.Cancel();
            _autoSaveCancellation?.Dispose();
            _autoSaveCancellation = null;

            _nudgeCancellation?.Cancel();
            _nudgeCancellation?.Dispose();
            _nudgeCancellation = null;

            return;
        }

        // Preserve the legacy custom-project exception.
        if (Options.EnableTypoCorrection &&
            !Variables.IsCustomProject)
        {
            Options.EnableTypoCorrection = false;
            Options.SkipIfNoRegexTypo = false;

            ProcessingStatusMessage =
                "Regex typo fixing disabled because bot mode was enabled.";
        }
    }

    /// <summary>
    /// Initializes regex typo fixing using the configured
    /// typo list source.
    /// </summary>
    private void OnRegexTypoFixEnabledChanged(bool enabled)
    {
        if (!enabled)
        {
            Options.SkipIfNoRegexTypo = false;
            return;
        }

        // Preserve the legacy restriction against enabling
        // regex typo fixing while bot mode is active.
        if (BotSettings.AutoSaveEnabled)
        {
            BotSettings.AutoSaveEnabled = false;

            ProcessingStatusMessage =
                "Bot mode disabled because regex typo fixing was enabled.";
        }

        if (_loadingTypos)
        {
            return;
        }

        string? sourceUrl = ResolveRegexTypoListSource();

        if (sourceUrl is null)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                // Ignore the deferred reset if typo fixing
                // is no longer requested.
                if (!Options.EnableTypoCorrection)
                {
                    return;
                }

                // Recheck the configured source in case the
                // preferences changed before this action executed.
                if (ResolveRegexTypoListSource() is not null)
                {
                    OnRegexTypoFixEnabledChanged(true);
                    return;
                }

                Options.EnableTypoCorrection = false;

                ProcessingStatusMessage =
                    "No typo list configured. Select a typo list in Processing Preferences.";
            });

            return;
        }

        if (_regexTypos is not null)
        {
            if (_regexTypos.TyposLoaded &&
                string.Equals(
                    _loadedTypoListSource,
                    sourceUrl,
                    StringComparison.Ordinal))
            {
                return;
            }

            // The configured source has changed.
            _regexTypos = null;
            _loadedTypoListSource = null;
        }

        _loadingTypos = true;

        try
        {
            ProcessingStatusMessage =
                "Loading regex typo rules...";

            _loadedTypoListSource = sourceUrl;

            _regexTypos = new RegExTypoFix(
                true,
                new TyposDownloader(sourceUrl),
                RegexTyposComplete);

            System.Diagnostics.Debug.WriteLine(
                "Regex typo fixing initialization started.");
        }
        catch (Exception ex)
        {
            _loadingTypos = false;
            _regexTypos = null;
            _loadedTypoListSource = null;

            Options.EnableTypoCorrection = false;

            ProcessingStatusMessage =
                "Unable to load regex typo rules";

            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    /// <summary>
    /// Handles completion of regex typo rule loading.
    /// </summary>
    private void RegexTyposComplete(BackgroundRequest request)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(
            ApplyRegexTypoLoadResult);
    }

    /// <summary>
    /// Applies the result of regex typo rule loading.
    /// </summary>
    private void ApplyRegexTypoLoadResult()
    {
        _loadingTypos = false;

        // Discard rules if the configured source changed
        // while the download was in progress.
        if (!string.Equals(
                _loadedTypoListSource,
                ResolveRegexTypoListSource(),
                StringComparison.Ordinal))
        {
            _regexTypos = null;
            _loadedTypoListSource = null;

            // Load the newly configured source if regex
            // typo fixing is still requested.
            if (Options.EnableTypoCorrection)
            {
                OnRegexTypoFixEnabledChanged(true);
            }
            else
            {
                ProcessingStatusMessage =
                    "Typo list source changed. Downloaded rules discarded.";
            }

            return;
        }

        if (_regexTypos?.TyposLoaded == true)
        {
            ProcessingStatusMessage =
                $"{_regexTypos.TypoCount:N0} regex typo rules loaded";

            System.Diagnostics.Debug.WriteLine(
                $"Regex typo rules loaded: {_regexTypos.TypoCount}");
        }
        else
        {
            string errorMessage =
                _regexTypos?.LoadError ??
                "Unable to load regex typo rules.";

            _regexTypos = null;
            _loadedTypoListSource = null;

            Options.EnableTypoCorrection = false;
            Options.SkipIfNoRegexTypo = false;

            ProcessingStatusMessage = errorMessage;

            System.Diagnostics.Debug.WriteLine(
                $"Regex typo rule loading failed: {errorMessage}");
        }
    }

    /// <summary>
    /// Requests the administrative Delete dialog for the current page.
    /// </summary>
    private void RequestDeleteCurrentPage()
    {
        if (CurrentArticle is null ||
            !Options.CanDeleteCurrentPage ||
            Session.Editor.IsActive)
        {
            return;
        }

        DeleteCurrentPageRequested?.Invoke();
    }

    /// <summary>
    /// Requests the administrative Move dialog for the current page.
    /// </summary>
    private void RequestMoveCurrentPage()
    {
        if (CurrentArticle is null ||
            !Options.CanMoveCurrentPage ||
            Session.Editor.IsActive)
        {
            return;
        }

        MoveCurrentPageRequested?.Invoke();
    }

    /// <summary>
    /// Requests the administrative Protect dialog for the current page.
    /// </summary>
    private void RequestProtectCurrentPage()
    {
        if (CurrentArticle is null ||
            !Options.CanProtectCurrentPage ||
            Session.Editor.IsActive)
        {
            return;
        }

        ProtectCurrentPageRequested?.Invoke();
    }

    /// <summary>
    /// Requests that the UI display the Delete dialog.
    /// </summary>
    public Action? DeleteCurrentPageRequested { get; set; }

    public Action? MoveCurrentPageRequested { get; set; }

    public Action? ProtectCurrentPageRequested { get; set; }
    private void InitializeStatisticsTimer()
    {
        _statisticsTimer.Interval =
            TimeSpan.FromMinutes(1);

        _statisticsTimer.Tick += (_, _) =>
        {
            _sessionCounters.GenerateEditStatistics();

            OnPropertyChanged(nameof(PagesPerMinute));
            OnPropertyChanged(nameof(EditsPerMinute));
        };

        _statisticsTimer.Start();
    }

    private ObservableCollection<PaneViewModel> CreateWorkspacePanes(
        WorkspaceLayout layout)
    {
        return new ObservableCollection<PaneViewModel>
    {
        CreatePane(
            BuiltInPaneDefinitions.ArticleEditor,
            FindState(layout, BuiltInPaneIds.ArticleEditor),
            Editor),

        CreatePane(
            BuiltInPaneDefinitions.ArticleList,
            FindState(layout, BuiltInPaneIds.ArticleList),
            MakeList),

        CreatePane(
            BuiltInPaneDefinitions.Options,
            FindState(layout, BuiltInPaneIds.Options),
            Options),

        CreatePane(
            BuiltInPaneDefinitions.WikilinkManagement,
            FindState(layout, BuiltInPaneIds.WikilinkManagement),
            WikilinkManagement),

        CreatePane(
            BuiltInPaneDefinitions.Diff,
            FindState(layout, BuiltInPaneIds.Diff),
            Diff)
    };
    }

    private void ConfigureWorkspacePanes()
    {
        PaneViewModel articleEditorPane = Panes.Single(
            pane => pane.Id == BuiltInPaneIds.ArticleEditor);

        articleEditorPane.HeaderAction = ShowOptions;
        articleEditorPane.HistoryAction = OpenArticleHistory;
        articleEditorPane.EditOnWikiAction = OpenArticleOnWiki;
        articleEditorPane.ToggleWatchlistAction =
            () => ToggleArticleWatchCommand.ExecuteAsync(null);
        articleEditorPane.AdministrativeOptions = Options;
        articleEditorPane.DeletePageAction = RequestDeleteCurrentPage;
        articleEditorPane.MovePageAction = RequestMoveCurrentPage;
        articleEditorPane.ProtectPageAction = RequestProtectCurrentPage;

        articleEditorPane.Title =
            string.IsNullOrWhiteSpace(CurrentArticleName)
                ? "Page Editor"
                : CurrentArticleName;

        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CurrentArticleName))
            {
                articleEditorPane.Title =
                    string.IsNullOrWhiteSpace(CurrentArticleName)
                        ? "Page Editor"
                        : CurrentArticleName;
            }
        };

        PaneViewModel makeListPane = Panes.Single(
            pane => pane.Id == BuiltInPaneIds.ArticleList);

        makeListPane.HeaderAction = MakeList.RequestShowFilter;
        makeListPane.HeaderActionToolTip = "Filter article list";
        makeListPane.HeaderActionIcon = PaneHeaderActionIcon.Filter;

        makeListPane.HeaderStatusText = MakeList.ArticleCountText;

        MakeList.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName ==
                nameof(MakeListViewModel.ArticleCountText))
            {
                makeListPane.HeaderStatusText =
                    MakeList.ArticleCountText;
            }
        };
    }

    /// <summary>
    /// Opens the current article in the connected
    /// MediaWiki site's editing interface.
    /// </summary>
    private void OpenArticleOnWiki()
    {
        if (string.IsNullOrWhiteSpace(CurrentArticleName))
            return;

        string wikiUrl = Session.Editor.URL;

        string editUrl =
            wikiUrl +
            "index.php?title=" +
            Uri.EscapeDataString(CurrentArticleName) +
            "&action=edit";

        try
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo
                {
                    FileName = editUrl,
                    UseShellExecute = true
                });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Unable to open article on wiki: {ex}");
        }
    }

    /// <summary>
    /// Opens the current article's revision history
    /// on the connected MediaWiki site.
    /// </summary>
    private void OpenArticleHistory()
    {
        if (string.IsNullOrWhiteSpace(CurrentArticleName))
            return;

        string wikiUrl = Session.Editor.URL;

        string historyUrl =
            wikiUrl +
            "index.php?title=" +
            Uri.EscapeDataString(CurrentArticleName) +
            "&action=history";

        try
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo
                {
                    FileName = historyUrl,
                    UseShellExecute = true
                });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Unable to open article history: {ex}");
        }
    }

    private void InitializeEditor(
        ArticleDocumentViewModel document)
    {
        document.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName !=
                nameof(ArticleDocumentViewModel.CurrentText))
            {
                return;
            }

            InvalidateWikilinkAnalysis();

            ArticleStatistics statistics =
                ArticleStatisticsCalculator.Calculate(
                    document.CurrentText);

            Options.UpdateArticleStatistics(statistics);

            WikilinkManagement.UpdateDuplicateWikilinks(
                statistics.DuplicateWikilinks);
        };

        Diff.GoToLineRequested = GoToDiffLineAsync;
    }

    /// <summary>
    /// Begins processing the selected article or the next Preparse article.
    /// </summary>
    internal void StartProcessing()
    {
        if (!CanBeginProcessing())
        {
            return;
        }

        Article? article = GetNextProcessingArticle();

        if (article is null)
        {
            return;
        }

        BeginArticleProcessing(article);
    }

    /// <summary>
    /// Verifies that processing can begin and that the session
    /// has the necessary permissions.
    /// </summary>
    private bool CanBeginProcessing()
    {
        if (IsCaptchaPending)
            return false;

        if (!IsRegexTypoProcessingReady)
            return false;

        if (_isCoreProcessing || Options.IsProcessingActive)
            return false;

        if (!CanEditWiki)
        {
            Options.IsWikiAuthenticated = false;
            BotSettings.AutoSaveEnabled = false;
            BotSettings.CanUseBotMode = false;

            if (Options.IsProcessing)
            {
                StopProcessing();
            }

            return false;
        }

        if (Session.IsBusy ||
            (MakeList.SelectedArticle is null &&
             MakeList.Articles.Count == 0))
        {
            return false;
        }

        if (!Options.PreParseMode &&
            !IsPreparseRunning &&
            BotSettings.AutoSaveEnabled &&
            !CanUseBotMode)
        {
            BotSettings.AutoSaveEnabled = false;
            return false;
        }

        return true;
    }

    /// <summary>
    /// Gets the next article to process, using a stable queue
    /// snapshot when Preparse is active.
    /// </summary>
    private Article? GetNextProcessingArticle()
    {
        Article? article =
            MakeList.SelectedArticle ??
            MakeList.Articles.FirstOrDefault();

        if (!Options.PreParseMode &&
            !IsPreparseRunning)
        {
            return article;
        }

        if (_preparseQueue is null)
        {
            _preparseQueue = MakeList.Articles.ToList();
            _preparseQueueIndex = 0;
        }

        if (_preparseQueueIndex >= _preparseQueue.Count)
        {
            _preparseQueue = null;
            _preparseQueueIndex = 0;

            CompleteProcessing(
                allowAutomaticShutdown: false);

            return null;
        }

        return _preparseQueue[_preparseQueueIndex];
    }

    /// <summary>
    /// Initializes processing state and opens the selected article.
    /// </summary>
    private void BeginArticleProcessing(Article article)
    {
        PaneViewModel articleEditorPane = Panes.Single(
            pane => pane.Id == BuiltInPaneIds.ArticleEditor);

        articleEditorPane.HasWatchlistStatus = false;
        articleEditorPane.IsArticleWatched = false;
        Options.IsCurrentArticleWatched = false;

        articleEditorPane.LastEditTimestamp = string.Empty;

        _activeQueueArticle = article;

        CurrentArticleName = article.Name;

        Options.IsProcessing = true;
        Options.IsProcessingActive = true;

        // Preparse does not use the automatic-save nudge workflow.
        if (!Options.PreParseMode &&
            !IsPreparseRunning &&
            BotSettings.AutoSaveEnabled &&
            BotSettings.NudgeEnabled)
        {
            _ = ScheduleNudgeAsync();
        }

        bool followRedirects =
            Preferences.General.FollowRedirects &&
            !Options.SkipRedirects;

        Session.Editor.Open(
            article.Name,
            followRedirects);
    }

    private bool _isWatchOperationRunning;

    [RelayCommand]
    private async Task ToggleArticleWatchAsync()
    {
        var articleEditorPane = Panes.Single(
            pane => pane.Id == BuiltInPaneIds.ArticleEditor);

        await SetArticleWatchStatusAsync(
            CurrentArticleName,
            !articleEditorPane.IsArticleWatched);
    }

    /// <summary>
    /// Sets the watchlist status of the current article and updates
    /// the corresponding workspace controls.
    /// </summary>
    /// <param name="articleTitle">
    /// The title of the article whose watchlist status is being changed.
    /// </param>
    /// <param name="watch">
    /// True to watch the article; false to unwatch it.
    /// </param>
    /// <returns>
    /// True if the requested watchlist status was successfully applied.
    /// </returns>
    public async Task<bool> SetArticleWatchStatusAsync(
        string articleTitle,
        bool watch)
    {
        if (_isWatchOperationRunning ||
            string.IsNullOrWhiteSpace(articleTitle) ||
            !Session.User.IsLoggedIn ||
            Session.Editor.IsActive ||
            CurrentArticleName != articleTitle)
        {
            return false;
        }

        var articleEditorPane = Panes.Single(
            pane => pane.Id == BuiltInPaneIds.ArticleEditor);

        if (!articleEditorPane.HasWatchlistStatus)
            return false;

        // No API request is needed if the article already has
        // the requested watchlist status.
        if (articleEditorPane.IsArticleWatched == watch)
            return true;

        _isWatchOperationRunning = true;
        Options.IsWatchOperationRunning = true;

        try
        {
            if (watch)
            {
                await Session.Editor.WatchArticleAsync(articleTitle);
            }
            else
            {
                await Session.Editor.UnwatchArticleAsync(articleTitle);
            }

            if (CurrentArticleName == articleTitle)
            {
                articleEditorPane.IsArticleWatched = watch;
                Options.IsCurrentArticleWatched = watch;
            }

            MakeList.UpdateArticleWatchStatus(
                articleTitle,
                watch);

            return true;
        }
        catch (Exception ex)
        {
            ErrorHandler.HandleException(ex);

            return false;
        }
        finally
        {
            _isWatchOperationRunning = false;
            Options.IsWatchOperationRunning = false;
        }
    }

    /// <summary>
    /// Captures the configured dependencies used by the Core
    /// article-processing pipeline.
    /// </summary>
    /// <returns>
    /// The dependencies associated with the current workspace
    /// processing state.
    /// </returns>
    private MainProcessDependencies CreateMainProcessDependencies()
    {
        FindReplaceProcessor findAndReplace = new()
        {
            IgnoreLinks = Options.FindReplace.IgnoreLinks,
            IgnoreMore = Options.FindReplace.IgnoreMore,
            AppendToSummary = Options.FindReplace.AppendToSummary
        };

        findAndReplace.LoadReplacements(
            Options.FindReplace.GetReplacements());

        Twain.Core.ReplaceSpecial.ReplaceSpecialProcessor replaceSpecial = new();

        replaceSpecial.LoadRules(
            Options.AdvancedFindReplaceRules);

        return new MainProcessDependencies
        {
            Skip = Options,
            RemoveText = _removeText,
            NoParse = _noParse,
            FindAndReplace = findAndReplace,
            SubstTemplates = Options.TemplateSubstitution,
            ReplaceSpecial = replaceSpecial,
            RegexTypos = _regexTypos?.TyposLoaded == true
                ? _regexTypos
                : null,
            NoRetf = _noRetf
        };
    }

    /// <summary>
    /// Captures the callbacks used by the Core article-processing pipeline.
    /// </summary>
    /// <returns>
    /// The callbacks associated with the current workspace processing lifecycle.
    /// </returns>
    private MainProcessCallbacks CreateMainProcessCallbacks()
    {
        return new MainProcessCallbacks
        {
            RunExtensionProcessing =
                RunExtensionProcessing,

            ApplyRegexTypoProcessing =
                ApplyRegexTypoProcessing,

            RequestDisambiguationAsync =
               RequestArticleDisambiguationAsync,

            AbortProcessing =
                AbortProcessing,

            HandleProcessingException =
                HandleProcessingException
        };
    }

    /// <summary>
    /// Requests interactive disambiguation and rejects the result
    /// if the active article-processing operation has been stopped.
    /// </summary>
    private async Task<(
        bool Abort,
        DisambiguationProcessor.DisambiguationProcessingResult ProcessingResult)>
        RequestArticleDisambiguationAsync(
            Article article,
            DisambiguationProcessor.DisambiguationPreparation preparation)
    {
        string originalText = article.ArticleText;

        var unchangedResult =
            new DisambiguationProcessor.DisambiguationProcessingResult(
                originalText,
                Array.Empty<
                    DisambiguationProcessor.DisambiguationCorrection>());

        if (!Options.IsProcessing ||
            !ReferenceEquals(CurrentArticle, article))
        {
            return (true, unchangedResult);
        }

        var requestDisambiguation =
            RequestDisambiguationAsync
            ?? throw new InvalidOperationException(
                "The disambiguation dialog callback has not been configured.");

        var result = await requestDisambiguation(
            article,
            preparation);

        if (!Options.IsProcessing ||
            !ReferenceEquals(CurrentArticle, article))
        {
            return (true, unchangedResult);
        }

        return result;
    }

    /// <summary>
    /// Runs the enabled custom module for the supplied article.
    /// </summary>
    /// <returns>
    /// True when article processing should continue; otherwise false.
    /// </returns>
    private bool RunExtensionProcessing(Article article)
    {
        if (!CustomModuleState.ModuleUsable)
            return true;

        IModule? module = CustomModuleState.Module;

        if (module is null)
            return true;

        article.SendPageToCustomModule(module);

        return !article.SkipArticle;
    }

    /// <summary>
    /// Handles the results produced by regular-expression typo processing.
    /// </summary>
    /// <param name="article">
    /// The article that was processed.
    /// </param>
    /// <param name="mainProcess">
    /// Whether processing is part of the normal article workflow.
    /// </param>
    /// <param name="typoStats">
    /// The typo statistics produced by Core processing, when available.
    /// </param>
    private void ApplyRegexTypoProcessing(
        Article article,
        bool mainProcess,
        List<TypoStat>? typoStats)
    {
        // Typo statistics are not yet displayed by the Twain workspace.
        // Core processing has already been applied before this callback runs.
    }

    /// <summary>
    /// Handles successful Save completion with its operation identifier.
    /// </summary>
    private void Editor_SaveCompletedWithId(
        AsyncApiEdit editor,
        SaveInfo saveInfo,
        long saveOperationId)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_pendingSaveArticle is null ||
                _pendingSaveOperationId != saveOperationId)
            {
                return;
            }

            if (!Options.IsProcessing)
            {
                _pendingSaveArticle = null;
                _pendingSaveOperationId = 0;
                return;
            }

            if (!ReferenceEquals(CurrentArticle, _pendingSaveArticle))
            {
                return;
            }

            Editor_SaveComplete(editor, saveInfo);
        });
    }

    /// <summary>
    /// Handles completion of a successful article save.
    /// Records confirmed saves even when processing has been stopped,
    /// but only advances the article queue while processing is active.
    /// </summary>
    private void Editor_SaveComplete(
        AsyncApiEdit editor,
        SaveInfo saveInfo)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (CurrentArticle is null)
            {
                return;
            }

            if (_pendingSaveArticle is null ||
                !ReferenceEquals(CurrentArticle, _pendingSaveArticle))
            {
                return;
            }

            bool continueProcessing = Options.IsProcessing;

            // Preserve the original Make List entry, which may differ
            // from CurrentArticle when MediaWiki resolves a redirect.
            Article? queueArticle = _activeQueueArticle;

            int currentIndex = queueArticle is null
                ? -1
                : MakeList.Articles.IndexOf(queueArticle);

            if (currentIndex < 0 ||
                queueArticle is null ||
                !MakeList.RemoveArticle(queueArticle.Name))
            {
                _pendingSaveArticle = null;
                _pendingSaveOperationId = 0;

                if (continueProcessing)
                {
                    StopProcessing();
                }

                return;
            }

            // The wiki confirmed the Save.
            _pendingSaveArticle = null;
            _pendingSaveOperationId = 0;

            // The original queue entry has been removed.
            _activeQueueArticle = null;

            _sessionCounters.NumberOfEdits++;
            OnPropertyChanged(nameof(TotalEdits));

            BotSettings.CurrentArticleNudgeCount = 0;

            // Preserve maximum-edits enforcement.
            if (continueProcessing &&
                BotSettings.AutoSaveEnabled &&
                BotSettings.MaximumEdits > 0 &&
                _sessionCounters.NumberOfEdits >= BotSettings.MaximumEdits)
            {
                StopProcessing();
                return;
            }

            // A successful Save after Stop must be recorded,
            // but processing must not restart automatically.
            if (!continueProcessing)
            {
                return;
            }

            AdvanceToNextArticle(currentIndex);
        });
    }

    /// <summary>
    /// Handles completion of a MediaWiki preview request.
    /// </summary>
    private void Editor_PreviewComplete(
        AsyncApiEdit editor,
        string html)
    {
        Dispatcher.UIThread.Post(() =>
        {
            PreviewHtml = html;
            PreviewError = string.Empty;
            IsPreviewLoading = false;
            IsPreviewVisible = true;
        });
    }

    /// <summary>
    /// Handles an exception reported by the active API editor.
    /// </summary>
    private void Editor_ExceptionCaught(
        AsyncApiEdit editor,
        Exception exception)
    {
        _autoSaveCancellation?.Cancel();
        _autoSaveCancellation?.Dispose();
        _autoSaveCancellation = null;

        _nudgeCancellation?.Cancel();
        _nudgeCancellation?.Dispose();
        _nudgeCancellation = null;

        Dispatcher.UIThread.Post(() =>
        {
            // Stopping processing intentionally cancels any active
            // HTTP request. This is expected behavior, not an error.
            if (exception is OperationCanceledException &&
                !Options.IsProcessing &&
                !Options.IsProcessingActive)
            {
                return;
            }

            // MediaWiki requires the editor to review new talk messages.
            // This is a notification, not an ordinary API failure.
            if (exception is NewMessagesException)
            {
                NewTalkMessagesNotificationRequested?.Invoke();
                return;
            }

            if (IsPreviewLoading)
            {
                IsPreviewLoading = false;
                PreviewError = exception.Message;
                IsPreviewVisible = false;
            }
            else if (Options.IsProcessingActive)
            {
                // The article operation failed.
                // Restore Start without automatically retrying.
                StopProcessing();
            }

            ErrorHandler.HandleException(exception);
        });
    }

    /// <summary>
    /// Handles a failed Save operation using its operation identifier.
    /// </summary>
    private void Editor_SaveFailedWithId(
        AsyncApiEdit editor,
        Exception exception,
        long saveOperationId)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_pendingSaveArticle is null ||
                _pendingSaveOperationId != saveOperationId)
            {
                return;
            }

            _pendingSaveArticle = null;
            _pendingSaveOperationId = 0;
        });
    }

    /// <summary>
    /// Verifies that the current session is permitted to submit
    /// an article edit using the selected processing mode.
    /// </summary>
    /// <returns>
    /// True when the edit may be submitted; otherwise false.
    /// </returns>
    private bool CanSubmitArticleEdit()
    {
        if (!CanEditWiki)
        {
            Options.IsWikiAuthenticated = false;
            BotSettings.AutoSaveEnabled = false;
            BotSettings.CanUseBotMode = false;

            ProcessingStatusMessage =
                "Saving blocked because the current session " +
                "does not have verified registration.";

            return false;
        }

        if (BotSettings.AutoSaveEnabled && !CanUseBotMode)
        {
            BotSettings.AutoSaveEnabled = false;
            BotSettings.CanUseBotMode = false;

            ProcessingStatusMessage =
                "Saving blocked because bot-mode eligibility " +
                "is no longer available.";

            return false;
        }

        return true;
    }

    /// <summary>
    /// Saves the current article to the active wiki.
    /// A confirmed Save is recorded even if processing was stopped
    /// while the request was running.
    /// </summary>
    [RelayCommand]
    private async Task SaveProcessing()
    {
        // Preparse must never submit edits.
        // Do not save while the Core processing pipeline is active.

        if (_isCoreProcessing ||
            Options.PreParseMode ||
            IsPreparseRunning ||
            !Options.IsProcessing ||
            CurrentArticle is null ||
            Session.Editor.IsActive ||
            _pendingSaveArticle is not null ||
            IsCaptchaPending)
        {
            return;
        }

        if (!CanSubmitArticleEdit())
        {
            return;
        }

        if (!string.Equals(
                CurrentArticle.Name,
                Session.Page.Title,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Attempted to save a page that does not match the active session page.");
        }

        string articleText = Editor.Document.CurrentText;

        if (string.IsNullOrEmpty(articleText))
        {
            return;
        }

        Article savingArticle = CurrentArticle;
        _pendingSaveArticle = savingArticle;

        bool saveCompleted = false;

        try
        {
            // Preserve the editor's displayed summary, including
            // any manual changes.
            string finalSummary = Editor.CalculatedEditSummary;

            // Correct an invalid section prefix before saving.
            finalSummary = Summary.CorrectSectionEditSummary(
                finalSummary,
                savingArticle.OriginalArticleText,
                articleText);

            // Apply attribution to the final submitted summary.
            finalSummary = AppendUsingTwainSummary(finalSummary);

            bool minor = Options.MinorEdit;
            const WatchOptions watch = WatchOptions.NoChange;
            const string contentModel = "wikitext";

            // Capture the original editing context before submitting
            // the edit, in case CAPTCHA verification is required.
            ApiEdit apiEditor = Session.Editor.SynchronousEditor;

            CaptchaEditContext editContext = new(
                apiEditor.ApiURL,
                apiEditor.User.Id,
                apiEditor.User.Name,
                apiEditor.AuthenticationSessionId,
                apiEditor.Page.Title,
                apiEditor.Page.PageID,
                apiEditor.Page.RevisionID,
                apiEditor.Page.Timestamp ?? string.Empty,
                apiEditor.Page.TokenTimestamp ?? string.Empty);

            try
            {
                SaveInfo saveInfo =
                                await Session.Editor.SaveArticleAsync(
                        articleText,
                        finalSummary,
                        minor,
                        watch,
                        contentModel);

                // A confirmed API success must be recorded,
                // even if processing was stopped meanwhile.
                if (!ReferenceEquals(
                            CurrentArticle,
                            savingArticle))
                {
                    return;
                }

                saveCompleted = true;
                Editor_SaveComplete(
                    Session.Editor,
                    saveInfo);

                return;
            }

            catch (CaptchaException ex)
            {
                // Do not initiate verification if processing was
                // stopped or the active article changed.
                if (!Options.IsProcessing ||
                    !ReferenceEquals(CurrentArticle, savingArticle))
                {
                    return;
                }

                CaptchaChallenge challenge =
                    ex.Challenge ??
                    new CaptchaChallenge(
                        new Dictionary<string, string>());

                PendingCaptchaEdit = new CaptchaPendingEdit(
                    editContext,
                    articleText,
                    finalSummary,
                    minor,
                    watch,
                    contentModel,
                    challenge);

                SuspendProcessingForCaptcha();

                Dispatcher.UIThread.Post(() =>
                {
                    if (IsCaptchaPending)
                    {
                        CaptchaVerificationRequested?.Invoke();
                    }
                });

                return;
            }

            catch (SpamlistException ex)
            {
                // Stop may have been pressed during the save.
                if (!Options.IsProcessing ||
                    !ReferenceEquals(CurrentArticle, savingArticle))
                {
                    ErrorHandler.HandleException(ex);
                    return;
                }

                // Automatically skip when the option is enabled
                // or Twain is running in bot mode.
                if (Options.SkipIfSpamFilterBlocked ||
                    BotSettings.AutoSaveEnabled)
                {
                    // The API rejected the save.
                    // Release pending state before advancing.
                    _pendingSaveArticle = null;
                    _pendingSaveOperationId = 0;

                    savingArticle.TwainSkip(ex.URL);
                    CompleteCurrentArticle(manualSkip: false);
                    return;
                }

                // Interactive mode: ask whether to retry.
                bool retry =
                    ConfirmSpamFilterRetryRequested is not null &&
                    await ConfirmSpamFilterRetryRequested(ex.URL);

                // Stop may have been pressed while the dialog was open.
                if (!Options.IsProcessing ||
                    !ReferenceEquals(CurrentArticle, savingArticle))
                {
                    return;
                }

                if (!retry)
                {
                    // The editor chose to skip the rejected article.
                    _pendingSaveArticle = null;
                    _pendingSaveOperationId = 0;

                    savingArticle.TwainSkip(ex.URL);
                    CompleteCurrentArticle(manualSkip: false);
                    return;
                }

                // The editor chose Retry.
                // Leave the article loaded so the blocked URL
                // can be corrected before another save attempt.
                //
                // Returning releases pending-save state in finally.
                // The article remains in Make List.
                return;
            }
        }
        catch (OperationCanceledException)
        {
            // No confirmed save. Leave the article in Make List.
        }
        catch (Exception ex)
        {
            ErrorHandler.HandleException(ex);
        }
        finally
        {
            // Successful saves are finalized by Editor_SaveComplete.
            // Failed or cancelled operations release pending state.
            if (!saveCompleted &&
                ReferenceEquals(
                    _pendingSaveArticle,
                    savingArticle))
            {
                _pendingSaveArticle = null;
                _pendingSaveOperationId = 0;
            }
        }
    }

    /// <summary>
    /// Appends Twain attribution to the edit summary when enabled,
    /// regardless of the current MediaWiki project.
    /// </summary>
    /// <summary>
    /// Appends application attribution to the edit summary unless
    /// the user has explicitly disabled it.
    /// </summary>
    private string AppendUsingTwainSummary(string summary)
    {
        // Attribution is enabled by default for all users and wikis.
        if (BotSettings.SuppressUsingTwain)
        {
            return summary;
        }

        // Avoid duplicating attribution when an application edit tag
        // already identifies Twain.
        if (Variables.TagEdits)
        {
            return summary;
        }

        string attribution = Variables.SummaryTag;

        if (string.IsNullOrEmpty(attribution))
        {
            return summary;
        }

        return Summary.Trim(summary) + attribution;
    }

    /// <summary>
    /// Retrieves the image associated with the current
    /// pending CAPTCHA challenge.
    /// </summary>
    public async Task<byte[]> GetCaptchaImageAsync(
        CaptchaPendingEdit pendingEdit,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pendingEdit);

        if (!ReferenceEquals(PendingCaptchaEdit, pendingEdit) ||
            !Options.IsProcessing)
        {
            throw new InvalidOperationException(
                "The CAPTCHA challenge is no longer pending.");
        }

        if (IsCaptchaRetryInProgress || Session.Editor.IsActive)
        {
            throw new InvalidOperationException(
                "Another API operation is already in progress.");
        }

        AsyncApiEdit editor = Session.Editor;

        byte[] image = await editor.GetCaptchaImageAsync(
            pendingEdit,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        if (!ReferenceEquals(PendingCaptchaEdit, pendingEdit) ||
            !ReferenceEquals(Session.Editor, editor) ||
            !Options.IsProcessing)
        {
            throw new InvalidOperationException(
                "The CAPTCHA challenge changed during image retrieval.");
        }

        return image;
    }

    /// <summary>
    /// Submits a user-provided CAPTCHA verification response
    /// for the original pending article edit.
    /// </summary>
    /// <remarks>
    /// The original article text, summary and editing context
    /// are preserved. Verification is never retried automatically.
    /// </remarks>
    /// <param name="response">
    /// The verification response supplied by the user.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel the verification operation.
    /// </param>
    /// <returns>
    /// The result of the protected CAPTCHA retry.
    /// </returns>
    public async Task<CaptchaRetryResult> RetryCaptchaAsync(
        CaptchaResponse response,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(response);

        if (IsCaptchaRetryInProgress ||
            Session.Editor.IsActive ||
            _pendingSaveArticle is not null)
        {
            return CaptchaRetryResult.AlreadyInProgress();
        }

        CaptchaPendingEdit? pending = PendingCaptchaEdit;

        if (pending is null ||
            CurrentArticle is null ||
            !Options.IsProcessing)
        {
            return CaptchaRetryResult.NoPendingEdit();
        }

        if (!ReferenceEquals(
                pending.Challenge,
                response.Challenge))
        {
            return CaptchaRetryResult.ChallengeMismatch();
        }

        Article savingArticle = CurrentArticle;

        AsyncApiEdit editor = Session.Editor;

        if (!string.Equals(
                savingArticle.Name,
                pending.PageTitle,
                StringComparison.Ordinal))
        {
            return CaptchaRetryResult.InvalidContext(
                CaptchaContextValidationResult.PageTitleChanged);
        }

        CaptchaContextValidationResult validation =
            CaptchaContextValidator.Validate(
                pending.Context,
                editor.SynchronousEditor);

        if (validation != CaptchaContextValidationResult.Valid)
        {
            ProcessingStatusMessage =
                "The CAPTCHA editing context is no longer valid.";

            return CaptchaRetryResult.InvalidContext(validation);
        }

        if (!CanSubmitArticleEdit())
        {
            return CaptchaRetryResult.Failed();
        }

        using CancellationTokenSource cancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        _captchaRetryCancellation = cancellation;

        IsCaptchaRetryInProgress = true;

        _pendingSaveArticle = savingArticle;

        bool saveCompleted = false;
        bool submissionStarted = false;

        try
        {
            cancellation.Token.ThrowIfCancellationRequested();

            ProcessingStatusMessage =
                "Checking CAPTCHA retry requirements...";

            ApiCapabilitiesSnapshot capabilities =
                await editor.ResolveEditCapabilitiesAsync(
                    cancellation.Token);

            cancellation.Token.ThrowIfCancellationRequested();

            // The user may have stopped processing while
            // capability discovery was running.
            if (!Options.IsProcessing ||
                !ReferenceEquals(PendingCaptchaEdit, pending) ||
                !ReferenceEquals(CurrentArticle, savingArticle) ||
                !ReferenceEquals(Session.Editor, editor))
            {
                return CaptchaRetryResult.Cancelled();
            }

            // Revalidate the editing context immediately
            // before submitting the verification response.
            validation = CaptchaContextValidator.Validate(
                pending.Context,
                editor.SynchronousEditor);

            if (validation != CaptchaContextValidationResult.Valid)
            {
                ProcessingStatusMessage =
                    "The CAPTCHA editing context has changed.";

                return CaptchaRetryResult.InvalidContext(validation);
            }

            if (!CaptchaRetryProtection.TryCreateParameters(
                    pending.Context,
                    capabilities,
                    out _))
            {
                ProcessingStatusMessage =
                    "The wiki does not provide the required " +
                    "CAPTCHA retry protection.";

                return CaptchaRetryResult.Failed();
            }

            if (!CanSubmitArticleEdit())
            {
                return CaptchaRetryResult.Failed();
            }

            ProcessingStatusMessage =
                "Submitting CAPTCHA verification...";

            submissionStarted = true;

            SaveInfo saveInfo =
                await editor.RetryCaptchaSaveAsync(
                    pending,
                    response,
                    capabilities,
                    cancellation.Token);

            // The wiki confirmed the save. Do not discard
            // that confirmation if Stop was pressed meanwhile.
            if (ReferenceEquals(PendingCaptchaEdit, pending))
            {
                PendingCaptchaEdit = null;
            }

            if (ReferenceEquals(CurrentArticle, savingArticle) &&
                ReferenceEquals(Session.Editor, editor))
            {
                saveCompleted = true;

                ProcessingStatusMessage =
                    "CAPTCHA verification successful. Edit saved.";

                Editor_SaveComplete(editor, saveInfo);
            }

            return CaptchaRetryResult.Saved();
        }
        catch (CaptchaException ex)
        {
            if (!Options.IsProcessing ||
                !ReferenceEquals(CurrentArticle, savingArticle) ||
                !ReferenceEquals(PendingCaptchaEdit, pending) ||
                !ReferenceEquals(Session.Editor, editor))
            {
                return CaptchaRetryResult.Cancelled();
            }

            if (ex.Challenge is not null)
            {
                PendingCaptchaEdit =
                    pending.WithChallenge(ex.Challenge);

                ProcessingStatusMessage =
                    "CAPTCHA verification was rejected. " +
                    "Another challenge is required.";

                return CaptchaRetryResult.VerificationRequired(
                    ex.Challenge);
            }

            // No replacement challenge was provided.
            // Do not allow the previous response to be reused.
            StopProcessing();

            ProcessingStatusMessage =
                "CAPTCHA verification was rejected without " +
                "a replacement challenge. Processing stopped.";

            return CaptchaRetryResult.VerificationRequired();
        }
        catch (OperationCanceledException)
        {
            if (submissionStarted)
            {
                // Cancellation during submission does not prove
                // that the server failed to save the edit.
                StopProcessing();

                ProcessingStatusMessage =
                    "CAPTCHA submission cancelled. " +
                    "The save result could not be confirmed.";
            }
            else if (ReferenceEquals(PendingCaptchaEdit, pending))
            {
                ProcessingStatusMessage =
                    "CAPTCHA verification cancelled. Processing paused.";
            }

            return CaptchaRetryResult.Cancelled();
        }
        catch (Exception)
        {
            if (submissionStarted)
            {
                // The response may have been consumed, or the
                // server may have saved before communication failed.
                StopProcessing();

                ProcessingStatusMessage =
                    "CAPTCHA submission failed. " +
                    "The save result could not be confirmed.";
            }
            else if (ReferenceEquals(PendingCaptchaEdit, pending))
            {
                ProcessingStatusMessage =
                    "Unable to check CAPTCHA retry requirements. " +
                    "Processing paused.";
            }

            return CaptchaRetryResult.Failed();
        }
        finally
        {
            if (!saveCompleted &&
                ReferenceEquals(_pendingSaveArticle, savingArticle))
            {
                _pendingSaveArticle = null;
                _pendingSaveOperationId = 0;
            }

            _captchaRetryCancellation = null;

            IsCaptchaRetryInProgress = false;
        }
    }

    /// <summary>
    /// Suspends automated article processing while retaining
    /// the current article and its pending CAPTCHA challenge.
    /// </summary>
    private void SuspendProcessingForCaptcha()
    {
        // Cancel any delayed automatic save.
        _autoSaveCancellation?.Cancel();
        _autoSaveCancellation?.Dispose();
        _autoSaveCancellation = null;

        // Prevent the nudge timer from restarting processing
        // or skipping the current article.
        _nudgeCancellation?.Cancel();
        _nudgeCancellation?.Dispose();
        _nudgeCancellation = null;

        Options.IsProcessingActive = false;

        ProcessingStatusMessage =
            "CAPTCHA verification required. Processing paused.";
    }

    /// <summary>
    /// Stops the active article-processing workflow and requests
    /// cancellation of any active Core processing operation.
    /// </summary>
    [RelayCommand]
    private void StopProcessing()
    {
        InvalidateWikilinkAnalysis();

        _ = RefreshWikilinkDecorationsAsync();

        // Cancel an active CAPTCHA verification operation.
        // The retry method owns the cancellation source.
        _captchaRetryCancellation?.Cancel();

        if (IsCaptchaPending)
        {
            PendingCaptchaEdit = null;

            ProcessingStatusMessage = IsCaptchaRetryInProgress
                ? "CAPTCHA verification cancellation requested."
                : "CAPTCHA verification cancelled. Edit not saved.";
        }

        if (!Options.IsProcessing &&
            !Options.IsProcessingActive &&
            !_isCoreProcessing)
        {
            return;
        }

        // Request cancellation without disposing the source.
        // The active processing operation owns its lifetime.
        _coreProcessingCancellation?.Cancel();

        _autoSaveCancellation?.Cancel();
        _autoSaveCancellation?.Dispose();
        _autoSaveCancellation = null;

        _nudgeCancellation?.Cancel();
        _nudgeCancellation?.Dispose();
        _nudgeCancellation = null;

        if (Session.Editor.IsActive)
        {
            Session.Editor.Abort();
        }

        Options.IsProcessingActive = false;
        Options.IsProcessing = false;

        // Discard the temporary Preparse snapshot.
        // Articles retained in Make List are not affected.
        _preparseQueue = null;
        _preparseQueueIndex = 0;
    }

    /// <summary>
    /// Completes article processing after the article queue has been exhausted.
    /// </summary>
    private async void CompleteProcessing(bool allowAutomaticShutdown = true)
    {
        StopProcessing();

        // Preparse must not trigger an automatic system shutdown.
        if (!allowAutomaticShutdown)
        {
            return;
        }

        if (!BotSettings.AutomaticShutdownEnabled ||
            ConfirmShutdownRequested is null)
        {
            return;
        }

        bool confirmed =
            await ConfirmShutdownRequested(
                BotSettings.ShutdownAction);

        if (!confirmed)
        {
            return;
        }

        App.SystemPowerAction?.Invoke(
            BotSettings.ShutdownAction);
    }

    /// <summary>
    /// Handles a request from the Core processing pipeline to abort the
    /// current article-processing workflow.
    /// </summary>
    private void AbortProcessing()
    {
        StopProcessing();
    }

    /// <summary>
    /// Handles an exception raised by the Core article-processing pipeline.
    /// </summary>
    /// <param name="article">
    /// The article being processed when the exception occurred.
    /// </param>
    /// <param name="exception">
    /// The exception raised by the processing pipeline.
    /// </param>
    private void HandleProcessingException(
        Article article,
        Exception exception)
    {
        ErrorHandler.HandleException(exception);

        string stackTrace =
            exception.StackTrace ?? string.Empty;

        // A regular-expression failure is a processing/configuration problem,
        // rather than a problem with the article itself.
        if (!stackTrace.Contains(
                "System.Text.RegularExpressions",
                StringComparison.Ordinal))
        {
            article.Trace.TwainSkipped(
                "Exception: " + exception.Message);
        }

        AbortProcessing();
    }

    /// <summary>
    /// Waits for the configured bot delay and then saves the current article.
    /// </summary>
    private async Task ScheduleAutoSaveAsync()
    {
        _autoSaveCancellation?.Cancel();
        _autoSaveCancellation?.Dispose();

        _autoSaveCancellation =
            new CancellationTokenSource();

        CancellationToken cancellationToken =
            _autoSaveCancellation.Token;

        try
        {
            await Task.Delay(
                TimeSpan.FromSeconds(
                    BotSettings.AutoSaveDelay),
                cancellationToken);

            if (cancellationToken.IsCancellationRequested ||
                !BotSettings.AutoSaveEnabled)
            {
                return;
            }

            await SaveProcessing();
        }
        catch (OperationCanceledException)
        {
            // A pending automatic save was intentionally cancelled.
        }
    }

    /// <summary>
    /// Waits for the current article operation to time out and records a nudge.
    /// </summary>
    private async Task ScheduleNudgeAsync()
    {
        _nudgeCancellation?.Cancel();
        _nudgeCancellation?.Dispose();

        _nudgeCancellation =
            new CancellationTokenSource();

        CancellationToken cancellationToken =
            _nudgeCancellation.Token;

        try
        {
            await Task.Delay(
                TimeSpan.FromSeconds(30),
                cancellationToken);

            if (cancellationToken.IsCancellationRequested ||
                !BotSettings.AutoSaveEnabled ||
                !BotSettings.NudgeEnabled)
            {
                return;
            }

            ProcessNudge();
        }
        catch (OperationCanceledException)
        {
            // The pending nudge was intentionally cancelled.
        }
    }

    /// <summary>
    /// Handles expiration of the nudge timer for the current article.
    /// </summary>
    internal async void ProcessNudge()
    {
        if (!Options.IsProcessing ||
            !BotSettings.AutoSaveEnabled ||
            !BotSettings.NudgeEnabled ||
            IsCaptchaPending)
        {
            return;
        }

        BotSettings.NudgeCount++;

        if (BotSettings.SkipAfterRepeatedNudge &&
            BotSettings.CurrentArticleNudgeCount > 0)
        {
            BotSettings.CurrentArticleNudgeCount = 0;
            SkipProcessing();
            return;
        }

        BotSettings.CurrentArticleNudgeCount++;

        Session.Editor.Abort();

        // Do not wait indefinitely for an aborted operation to finish.
        // Never restart processing while the previous API operation is active.
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        TimeSpan elapsed = TimeSpan.Zero;

        while (Session.IsBusy && elapsed < timeout)
        {
            await Task.Delay(50);
            elapsed += TimeSpan.FromMilliseconds(50);
        }

        // Processing may have been stopped or suspended
        // for CAPTCHA verification while waiting.
        if (!Options.IsProcessing || IsCaptchaPending)
        {
            return;
        }

        if (Session.IsBusy)
        {
            // The previous operation did not terminate cleanly.
            // Stop processing rather than risk overlapping API requests.
            StopProcessing();
            return;
        }

        // The previous operation has been aborted.
        // Allow StartProcessing to retry the article.
        Options.IsProcessingActive = false;

        StartProcessing();
    }

    /// <summary>
    /// Completes a skipped article, removes its original queue
    /// entry, and advances to the next article.
    /// </summary>
    private void CompleteCurrentArticle(bool manualSkip = true)
    {
        if (_isCoreProcessing ||
            !Options.IsProcessing ||
            CurrentArticle is null ||
            _pendingSaveArticle is not null ||
            Session.Editor.IsActive ||
            IsCaptchaPending)
        {
            return;
        }

        _autoSaveCancellation?.Cancel();
        _autoSaveCancellation?.Dispose();
        _autoSaveCancellation = null;

        _nudgeCancellation?.Cancel();
        _nudgeCancellation?.Dispose();
        _nudgeCancellation = null;

        // Manual skips are recorded here.
        // Automatic skip reasons are recorded by the processing logic.
        if (manualSkip)
        {
            CurrentArticle.Trace.UserSkipped();
        }

        Session.Editor.Reset();

        // Use the original queue entry, which may differ from
        // CurrentArticle when a redirect was followed.
        Article? queueArticle = _activeQueueArticle;

        int currentIndex = queueArticle is null
            ? -1
            : MakeList.Articles.IndexOf(queueArticle);

        if (currentIndex < 0 ||
            queueArticle is null ||
            !MakeList.RemoveArticle(queueArticle.Name))
        {
            StopProcessing();
            return;
        }

        _activeQueueArticle = null;

        _sessionCounters.NumberOfIgnoredEdits++;
        OnPropertyChanged(nameof(SkippedArticles));

        AdvanceToNextArticle(currentIndex);
    }

    /// <summary>
    /// Clears the completed article and advances to the next
    /// available entry in Make List.
    /// </summary>
    /// <param name="completedIndex">
    /// The original position of the completed queue entry,
    /// captured before that entry was removed.
    /// </param>
    private void AdvanceToNextArticle(int completedIndex)
    {
        if (!Options.IsProcessing)
        {
            return;
        }

        Article? nextArticle =
            completedIndex >= 0 &&
            completedIndex < MakeList.Articles.Count
                ? MakeList.Articles[completedIndex]
                : MakeList.Articles.FirstOrDefault();

        CurrentArticle = null;
        CurrentArticleName = string.Empty;

        Editor.Document.CurrentText = string.Empty;

        Options.ResetArticleStatistics();

        WikilinkManagement.Clear();

        CurrentAlertResult = null;
        _alertEvaluatedText = null;

        ArticleAlerts.ClearAlerts();

        _ = RefreshArticleAlertMarkersAsync();

        BotSettings.CurrentArticleNudgeCount = 0;

        if (nextArticle is null)
        {
            CompleteProcessing();
            return;
        }

        MakeList.SelectedArticle = nextArticle;

        Options.IsProcessingActive = false;

        StartProcessing();
    }

    /// <summary>
    /// Skips the current article and advances to the next.
    /// </summary>
    [RelayCommand]
    private void SkipProcessing()
    {
        CompleteCurrentArticle();
    }

    /// <summary>
    /// Advances to the next article in the Preparse snapshot.
    /// Retained articles remain in Make List but are not
    /// processed again during the same run.
    /// </summary>
    private void AdvancePreparseQueue()
    {
        if (!IsPreparseRunning ||
            !Options.IsProcessing)
        {
            return;
        }

        // The user disabled Preparse while the current article
        // was being processed. Finish this article, then stop.
        if (!Options.PreParseMode)
        {
            StopProcessing();
            return;
        }

        _preparseQueueIndex++;

        if (_preparseQueueIndex >= _preparseQueue!.Count)
        {
            // The Preparse snapshot has been exhausted.
            _preparseQueue = null;
            _preparseQueueIndex = 0;

            CompleteProcessing(allowAutomaticShutdown: false);
            return;
        }

        Article nextArticle =
            _preparseQueue[_preparseQueueIndex];

        // Clear the previous article's workspace state.
        CurrentArticle = null;
        CurrentArticleName = string.Empty;
        _activeQueueArticle = null;

        Editor.Document.CurrentText = string.Empty;
        Editor.CalculatedEditSummary = string.Empty;

        Options.ResetArticleStatistics();

        WikilinkManagement.Clear();

        CurrentAlertResult = null;
        _alertEvaluatedText = null;

        ArticleAlerts.ClearAlerts();

        _ = RefreshArticleAlertMarkersAsync();

        // Select the next snapshot entry, even when previously
        // processed articles were retained in Make List.
        MakeList.SelectedArticle = nextArticle;

        Options.IsProcessingActive = false;

        StartProcessing();
    }

    /// <summary>
    /// Completes Preparse processing for an article, retaining
    /// articles with changes or errors and removing articles
    /// that were unchanged or skipped.
    /// </summary>
    private void CompletePreparseArticle(
        ArticleProcessingResult result)
    {
        if (!IsPreparseRunning ||
            !Options.IsProcessing ||
            _activeQueueArticle is null)
        {
            return;
        }

        Article queueArticle = _activeQueueArticle;
        bool articleSkipped = false;

        switch (result.Outcome)
        {
            case ArticleProcessingOutcome.ChangesMade:
                // With Skip if No Alerts enabled, retain changed
                // articles only when at least one alert was found.
                if (Options.SkipIfNoAlerts &&
                    CurrentAlertResult?.DetectedAlerts.Count is not > 0)
                {
                    CurrentArticle!.TwainSkip("Page has no alerts");

                    if (!MakeList.RemoveArticle(queueArticle.Name))
                    {
                        StopProcessing();
                        return;
                    }

                    articleSkipped = true;
                }
                else
                {
                    MakeList.MarkPreparseRetained(queueArticle);
                }

                break;

            case ArticleProcessingOutcome.NoChanges:
            case ArticleProcessingOutcome.Skipped:
                // Remove articles that do not require editing.
                if (!MakeList.RemoveArticle(queueArticle.Name))
                {
                    StopProcessing();
                    return;
                }

                articleSkipped = true;
                break;

            case ArticleProcessingOutcome.Failed:
                // Preserve the failed article in Make List.
                // Stop Preparse and require an explicit restart.
                StopProcessing();
                return;

            default:
                StopProcessing();
                return;
        }

        // Count only articles successfully removed by Preparse.
        // Retained articles and failed processing are not skips.
        if (articleSkipped)
        {
            _sessionCounters.NumberOfIgnoredEdits++;
            OnPropertyChanged(nameof(SkippedArticles));
        }

        AdvancePreparseQueue();
    }

    /// <summary>
    /// Updates the calculated edit summary displayed above the article editor.
    /// </summary>
    private void UpdateCalculatedEditSummary()
    {
        if (CurrentArticle is null)
        {
            Editor.CalculatedEditSummary = string.Empty;
            return;
        }

        string originalText = CurrentArticle.OriginalArticleText;
        string currentText = Editor.Document.CurrentText;

        IReadOnlyList<string> modifiedSections =
            Summary.GetModifiedSections(originalText, currentText);

        string calculatedSummary = EditSummaryBuilder.Build(
            Options.EditSummary,
            CurrentArticle.EditSummary,
            originalText,
            currentText,
            !Preferences.General.noSectionEditSummary);

        System.Diagnostics.Debug.WriteLine(
            $"[EditSummary] Modified sections: " +
            $"{string.Join(", ", modifiedSections)}");

        System.Diagnostics.Debug.WriteLine(
            $"[EditSummary] Configured summary: {Options.EditSummary}");

        System.Diagnostics.Debug.WriteLine(
            $"[EditSummary] Article summary: {CurrentArticle.EditSummary}");

        System.Diagnostics.Debug.WriteLine(
            $"[EditSummary] Calculated summary: {calculatedSummary}");

        System.Diagnostics.Debug.WriteLine(
            $"[EditSummary] Original length: {originalText.Length}; " +
            $"Current length: {currentText.Length}");

        Editor.CalculatedEditSummary = calculatedSummary;
    }

    /// <summary>
    /// Handles completion of an article-open request.
    /// </summary>
    private void Editor_OpenComplete(
        AsyncApiEdit editor,
        PageInfo page)
    {
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                await HandleOpenedArticleAsync(page);
            }
            catch (Exception ex)
            {
                StopProcessing();
                ErrorHandler.HandleException(ex);
            }
        });
    }

    /// <summary>
    /// Processes the newly opened article and handles
    /// the resulting processing outcome.
    /// </summary>
    private async Task HandleOpenedArticleAsync(PageInfo page)
    {
        // Ignore callbacks after processing has stopped.
        if (!Options.IsProcessing ||
            !Options.IsProcessingActive)
        {
            return;
        }

        InitializeOpenedArticle(page);

        // Legacy AWB checks for new talk messages after loading
        // an article, but does not interrupt unattended Preparse.
        if (!Options.PreParseMode &&
            !IsPreparseRunning &&
            Session.User.HasMessages)
        {
            NewTalkMessagesNotificationRequested?.Invoke();
            return;
        }

        // Before-processing skip: redirect page.
        if (!IsPreparseRunning &&
            Options.SkipRedirects &&
            Tools.IsRedirect(page.Text))
        {
            CurrentArticle!.TwainSkip("Page is a redirect");

            CompleteCurrentArticle(manualSkip: false);
            return;
        }

        // Before-processing skip: page is in use.
        // Keep Preparse on its existing path for now.
        if (!IsPreparseRunning &&
            Options.SkipIfInUse &&
            CurrentArticle!.IsInUse)
        {
            CurrentArticle.TwainSkip("Page contains {{inuse}}");

            CompleteCurrentArticle(manualSkip: false);
            return;
        }

        Article article = CurrentArticle!;

        ArticleProcessingResult result =
            await ProcessOpenedArticleAsync();

        // Core may have stopped processing, or the current
        // article may have changed during asynchronous processing.
        if (!Options.IsProcessing ||
            !ReferenceEquals(CurrentArticle, article))
        {
            return;
        }

        // Cancellation is neither a processing failure nor an article skip.
        // Preserve the current article and do not advance the article list.
        if (result.WasCancelled)
        {
            StopProcessing();
            return;
        }

        if (IsPreparseRunning)
        {
            HandlePreparseProcessingResult(result);
            return;
        }

        if (result.Outcome == ArticleProcessingOutcome.Skipped)
        {
            CompleteCurrentArticle(manualSkip: false);
            return;
        }

        // Do not complete normal processing for an incomplete
        // or failed processing result.
        if (!result.Completed ||
            result.Outcome == ArticleProcessingOutcome.Failed)
        {
            StopProcessing();
            return;
        }

        await CompleteNormalArticleProcessingAsync();
    }

    /// <summary>
    /// Initializes the newly opened article and resets
    /// state associated with the previous article.
    /// </summary>
    internal void InitializeOpenedArticle(PageInfo page)
    {
        _nudgeCancellation?.Cancel();
        _nudgeCancellation?.Dispose();
        _nudgeCancellation = null;

        CurrentArticle = new Article(page);

        // Update administrative action availability for the opened page.
        Options.CanDeleteCurrentPage =
            page.Exists &&
            Session.User.CanDeletePage(page);

        Options.CanMoveCurrentPage =
            page.Exists &&
            Session.User.CanMovePage(page);

        Options.CanProtectCurrentPage =
            Session.User.CanProtectPage(page);

        PaneViewModel articleEditorPane = Panes.Single(
            pane => pane.Id == BuiltInPaneIds.ArticleEditor);

        articleEditorPane.IsArticleWatched = page.IsWatched;
        Options.IsCurrentArticleWatched = page.IsWatched;
        articleEditorPane.HasWatchlistStatus = true;

        if (DateTimeOffset.TryParse(
                page.Timestamp,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal,
                out DateTimeOffset lastEdit))
        {
            articleEditorPane.LastEditTimestamp =
                $"Last edit: {lastEdit.UtcDateTime:yyyy-MM-dd HH:mm} UTC";
        }
        else
        {
            articleEditorPane.LastEditTimestamp = string.Empty;
        }

        Editor.CalculatedEditSummary = string.Empty;

        Options.CanSaveCurrentArticle = true;

        // Reset the previous article's preview.
        IsPreviewVisible = false;
        PreviewHtml = string.Empty;
        PreviewError = string.Empty;
        IsPreviewLoading = false;

        Article? queuedArticle =
            MakeList.Articles.FirstOrDefault(
                article =>
                    string.Equals(
                        article.Name,
                        CurrentArticle.Name,
                        StringComparison.Ordinal));

        if (queuedArticle is not null)
        {
            queuedArticle.DisplayTitle =
                CurrentArticle.DisplayTitle;
        }

        CurrentArticleName = CurrentArticle.Name;

        Editor.Document.LoadArticle(
            CurrentArticle.ArticleText);
    }

    /// <summary>
    /// Asynchronously runs the configured article-processing pipeline.
    /// </summary>
    private async Task<ArticleProcessingResult> ProcessOpenedArticleAsync()
    {
        using CancellationTokenSource cancellation = new();

        _coreProcessingCancellation = cancellation;
        _isCoreProcessing = true;

        try
        {
            MainProcessOptions options =
                Options.CreateMainProcessOptions(Preferences);

            MainProcessDependencies dependencies =
                CreateMainProcessDependencies();

            MainProcessCallbacks callbacks =
                CreateMainProcessCallbacks();

            Article article = CurrentArticle!;

            return await _mainProcess.ProcessPageWithResultAsync(
                article,
                true,
                options,
                Session,
                dependencies,
                callbacks,
                cancellation.Token);
        }
        finally
        {
            _coreProcessingCancellation = null;
            _isCoreProcessing = false;
        }
    }

    /// <summary>
    /// Handles the result of unattended Preparse processing.
    /// </summary>
    private void HandlePreparseProcessingResult(
        ArticleProcessingResult result)
    {
        if (!result.Completed &&
            result.Outcome != ArticleProcessingOutcome.Failed &&
            result.Outcome != ArticleProcessingOutcome.Skipped)
        {
            StopProcessing();
            return;
        }

        // Evaluate alerts only when needed for Preparse filtering.
        if (Options.SkipIfNoAlerts &&
            result.Completed &&
            result.Outcome != ArticleProcessingOutcome.Failed &&
            result.Outcome != ArticleProcessingOutcome.Skipped)
        {
            Editor.Document.CurrentText = CurrentArticle!.ArticleText;
            UpdateArticleAlerts();
        }

        CompletePreparseArticle(result);
    }

    /// <summary>
    /// Requests the configured article-ready notifications.
    /// </summary>
    private void NotifyArticleReady()
    {
        bool beep = Preferences.General.Beep;
        bool flash = Preferences.General.Flash;

        if (!beep && !flash)
        {
            return;
        }

        ArticleReadyNotificationRequested?.Invoke(beep, flash);
    }

    /// <summary>
    /// Updates the editor after normal article processing
    /// and schedules automatic saving when enabled.
    /// </summary>
    private async Task CompleteNormalArticleProcessingAsync()
    {
        Editor.Document.CurrentText =
            CurrentArticle!.ArticleText;

        // Evaluate alerts for the processed article.
        UpdateArticleAlerts();

        // Preserve legacy Twain behavior: skip articles with no
        // enabled alerts when the option is selected.
        if (Options.SkipIfNoAlerts &&
            CurrentAlertResult?.DetectedAlerts.Count is not > 0)
        {
            CurrentArticle!.TwainSkip("Page has no alerts");

            CompleteCurrentArticle(manualSkip: false);
            return;
        }

        // Display the calculated edit summary.
        UpdateCalculatedEditSummary();

        // Analyze wikilinks before making the article
        // available for manual review.
        if (!BotSettings.AutoSaveEnabled &&
            !Options.PreParseMode)
        {
            Article article = CurrentArticle!;

            using CancellationTokenSource cancellation = new();

            _coreProcessingCancellation = cancellation;
            _isCoreProcessing = true;

            try
            {
                await AnalyzeCurrentWikilinksAsync(
                    cancellation.Token);
            }
            catch (OperationCanceledException)
                when (cancellation.IsCancellationRequested)
            {
                return;
            }
            finally
            {
                _coreProcessingCancellation = null;
                _isCoreProcessing = false;
            }

            // Processing may have stopped during analysis.
            if (cancellation.IsCancellationRequested ||
                !Options.IsProcessing ||
                !ReferenceEquals(CurrentArticle, article))
            {
                return;
            }

            Options.IsProcessingActive = false;

            NotifyArticleReady();

            return;
        }

        // Do not schedule another automatic save after reaching
        // the configured maximum number of successful edits.
        if (BotSettings.AutoSaveEnabled &&
            BotSettings.MaximumEdits > 0 &&
            TotalEdits >= BotSettings.MaximumEdits)
        {
            StopProcessing();
            return;
        }

        // Preparse must never save articles.
        if (!Options.PreParseMode &&
            !IsPreparseRunning &&
            BotSettings.AutoSaveEnabled)
        {
            if (BotSettings.AutoSaveDelay == 0)
            {
                _ = SaveProcessing();
            }
            else
            {
                _ = ScheduleAutoSaveAsync();
            }
        }
    }

    /// <summary>
    /// Updates processing availability when the article list changes.
    /// </summary>
    private void MakeListArticles_CollectionChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        Options.CanStartProcessing =
            MakeList.ArticleCount > 0;
    }

    /// <summary>
    /// Gets the panes available in the current workspace.
    /// </summary>
    public ObservableCollection<PaneViewModel> Panes { get; }

    /// <summary>
    /// Gets the panes assigned to the left workspace region.
    /// </summary>
    public IEnumerable<PaneViewModel> LeftPanes =>
        Panes.Where(
            pane =>
                pane.Definition.PreferredRegion ==
                WorkspaceRegion.Left);

    /// <summary>
    /// Gets the panes assigned to the center workspace region.
    /// </summary>
    /// <remarks>
    /// The center region is intended for secondary tools such as job options,
    /// configuration panels, and other supporting functionality that complements
    /// the primary editing experience.
    /// </remarks>
    public IEnumerable<PaneViewModel> CenterPanes =>
        Panes.Where(
            pane =>
                pane.Definition.PreferredRegion ==
                WorkspaceRegion.Center);

    /// <summary>
    /// Gets the panes assigned to the primary document region.
    /// </summary>
    public IEnumerable<PaneViewModel> DocumentPanes =>
        Panes.Where(
            pane =>
                pane.Definition.PreferredRegion ==
                WorkspaceRegion.Document);

    /// <summary>
    /// Gets the panes assigned to the lower results region.
    /// </summary>
    /// <remarks>
    /// The bottom region is intended for supporting output such as diffs,
    /// previews, validation results, and other information related to the
    /// active document.
    /// </remarks>
    public IEnumerable<PaneViewModel> BottomPanes =>
        Panes.Where(
            pane =>
                pane.Definition.PreferredRegion ==
                WorkspaceRegion.Bottom);

    /// <summary>
    /// Shows all panes in the current workspace.
    /// </summary>
    [RelayCommand]
    private void ShowAllPanes()
    {
        foreach (PaneViewModel pane in Panes)
        {
            pane.IsVisible = true;
        }
    }

    /// <summary>
    /// Hides the specified pane.
    /// </summary>
    /// <param name="pane">The pane to hide.</param>
    [RelayCommand]
    private static void HidePane(PaneViewModel? pane)
    {
        if (pane is not null)
        {
            pane.IsVisible = false;
        }
    }

    /// <summary>
    /// Finds the initial state associated with a pane definition.
    /// </summary>
    /// <param name="layout">
    /// The workspace layout containing the pane state.
    /// </param>
    /// <param name="definitionId">
    /// The stable identifier of the pane definition to locate.
    /// </param>
    /// <returns>
    /// The pane state associated with the specified definition.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the layout does not contain exactly one matching pane state.
    /// </exception>
    private static PaneState FindState(
        WorkspaceLayout layout,
        PaneId definitionId)
    {
        return layout.Panes.Single(
            pane => pane.DefinitionId == definitionId);
    }

    /// <summary>
    /// Creates presentation state for a defined workspace pane.
    /// </summary>
    /// <param name="definition">
    /// The pane definition.
    /// </param>
    /// <param name="state">
    /// The initial workspace state of the pane.
    /// </param>
    /// <param name="content">
    /// The view model or temporary content displayed within the pane.
    /// </param>
    /// <returns>
    /// The corresponding pane view model.
    /// </returns>
    private static PaneViewModel CreatePane(
        PaneDefinition definition,
        PaneState state,
        object content)
    {
        return new PaneViewModel(
            definition,
            state,
            content);
    }

    /// <summary>
    /// Gets the view model for the article-list pane.
    /// </summary>
    public MakeListViewModel MakeList { get; }

    /// <summary>
    /// Gets the view model for the options pane.
    /// </summary>
    public OptionsViewModel Options { get; }

    /// <summary>
    /// Gets the view model for the article editor pane.
    /// </summary>
    public ArticleEditorViewModel Editor { get; }

    /// <summary>
    /// Requests that the article-list filtering dialog be opened.
    /// </summary>
    public Action? ShowFilterRequested { get; set; }

    /// <summary>
    /// Opens the article-list filtering dialog when a handler is available.
    /// </summary>
    public void RequestShowFilter()
    {
        ShowFilterRequested?.Invoke();
    }

    /// <summary>
    /// Navigates the article editor to a line selected in the diff.
    /// </summary>
    private Task GoToDiffLineAsync(
        int line)
    {
        if (Editor.GoToLineRequested is null)
        {
            return Task.CompletedTask;
        }

        return Editor.GoToLineRequested(line);
    }

    /// <summary>
    /// Refreshes workspace controls after preferences are loaded.
    /// </summary>
    public void ApplyLoadedSettings()
    {
        // Clear the previous bot-mode state before restoring
        // the processing options from the loaded settings.
        BotSettings.AutoSaveEnabled = false;

        // Invalidate cached regex typo rules if the loaded
        // settings specify a different typo list source.
        ApplyRegexTypoListPreferences();

        Options.LoadFromPreferences(Preferences);
        MakeList.LoadFromPreferences(Preferences);
        CustomModuleState.LoadFromPreferences(Preferences);

        // Restore Bot Settings from persisted preferences.
        BotSettings.AutoSaveDelay =
            Preferences.Editprefs.AutoDelay;

        BotSettings.MaximumEdits =
            Preferences.Editprefs.BotMaxEdits;

        BotSettings.SuppressUsingTwain =
            Preferences.Editprefs.SupressTag;

        BotSettings.AutoSaveEnabled =
           Preferences.Editprefs.AutoSaveEnabled;

        BotSettings.NudgeEnabled =
           Preferences.Editprefs.NudgeEnabled;

        BotSettings.SkipAfterRepeatedNudge =
            Preferences.Editprefs.SkipAfterRepeatedNudge;

        BotSettings.AutomaticShutdownEnabled =
           Preferences.Editprefs.AutomaticShutdownEnabled;

        BotSettings.DiffInBotMode =
            Preferences.General.DiffInBotMode;

        BotSettings.IgnoreNoBots =
            Preferences.General.IgnoreNoBots;
    }

    /// <summary>
    /// Copies the current workspace options into the shared Twain preferences.
    /// </summary>
    public void UpdatePreferencesForSave()
    {
        Options.SaveToPreferences(Preferences);
        MakeList.SaveToPreferences(Preferences);
        CustomModuleState.SaveToPreferences(Preferences);

        // Persist Bot Settings to preferences.
        Preferences.Editprefs.AutoDelay =
            BotSettings.AutoSaveDelay;

        Preferences.Editprefs.BotMaxEdits =
            BotSettings.MaximumEdits;

        Preferences.Editprefs.SupressTag =
            BotSettings.SuppressUsingTwain;

        Preferences.Editprefs.AutoSaveEnabled =
            BotSettings.AutoSaveEnabled;

        Preferences.Editprefs.NudgeEnabled =
           BotSettings.NudgeEnabled;

        Preferences.Editprefs.SkipAfterRepeatedNudge =
            BotSettings.SkipAfterRepeatedNudge;

        Preferences.Editprefs.AutomaticShutdownEnabled =
            BotSettings.AutomaticShutdownEnabled;

        Preferences.General.DiffInBotMode =
            BotSettings.DiffInBotMode;

        Preferences.General.IgnoreNoBots =
            BotSettings.IgnoreNoBots;
    }

    /// <summary>
    /// Evaluates alerts for the currently processed article,
    /// respecting the user's alert preferences.
    /// </summary>
    private void UpdateArticleAlerts()
    {
        ResetAlertNavigation();

        if (CurrentArticle is null)
        {
            CurrentAlertResult = null;
            _alertEvaluatedText = null;

            ArticleAlerts.ClearAlerts();

            _ = RefreshArticleAlertMarkersAsync();

            return;
        }

        string articleText = Editor.Document.CurrentText;

        List<int> enabledAlertIds =
            Preferences.General.AlertPreferences;

        // Preserve the legacy default only when alerts have not
        // been explicitly configured.
        bool allAlertsEnabled =
            !Preferences.General.AlertPreferencesConfigured &&
            enabledAlertIds.Count == 0;

        // The evaluator currently checks template patterns against article markup.
        // Keep the full text until a dedicated extraction method is verified.
        string templateSource = articleText;

        ArticleAlertResult result = ArticleAlertEvaluator.Evaluate(
            CurrentArticle,
            articleText,
            templateSource,
            Options.WordCount,
            Options.CategoryCount,
            allAlertsEnabled,
            enabledAlertIds,
            Options.EnableTypoCorrection);

        // Preserve the evaluation and the exact text used.
        CurrentAlertResult = result;
        _alertEvaluatedText = articleText;

        // Update the dedicated article alerts view model.
        ArticleAlerts.UpdateAlerts(result);

        // Refresh diagnostic highlighting in the editor.
        _ = RefreshArticleAlertMarkersAsync();
    }

    /// <summary>
    /// Refreshes editor diagnostic highlighting using the
    /// current article alert evaluation.
    /// </summary>
    public async Task RefreshArticleAlertMarkersAsync()
    {
        try
        {
            ArticleAlertResult? result = CurrentAlertResult;
            string? evaluatedText = _alertEvaluatedText;

            if (!Preferences.General.HighlightErrors ||
                CurrentArticle is null ||
                result is null ||
                evaluatedText is null ||
                !string.Equals(
                    evaluatedText,
                    Editor.Document.CurrentText,
                    StringComparison.Ordinal))
            {
                if (Editor.ClearArticleAlertMarkersRequested
                    is not null)
                {
                    await Editor.ClearArticleAlertMarkersRequested();
                }

                return;
            }

            if (Editor.SetArticleAlertMarkersRequested is not null)
            {
                IReadOnlyList<ArticleAlertMarker> markers =
                    result.GetAlertMarkers(evaluatedText.Length);

                await Editor.SetArticleAlertMarkersRequested(
                    evaluatedText,
                    markers);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Unable to refresh article alert markers: {ex}");
        }
    }

    /// <summary>
    /// Invalidates wikilink analysis when the article
    /// or its editing context changes.
    /// </summary>
    private void InvalidateWikilinkAnalysis()
    {
        _wikilinkAnalysisGeneration++;

        CurrentWikilinkAnalysis = null;
        _wikilinkAnalyzedArticle = null;
        _wikilinkAnalysisEditor = null;

        WikilinkManagement.UpdateWikilinkAnalysis(null);
    }

    /// <summary>
    /// Discards wikilink results associated with
    /// the previously loaded article.
    /// </summary>
    partial void OnCurrentArticleChanged(Article? value)
    {
        InvalidateWikilinkAnalysis();

        WikilinkManagement.Clear();

        _ = RefreshWikilinkDecorationsAsync();
    }

    /// <summary>
    /// Analyzes the current article's wikilinks and displays
    /// confirmed redlinks in the article editor.
    /// </summary>
    /// <remarks>
    /// Must be called from a coordinated article-processing
    /// operation to avoid competing with other API requests.
    /// Does not modify article text or edit summaries.
    /// </remarks>
    private async Task AnalyzeCurrentWikilinksAsync(
        CancellationToken cancellationToken)
    {
        InvalidateWikilinkAnalysis();

        long analysisGeneration =
            _wikilinkAnalysisGeneration;

        try
        {
            if (Editor.ClearWikilinkDecorationsRequested is not null)
            {
                await Editor.ClearWikilinkDecorationsRequested();
            }

            if (analysisGeneration != _wikilinkAnalysisGeneration)
            {
                return;
            }

            if (CurrentArticle is null ||
                Options.PreParseMode ||
                IsPreparseRunning ||
                BotSettings.AutoSaveEnabled ||
                !Options.IsProcessing ||
                !CanEditWiki)
            {
                return;
            }

            cancellationToken.ThrowIfCancellationRequested();

            Article article = CurrentArticle;
            AsyncApiEdit apiEditor = Session.Editor;
            string articleText = Editor.Document.CurrentText;

            ArticleWikilinkAnalysis analysis =
                await Session.AnalyzeWikilinksAsync(
                    articleText,
                    cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            // Discard results if the analysis was superseded
            // or the editing context changed while it was running.
            if (analysisGeneration != _wikilinkAnalysisGeneration ||
                !Options.IsProcessing ||
                !ReferenceEquals(CurrentArticle, article) ||
                !ReferenceEquals(Session.Editor, apiEditor) ||
                !analysis.MatchesArticleText(
                    Editor.Document.CurrentText))
            {
                return;
            }

            CurrentWikilinkAnalysis = analysis;
            _wikilinkAnalyzedArticle = article;
            _wikilinkAnalysisEditor = apiEditor;

            WikilinkManagement.UpdateWikilinkAnalysis(analysis);

            await RefreshWikilinkDecorationsAsync();
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            // Cancellation is expected when processing stops.
            throw;
        }
        catch (Exception ex)
        {
            // Optional highlighting must not prevent
            // normal article editing.
            System.Diagnostics.Debug.WriteLine(
                $"Unable to analyze article wikilinks: {ex}");
        }
    }

    /// <summary>
    /// Refreshes wikilink highlighting using the current
    /// wikilink analysis without making additional API requests.
    /// </summary>
    public async Task RefreshWikilinkDecorationsAsync()
    {
        try
        {
            ArticleWikilinkAnalysis? analysis =
                CurrentWikilinkAnalysis;

            if ((!Preferences.General.HighlightRedLinks &&
                 !Preferences.General.HighlightNormalWikilinks &&
                 !Preferences.General.HighlightRedirects) ||
                  CurrentArticle is null ||
                analysis is null ||
                !ReferenceEquals(
                    CurrentArticle,
                    _wikilinkAnalyzedArticle) ||
                !ReferenceEquals(
                    Session.Editor,
                    _wikilinkAnalysisEditor) ||
                !analysis.MatchesArticleText(
                    Editor.Document.CurrentText))
            {
                if (Editor.ClearWikilinkDecorationsRequested
                    is not null)
                {
                    await Editor.ClearWikilinkDecorationsRequested();
                }

                return;
            }

            if (Editor.SetWikilinkDecorationsRequested is not null)
            {
                await Editor.SetWikilinkDecorationsRequested(
                    analysis);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Unable to refresh wikilink decorations: {ex}");
        }
    }

    /// <summary>
    /// Gets the location of the first unbalanced bracket
    /// in the current article.
    /// </summary>
    /// <returns>
    /// The character offset and selection length,
    /// or null if no unbalanced bracket was detected.
    /// </returns>
    public (int Offset, int Length)? GetFirstUnbalancedBracket()
    {
        if (CurrentArticle is null ||
            CurrentAlertResult is null ||
            CurrentAlertResult.UnbalancedBrackets.Count == 0)
        {
            return null;
        }

        KeyValuePair<int, int> first =
            CurrentAlertResult.UnbalancedBrackets
                .OrderBy(entry => entry.Key)
                .First();

        return (first.Key, first.Value);
    }

    /// <summary>
    /// Gets the location of the first targetless link
    /// in the current article.
    /// </summary>
    public (int Offset, int Length)? GetFirstTargetlessLink()
    {
        if (CurrentArticle is null ||
            CurrentAlertResult is null ||
            CurrentAlertResult.TargetlessLinks.Count == 0)
        {
            return null;
        }

        KeyValuePair<int, int> first =
            CurrentAlertResult.TargetlessLinks
                .OrderBy(entry => entry.Key)
                .First();

        return (first.Key, first.Value);
    }

    /// <summary>
    /// Gets the first detected location associated
    /// with an article alert.
    /// </summary>
    public (int Offset, int Length)? GetAlertLocation(
        ArticleAlertId alertId)
    {
        IReadOnlyDictionary<int, int>? locations =
            ResolveAlertLocations(alertId);

        if (locations is null || locations.Count == 0)
        {
            return null;
        }

        KeyValuePair<int, int> first =
            locations.OrderBy(entry => entry.Key).First();

        return (first.Key, first.Value);
    }

    /// <summary>
    /// Returns the next location for an alert, cycling through
    /// detected occurrences in document order.
    /// </summary>
    public (int Offset, int Length)? GetNextAlertLocation(
        ArticleAlertId alertId)
    {
        IReadOnlyDictionary<int, int>? locations =
            ResolveAlertLocations(alertId);

        if (locations is null || locations.Count == 0)
        {
            return null;
        }

        KeyValuePair<int, int>[] orderedLocations =
            locations.OrderBy(entry => entry.Key).ToArray();

        if (_lastNavigatedAlert != alertId)
        {
            _lastNavigatedAlert = alertId;
            _lastAlertLocationIndex = -1;
        }

        _lastAlertLocationIndex =
            (_lastAlertLocationIndex + 1) %
            orderedLocations.Length;

        KeyValuePair<int, int> location =
            orderedLocations[_lastAlertLocationIndex];

        return (location.Key, location.Value);
    }

    /// <summary>
    /// Gets the detected locations associated with an article
    /// alert, provided the evaluation results are still current.
    /// </summary>
    private IReadOnlyDictionary<int, int>? ResolveAlertLocations(
        ArticleAlertId alertId)
    {
        if (CurrentArticle is null ||
            CurrentAlertResult is null)
        {
            return null;
        }

        // Prevent navigation using outdated character offsets.
        if (!string.Equals(
            _alertEvaluatedText,
            Editor.Document.CurrentText,
            StringComparison.Ordinal))
        {
            return null;
        }

        return CurrentAlertResult.GetAlertLocations(alertId);
    }
}
