using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.Lists;
using Twain.Core.Lists.Providers;
using Twain.Core.TwainSettings;

namespace Twain.UI.ViewModels.Lists;

/// <summary>
/// Provides presentation state for the Make List workspace region.
/// </summary>
public partial class MakeListViewModel : ObservableObject, IDisposable
{
    /// <summary>
    /// Gets the articles currently displayed in the Make List region.
    /// </summary>
    public ObservableCollection<Article> Articles { get; } = new();

    /// <summary>
    /// Gets or sets the article currently selected in the Make List region.
    /// </summary>
    [ObservableProperty]
    private Article? _selectedArticle;

    private readonly HashSet<Article> _preparseRetainedArticles =
    new(ReferenceEqualityComparer.Instance);

    public bool IsPreparseRetained(Article article) =>
        _preparseRetainedArticles.Contains(article);

    public void MarkPreparseRetained(Article article)
    {
        if (_preparseRetainedArticles.Add(article))
        {
            PreparseHighlightVersion++;
            OnPropertyChanged(nameof(PreparseHighlightVersion));
        }
    }

    public void ClearPreparseHighlights()
    {
        if (_preparseRetainedArticles.Count == 0)
            return;

        _preparseRetainedArticles.Clear();
        PreparseHighlightVersion++;
        OnPropertyChanged(nameof(PreparseHighlightVersion));
    }

    public int PreparseHighlightVersion { get; private set; }

    /// <summary>
    /// Gets or sets the source text used by the selected list provider.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MakeListCommand))]
    private string _sourceText = string.Empty;

    /// <summary>
    /// Gets or sets the title entered for manual addition to the article list.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddArticleCommand))]
    private string _manualArticleTitle = string.Empty;

    /// <summary>
    /// Requests that the article-list filtering dialog be opened.
    /// </summary>
    public Action? ShowFilterRequested { get; set; }

    /// <summary>
    /// Requests the Avalonia Special Pages dialog and returns
    /// the user's selection, or null when cancelled.
    /// </summary>
    public Func<
        SpecialPageListService.DialogRequest,
        Task<SpecialPageListService.DialogSelection?>>?
        ShowSpecialPageDialogRequestedAsync
    { get; set; }

    /// <summary>
    /// Requests a numeric parameter required by a list provider.
    /// </summary>
    /// <remarks>
    /// The first argument indicates whether a contribution count is
    /// being requested. The second argument specifies the maximum
    /// permitted value. A null result indicates cancellation.
    /// </remarks>
    public Func<bool, int, Task<int?>>?
        ShowLevelNumberRequestedAsync
    { get; set; }

    /// <summary>
    /// Requests the Advanced Regex HTML Scraper configuration dialog.
    /// </summary>
    /// <remarks>
    /// Previously accepted scraper settings are supplied to the dialog.
    /// A null result indicates cancellation.
    /// </remarks>
    public Func<
        AdvancedRegexHtmlScraper.ScraperSettings?,
        Task<AdvancedRegexHtmlScraper.ScraperSettings?>>?
        ShowAdvancedRegexHtmlScraperRequestedAsync
    { get; set; }

    /// <summary>
    /// Requests the protection type and level selection dialog.
    /// </summary>
    /// <remarks>
    /// A null result indicates that the selection was cancelled.
    /// </remarks>
    public Func<Task<(string Type, string Level)?>>?
        ShowProtectionLevelRequestedAsync
    { get; set; }

    /// <summary>
    /// Requests selection of one or more local article-list files.
    /// </summary>
    /// <remarks>
    /// A null or empty result indicates that no files were selected.
    /// </remarks>
    public Func<Task<string[]?>>?
        SelectTextFilesRequestedAsync
    { get; set; }

    /// <summary>
    /// Opens the article-list filtering dialog when a handler is available.
    /// </summary>
    public void RequestShowFilter()
    {
        ShowFilterRequested?.Invoke();
    }

    /// <summary>
    /// Gets or sets a value indicating whether list generation is in progress.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MakeListCommand))]
    private bool _isBusy;

    /// <summary>
    /// Gets or sets the current list-generation status text.
    /// </summary>
    [ObservableProperty]
    private string _statusText = string.Empty;

    /// <summary>
    /// Gets the number of articles currently displayed.
    /// </summary>
    public int ArticleCount => Articles.Count;

    /// <summary>
    /// Gets the formatted article count for display in the workspace header.
    /// </summary>
    public string ArticleCountText =>
        $"{ArticleCount.ToString("N0", CultureInfo.CurrentCulture)} " +
        (ArticleCount == 1 ? "page" : "pages");

    /// <summary>
    /// Gets the list providers available to the Make List region.
    /// </summary>
    public ObservableCollection<IListProvider> Providers { get; } = new();

    /// <summary>
    /// Gets or sets the currently selected list provider.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTextFileProviderSelected))]
    private IListProvider? _selectedProvider;

    /// <summary>
    /// Gets or sets the label describing the input expected by the selected
    /// list provider.
    /// </summary>
    [ObservableProperty]
    private string _sourcePrompt = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the selected list provider
    /// accepts source text.
    /// </summary>
    [ObservableProperty]
    private bool _isSourceTextEnabled;

    /// <summary>
    /// Gets or sets whether article titles should be validated
    /// when loading text files.
    /// </summary>
    [ObservableProperty]
    private bool _validateTextFileTitles = true;

    /// <summary>
    /// Gets whether the selected provider loads articles
    /// from local text files.
    /// </summary>
    public bool IsTextFileProviderSelected =>
        SelectedProvider is TextFileListProviderUFT8;

    private readonly Session _session;

    [ObservableProperty]
    private bool _formatDisplayTitles;

    /// <summary>
    /// Gets or sets whether watched articles are highlighted
    /// in the Make List panel.
    /// </summary>
    [ObservableProperty]
    private bool _highlightWatchedArticles;

    /// <summary>
    /// Loads watchlist information when highlighting is enabled.
    /// </summary>
    partial void OnHighlightWatchedArticlesChanged(bool value)
    {
        if (value && !IsWatchlistLoading)
        {
            _ = LoadWatchedArticlesSafelyAsync();
        }
    }

    /// <summary>
    /// Loads watchlist information and handles retrieval failures.
    /// </summary>
    private async Task LoadWatchedArticlesSafelyAsync()
    {
        try
        {
            await LoadWatchedArticlesAsync();
        }
        catch (Exception ex)
        {
            ResetWatchedArticles();
            HighlightWatchedArticles = false;

            ErrorHandler.HandleException(ex);
        }
    }

    /// <summary>
    /// Stores watched article titles for the active wiki session.
    /// </summary>
    private readonly HashSet<string> _watchedArticleTitles =
        new(StringComparer.Ordinal);

    /// <summary>
    /// Gets whether watchlist information has been loaded.
    /// </summary>
    [ObservableProperty]
    private bool _isWatchlistLoaded;

    /// <summary>
    /// Gets whether a watchlist lookup is currently running.
    /// </summary>
    [ObservableProperty]
    private bool _isWatchlistLoading;

    /// <summary>
    /// Gets whether the specified article is on the loaded watchlist.
    /// </summary>
    public bool IsArticleWatched(string articleTitle)
    {
        return IsWatchlistLoaded &&
               _watchedArticleTitles.Contains(articleTitle);
    }

    /// <summary>
    /// Notifies article-list bindings that watchlist highlighting
    /// should be refreshed.
    /// </summary>
    public int WatchlistHighlightVersion { get; private set; }

    private void RefreshWatchlistHighlight()
    {
        WatchlistHighlightVersion++;
        OnPropertyChanged(nameof(WatchlistHighlightVersion));
    }

    /// <summary>
    /// Replaces the cached watched article titles.
    /// </summary>
    public void UpdateWatchedArticles(IEnumerable<string> titles)
    {
        ArgumentNullException.ThrowIfNull(titles);

        _watchedArticleTitles.Clear();

        foreach (string title in titles)
        {
            _watchedArticleTitles.Add(title);
        }

        IsWatchlistLoaded = true;

        RefreshWatchlistHighlight();
    }

    /// <summary>
    /// Updates the cached watchlist status of a single article
    /// after a successful Watch/Unwatch operation.
    /// </summary>
    public void UpdateArticleWatchStatus(string articleTitle, bool isWatched)
    {
        if (!IsWatchlistLoaded)
            return;

        bool changed = isWatched
            ? _watchedArticleTitles.Add(articleTitle)
            : _watchedArticleTitles.Remove(articleTitle);

        if (changed)
            RefreshWatchlistHighlight();
    }

    /// <summary>
    /// Clears the cached watchlist information.
    /// </summary>
    public void ResetWatchedArticles()
    {
        _watchedArticleTitles.Clear();
        IsWatchlistLoaded = false;

        RefreshWatchlistHighlight();
    }

    /// <summary>
    /// Loads the current user's watched article titles
    /// using the active wiki session.
    /// </summary>
    public async Task LoadWatchedArticlesAsync()
    {
        if (IsWatchlistLoading)
            return;

        IsWatchlistLoading = true;

        try
        {
            MyWatchlistListProvider provider = new();

            provider.SetSession(_session);

            // Run the synchronous API provider without
            // blocking the Avalonia UI thread.

            List<Article> watchedArticles =
                await Task.Run(() => provider.MakeList());

            UpdateWatchedArticles(
                watchedArticles.Select(article => article.Name));

            // The legacy provider currently limits retrieval to 25,000 pages.
            // Reaching that limit may mean the watchlist is incomplete.
            if (watchedArticles.Count >= 25000)
            {
                StatusText =
                    "Watchlist retrieval reached the current limit of " +
                    "25,000 pages. Some watched articles may not be highlighted.";
            }

        }
        finally
        {
            IsWatchlistLoading = false;
        }
    }

    /// <summary>
    /// Gets the list providers that can generate additional articles
    /// from selected article titles.
    /// </summary>
    public IEnumerable<IListProvider> AddFromSelectedProviders =>
        Providers.Where(
            provider => provider.UserInputTextBoxEnabled);

    public void RefreshArticleDisplay()
    {
        OnPropertyChanged(nameof(FormatDisplayTitles));
    }

    partial void OnSelectedProviderChanged(IListProvider? value)
    {
        if (value is null)
        {
            SourcePrompt = string.Empty;
            IsSourceTextEnabled = false;
            MakeListCommand.NotifyCanExecuteChanged();
            return;
        }

        value.Selected();

        SourcePrompt = value.UserInputTextBoxText;
        IsSourceTextEnabled = value.UserInputTextBoxEnabled;

        MakeListCommand.NotifyCanExecuteChanged();
    }

    public MakeListViewModel()
        : this(new Session())
    {
    }

    public MakeListViewModel(Session session)
    {
        ArgumentNullException.ThrowIfNull(session);

        _session = session;

        Articles.CollectionChanged += Articles_CollectionChanged;

        foreach (IListProvider provider in
                 ListProviderRegistry.CreateProviders()
                     .OrderBy(provider => provider.DisplayText,
                         StringComparer.CurrentCultureIgnoreCase))
        {
            ConfigureProvider(provider);
            Providers.Add(provider);
        }

        ListProviderRegistry.ProviderAdded += OnProviderAdded;

        SelectedProvider = Providers.FirstOrDefault(
            provider => provider.GetType().Name == "CategoryListProvider");
    }

    /// <summary>
    /// Updates article-count properties whenever the article list changes.
    /// </summary>
    private void Articles_CollectionChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(ArticleCount));
        OnPropertyChanged(nameof(ArticleCountText));
    }

    /// <summary>
    /// Configures a list provider with the active wiki session
    /// when the provider requires access to the MediaWiki API.
    /// </summary>
    /// <param name="provider">
    /// The list provider to configure.
    /// </param>
    /// <remarks>
    /// Both XML-based and JSON-based API list providers require
    /// an explicitly assigned wiki session. Providers that do not
    /// require API access are left unchanged.
    /// </remarks>
    private void ConfigureProvider(IListProvider provider)
    {
        if (provider is ApiListProviderBase apiProvider)
        {
            apiProvider.SetSession(_session);
        }
        else if (provider is ApiJsonListProviderBase jsonProvider)
        {
            jsonProvider.SetSession(_session);
        }
    }

    /// <summary>
    /// Creates and configures an independent provider instance
    /// when a new provider factory is registered.
    /// </summary>
    private void OnProviderAdded(Func<IListProvider> factory)
    {
        IListProvider provider = factory();

        ConfigureProvider(provider);

        Providers.Add(provider);

        OnPropertyChanged(nameof(AddFromSelectedProviders));
    }


    /// <summary>
    /// Releases event subscriptions held by this view model.
    /// </summary>
    public void Dispose()
    {
        ListProviderRegistry.ProviderAdded -= OnProviderAdded;
        Articles.CollectionChanged -= Articles_CollectionChanged;

        GC.SuppressFinalize(this);
    }


    [RelayCommand(CanExecute = nameof(CanAddArticle))]
    private void AddArticle()
    {
        AddArticleTitles(
            [ManualArticleTitle]);

        ManualArticleTitle = string.Empty;
    }

    private bool CanAddArticle()
    {
        return !string.IsNullOrWhiteSpace(ManualArticleTitle);
    }

    /// <summary>
    /// Adds the supplied article titles to the current article list.
    /// </summary>
    /// <param name="titles">
    /// The article titles to add.
    /// </param>
    public void AddArticleTitles(
        IEnumerable<string> titles)
    {
        ArgumentNullException.ThrowIfNull(titles);

        foreach (string value in titles)
        {
            string title =
                ListGenerationProcessor.PrepareArticleTitle(
                    value);

            if (title.Length == 0)
            {
                continue;
            }

            Articles.Add(
                new Article(title));
        }
    }

    [RelayCommand]
    private void RemoveArticles(IEnumerable<Article>? articles)
    {
        if (articles is null)
            return;

        foreach (Article article in articles.ToList())
            Articles.Remove(article);
    }

    /// <summary>
    /// Removes all articles from the current list.
    /// </summary>
    [RelayCommand]
    private void RemoveAllArticles()
    {
        Articles.Clear();
        SelectedArticle = null;
    }

    /// <summary>
    /// Removes duplicate article titles while preserving
    /// the first occurrence and original list order.
    /// </summary>
    [RelayCommand]
    private void RemoveDuplicateArticles()
    {
        HashSet<string> seen = new(
            StringComparer.OrdinalIgnoreCase);

        Article[] uniqueArticles = Articles
            .Where(article => seen.Add(article.Name))
            .ToArray();

        int removedCount = Articles.Count - uniqueArticles.Length;

        if (removedCount == 0)
            return;

        ReplaceArticles(uniqueArticles);

        StatusText =
            $"{removedCount} duplicate article(s) removed.";
    }

    /// <summary>
    /// Removes articles outside the main namespace.
    /// </summary>
    [RelayCommand]
    private void RemoveNonMainSpaceArticles()
    {
        Article[] mainSpaceArticles = Articles
            .Where(article =>
                article.NameSpaceKey == Namespace.Article)
            .ToArray();

        int removedCount =
            Articles.Count - mainSpaceArticles.Length;

        if (removedCount == 0)
            return;

        ReplaceArticles(mainSpaceArticles);

        StatusText =
            $"{removedCount} non-main space article(s) removed.";
    }

    /// <summary>
    /// Removes the specified article from the current article list.
    /// </summary>
    /// <param name="article">The article to remove.</param>
    /// <returns>
    /// <see langword="true"/> when the article was removed; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    public bool RemoveArticle(Article article)
    {
        ArgumentNullException.ThrowIfNull(article);

        return Articles.Remove(article);
    }

    /// <summary>
    /// Removes the article with the specified title from the current article list.
    /// </summary>
    /// <param name="articleName">
    /// The title of the article to remove.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the article was found and removed; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    public bool RemoveArticle(string articleName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(articleName);

        Article? article =
            Articles.FirstOrDefault(
                item =>
                    string.Equals(
                        item.Name,
                        articleName,
                        StringComparison.Ordinal));

        if (article is null)
        {
            return false;
        }

        int removedIndex = Articles.IndexOf(article);

        if (!Articles.Remove(article))
        {
            return false;
        }

        if (Articles.Count == 0)
        {
            SelectedArticle = null;
        }
        else if (SelectedArticle is null ||
                 ReferenceEquals(SelectedArticle, article) ||
                 !Articles.Contains(SelectedArticle))
        {
            int nextIndex =
                removedIndex < Articles.Count
                    ? removedIndex
                    : 0;

            SelectedArticle = Articles[nextIndex];
        }

        return true;
    }

    /// <summary>
    /// Requests any additional user configuration required by the
    /// specified list provider before list generation begins.
    /// </summary>
    /// <param name="provider">
    /// The list provider to configure.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the provider is ready to generate
    /// a list; otherwise, <see langword="false"/>.
    /// </returns>
    private async Task<bool> PrepareProviderAsync(
        IListProvider provider)
    {
        switch (provider)
        {
            case CategoryRecursiveUserDefinedLevelListProvider
                categoryProvider:

                if (ShowLevelNumberRequestedAsync is null)
                {
                    StatusText =
                        "Numeric selection dialog is unavailable.";

                    return false;
                }

                int? depth =
                    await ShowLevelNumberRequestedAsync(
                        false,
                        CategoryRecursiveListProvider.MaxDepth);

                if (depth is null)
                {
                    StatusText = "List generation cancelled.";
                    return false;
                }

                categoryProvider.Depth = depth.Value;

                return true;

            case UserContribUserDefinedNumberListProvider
                contributionProvider:

                if (ShowLevelNumberRequestedAsync is null)
                {
                    StatusText =
                        "Numeric selection dialog is unavailable.";

                    return false;
                }

                int? contributionCount =
                    await ShowLevelNumberRequestedAsync(
                        true,
                        UserContribUserDefinedNumberListProvider.UpperLimit);

                if (contributionCount is null)
                {
                    StatusText = "List generation cancelled.";
                    return false;
                }

                contributionProvider.ContributionCount =
                    contributionCount.Value;

                return true;

            case AdvancedRegexHtmlScraper scraperProvider:

                if (ShowAdvancedRegexHtmlScraperRequestedAsync is null)
                {
                    StatusText =
                        "Advanced Regex HTML Scraper dialog is unavailable.";

                    return false;
                }

                AdvancedRegexHtmlScraper.ScraperSettings? scraperSettings =
                    await ShowAdvancedRegexHtmlScraperRequestedAsync(
                        scraperProvider.Settings);

                if (scraperSettings is null)
                {
                    StatusText = "List generation cancelled.";
                    return false;
                }

                scraperProvider.Settings = scraperSettings;

                return true;

            case ProtectedPagesSpecialPageProvider protectionProvider:

                if (ShowProtectionLevelRequestedAsync is null)
                {
                    StatusText =
                        "Protection selection dialog is unavailable.";

                    return false;
                }

                (string Type, string Level)? protectionSelection =
                    await ShowProtectionLevelRequestedAsync();

                if (protectionSelection is null)
                {
                    StatusText = "List generation cancelled.";
                    return false;
                }

                protectionProvider.ProtectionType =
                    protectionSelection.Value.Type;

                protectionProvider.ProtectionLevel =
                    protectionSelection.Value.Level;

                return true;

            default:
                return true;
        }
    }

    [RelayCommand(CanExecute = nameof(CanMakeList))]
    private async Task MakeListAsync()
    {
        if (SelectedProvider is null || IsBusy)
            return;

        IListProvider provider = SelectedProvider;

        IsBusy = true;
        StatusText = "Generating list...";

        try
        {
            if (!await PrepareProviderAsync(provider))
                return;

            List<Article> generatedArticles;

            if (provider is SpecialPageListAdapter)
            {
                if (ShowSpecialPageDialogRequestedAsync is null)
                {
                    StatusText = "Special Pages dialog is unavailable.";
                    return;
                }

                SpecialPageListService service = new(_session);

                SpecialPageListService.DialogSelection? selection =
                    await ShowSpecialPageDialogRequestedAsync(
                        service.CreateDialogRequest());

                if (selection is null)
                {
                    StatusText = "Special Pages list generation cancelled.";
                    return;
                }

                generatedArticles = await Task.Run(
                    () => service.MakeList(selection));
            }
            else if (provider is TextFileListProviderUFT8 textFileProvider)
            {
                if (SelectTextFilesRequestedAsync is null)
                {
                    StatusText =
                        "Text file selection dialog is unavailable.";

                    return;
                }

                string[]? fileNames =
                    await SelectTextFilesRequestedAsync();

                if (fileNames is null || fileNames.Length == 0)
                {
                    StatusText = "List generation cancelled.";
                    return;
                }

                bool validateTitles = ValidateTextFileTitles;

                generatedArticles = await Task.Run(
                    () => textFileProvider.MakeList(
                        fileNames,
                        validateTitles));
            }
            else
            {
                string[] sourceValues =
                                ListGenerationProcessor.ParseSourceValues(SourceText);

                sourceValues =
                    ListGenerationProcessor.PrepareSourceValues(
                        provider,
                        sourceValues);

                ListGenerationRequest request = new(
                    provider,
                    sourceValues);

                ListGenerationResult result =
                    await Task.Run(
                        () => ListGenerationProcessor.Generate(request));

                if (!result.Succeeded)
                {
                    StatusText =
                        string.IsNullOrWhiteSpace(result.ErrorMessage)
                            ? $"Unable to generate list: {result.Failure}"
                            : result.ErrorMessage;

                    return;
                }

                generatedArticles = result.Articles.ToList();
            }

            Articles.Clear();

            foreach (Article article in generatedArticles)
            {
                Articles.Add(article);
            }

            StatusText =
                $"{Articles.Count} article" +
                $"{(Articles.Count == 1 ? string.Empty : "s")}";
        }
        catch (Exception exception)
        {
            StatusText = $"Unable to generate list: {exception.Message}";
            ErrorHandler.HandleException(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Generates additional articles from the supplied source articles
    /// using the specified list provider and appends the results to the
    /// current article list.
    /// </summary>
    public async Task AddFromSelectedArticlesAsync(
        IListProvider provider,
        IEnumerable<Article> sourceArticles)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(sourceArticles);

        if (IsBusy)
            return;

        string[] sourceValues =
            sourceArticles
                .Select(article => article.Name)
                .ToArray();

        if (sourceValues.Length == 0)
            return;

        IsBusy = true;
        StatusText = "Generating list...";

        try
        {
            ConfigureProvider(provider);

            if (!await PrepareProviderAsync(provider))
                return;

            sourceValues =
                        ListGenerationProcessor.PrepareSourceValues(
                    provider,
                    sourceValues);

            ListGenerationRequest request =
                new(
                    provider,
                    sourceValues);

            ListGenerationResult result =
                await Task.Run(
                    () => ListGenerationProcessor.Generate(request));

            if (!result.Succeeded)
            {
                StatusText =
                    string.IsNullOrWhiteSpace(result.ErrorMessage)
                        ? $"Unable to generate list: {result.Failure}"
                        : result.ErrorMessage;

                return;
            }

            foreach (Article article in result.Articles)
                Articles.Add(article);

            StatusText =
                $"{Articles.Count} article{(Articles.Count == 1 ? string.Empty : "s")}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanMakeList()
    {
        if (IsBusy || SelectedProvider is null)
            return false;

        return !SelectedProvider.UserInputTextBoxEnabled ||
               !string.IsNullOrWhiteSpace(SourceText);
    }

    /// <summary>
    /// Opens the currently selected article in the default web browser.
    /// </summary>
    [RelayCommand]
    private void OpenSelectedArticle()
    {
        if (SelectedArticle is null)
        {
            return;
        }

        _session.Site.OpenPageInBrowser(
            SelectedArticle.Name);
    }

    /// <summary>
    /// Opens the revision history of the currently selected article
    /// in the default web browser.
    /// </summary>
    [RelayCommand]
    private void OpenSelectedArticleHistory()
    {
        if (SelectedArticle is null)
        {
            return;
        }

        _session.Site.OpenPageHistoryInBrowser(
            SelectedArticle.Name);
    }

    /// <summary>
    /// Opens the talk page associated with the currently selected
    /// article in the default web browser.
    /// </summary>
    [RelayCommand]
    private void OpenSelectedArticleTalk()
    {
        if (SelectedArticle is null)
        {
            return;
        }

        _session.Site.OpenPageInBrowser(
            Tools.ConvertToTalk(SelectedArticle));
    }

    [RelayCommand]
    private void MoveArticlesToTop(
    IEnumerable<Article>? articles)
    {
        if (articles is null)
        {
            return;
        }

        List<Article> selectedArticles =
            articles
                .Where(Articles.Contains)
                .OrderBy(Articles.IndexOf)
                .ToList();

        if (selectedArticles.Count == 0)
        {
            return;
        }

        foreach (Article article in selectedArticles)
        {
            Articles.Remove(article);
        }

        for (int index = 0;
             index < selectedArticles.Count;
             index++)
        {
            Articles.Insert(
                index,
                selectedArticles[index]);
        }
    }

    [RelayCommand]
    private void MoveArticlesToBottom(
        IEnumerable<Article>? articles)
    {
        if (articles is null)
        {
            return;
        }

        List<Article> selectedArticles =
            articles
                .Where(Articles.Contains)
                .OrderBy(Articles.IndexOf)
                .ToList();

        if (selectedArticles.Count == 0)
        {
            return;
        }

        foreach (Article article in selectedArticles)
        {
            Articles.Remove(article);
        }

        foreach (Article article in selectedArticles)
        {
            Articles.Add(article);
        }
    }

    /// <summary>
    /// Converts the current article list to the corresponding talk pages.
    /// </summary>
    [RelayCommand]
    private void ConvertToTalkPages()
    {
        if (Articles.Count == 0)
        {
            return;
        }

        List<Article> convertedArticles =
            Tools.ConvertToTalk(
                Articles.ToList());

        Articles.Clear();

        foreach (Article article in convertedArticles)
        {
            Articles.Add(article);
        }
    }

    /// <summary>
    /// Converts talk pages in the current list to their corresponding
    /// non-talk pages.
    /// </summary>
    [RelayCommand]
    private void ConvertFromTalkPages()
    {
        if (Articles.Count == 0)
        {
            return;
        }

        List<Article> convertedArticles =
            Tools.ConvertFromTalk(
                Articles.ToList());

        Articles.Clear();

        foreach (Article article in convertedArticles)
        {
            Articles.Add(article);
        }
    }

    /// <summary>
    /// Sorts the current article list alphabetically by page title.
    /// </summary>
    [RelayCommand]
    private void SortAscending()
    {
        List<Article> sortedArticles =
            Articles
                .OrderBy(
                    article => article.Name,
                    StringComparer.CurrentCultureIgnoreCase)
                .ToList();

        Articles.Clear();

        foreach (Article article in sortedArticles)
        {
            Articles.Add(article);
        }
    }

    /// <summary>
    /// Sorts the current article list in reverse alphabetical order
    /// by page title.
    /// </summary>
    [RelayCommand]
    private void SortDescending()
    {
        List<Article> sortedArticles =
            Articles
                .OrderByDescending(
                    article => article.Name,
                    StringComparer.CurrentCultureIgnoreCase)
                .ToList();

        Articles.Clear();

        foreach (Article article in sortedArticles)
        {
            Articles.Add(article);
        }
    }

    public string GetArticleDisplayText(Article article)
    {
        ArgumentNullException.ThrowIfNull(article);

        if (!FormatDisplayTitles ||
            string.IsNullOrWhiteSpace(article.DisplayTitle))
        {
            return article.Name;
        }

        return article.DisplayTitle;
    }

    public void ReplaceArticles(
    IEnumerable<Article> articles)
    {
        ArgumentNullException.ThrowIfNull(articles);

        Article? selectedArticle = SelectedArticle;

        Articles.Clear();

        foreach (Article article in articles)
            Articles.Add(article);

        if (selectedArticle is not null)
        {
            SelectedArticle =
                Articles.FirstOrDefault(
                    article =>
                        string.Equals(
                            article.Name,
                            selectedArticle.Name,
                            StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// Restores the Make List state from preferences.
    /// </summary>
    public void LoadFromPreferences(UserPrefs preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        SourceText = preferences.List.ListSource;

        SelectedProvider = Providers.FirstOrDefault(
            provider => string.Equals(
                provider.GetType().Name,
                preferences.List.SelectedProvider,
                StringComparison.Ordinal));

        ReplaceArticles(preferences.List.ArticleList);
        SelectedArticle = null;
    }

    /// <summary>
    /// Copies the current Make List state into preferences.
    /// </summary>
    public void SaveToPreferences(UserPrefs preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        preferences.List.ListSource = SourceText;

        preferences.List.SelectedProvider =
            SelectedProvider?.GetType().Name
            ?? preferences.List.SelectedProvider;

        preferences.List.ArticleList =
            preferences.General.SaveArticleList
                ? Articles.ToList()
                : new List<Article>();
    }
}