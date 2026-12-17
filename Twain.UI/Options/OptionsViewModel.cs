using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.Parse;
using Twain.Core.Plugin;
using Twain.Core.Processing;
using Twain.Core.ReplaceSpecial;
using Twain.Core.Settings;
using Twain.Core.TwainSettings;
using Twain.UI.Controls;
using Twain.UI.FindReplace;

namespace Twain.UI.Options;

/// <summary>
/// Provides presentation state for the editing-options pane.
/// </summary>
/// <remarks>
/// This initial implementation establishes the options-pane presentation
/// contract. Persistent settings and article-processing behavior will later
/// be provided by services in Twain.Core.
/// </remarks>
public sealed partial class OptionsViewModel : ViewModelBase, ISkipOptions
{
    /// <summary>
    /// Gets or sets whether automatic tagging is enabled.
    /// </summary>
    [ObservableProperty]
    private bool _autoTag = true;

    /// <summary>
    /// Gets or sets whether general fixes are applied.
    /// </summary>
    [ObservableProperty]
    private bool _applyGeneralFixes = true;

    /// <summary>
    /// Gets or sets whether the entire page is normalized to Unicode.
    /// </summary>
    [ObservableProperty]
    private bool _unicodifyWholePage = true;

    /// <summary>
    /// Determines how action buttons are displayed in the processing toolbar.
    /// </summary>
    [NotifyPropertyChangedFor(nameof(ShowToolbarIcons))]
    [NotifyPropertyChangedFor(nameof(ShowToolbarText))]
    [ObservableProperty]
    private DisplayMode _DisplayMode =
        DisplayMode.IconsAndText;

    /// <summary>
    /// Gets whether processing toolbar icons should be displayed.
    /// </summary>
    public bool ShowToolbarIcons =>
        DisplayMode != DisplayMode.TextOnly;

    /// <summary>
    /// Gets or sets whether the current article is on the user's watchlist.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WatchButtonText))]
    private bool _isCurrentArticleWatched;

    /// <summary>
    /// Gets the appropriate label for the watchlist button.
    /// </summary>
    public string WatchButtonText =>
        IsCurrentArticleWatched ? "Unwatch" : "Watch";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanToggleArticleWatch))]
    private bool _isWatchOperationRunning;

    public bool CanToggleArticleWatch =>
        AreArticleProcessingControlsEnabled &&
        !IsWatchOperationRunning;

    /// <summary>
    /// Requests a watchlist change for the current article.
    /// </summary>
    public Func<Task>? ToggleArticleWatchRequested { get; set; }

    [RelayCommand]
    private async Task ToggleArticleWatchAsync()
    {
        if (ToggleArticleWatchRequested is not null)
            await ToggleArticleWatchRequested();
    }

    [RelayCommand]
    private void DeleteCurrentPage()
    {
        if (!CanDeleteCurrentPage)
            return;

        DeleteCurrentPageRequested?.Invoke();
    }

    [RelayCommand]
    private void MoveCurrentPage()
    {
        if (!CanMoveCurrentPage)
            return;

        MoveCurrentPageRequested?.Invoke();
    }


    [RelayCommand]
    private void ProtectCurrentPage()
    {
        if (!CanProtectCurrentPage)
            return;

        ProtectCurrentPageRequested?.Invoke();
    }

    /// <summary>
    /// Gets whether processing toolbar labels should be displayed.
    /// </summary>
    public bool ShowToolbarText =>
        DisplayMode != DisplayMode.IconsOnly;

    /// <summary>
    /// Gets or sets whether typo correction is enabled.
    /// </summary>
    [ObservableProperty]
    private bool _enableTypoCorrection;

    /// <summary>
    /// Raised when the user or settings loader changes
    /// the regex typo-fixing option.
    /// </summary>
    public Action<bool>? RegexTypoFixEnabledChanged { get; set; }

    partial void OnEnableTypoCorrectionChanged(bool value)
    {
        RegexTypoFixEnabledChanged?.Invoke(value);
    }

    /// <summary>
    /// Gets or sets whether unchanged articles should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipUnchangedArticles = true;

    /// <summary>
    /// Gets or sets whether find and replace processing is enabled.
    /// </summary>
    [ObservableProperty]
    private bool _findAndReplaceEnabled;

    /// <summary>
    /// Gets or sets whether article processing uses pre-parse mode.
    /// </summary>
    [ObservableProperty]
    private bool _preParseMode;

    /// <summary>
    /// Gets or sets whether an article should be skipped when no replacement is made.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfNoReplacement;

    /// <summary>
    /// Gets or sets whether an article should be skipped when only minor replacements are made.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfOnlyMinorReplacement;

    /// <summary>
    /// Gets or sets whether articles should be skipped when regex typo fixing
    /// makes no changes.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfNoRegexTypo;

    /// <summary>
    /// Gets or sets whether text should be appended or prepended to the article.
    /// </summary>
    [ObservableProperty]
    private bool _appendPrependEnabled;

    /// <summary>
    /// Gets or sets whether configured text should be appended to the article.
    /// </summary>
    [ObservableProperty]
    private bool _appendText = true;

    /// <summary>
    /// Gets or sets the text to append or prepend.
    /// </summary>
    [ObservableProperty]
    private string _appendPrependText = string.Empty;

    [ObservableProperty]
    private bool _followRedirects;

    /// <summary>
    /// Gets or sets whether metadata should be sorted after appending or prepending.
    /// </summary>
    [ObservableProperty]
    private bool _sortMetadataAfterAppend;

    /// <summary>
    /// Gets or sets the selected file operation.
    /// </summary>
    [ObservableProperty]
    private int _fileOperation;

    /// <summary>
    /// Gets or sets the file targeted by the configured file operation.
    /// </summary>
    [ObservableProperty]
    private string _fileReplace = string.Empty;

    /// <summary>
    /// Gets or sets the replacement file.
    /// </summary>
    [ObservableProperty]
    private string _fileWith = string.Empty;

    /// <summary>
    /// Gets or sets whether the article should be skipped when no file is changed.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfNoFileChange;

    /// <summary>
    /// Gets or sets the selected category operation.
    /// </summary>
    [ObservableProperty]
    private int _categoryOperation;

    /// <summary>
    /// Gets or sets the primary category used by the configured operation.
    /// </summary>
    [ObservableProperty]
    private string _category = string.Empty;

    /// <summary>
    /// Gets or sets the replacement or secondary category.
    /// </summary>
    [ObservableProperty]
    private string _categoryReplacement = string.Empty;

    /// <summary>
    /// Gets or sets whether the article should be skipped when no category is changed.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfNoCategoryChange;

    /// <summary>
    /// Gets or sets whether the category sort key should be removed.
    /// </summary>
    [ObservableProperty]
    private bool _removeCategorySortKey;

    /// <summary>
    /// Gets or sets the number of newline characters used when appending
    /// or prepending text.
    /// </summary>
    [ObservableProperty]
    private int _appendNewlineCount = 2;

    /// <summary>
    /// Gets or sets whether disambiguation processing is enabled.
    /// </summary>
    [ObservableProperty]
    private bool _disambiguationEnabled;

    /// <summary>
    /// Gets or sets the link to disambiguate.
    /// </summary>
    [ObservableProperty]
    private string _disambiguationLink = string.Empty;

    /// <summary>
    /// Gets or sets the newline-separated disambiguation variants.
    /// </summary>
    [ObservableProperty]
    private string _disambiguationVariants = string.Empty;

    /// <summary>
    /// Gets or sets the number of characters shown around a disambiguation
    /// match for context.
    /// </summary>
    [ObservableProperty]
    private int _disambiguationContextCharacters = 20;

    /// <summary>
    /// Gets or sets whether pages with no disambiguation changes should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfNoDisambiguation;

    /// <summary>
    /// Gets or sets the page-existence condition used to skip articles.
    /// 0 = Exists, 1 = Doesn't exist, 2 = Don't care.
    /// </summary>
    [ObservableProperty]
    private int _pageExistenceSkip = 1;

    /// <summary>
    /// Gets or sets whether pages containing an in-use template should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfInUse;

    /// <summary>
    /// Gets or sets whether edits blocked by the spam filter should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfSpamFilterBlocked;

    /// <summary>
    /// Gets or sets whether pages with no automatic changes should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipNoChanges;

    /// <summary>
    /// Gets or sets whether pages with only whitespace changes should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipWhitespaceChanges;

    /// <summary>
    /// Gets or sets whether pages with only casing changes should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipCasingChanges;

    /// <summary>
    /// Gets or sets whether pages with only general-fix changes should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipGeneralFixChanges;

    /// <summary>
    /// Gets or sets whether pages with only minor general-fix changes should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipMinorGeneralFixChanges;

    /// <summary>
    /// Gets or sets whether redirect pages should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipRedirects;

    /// <summary>
    /// Gets or sets whether pages with no alerts should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfNoAlerts;

    /// <summary>
    /// Gets or sets whether pages containing no links should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipPagesWithNoLinks;

    /// <summary>
    /// Gets or sets whether pages containing only cosmetic changes should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipCosmeticChanges;

    /// <summary>
    /// Gets or sets whether pages containing the specified text should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfContainsEnabled;

    /// <summary>
    /// Gets or sets the text used by the contains skip condition.
    /// </summary>
    [ObservableProperty]
    private string _skipIfContainsText = string.Empty;

    /// <summary>
    /// Gets or sets whether the contains skip condition is a regular expression.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfContainsRegex;

    /// <summary>
    /// Gets or sets whether the contains skip condition is case-sensitive.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfContainsCaseSensitive;

    /// <summary>
    /// Gets or sets whether pages not containing the specified text should be skipped.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfNotContainsEnabled;

    /// <summary>
    /// Gets or sets the text used by the not-contains skip condition.
    /// </summary>
    [ObservableProperty]
    private string _skipIfNotContainsText = string.Empty;

    /// <summary>
    /// Gets or sets whether the not-contains skip condition is a regular expression.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfNotContainsRegex;

    /// <summary>
    /// Gets or sets whether the not-contains skip condition is case-sensitive.
    /// </summary>
    [ObservableProperty]
    private bool _skipIfNotContainsCaseSensitive;

    /// <summary>
    /// Gets or sets the default edit summary.
    /// </summary>
    [ObservableProperty]
    private string _editSummary = "clean up";

    /// <summary>
    /// Gets or sets whether the default edit summary is locked.
    /// </summary>
    [ObservableProperty]
    private bool _editSummaryLocked;

    /// <summary>
    /// Gets or sets whether edits should be marked as minor.
    /// </summary>
    [ObservableProperty]
    private bool _minorEdit;

    /// <summary>
    /// Gets or sets the text to find in the current article.
    /// </summary>
    [ObservableProperty]
    private string _findText = string.Empty;

    /// <summary>
    /// Gets or sets whether the find text is interpreted as a regular expression.
    /// </summary>
    [ObservableProperty]
    private bool _findRegex;

    /// <summary>
    /// Gets or sets whether find operations are case-sensitive.
    /// </summary>
    [ObservableProperty]
    private bool _findCaseSensitive;

    /// <summary>
    /// Gets or sets the number of words in the current article.
    /// </summary>
    [ObservableProperty]
    private int _wordCount;

    /// <summary>
    /// Gets or sets the number of links in the current article.
    /// </summary>
    [ObservableProperty]
    private int _linkCount;

    /// <summary>
    /// Gets or sets the number of images in the current article.
    /// </summary>
    [ObservableProperty]
    private int _imageCount;

    /// <summary>
    /// Gets or sets the number of categories in the current article.
    /// </summary>
    [ObservableProperty]
    private int _categoryCount;

    /// <summary>
    /// Gets or sets the number of interwiki links in the current article.
    /// </summary>
    [ObservableProperty]
    private int _interwikiLinkCount;

    /// <summary>
    /// Gets or sets the ISO-format date count for the current article.
    /// </summary>
    [ObservableProperty]
    private int _isoDateCount;

    /// <summary>
    /// Gets or sets the international-format date count for the current article.
    /// </summary>
    [ObservableProperty]
    private int _internationalDateCount;

    /// <summary>
    /// Gets or sets the American-format date count for the current article.
    /// </summary>
    [ObservableProperty]
    private int _americanDateCount;

    /// <summary>
    /// Gets the alerts reported for the current article.
    /// </summary>
    public ObservableCollection<string> Alerts { get; } = [];

    /// <summary>
    /// Gets the duplicate wikilinks detected in the current article.
    /// </summary>
    public ObservableCollection<string> DuplicateWikilinks { get; } = [];

    public List<IRule> AdvancedFindReplaceRules { get; set; } = [];

    /// <summary>
    /// Gets a value indicating whether duplicate wikilinks are available.
    /// </summary>
    public bool HasDuplicateWikilinks =>
        DuplicateWikilinks.Count > 0;

    /// <summary>
    /// Gets the editable find and replace configuration for the current workspace.
    /// </summary>
    public FindReplaceViewModel FindReplace { get; } = new();

    /// <summary>
    /// Gets the template substitution processor configured
    /// for the current workspace.
    /// </summary>
    public TemplateSubstitutionProcessor TemplateSubstitution { get; } =
        new()
        {
            ExpandRecursively = true
        };

    /// <summary>
    /// Gets or sets the templates configured for substitution.
    /// </summary>
    public string[] TemplateSubstitutionTemplates
    {
        get => TemplateSubstitution.TemplateList;
        set
        {
            TemplateSubstitution.TemplateList = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Gets or sets whether templates are expanded recursively.
    /// </summary>
    public bool TemplateSubstitutionExpandRecursively
    {
        get => TemplateSubstitution.ExpandRecursively;
        set
        {
            if (TemplateSubstitution.ExpandRecursively == value)
                return;

            TemplateSubstitution.ExpandRecursively = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Gets or sets whether unformatted text is excluded
    /// from template substitution.
    /// </summary>
    public bool TemplateSubstitutionIgnoreUnformatted
    {
        get => TemplateSubstitution.IgnoreUnformatted;
        set
        {
            if (TemplateSubstitution.IgnoreUnformatted == value)
                return;

            TemplateSubstitution.IgnoreUnformatted = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Gets or sets whether comments are included
    /// during recursive template expansion.
    /// </summary>
    public bool TemplateSubstitutionIncludeComments
    {
        get => TemplateSubstitution.IncludeComments;
        set
        {
            if (TemplateSubstitution.IncludeComments == value)
                return;

            TemplateSubstitution.IncludeComments = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Gets whether the file name to replace can be edited for the
    /// selected file operation.
    /// </summary>
    public bool IsFileReplaceEnabled =>
        FileOperation is 1 or 2 or 3;

    /// <summary>
    /// Gets whether the replacement file or comment can be edited for the
    /// selected file operation.
    /// </summary>
    public bool IsFileWithEnabled =>
        FileOperation is 1 or 3;

    /// <summary>
    /// Gets whether the skip-if-no-file-change option is available for the
    /// selected file operation.
    /// </summary>
    public bool IsSkipIfNoFileChangeEnabled =>
        FileOperation is 1 or 2 or 3;

    partial void OnFileOperationChanged(int value)
    {
        OnPropertyChanged(nameof(IsFileReplaceEnabled));
        OnPropertyChanged(nameof(IsFileWithEnabled));
        OnPropertyChanged(nameof(IsSkipIfNoFileChangeEnabled));
        OnPropertyChanged(nameof(FileWithLabel));
    }

    /// <summary>
    /// Gets the label displayed for the secondary file-operation value.
    /// </summary>
    public string FileWithLabel =>
        FileOperation switch
        {
            1 => "With File:",
            3 => "Comment:",
            _ => string.Empty
        };

    /// <summary>
    /// Gets whether category controls are available for the selected operation.
    /// </summary>
    public bool IsCategoryEnabled =>
        CategoryOperation > 0;

    /// <summary>
    /// Gets whether replacement-specific category controls are available.
    /// </summary>
    public bool IsCategoryReplacementEnabled =>
        CategoryOperation == 1;

    /// <summary>
    /// Gets the label displayed for the replacement category.
    /// </summary>
    public string CategoryReplacementLabel =>
        CategoryOperation == 1
            ? "with Category:"
            : string.Empty;

    partial void OnCategoryOperationChanged(int value)
    {
        OnPropertyChanged(nameof(IsCategoryEnabled));
        OnPropertyChanged(nameof(IsCategoryReplacementEnabled));
        OnPropertyChanged(nameof(CategoryReplacementLabel));
    }

    /// <summary>
    /// Gets whether disambiguation links can be loaded from the current page name.
    /// </summary>
    public bool CanLoadDisambiguationLinks =>
        DisambiguationEnabled &&
        !string.IsNullOrWhiteSpace(DisambiguationLink);

    partial void OnDisambiguationEnabledChanged(bool value)
    {
        OnPropertyChanged(nameof(CanLoadDisambiguationLinks));
    }

    partial void OnDisambiguationLinkChanged(string value)
    {
        OnPropertyChanged(nameof(CanLoadDisambiguationLinks));
    }

    /// <summary>
    /// Gets or sets the source used to populate an empty disambiguation link.
    /// </summary>
    public Func<string>? DisambiguationSourceProvider { get; set; }

    /// <summary>
    /// Provides the active wiki session for disambiguation link loading.
    /// </summary>
    public Func<Session?>? DisambiguationSessionProvider { get; set; }

    /// <summary>
    /// Populates the disambiguation link from the current list source when
    /// the link has not already been entered.
    /// </summary>
    public void PopulateDisambiguationLinkFromSource()
    {
        if (DisambiguationLink.Length != 0)
        {
            return;
        }

        DisambiguationLink =
            DisambiguationSourceProvider?.Invoke() ??
            string.Empty;
    }

    [ObservableProperty]
    private bool _skipIfContainsAfterProcessing;

    [ObservableProperty]
    private bool _skipIfNotContainsAfterProcessing;

    partial void OnSkipGeneralFixChangesChanged(bool value)
    {
        if (value)
        {
            SkipMinorGeneralFixChanges = false;
        }
    }

    public partial class AutoChangeSkipOptionViewModel
    : ObservableObject
    {
        public AutoChangeSkipOptionViewModel(
            int id,
            string description)
        {
            Id = id;
            Description = description;
        }

        public int Id { get; }

        public string Description { get; }

        [ObservableProperty]
        private bool _isSelected;
    }

    public ObservableCollection<AutoChangeSkipOptionViewModel>
    AutoChangeSkipOptions
    { get; } = new(
        SkipOptionsHelper.AvailableOptions.Select(
            option => new AutoChangeSkipOptionViewModel(
                option.Id,
                option.Description)));

    public List<int> SelectedAutoChangeSkipOptions
    {
        get => AutoChangeSkipOptions
            .Where(option => option.IsSelected)
            .Select(option => option.Id)
            .ToList();

        set
        {
            ArgumentNullException.ThrowIfNull(value);

            foreach (AutoChangeSkipOptionViewModel option in AutoChangeSkipOptions)
            {
                option.IsSelected =
                    SkipOptionsHelper.IsSelected(value, option.Id);
            }
        }
    }

    [RelayCommand]
    private void SelectAllAutoChangeSkipOptions()
    {
        foreach (AutoChangeSkipOptionViewModel option
                 in AutoChangeSkipOptions)
        {
            option.IsSelected = true;
        }
    }

    [RelayCommand]
    private void ClearAutoChangeSkipOptions()
    {
        foreach (AutoChangeSkipOptionViewModel option
                 in AutoChangeSkipOptions)
        {
            option.IsSelected = false;
        }
    }

    public bool SkipNoUnicode =>
    IsAutoChangeSkipOptionSelected(
        SkipOptionsHelper.UnicodeOptionId);

    public bool SkipNoTag =>
        IsAutoChangeSkipOptionSelected(
            SkipOptionsHelper.AutoTagOptionId);

    public bool SkipNoHeaderError =>
        IsAutoChangeSkipOptionSelected(
            SkipOptionsHelper.HeaderErrorOptionId);

    public bool SkipNoBoldTitle =>
        IsAutoChangeSkipOptionSelected(
            SkipOptionsHelper.BoldTitleOptionId);

    public bool SkipNoBulletedLink =>
        IsAutoChangeSkipOptionSelected(
            SkipOptionsHelper.BulletedExternalLinkOptionId);

    public bool SkipNoBadLink =>
        IsAutoChangeSkipOptionSelected(
            SkipOptionsHelper.BadLinksOptionId);

    public bool SkipNoDefaultSortAdded =>
        IsAutoChangeSkipOptionSelected(
            SkipOptionsHelper.DefaultSortOptionId);

    public bool SkipNoUserTalkTemplatesSubstd =>
        IsAutoChangeSkipOptionSelected(
            SkipOptionsHelper.UserTalkTemplatesOptionId);

    public bool SkipNoCiteTemplateDatesFixed =>
        IsAutoChangeSkipOptionSelected(
            SkipOptionsHelper.CitationTemplateDatesOptionId);

    public bool SkipNoPeopleCategoriesFixed =>
        IsAutoChangeSkipOptionSelected(
            SkipOptionsHelper.HumanCategoriesOptionId);

    private bool IsAutoChangeSkipOptionSelected(int optionId)
    {
        return AutoChangeSkipOptions.Any(
            option =>
                option.Id == optionId &&
                option.IsSelected);
    }

    /// <summary>
    /// Updates the displayed statistics for the current article.
    /// </summary>
    /// <param name="statistics">
    /// The calculated article statistics.
    /// </param>
    public void UpdateArticleStatistics(
        ArticleStatistics statistics)
    {
        ArgumentNullException.ThrowIfNull(statistics);

        WordCount = statistics.WordCount;
        LinkCount = statistics.LinkCount;
        ImageCount = statistics.ImageCount;
        CategoryCount = statistics.CategoryCount;
        InterwikiLinkCount = statistics.InterwikiLinkCount;
        IsoDateCount = statistics.IsoDateCount;
        InternationalDateCount = statistics.InternationalDateCount;
        AmericanDateCount = statistics.AmericanDateCount;
        DuplicateWikilinks.Clear();

        foreach (string duplicateWikilink in statistics.DuplicateWikilinks)
        {
            DuplicateWikilinks.Add(duplicateWikilink);
        }

        OnPropertyChanged(nameof(HasDuplicateWikilinks));
    }

    /// <summary>
    /// Clears the displayed statistics for the current article.
    /// </summary>
    public void ResetArticleStatistics()
    {
        WordCount = 0;
        LinkCount = 0;
        ImageCount = 0;
        CategoryCount = 0;
        InterwikiLinkCount = 0;
        IsoDateCount = 0;
        InternationalDateCount = 0;
        AmericanDateCount = 0;
        DuplicateWikilinks.Clear();

        OnPropertyChanged(nameof(HasDuplicateWikilinks));
    }

    /// <summary>
    /// Updates the alerts displayed for the current article.
    /// </summary>
    /// <param name="alerts">
    /// The alert descriptions to display.
    /// </param>
    public void UpdateAlerts(IEnumerable<string> alerts)
    {
        ArgumentNullException.ThrowIfNull(alerts);

        Alerts.Clear();

        foreach (string alert in alerts)
        {
            Alerts.Add(alert);
        }
    }

    /// <summary>
    /// Clears the alerts displayed for the current article.
    /// </summary>
    public void ResetAlerts()
    {
        Alerts.Clear();
    }

    /// <summary>
    /// Gets a value indicating whether a Find operation can be requested.
    /// </summary>
    public bool CanFind =>
        AreArticleProcessingControlsEnabled &&
        !string.IsNullOrEmpty(FindText);

    partial void OnFindTextChanged(string value)
    {
        OnPropertyChanged(nameof(CanFind));
    }

    /// <summary>
    /// Gets or sets whether article processing is currently active.
    /// </summary>
    [ObservableProperty]
    private bool _isProcessing;

    /// <summary>
    /// Gets or sets whether an article is actively loading or processing.
    /// </summary>
    [ObservableProperty]
    private bool _isProcessingActive;

    /// <summary>
    /// Gets or sets whether the article list contains an article that can be started.
    /// </summary>
    [ObservableProperty]
    private bool _canStartProcessing;

    /// <summary>
    /// Gets or sets whether the active wiki session is authenticated.
    /// </summary>
    [ObservableProperty]
    private bool _isWikiAuthenticated;

    /// <summary>
    /// Gets a value indicating whether processing can be started.
    /// </summary>
    public bool IsStartEnabled =>
        CanStartProcessing &&
        !IsProcessingActive &&
        IsWikiAuthenticated;

    partial void OnIsProcessingActiveChanged(bool value)
    {
        OnPropertyChanged(nameof(IsStartEnabled));
        OnPropertyChanged(nameof(IsStopEnabled));
    }

    /// <summary>
    /// Gets a value indicating whether processing can be stopped.
    /// </summary>
    public bool IsStopEnabled =>
        IsProcessing;

    partial void OnCanStartProcessingChanged(bool value)
    {
        OnPropertyChanged(nameof(IsStartEnabled));
    }

    partial void OnIsWikiAuthenticatedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsStartEnabled));
    }

    /// <summary>
    /// Gets a value indicating whether controls that operate on the current
    /// processed article are available.
    /// </summary>
    public bool AreArticleProcessingControlsEnabled =>
        IsProcessing;

    partial void OnIsProcessingChanged(bool value)
    {
        OnPropertyChanged(nameof(IsStartEnabled));
        OnPropertyChanged(nameof(IsStopEnabled));
        OnPropertyChanged(nameof(AreArticleProcessingControlsEnabled));
        OnPropertyChanged(nameof(CanFind));
        OnPropertyChanged(nameof(IsSaveEnabled));
        OnPropertyChanged(nameof(CanToggleArticleWatch));
    }

    /// <summary>
    /// Gets or sets whether the current article is available for saving.
    /// </summary>
    [ObservableProperty]
    private bool _canSaveCurrentArticle;

    /// <summary>
    /// Gets a value indicating whether the current article can be saved.
    /// </summary>
    public bool IsSaveEnabled =>
        AreArticleProcessingControlsEnabled &&
        CanSaveCurrentArticle;

    partial void OnCanSaveCurrentArticleChanged(bool value)
    {
        OnPropertyChanged(nameof(IsSaveEnabled));
    }

    /// <summary>
    /// Gets or sets whether the current page can be protected.
    /// </summary>
    [ObservableProperty]
    private bool _canProtectCurrentPage;

    /// <summary>
    /// Gets or sets whether the current page can be moved.
    /// </summary>
    [ObservableProperty]
    private bool _canMoveCurrentPage;

    /// <summary>
    /// Gets or sets whether the current page can be deleted.
    /// </summary>
    [ObservableProperty]
    private bool _canDeleteCurrentPage;

    /// <summary>
    /// Gets or sets whether the false-positive action is displayed.
    /// </summary>
    [ObservableProperty]
    private bool _showFalsePositiveAction;

    /// <summary>
    /// Gets or sets the action invoked when the user requests the next
    /// editor search match.
    /// </summary>
    public Action? FindNextRequested { get; set; }

    /// <summary>
    /// Requests that the application shell display the login workflow.
    /// </summary>
    public Action? LoginRequested { get; set; }

    /// <summary>
    /// Requests authentication for the active wiki session.
    /// </summary>
    [RelayCommand]
    private void Login()
    {
        LoginRequested?.Invoke();
    }

    /// <summary>
    /// Gets or sets the action invoked when article processing is started.
    /// </summary>
    public Action? StartProcessingRequested { get; set; }

    /// <summary>
    /// Requests deletion of the current article.
    /// </summary>
    public Action? DeleteCurrentPageRequested { get; set; }

    public Action? MoveCurrentPageRequested { get; set; }

    public Action? ProtectCurrentPageRequested { get; set; }

    /// <summary>
    /// Requests that the current article be reprocessed
    /// using the active processing options.
    /// </summary>
    public Action? ReparseProcessingRequested { get; set; }

    /// <summary>
    /// Requests reparsing of the current article.
    /// </summary>
    [RelayCommand]
    private void ReparseProcessing()
    {
        ReparseProcessingRequested?.Invoke();
    }

    /// <summary>
    /// Requests that the workspace save the current article.
    /// </summary>
    public Action? SaveProcessingRequested { get; set; }

    /// <summary>
    /// Gets or sets the action invoked when article processing is stopped.
    /// </summary>
    public Action? StopProcessingRequested { get; set; }

    /// <summary>
    /// Requests that the workspace stop article processing.
    /// </summary>
    [RelayCommand]
    private void StopProcessing()
    {
        StopProcessingRequested?.Invoke();
    }

    /// <summary>
    /// Gets or sets the action invoked when the current article is skipped.
    /// </summary>
    public Action? SkipProcessingRequested { get; set; }

    /// <summary>
    /// Requests that the workspace skip the current article.
    /// </summary>
    [RelayCommand]
    private void SkipProcessing()
    {
        SkipProcessingRequested?.Invoke();
    }

    /// <summary>
    /// Gets or sets the action invoked when article preview is requested.
    /// </summary>
    public Action? ShowPreviewRequested { get; set; }

    /// <summary>
    /// Gets or sets the action invoked when the article diff is requested.
    /// </summary>
    public Action? ShowDiffRequested { get; set; }

    /// <summary>
    /// Requests a preview of the current article.
    /// </summary>
    [RelayCommand]
    private void ShowPreview()
    {
        ShowPreviewRequested?.Invoke();
    }

    /// <summary>
    /// Requests the article diff.
    /// </summary>
    [RelayCommand]
    private void ShowDiff()
    {
        ShowDiffRequested?.Invoke();
    }

    /// <summary>
    /// Requests that article processing begin.
    /// </summary>
    [RelayCommand]
    private void StartProcessing()
    {
        if (!IsStartEnabled)
        {
            return;
        }

        StartProcessingRequested?.Invoke();
    }

    /// <summary>
    /// Requests that the workspace save the current article.
    /// </summary>
    [RelayCommand]
    private void SaveProcessing()
    {
        SaveProcessingRequested?.Invoke();
    }

    /// <summary>
    /// Requests navigation to the next match in the article editor.
    /// </summary>
    [RelayCommand]
    private void FindNext()
    {
        FindNextRequested?.Invoke();
    }

    /// <summary>
    /// Creates a snapshot of the current article-processing options.
    /// </summary>
    /// <returns>
    /// The processing options represented by the current workspace state.
    /// </returns>
    public MainProcessOptions CreateMainProcessOptions(
       UserPrefs preferences)
    {
        return new MainProcessOptions
        {
            FindAndReplaceEnabled =
                FindAndReplaceEnabled,

            SkipWhenNoFindAndReplace =
                SkipIfNoReplacement,

            SkipOnlyMinorFindAndReplace =
                SkipIfOnlyMinorReplacement,

            GeneralFixesEnabled =
               ApplyGeneralFixes,

            EnabledGeneralFixes =
                preferences.General.GeneralFixPreferences.GetEnabledFixes(),

            ReplaceReferenceTags =
               preferences.General.ReplaceReferenceTags,

            RestrictDefaultSortChanges =
                preferences.General.restrictDefaultsortAddition,

            RestrictOrphanTagging =
               preferences.General.restrictOrphanTagging,

            NoMosComplianceFixes =
                preferences.General.noMOSComplianceFixes,

            RegexTypoFixEnabled =
                EnableTypoCorrection,

            SkipIfNoRegexTypo =
                SkipIfNoRegexTypo,

            SkipNoChanges =
                SkipNoChanges,

            SkipWhitespaceChanges =
                SkipWhitespaceChanges,

            SkipCasingChanges =
                SkipCasingChanges,

            SkipMinorGeneralFixChanges =
                SkipMinorGeneralFixChanges,

            SkipGeneralFixChanges =
                SkipGeneralFixChanges,

            SkipPagesWithNoLinks =
                SkipPagesWithNoLinks,

            SkipCosmeticChanges =
                SkipCosmeticChanges,

            UnicodifyWholeArticle =
                UnicodifyWholePage,

            AutoTaggerEnabled =
                AutoTag,

            PreParseMode = PreParseMode,

            DisambiguationEnabled =
                DisambiguationEnabled,

            DisambiguationLink =
                DisambiguationLink.Trim(),

            DisambiguationVariants =
                DisambiguationVariants
                    .Split(
                        ['\r', '\n'],
                        StringSplitOptions.RemoveEmptyEntries),

            DisambiguationContextCharacters =
                DisambiguationContextCharacters,

            SkipIfNoDisambiguation =
                SkipIfNoDisambiguation,

            ImageOperation =
                (ImageReplaceOptions)FileOperation,

            ImageReplace =
                FileReplace,

            ImageWith =
                FileWith,

            SkipIfNoImageChange =
                SkipIfNoFileChange,

            CategorisationOperation =
                (CategorisationOptions)CategoryOperation,

            SkipIfNoCategoryChange =
                SkipIfNoCategoryChange,

            NewCategory =
                Category.Trim(),

            NewCategory2 =
                CategoryReplacement.Trim(),

            RemoveCategorySortKey =
                RemoveCategorySortKey,

            AppendEnabled =
                AppendPrependEnabled,

            AppendText =
                AppendPrependText,

            AppendNewLineCount =
                AppendNewlineCount,

            AppendInsteadOfPrepend =
                AppendText,

            SortMetadataAfterAppend =
                SortMetadataAfterAppend
        };
    }

    /// <summary>
    /// Loads processing options from the shared Twain preferences.
    /// </summary>
    public void LoadFromPreferences(UserPrefs preferences)
    {
        OptionsPreferencesMapper.Load(preferences, this);
    }

    /// <summary>
    /// Copies the current editing options into the shared Twain preferences.
    /// </summary>
    public void SaveToPreferences(UserPrefs preferences)
    {
        OptionsPreferencesMapper.Save(this, preferences);
    }
}