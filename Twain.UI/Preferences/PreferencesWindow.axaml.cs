using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using System.Collections.Generic;
using System.Linq;
using Twain.Core;
using Twain.Core.Alerts;
using Twain.Core.Settings;
using Twain.Core.TwainSettings;
using Twain.UI.Controls;
using Twain.UI.Settings;
using Twain.UI.Themes;


namespace Twain.UI.Preferences;

/// <summary>
/// Displays and edits application preferences.
/// </summary>
public partial class PreferencesWindow : UserControl
{
    private readonly Dictionary<int, CheckBox> _alertCheckBoxes = new();

    /// <summary>
    /// Stores the headers displaying the selection counts
    /// for each alert severity group.
    /// </summary>
    private readonly Dictionary<ArticleAlertSeverity, TextBlock>
        _alertGroupHeaders = new();

    private bool _alertPreferencesConfigured;
    private TwainTheme _originalTheme;
    private bool _initializingTheme = true;
    private bool _themeAccepted;

    /// <summary>
    /// Raised when the user accepts or cancels preferences.
    /// </summary>
    public event EventHandler<bool>? Completed;

    /// <summary>
    /// Prevents recursive updates when changing the
    /// selected regex typo list source.
    /// </summary>
    private bool _updatingTypoListSource;

    /// <summary>
    /// Initializes a new preferences window.
    /// </summary>
    public PreferencesWindow()
    {
        InitializeComponent();
        PopulateAlertControls();
        InitializeThemeSelection();

    }

    /// <summary>
    /// Initializes the application-wide appearance controls.
    /// </summary>

    public void LoadAppearanceSettings(
        ApplicationAppearanceSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        ShowProcessingToolbarCheckBox.IsChecked =
            settings.ShowProcessingToolbar;

        ShowEditBar = settings.ShowEditBar;

        EditBarDisplayMode = settings.EditBarDisplayMode;

        PrefAskForTerminate =
           settings.AlwaysConfirmExit;
    }

    /// <summary>
    /// Maintains mutually exclusive regex typo list source
    /// selections while allowing neither source to be selected.
    /// </summary>
    private void TypoListSource_IsCheckedChanged(
        object? sender,
        RoutedEventArgs e)
    {
        if (_updatingTypoListSource ||
            UseWikipediaTypoListCheckBox is null ||
            UseCustomTypoListCheckBox is null ||
            CustomTypoListUrlTextBox is null)
        {
            return;
        }

        _updatingTypoListSource = true;

        try
        {
            if (sender == UseWikipediaTypoListCheckBox &&
                UseWikipediaTypoListCheckBox.IsChecked == true)
            {
                UseCustomTypoListCheckBox.IsChecked = false;
            }
            else if (sender == UseCustomTypoListCheckBox &&
                     UseCustomTypoListCheckBox.IsChecked == true)
            {
                UseWikipediaTypoListCheckBox.IsChecked = false;
            }

            CustomTypoListUrlTextBox.IsEnabled =
                UseCustomTypoListCheckBox.IsChecked == true;

            UpdateOkButtonState();
        }
        finally
        {
            _updatingTypoListSource = false;
        }
    }

    /// <summary>
    /// Selects the Processing preferences tab.
    /// </summary>
    public void SelectProcessingTab()
    {
        PreferencesTabs.SelectedItem = ProcessingTab;
    }

    /// <summary>
    /// Selects the General Fixes preferences tab.
    /// </summary>
    public void SelectGeneralFixesTab()
    {
        PreferencesTabs.SelectedItem = GeneralFixesTab;
    }

    /// <summary>
    /// Loads the processing toolbar display mode into Preferences.
    /// </summary>
    public void LoadProcessingDisplayMode(
        DisplayMode displayMode)
    {
        ProcessingDisplayMode = displayMode;
    }

    /// <summary>
    /// Gets whether the processing toolbar should be displayed.
    /// </summary>
    public bool ShowProcessingToolbar =>
        ShowProcessingToolbarCheckBox.IsChecked == true;

    /// <summary>
    /// Gets or sets how processing toolbar buttons display
    /// their icons and text.
    /// </summary>
    public DisplayMode ProcessingDisplayMode
    {
        get => DisplayModeComboBox.SelectedIndex switch
        {
            0 => DisplayMode.IconsOnly,
            2 => DisplayMode.TextOnly,
            _ => DisplayMode.IconsAndText
        };

        set => DisplayModeComboBox.SelectedIndex = value switch
        {
            DisplayMode.IconsOnly => 0,
            DisplayMode.TextOnly => 2,
            _ => 1
        };
    }


    /// <summary>
    /// Gets or sets whether the Edit Bar should be displayed.
    /// </summary>
    public bool ShowEditBar
    {
        get => ShowEditBarCheckBox.IsChecked == true;
        set => ShowEditBarCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets how Edit Bar buttons display
    /// their icons and text.
    /// </summary>
    public DisplayMode EditBarDisplayMode
    {
        get => EditBarDisplayModeComboBox.SelectedIndex switch
        {
            0 => DisplayMode.IconsOnly,
            2 => DisplayMode.TextOnly,
            _ => DisplayMode.IconsAndText
        };

        set => EditBarDisplayModeComboBox.SelectedIndex = value switch
        {
            DisplayMode.IconsOnly => 0,
            DisplayMode.TextOnly => 2,
            _ => 1
        };
    }


    /// <summary>
    /// Gets or sets the selected navigation display mode.
    /// </summary>
    public DisplayMode NavigationDisplayMode
    {
        get => NavigationDisplayModeComboBox.SelectedIndex switch
        {
            0 => DisplayMode.IconsOnly,
            2 => DisplayMode.TextOnly,
            _ => DisplayMode.IconsAndText
        };

        set => NavigationDisplayModeComboBox.SelectedIndex = value switch
        {
            DisplayMode.IconsOnly => 0,
            DisplayMode.TextOnly => 2,
            _ => 1
        };
    }

    /// <summary>
    /// Loads the current navigation display mode into Preferences.
    /// </summary>
    public void LoadNavigationDisplayMode(DisplayMode displayMode)
    {
        NavigationDisplayMode = displayMode;
    }

    /// <summary>
    /// Gets the theme currently selected in Preferences.
    /// </summary>
    public TwainTheme SelectedTheme =>
        ThemeComboBox.SelectedIndex switch
        {
            0 => TwainTheme.ModernLight,
            1 => TwainTheme.ModernDark,
            _ => ThemeManager.CurrentTheme
        };

    /// <summary>
    /// Initializes the theme selector with the currently active theme.
    /// </summary>
    private void InitializeThemeSelection()
    {
        _initializingTheme = true;

        _originalTheme = ThemeManager.CurrentTheme;

        ThemeComboBox.SelectedIndex =
            _originalTheme switch
            {
                TwainTheme.ModernLight => 0,
                TwainTheme.ModernDark => 1,
                _ => 0
            };

        _initializingTheme = false;
    }

    /// <summary>
    /// Previews the selected application theme immediately.
    /// </summary>
    private void ThemeComboBox_SelectionChanged(
        object? sender,
        SelectionChangedEventArgs e)
    {
        if (_initializingTheme)
        {
            return;
        }

        TwainTheme selectedTheme =
            ThemeComboBox.SelectedIndex switch
            {
                0 => TwainTheme.ModernLight,
                1 => TwainTheme.ModernDark,
                _ => ThemeManager.CurrentTheme
            };

        if (selectedTheme != ThemeManager.CurrentTheme)
        {
            ThemeManager.ApplyTheme(selectedTheme);
        }
    }


    /// <summary>
    /// Accepts the current preferences and closes the window.
    /// </summary>
    private void OkButton_Click(
        object? sender,
        RoutedEventArgs e)

    {
        ValidateAutoSaveSettings();

        if (ProjectComboBox.SelectedItem is ProjectEnum project &&
            UserSettingsHelper.UsesCustomProjectControls(project))
        {
            CustomProjectComboBox.Text =
                UserSettingsHelper.NormalizeCustomProject(
                    CustomProjectComboBox.Text,
                    project);
        }

        UpdateOkButtonState();

        if (!OkButton.IsEnabled)
        {
            return;
        }


        _themeAccepted = true;
        Completed?.Invoke(this, true);

    }

    /// <summary>
    /// Restores the theme that was active when preferences opened.
    /// </summary>
    public void CancelChanges()
    {
        if (!_themeAccepted &&
            ThemeManager.CurrentTheme != _originalTheme)
        {
            ThemeManager.ApplyTheme(_originalTheme);
        }
    }

    /// <summary>
    /// Cancels preference changes and closes the window.
    /// </summary>
    private void CancelButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        CancelChanges();
        Completed?.Invoke(this, false);
    }

    /// <summary>
    /// Initializes a new preferences window with the supplied site settings.
    /// </summary>
    /// <param name="language">
    /// The currently selected wiki language.
    /// </param>
    /// <param name="project">
    /// The currently selected wiki project.
    /// </param>
    /// <param name="customProject">
    /// The currently configured custom project.
    /// </param>
    /// <param name="protocol">
    /// The currently selected connection protocol.
    /// </param>
    public PreferencesWindow(
        string language,
        ProjectEnum project,
        string customProject,
        string protocol)
    {
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(customProject);
        ArgumentNullException.ThrowIfNull(protocol);

        InitializeComponent();
        PopulateAlertControls();
        InitializeThemeSelection();


        InitializeProjectSelection(project);
        InitializeLanguageSelection(language);
        InitializeCustomProject(customProject);
        InitializeProtocolSelection(protocol);

        UpdateOkButtonState();
    }

    /// <summary>
    /// Populates the preferences window from the supplied user settings.
    /// </summary>
    /// <param name="preferences">
    /// The user settings to display.
    /// </param>
    public void LoadPreferences(UserPrefs preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        PrefDomain = preferences.LoginDomain;

        GeneralPrefs general =
           preferences.General;

        FollowRedirectsCheckBox.IsChecked =
            general.FollowRedirects;

        BypassWikilinkRedirectsCheckBox.IsChecked =
           general.BypassWikilinkRedirects;

        EditorFontComboBox.Text = general.TextBoxFont;

        EditorFontSizeNumericUpDown.Value =
            general.TextBoxSize;

        EditorWordWrapCheckBox.IsChecked =
            general.WordWrap;

        EditorLineNumbersCheckBox.IsChecked =
            general.EditorLineNumbers;

        ReplaceReferenceTagsCheckBox.IsChecked =
           general.ReplaceReferenceTags;

        RestrictDefaultSortCheckBox.IsChecked =
            general.restrictDefaultsortAddition;

        RestrictOrphanTaggingCheckBox.IsChecked =
            general.restrictOrphanTagging;

        NoMosComplianceFixesCheckBox.IsChecked =
            general.noMOSComplianceFixes;

        // Restore regex typo list preferences.
        _updatingTypoListSource = true;

        try
        {
            UseWikipediaTypoListCheckBox.IsChecked =
                general.UseWikipediaTypoList;

            UseCustomTypoListCheckBox.IsChecked =
                general.UseCustomTypoList &&
                !general.UseWikipediaTypoList;

            CustomTypoListUrlTextBox.Text =
                general.CustomTypoListUrl;

            CustomTypoListUrlTextBox.IsEnabled =
                UseCustomTypoListCheckBox.IsChecked == true;
        }
        finally
        {
            _updatingTypoListSource = false;
        }

        UpdateOkButtonState();

        PrefMinimize = general.Minimize;
        LowThreadPriority = general.LowThreadPriority;
        PrefSaveArticleList = general.SaveArticleList;
        PrefClearPageListOnProjectChange =
            general.ClearPageListOnProjectChange;

        PrefOnLoad = general.OnLoadAction;
        PrefShowTimer = general.TimerEnabled;

        PrefAddUsingTwainOnArticleAction =
            general.AddUsingTwainToActionSummaries;

        PrefFlash = general.Flash;
        PrefBeep = general.Beep;
        PrefSuppressUsingTwain = general.SuppressUsingTwain;

        NoSectionEditSummariesCheckBox.IsChecked =
               general.noSectionEditSummary;

        PrefAutoSaveEditBoxEnabled =
            general.AutoSaveEdit.Enabled;

        PrefAutoSaveEditBoxFile =
            general.AutoSaveEdit.SaveFile;

        PrefAutoSaveEditBoxPeriod =
            Convert.ToInt32(
                general.AutoSaveEdit.SavePeriod);

        EnableLogging =
            general.LoggingEnabled;

        ToolsPrefs tools =
           preferences.Tool;

        PrefListComparerUseCurrentArticleList =
            tools.ListComparerUseCurrentArticleList;

        PrefListSplitterUseCurrentArticleList =
            tools.ListSplitterUseCurrentArticleList;

        PrefDBScannerUseCurrentArticleList =
            tools.DatabaseScannerUseCurrentArticleList;

        _alertPreferencesConfigured =
            general.AlertPreferencesConfigured;

        AlertPreferences =
            general.AlertPreferences;

        GeneralFixesControl.SetEnabledFixes(
            general.GeneralFixPreferences.GetEnabledFixes());

        AutoFocusEditorCheckBox.IsChecked =
            general.FocusAtEndOfEditBox;

        HighlightSyntaxCheckBox.IsChecked =
            general.syntaxHighlightEditBox;

        HighlightErrorsCheckBox.IsChecked =
            general.HighlightErrors;

        HighlightRedLinksCheckBox.IsChecked =
            general.HighlightRedLinks;

        HighlightNormalWikilinksCheckBox.IsChecked =
            general.HighlightNormalWikilinks;

        HighlightRedirectsCheckBox.IsChecked =
            general.HighlightRedirects;

        UnicodifyWholePageCheckBox.IsChecked =
            preferences.Editprefs.Unicodify;
    }

    /// <summary>
    /// Populates the project selector and selects the supplied project.
    /// Custom is always displayed as the final option.
    /// </summary>
    private void InitializeProjectSelection(
        ProjectEnum project)
    {
        ProjectComboBox.ItemsSource =
            Enum.GetValues<ProjectEnum>()
                .OrderBy(item => item == ProjectEnum.custom)
                .ToArray();

        ProjectComboBox.SelectedItem =
            project;

        UpdateProjectSelection();
    }

    /// <summary>
    /// Updates the site controls for the currently selected wiki project.
    /// </summary>
    private void UpdateProjectSelection()
    {
        if (ProjectComboBox.SelectedItem is not ProjectEnum project)
        {
            return;
        }

        UserSettingsHelper.ProjectSettingsState state =
            UserSettingsHelper.GetProjectSettingsState(
                project);

        string? selectedLanguage =
            LanguageComboBox.SelectedItem?.ToString();

        LanguageComboBox.ItemsSource =
            state.Languages;

        if (!string.IsNullOrEmpty(selectedLanguage) &&
            state.Languages.Contains(selectedLanguage))
        {
            LanguageComboBox.SelectedItem =
                selectedLanguage;
        }

        LanguageComboBox.IsEnabled =
            state.SupportsLanguageSelection;

        LanguageLabel.IsVisible =
            !state.UsesCustomProjectControls;

        LanguageComboBox.IsVisible =
            !state.UsesCustomProjectControls;

        CustomProjectLabel.IsVisible =
            state.UsesCustomProjectControls;

        CustomProjectComboBox.IsVisible =
            state.UsesCustomProjectControls;

        ProtocolLabel.IsVisible =
            state.UsesCustomProjectControls;

        ProtocolComboBox.IsVisible =
            state.UsesCustomProjectControls;

        PostfixLabel.IsVisible =
            state.UsesCustomProjectControls;

        PostfixLabel.Text =
            state.ProjectPostfix;

        ProtocolComboBox.IsEnabled =
            state.SupportsCustomConnectionSettings;

        UpdateDomainControls();

        UpdateOkButtonState();
    }

    /// <summary>
    /// Applies the values currently displayed by the preferences window
    /// to the supplied application preferences.
    /// </summary>
    /// <param name="preferences">
    /// The preferences object to update.
    /// </param>
    public void ApplyPreferences(
        UserPrefs preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        preferences.LanguageCode = Language;
        preferences.Project = Project;
        preferences.CustomProject = CustomProject;
        preferences.Protocol = Protocol;
        preferences.LoginDomain = PrefDomain;

        GeneralPrefs general =
            preferences.General;

        general.FollowRedirects =
            FollowRedirectsCheckBox.IsChecked == true;

        general.BypassWikilinkRedirects =
           BypassWikilinkRedirectsCheckBox.IsChecked == true;

        general.TextBoxFont =
            string.IsNullOrWhiteSpace(EditorFontComboBox.Text)
                ? "Courier New"
                : EditorFontComboBox.Text.Trim();

        general.TextBoxSize =
            Convert.ToInt32(
                EditorFontSizeNumericUpDown.Value ?? 10);

        general.WordWrap =
            EditorWordWrapCheckBox.IsChecked == true;

        general.EditorLineNumbers =
            EditorLineNumbersCheckBox.IsChecked == true;

        general.ReplaceReferenceTags =
           ReplaceReferenceTagsCheckBox.IsChecked == true;

        general.restrictDefaultsortAddition =
            RestrictDefaultSortCheckBox.IsChecked == true;

        general.restrictOrphanTagging =
            RestrictOrphanTaggingCheckBox.IsChecked == true;

        general.noMOSComplianceFixes =
            NoMosComplianceFixesCheckBox.IsChecked == true;

        // Save regex typo list preferences.
        general.UseWikipediaTypoList =
            UseWikipediaTypoListCheckBox.IsChecked == true;

        general.UseCustomTypoList =
            UseCustomTypoListCheckBox.IsChecked == true;

        general.CustomTypoListUrl =
            CustomTypoListUrlTextBox.Text?.Trim() ??
            string.Empty;

        general.Minimize = PrefMinimize;
        general.LowThreadPriority = LowThreadPriority;
        general.SaveArticleList = PrefSaveArticleList;
        general.ClearPageListOnProjectChange =
            PrefClearPageListOnProjectChange;

        general.OnLoadAction = PrefOnLoad;
        general.TimerEnabled = PrefShowTimer;

        general.AddUsingTwainToActionSummaries =
            PrefAddUsingTwainOnArticleAction;

        general.Flash = PrefFlash;
        general.Beep = PrefBeep;
        general.SuppressUsingTwain = PrefSuppressUsingTwain;

        general.noSectionEditSummary =
           NoSectionEditSummariesCheckBox.IsChecked == true;

        general.AutoSaveEdit.Enabled =
            PrefAutoSaveEditBoxEnabled;

        general.AutoSaveEdit.SaveFile =
            PrefAutoSaveEditBoxFile;

        general.AutoSaveEdit.SavePeriod =
            PrefAutoSaveEditBoxPeriod;

        general.LoggingEnabled =
            EnableLogging;

        general.AlertPreferences =
            AlertPreferences;

        general.AlertPreferencesConfigured = true;

        general.GeneralFixPreferences.SetEnabledFixes(
            GeneralFixesControl.GetEnabledFixes());

        general.FocusAtEndOfEditBox =
            AutoFocusEditorCheckBox.IsChecked == true;

        general.syntaxHighlightEditBox =
            HighlightSyntaxCheckBox.IsChecked == true;

        general.HighlightErrors =
            HighlightErrorsCheckBox.IsChecked == true;

        general.HighlightRedLinks =
            HighlightRedLinksCheckBox.IsChecked == true;

        general.HighlightNormalWikilinks =
            HighlightNormalWikilinksCheckBox.IsChecked == true;

        general.HighlightRedirects =
            HighlightRedirectsCheckBox.IsChecked == true;

        ToolsPrefs tools =
            preferences.Tool;

        tools.ListComparerUseCurrentArticleList =
            PrefListComparerUseCurrentArticleList;

        tools.ListSplitterUseCurrentArticleList =
            PrefListSplitterUseCurrentArticleList;

        tools.DatabaseScannerUseCurrentArticleList =
            PrefDBScannerUseCurrentArticleList;

        preferences.Editprefs.Unicodify =
            UnicodifyWholePageCheckBox.IsChecked == true;
    }

    /// <summary>
    /// Selects every available article alert.
    /// </summary>
    private void SelectAllAlerts_Click(
        object? sender,
        RoutedEventArgs e)
    {
        SetAllAlertSelections(true);
    }

    /// <summary>
    /// Deselects every available article alert.
    /// </summary>
    private void DeselectAllAlerts_Click(
        object? sender,
        RoutedEventArgs e)
    {
        SetAllAlertSelections(false);
    }

    /// <summary>
    /// Updates the selection state of every article alert.
    /// </summary>
    private void SetAllAlertSelections(bool selected)
    {
        foreach (CheckBox checkBox in _alertCheckBoxes.Values)
        {
            checkBox.IsChecked = selected;
        }

        UpdateAlertSelectionCount();
    }

    /// <summary>
    /// Updates the global and severity-specific alert selection counts.
    /// </summary>
    private void UpdateAlertSelectionCount()
    {
        int selectedCount = _alertCheckBoxes.Values.Count(
            checkBox => checkBox.IsChecked == true);

        AlertSelectionCountText.Text =
            $"{selectedCount} of {_alertCheckBoxes.Count} selected";

        foreach (var entry in _alertGroupHeaders)
        {
            ArticleAlertSeverity severity = entry.Key;

            var definitions = ArticleAlertHelper.AlertDefinitions.Values
                .Where(definition => definition.Severity == severity)
                .ToArray();

            int groupSelectedCount = definitions.Count(
                definition =>
                    _alertCheckBoxes.TryGetValue(
                        (int)definition.Id,
                        out CheckBox? checkBox) &&
                    checkBox.IsChecked == true);

            entry.Value.Text =
                $"{GetAlertSeverityDisplayName(severity)} " +
                $"({groupSelectedCount}/{definitions.Length} selected)";
        }
    }

    /// <summary>
    /// Gets the user-facing name of an alert severity group.
    /// </summary>
    private static string GetAlertSeverityDisplayName(
        ArticleAlertSeverity severity)
    {
        return severity switch
        {
            ArticleAlertSeverity.Error => "Errors",
            ArticleAlertSeverity.Warning => "Warnings",
            ArticleAlertSeverity.Information => "Information",
            ArticleAlertSeverity.Hint => "Hints",
            _ => severity.ToString()
        };
    }

    /// <summary>
    /// Validates the custom regex typo list URL when
    /// the custom source is selected.
    /// </summary>
    private bool ValidateTypoListSource()
    {
        if (UseCustomTypoListCheckBox is null ||
            CustomTypoListUrlTextBox is null ||
            CustomTypoListUrlValidationText is null)
        {
            return true;
        }

        bool useCustom =
            UseCustomTypoListCheckBox.IsChecked == true;

        bool valid =
            !useCustom ||
            (Uri.TryCreate(
                CustomTypoListUrlTextBox.Text?.Trim(),
                UriKind.Absolute,
                out Uri? uri) &&
             (uri.Scheme == Uri.UriSchemeHttp ||
              uri.Scheme == Uri.UriSchemeHttps) &&
             !string.IsNullOrWhiteSpace(uri.Host));

        CustomTypoListUrlValidationText.IsVisible = !valid;

        return valid;
    }

    /// <summary>
    /// Updates preference validation when the custom
    /// typo list URL changes.
    /// </summary>
    private void CustomTypoListUrlTextBox_TextChanged(
        object? sender,
        TextChangedEventArgs e)
    {
        if (_updatingTypoListSource)
        {
            return;
        }

        UpdateOkButtonState();
    }

    /// <summary>
    /// Updates project-specific controls when the selected wiki project changes.
    /// </summary>
    private void ProjectComboBox_SelectionChanged(
        object? sender,
        SelectionChangedEventArgs e)
    {
        UpdateProjectSelection();
    }

    /// <summary>
    /// Populates the language selector for the selected project and selects the
    /// supplied language.
    /// </summary>
    private void InitializeLanguageSelection(
        string language)
    {
        string normalizedLanguage =
            UserSettingsHelper.NormalizeLanguageCode(
                language);

        UserSettingsHelper.ProjectSettingsState state =
            UserSettingsHelper.GetProjectSettingsState(
                project: Project);

        LanguageComboBox.ItemsSource =
            state.Languages;

        LanguageComboBox.SelectedItem =
            normalizedLanguage;
    }

    /// <summary>
    /// Initializes the custom-project selector.
    /// </summary>
    private void InitializeCustomProject(
        string customProject)
    {
        CustomProjectComboBox.Text =
            customProject;
    }

    /// <summary>
    /// Initializes the protocol selector.
    /// </summary>
    private void InitializeProtocolSelection(
        string protocol)
    {
        ProtocolComboBox.SelectedIndex =
            UserSettingsHelper.GetProtocolSelectionIndex(
                protocol);
    }

    /// <summary>
    /// Gets the currently selected wiki project.
    /// </summary>
    public ProjectEnum Project
    {
        get
        {
            if (ProjectComboBox.SelectedItem is ProjectEnum project)
            {
                return project;
            }

            throw new InvalidOperationException(
                "No wiki project is currently selected.");
        }
    }

    /// <summary>
    /// Updates the domain controls for the current project and checkbox state.
    /// </summary>
    private void UpdateDomainControls()
    {
        if (ProjectComboBox.SelectedItem is not ProjectEnum project)
        {
            DomainCheckBox.IsEnabled = false;
            DomainTextBox.IsEnabled = false;
            return;
        }

        UserSettingsHelper.ProjectSettingsState state =
            UserSettingsHelper.GetProjectSettingsState(
                project);

        DomainCheckBox.IsEnabled =
            state.SupportsCustomConnectionSettings;

        DomainTextBox.IsEnabled =
            state.SupportsCustomConnectionSettings &&
            DomainCheckBox.IsChecked == true;
    }

    /// <summary>
    /// Updates the custom domain field when its checkbox state changes.
    /// </summary>
    private void DomainCheckBox_IsCheckedChanged(
        object? sender,
        RoutedEventArgs e)
    {
        UpdateDomainControls();
    }

    /// <summary>
    /// Updates whether the current preference settings can be accepted.
    /// </summary>
    private void UpdateOkButtonState()
    {
        if (ProjectComboBox is null ||
            CustomProjectComboBox is null ||
            OkButton is null)
        {
            return;
        }

        bool validTypoListSource = ValidateTypoListSource();

        if (ProjectComboBox.SelectedItem is not ProjectEnum project)
        {
            OkButton.IsEnabled = false;
            return;
        }

        UserSettingsHelper.ProjectSettingsState state =
            UserSettingsHelper.GetProjectSettingsState(
                project);

        OkButton.IsEnabled =
            validTypoListSource &&
            (!state.RequiresCustomProject ||
             !string.IsNullOrWhiteSpace(
                 CustomProjectComboBox.Text));
    }

    /// <summary>
    /// Updates preference validation after custom-project editing completes.
    /// </summary>
    private void CustomProjectComboBox_LostFocus(
        object? sender,
        RoutedEventArgs e)
    {
        UpdateOkButtonState();
    }

    /// <summary>
    /// Gets the currently selected wiki language.
    /// </summary>
    public string Language =>
        LanguageComboBox.SelectedItem?.ToString() ??
        string.Empty;

    /// <summary>
    /// Gets the currently configured custom project.
    /// </summary>
    public string CustomProject =>
        UserSettingsHelper.NormalizeCustomProject(
            CustomProjectComboBox.Text,
            Project);

    /// <summary>
    /// Gets the currently selected connection protocol.
    /// </summary>
    /// <summary>
    /// Gets the currently selected connection protocol.
    /// </summary>
    public string Protocol =>
        ProtocolComboBox.SelectedIndex == 1
            ? "http://"
            : "https://";

    /// <summary>
    /// Gets or sets whether Twain identification should be suppressed.
    /// </summary>
    public bool PrefSuppressUsingTwain
    {
        get => SuppressTwainCheckBox.IsChecked == true;
        set => SuppressTwainCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets the custom domain.
    /// </summary>
    public string PrefDomain
    {
        get => DomainTextBox.Text ?? string.Empty;

        set
        {
            DomainTextBox.Text =
                value ?? string.Empty;

            DomainCheckBox.IsChecked =
                !string.IsNullOrEmpty(value);

            UpdateDomainControls();
        }
    }

    /// <summary>
    /// Gets or sets whether application logging is enabled.
    /// </summary>
    public bool EnableLogging
    {
        get => LoggingCheckBox.IsChecked == true;
        set => LoggingCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets whether the application should minimize when appropriate.
    /// </summary>
    public bool PrefMinimize
    {
        get => MinimizeCheckBox.IsChecked == true;
        set => MinimizeCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets whether the application should use low thread priority.
    /// </summary>
    public bool LowThreadPriority
    {
        get => LowThreadPriorityCheckBox.IsChecked == true;
        set => LowThreadPriorityCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets whether the article list should be saved.
    /// </summary>
    public bool PrefSaveArticleList
    {
        get => SaveArticleListCheckBox.IsChecked == true;
        set => SaveArticleListCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets whether confirmation is required before exiting.
    /// </summary>
    public bool PrefAskForTerminate
    {
        get => ConfirmExitCheckBox.IsChecked == true;
        set => ConfirmExitCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets whether the page list should be cleared when the project changes.
    /// </summary>
    public bool PrefClearPageListOnProjectChange
    {
        get => ClearPageListOnProjectChangeCheckBox.IsChecked == true;
        set => ClearPageListOnProjectChangeCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets the startup behavior selection.
    /// </summary>
    public int PrefOnLoad
    {
        get =>
            UserSettingsHelper.NormalizeOnLoadSelection(
                OnLoadComboBox.SelectedIndex);

        set =>
            OnLoadComboBox.SelectedIndex =
                UserSettingsHelper.NormalizeOnLoadSelection(value);
    }

    /// <summary>
    /// Gets or sets whether the timer should be displayed.
    /// </summary>
    public bool PrefShowTimer
    {
        get => ShowTimerCheckBox.IsChecked == true;
        set => ShowTimerCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Updates controls associated with automatic edit-box saving.
    /// </summary>
    private void UpdateAutoSaveControls()
    {
        bool enabled =
            AutoSaveEditCheckBox.IsChecked == true;

        AutoSaveFileTextBox.IsEnabled =
            enabled;

        SetAutoSaveFileButton.IsEnabled =
            enabled;

        AutoSavePeriodLabel.IsEnabled =
            enabled;

        AutoSavePeriodNumericUpDown.IsEnabled =
            enabled;
    }

    /// <summary>
    /// Updates autosave controls when automatic saving is enabled or disabled.
    /// </summary>
    private void AutoSaveEditCheckBox_IsCheckedChanged(
        object? sender,
        RoutedEventArgs e)
    {
        UpdateAutoSaveControls();
    }

    /// <summary>
    /// Gets or sets whether Twain identification should be added on article actions.
    /// </summary>
    public bool PrefAddUsingTwainOnArticleAction
    {
        get => AddUsingTwainCheckBox.IsChecked == true;
        set => AddUsingTwainCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets whether the window should flash when attention is required.
    /// </summary>
    public bool PrefFlash
    {
        get => FlashCheckBox.IsChecked == true;
        set => FlashCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets whether a beep should sound when attention is required.
    /// </summary>
    public bool PrefBeep
    {
        get => BeepCheckBox.IsChecked == true;
        set => BeepCheckBox.IsChecked = value;
    }

    /// <summary>
    /// Gets or sets whether automatic edit-box saving is enabled.
    /// </summary>
    public bool PrefAutoSaveEditBoxEnabled
    {
        get => AutoSaveEditCheckBox.IsChecked == true;

        set
        {
            AutoSaveEditCheckBox.IsChecked = value;
            UpdateAutoSaveControls();
        }
    }

    /// <summary>
    /// Gets or sets the autosave interval in seconds.
    /// </summary>
    public int PrefAutoSaveEditBoxPeriod
    {
        get =>
            Convert.ToInt32(
                AutoSavePeriodNumericUpDown.Value ?? 1);

        set =>
            AutoSavePeriodNumericUpDown.Value =
                value;
    }

    /// <summary>
    /// Gets or sets the autosave file path.
    /// </summary>
    public string PrefAutoSaveEditBoxFile
    {
        get => AutoSaveFileTextBox.Text ?? string.Empty;
        set => AutoSaveFileTextBox.Text = value ?? string.Empty;
    }

    /// <summary>
    /// Validates the automatic edit-box saving configuration.
    /// </summary>
    private void ValidateAutoSaveSettings()
    {
        PrefAutoSaveEditBoxEnabled =
            UserSettingsHelper.NormalizeAutoSaveEnabled(
                PrefAutoSaveEditBoxEnabled,
                PrefAutoSaveEditBoxFile);
    }

    /// <summary>
    /// Prompts for the file used to automatically save the edit-box contents.
    /// </summary>
    private async void SetAutoSaveFileButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        TopLevel? topLevel = TopLevel.GetTopLevel(this);

        if (topLevel is null)
        {
            return;
        }

        IStorageFile? file =
            await topLevel.StorageProvider.SaveFilePickerAsync(
                new FilePickerSaveOptions
                {
                    Title = "Select autosave file",
                    SuggestedFileName = "autosave.txt",
                    DefaultExtension = "txt",
                    FileTypeChoices =
                    [
                        new FilePickerFileType("Text files")
                    {
                        Patterns = ["*.txt"]
                    },
                    FilePickerFileTypes.All
                    ]
                });

        if (file is null)
        {
            return;
        }

        PrefAutoSaveEditBoxFile =
            file.Path.LocalPath;
    }

    /// <summary>
    /// Begins editing the supplied user preferences.
    /// </summary>
    public void BeginEditing(UserPrefs preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        _themeAccepted = false;

        InitializeThemeSelection();

        RefreshLoadedPreferences(preferences);
    }

    /// <summary>
    /// Refreshes the settings file preferences without resetting
    /// application-wide appearance settings or theme preview state.
    /// </summary>
    /// <param name="preferences">
    /// The currently active user preferences.
    /// </param>
    public void RefreshLoadedPreferences(UserPrefs preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        InitializeProjectSelection(preferences.Project);
        InitializeLanguageSelection(preferences.LanguageCode);
        InitializeCustomProject(preferences.CustomProject);
        InitializeProtocolSelection(preferences.Protocol);

        LoadPreferences(preferences);

        UpdateOkButtonState();
    }

    /// <summary>
    /// Gets or sets how List Comparer uses the current article list.
    /// </summary>
    public int PrefListComparerUseCurrentArticleList
    {
        get => ListComparerArticleListComboBox.SelectedIndex;
        set => ListComparerArticleListComboBox.SelectedIndex = value;
    }

    /// <summary>
    /// Gets or sets how List Splitter uses the current article list.
    /// </summary>
    public int PrefListSplitterUseCurrentArticleList
    {
        get => ListSplitterArticleListComboBox.SelectedIndex;
        set => ListSplitterArticleListComboBox.SelectedIndex = value;
    }

    /// <summary>
    /// Gets or sets how Database Scanner uses the current article list.
    /// </summary>
    public int PrefDBScannerUseCurrentArticleList
    {
        get => DatabaseScannerArticleListComboBox.SelectedIndex;
        set => DatabaseScannerArticleListComboBox.SelectedIndex = value;
    }

    /// <summary>
    /// Populates the alert preference controls from the centralized
    /// article alert definitions, grouped by severity.
    /// </summary>
    private void PopulateAlertControls()
    {
        AlertCheckBoxPanel.Children.Clear();
        _alertCheckBoxes.Clear();
        _alertGroupHeaders.Clear();

        var groups = ArticleAlertHelper.AlertDefinitions.Values
            .GroupBy(definition => definition.Severity)
            .OrderBy(group => group.Key);

        foreach (var group in groups)
        {
            Expander expander = CreateAlertSeverityGroup(
                group.Key,
                group.OrderBy(definition => definition.Description));

            AlertCheckBoxPanel.Children.Add(expander);
        }

        UpdateAlertSelectionCount();
    }

    /// <summary>
    /// Creates a collapsible group of article alert preferences
    /// for the specified severity.
    /// </summary>
    private Expander CreateAlertSeverityGroup(
        ArticleAlertSeverity severity,
        IEnumerable<ArticleAlertDefinition> definitions)
    {
        TextBlock header = new()
        {
            FontWeight = FontWeight.SemiBold
        };

        _alertGroupHeaders.Add(severity, header);

        StackPanel content = new()
        {
            Spacing = 6,
            Margin = new Thickness(8)
        };

        StackPanel selectionButtons = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8
        };

        Button selectAllButton = new()
        {
            Content = "Select all"
        };

        selectAllButton.Classes.Add("twain-command-button");

        selectAllButton.Click += (_, _) =>
            SetAlertGroupSelections(severity, true);

        Button deselectAllButton = new()
        {
            Content = "Deselect all"
        };

        deselectAllButton.Classes.Add("twain-command-button");

        deselectAllButton.Click += (_, _) =>
            SetAlertGroupSelections(severity, false);

        selectionButtons.Children.Add(selectAllButton);
        selectionButtons.Children.Add(deselectAllButton);

        content.Children.Add(selectionButtons);

        foreach (ArticleAlertDefinition definition in definitions)
        {
            CheckBox checkBox = new()
            {
                Content = new TextBlock
                {
                    Text = definition.Description,
                    TextWrapping = TextWrapping.Wrap
                },
                IsChecked = true
            };

            _alertCheckBoxes.Add(
                (int)definition.Id,
                checkBox);

            checkBox.IsCheckedChanged += (_, _) =>
                UpdateAlertSelectionCount();

            content.Children.Add(checkBox);
        }

        return new Expander
        {
            Header = header,
            Content = content,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            IsExpanded = severity is
                ArticleAlertSeverity.Error or
                ArticleAlertSeverity.Warning
        };
    }

    /// <summary>
    /// Updates the selection state of every article alert
    /// belonging to the specified severity group.
    /// </summary>
    private void SetAlertGroupSelections(
        ArticleAlertSeverity severity,
        bool selected)
    {
        foreach (ArticleAlertDefinition definition in
                 ArticleAlertHelper.AlertDefinitions.Values)
        {
            if (definition.Severity == severity &&
                _alertCheckBoxes.TryGetValue(
                    (int)definition.Id,
                    out CheckBox? checkBox))
            {
                checkBox.IsChecked = selected;
            }
        }

        UpdateAlertSelectionCount();
    }

    /// <summary>
    /// Selects the Alerts preferences tab.
    /// </summary>
    public void SelectAlertsTab()
    {
        PreferencesTabs.SelectedItem = AlertsTab;
    }

    /// <summary>
    /// Gets or sets the enabled alert identifiers.
    /// </summary>
    /// <remarks>
    /// An empty unconfigured selection represents the legacy default
    /// where all alerts are enabled. An explicitly configured empty
    /// selection disables all alerts.
    /// </remarks>
    public List<int> AlertPreferences
    {
        get
        {
            List<int> availableAlertIds =
                _alertCheckBoxes.Keys.ToList();

            List<int> selectedAlertIds =
                _alertCheckBoxes
                    .Where(alert =>
                        alert.Value.IsChecked == true)
                    .Select(alert => alert.Key)
                    .ToList();

            return ArticleAlertHelper.ResolveEnabledAlertIds(
                availableAlertIds,
                selectedAlertIds,
                preferencesConfigured: true);
        }

        set
        {
            ArgumentNullException.ThrowIfNull(value);

            foreach (KeyValuePair<int, CheckBox> alert in
                     _alertCheckBoxes)
            {
                alert.Value.IsChecked =
                    ArticleAlertHelper.IsAlertEnabled(
                        value,
                        alert.Key,
                        _alertPreferencesConfigured);
            }

            UpdateAlertSelectionCount();
        }
    }
}