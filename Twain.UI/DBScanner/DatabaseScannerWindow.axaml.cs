using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.DBScanner;
using Twain.Core.Lists;
using Twain.UI.Lists;
using Twain.UI.ViewModels.Workspaces;

namespace Twain.UI.DBScanner;

/// <summary>
/// Provides the user interface for scanning MediaWiki XML database dumps.
/// </summary>
public partial class DatabaseScannerWindow : Window
{
    private MainProcess? _mainProcess;
    private bool _busy;
    private WorkspaceViewModel? _workspace;
    private string? _resultsBaseUrl;
    private bool _closeRequested;
    private readonly ObservableCollection<string> _results = new();

    private readonly DispatcherTimer _progressTimer;

    private readonly ArticleListFilterConfiguration _filterConfiguration =
        new();

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseScannerWindow"/> class.
    /// </summary>
    public DatabaseScannerWindow()
    {
        InitializeComponent();
        ResultsListBox.ItemsSource = _results;
        Closing += (_, e) =>
        {
            if (_mainProcess is null && !_busy) return;
            e.Cancel = true;
            _closeRequested = true;
            RequestCancellation();
        };

        LengthComparisonComboBox.SelectionChanged +=
            LengthComparisonComboBox_SelectionChanged;

        LinksComparisonComboBox.SelectionChanged +=
            LinksComparisonComboBox_SelectionChanged;

        WordsComparisonComboBox.SelectionChanged +=
            WordsComparisonComboBox_SelectionChanged;

        _progressTimer =
            new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };

        _progressTimer.Tick += ProgressTimer_Tick;
    }

    public DatabaseScannerWindow(WorkspaceViewModel workspace) : this()
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
    }

    private bool ResultsMatchActiveWiki()
    {
        return _workspace is not null &&
            Uri.TryCreate(_resultsBaseUrl, UriKind.Absolute, out Uri? dump) &&
            Uri.TryCreate(_workspace.Session.Editor.URL, UriKind.Absolute, out Uri? active) &&
            string.Equals(dump.Authority, active.Authority, StringComparison.OrdinalIgnoreCase);
    }

    private void TransferResults(IEnumerable<string> titles)
    {
        if (_busy || _mainProcess is not null) return;
        string[] selected = titles.ToArray();
        if (selected.Length == 0)
        {
            ScanStatusTextBlock.Text = "There are no articles to transfer. Select or scan articles first.";
            return;
        }
        if (_workspace is null || !ResultsMatchActiveWiki())
        {
            ScanStatusTextBlock.Text = "Cannot transfer results: the dump wiki does not match the active wiki, or its identity is unknown.";
            return;
        }
        if (_workspace.Options.IsProcessing || _workspace.MakeList.IsBusy)
        {
            ScanStatusTextBlock.Text = "Stop article processing or list generation before transferring results.";
            return;
        }
        try
        {
            int before = _workspace.MakeList.ArticleCount;
            _workspace.MakeList.AddArticleTitles(selected);
            ScanStatusTextBlock.Text = $"Added {_workspace.MakeList.ArticleCount - before:N0} articles to the main article list.";
        }
        catch (Exception ex) { ScanStatusTextBlock.Text = $"Unable to transfer articles: {ex.Message}"; }
    }

    private void AddSelectedButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) =>
        TransferResults(ResultsListBox.SelectedItems?.OfType<string>() ?? Enumerable.Empty<string>());

    private void AddAllButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => TransferResults(_results);

    private void OpenSelectedButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        string[] titles = ResultsListBox.SelectedItems?.OfType<string>().ToArray() ?? Array.Empty<string>();
        if (titles.Length == 0) { ScanStatusTextBlock.Text = "Select articles to open."; return; }
        if (!ResultsMatchActiveWiki() || _workspace is null)
        { ScanStatusTextBlock.Text = "Cannot open articles: the dump wiki does not match the active wiki, or its identity is unknown."; return; }
        if (titles.Length > 10) { ScanStatusTextBlock.Text = "Select no more than 10 articles at a time to open in the browser."; return; }
        try { foreach (string title in titles) _workspace.Session.Site.OpenPageInBrowser(title); }
        catch (Exception ex) { ScanStatusTextBlock.Text = $"Unable to open articles: {ex.Message}"; }
    }

    private void OpenResource(string url)
    {
        try { Tools.OpenURLInBrowser(url); }
        catch (Exception ex) { ScanStatusTextBlock.Text = $"Unable to open link: {ex.Message}"; }
    }

    private void DumpDownloadsButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => OpenResource("https://dumps.wikimedia.org/");
    private void DumpHelpButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => OpenResource("https://www.mediawiki.org/wiki/Manual:DumpBackup.php");
    private void ScannerHelpButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => OpenResource("https://en.wikipedia.org/wiki/Wikipedia:AutoWikiBrowser/Database_Scanner");

    private void ProgressTimer_Tick(object? sender, EventArgs e)
    {
        if (_mainProcess is not MainProcess scanner) return;
        DrainOutputQueue(scanner, 2000);
        double progress = DatabaseScannerProcessor.CalculateProgress(
            scanner.MatchesFound, scanner.ResultLimit, scanner.PercentageComplete);
        ScanProgressBar.Value = Math.Min(99.9, progress * 100);
        double remaining = progress > 0.001 && progress < 1
            ? scanner.ElapsedTime.TotalSeconds * (1 - progress) / progress : 0;
        EstimatedTimeTextBlock.Text = !scanner.IsCancellationRequested && remaining > 0 && remaining < TimeSpan.MaxValue.TotalSeconds
            ? $"Estimated remaining: {TimeSpan.FromSeconds(remaining):g}" : string.Empty;
        ProgressTextBlock.Text = $"{ScanProgressBar.Value:0.0}%";
        ScanStatisticsTextBlock.Text = $"{scanner.ArticlesScanned:N0} scanned | {scanner.MatchesFound:N0} matches | {scanner.ElapsedTime:hh\\:mm\\:ss}";
    }

    private void ArticleContainsCheckBox_IsCheckedChanged(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        ArticleContainsTextBox.IsEnabled =
            ArticleContainsCheckBox.IsChecked == true;
    }

    private void ArticleDoesNotContainCheckBox_IsCheckedChanged(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        ArticleDoesNotContainTextBox.IsEnabled =
            ArticleDoesNotContainCheckBox.IsChecked == true;
    }

    private void ArticleRegexCheckBox_IsCheckedChanged(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        bool enabled =
            ArticleRegexCheckBox.IsChecked == true;

        ArticleSinglelineCheckBox.IsEnabled = enabled;
        ArticleMultilineCheckBox.IsEnabled = enabled;
    }

    private void TitleContainsCheckBox_IsCheckedChanged(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        TitleContainsTextBox.IsEnabled =
            TitleContainsCheckBox.IsChecked == true;
    }

    private void TitleDoesNotContainCheckBox_IsCheckedChanged(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        TitleDoesNotContainTextBox.IsEnabled =
            TitleDoesNotContainCheckBox.IsChecked == true;
    }

    private void SearchDatesCheckBox_IsCheckedChanged(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        bool enabled =
            SearchDatesCheckBox.IsChecked == true;

        DateFromPicker.IsEnabled = enabled;
        DateToPicker.IsEnabled = enabled;
    }

    private void LengthComparisonComboBox_SelectionChanged(
    object? sender,
    SelectionChangedEventArgs e)
    {
        LengthNumericUpDown.IsEnabled =
            LengthComparisonComboBox.SelectedIndex != 0;
    }

    private void LinksComparisonComboBox_SelectionChanged(
        object? sender,
        SelectionChangedEventArgs e)
    {
        LinksNumericUpDown.IsEnabled =
            LinksComparisonComboBox.SelectedIndex != 0;
    }

    private void WordsComparisonComboBox_SelectionChanged(
        object? sender,
        SelectionChangedEventArgs e)
    {
        WordsNumericUpDown.IsEnabled =
            WordsComparisonComboBox.SelectedIndex != 0;
    }

    private void CheckProtectionCheckBox_IsCheckedChanged(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        ProtectionControl.IsEnabled =
            CheckProtectionCheckBox.IsChecked == true;
    }

    private DatabaseScannerOptions CreateOptions()
    {
        return new DatabaseScannerOptions
        {
            FileName =
                DumpLocationTextBox.Text ?? string.Empty,

            StartFrom =
                StartFromTextBox.Text ?? string.Empty,

            IgnoreRedirects =
                IgnoreRedirectsCheckBox.IsChecked == true,

            IgnoreComments =
                IgnoreCommentsCheckBox.IsChecked == true,

            Priority =
                PriorityComboBox.SelectedIndex switch
                {
                    0 => ThreadPriority.Highest,
                    1 => ThreadPriority.AboveNormal,
                    3 => ThreadPriority.BelowNormal,
                    4 => ThreadPriority.Lowest,
                    _ => ThreadPriority.Normal
                },

            ResultLimit =
                (int)(ResultLimitNumericUpDown.Value ?? 30000),

            Namespaces =
                NamespacesControl.GetSelectedNamespaces(),

            TitleContainsEnabled =
                TitleContainsCheckBox.IsChecked == true,

            TitleContains =
                TitleContainsTextBox.Text ?? string.Empty,

            TitleDoesNotContainEnabled =
                TitleDoesNotContainCheckBox.IsChecked == true,

            TitleDoesNotContain =
                TitleDoesNotContainTextBox.Text ?? string.Empty,

            TitleRegex =
                TitleRegexCheckBox.IsChecked == true,

            TitleCaseSensitive =
                TitleCaseSensitiveCheckBox.IsChecked == true,

            ArticleContainsEnabled =
                ArticleContainsCheckBox.IsChecked == true,

            ArticleContains =
                ArticleContainsTextBox.Text ?? string.Empty,

            ArticleDoesNotContainEnabled =
                ArticleDoesNotContainCheckBox.IsChecked == true,

            ArticleDoesNotContain =
                ArticleDoesNotContainTextBox.Text ?? string.Empty,

            ArticleRegex =
                ArticleRegexCheckBox.IsChecked == true,

            ArticleCaseSensitive =
                ArticleCaseSensitiveCheckBox.IsChecked == true,

            ArticleRegexMultiline =
                ArticleMultilineCheckBox.IsChecked == true,

            ArticleRegexSingleline =
                ArticleSinglelineCheckBox.IsChecked == true,

            SearchDates =
                SearchDatesCheckBox.IsChecked == true,

            DateFrom =
               DateFromPicker.SelectedDate ?? DateTime.MinValue,

            DateTo =
               EndOfDay(DateToPicker.SelectedDate),

            CheckProtection =
                CheckProtectionCheckBox.IsChecked == true,

            EditProtectionLevel =
                ProtectionControl.EditProtectionLevel,

            MoveProtectionLevel =
                ProtectionControl.MoveProtectionLevel,

            LengthComparison =
                LengthComparisonComboBox.SelectedIndex,

            Length =
                (int)(LengthNumericUpDown.Value ?? 1000),

            LinkComparison =
                LinksComparisonComboBox.SelectedIndex,

            Links =
                (int)(LinksNumericUpDown.Value ?? 5),

            WordComparison =
                WordsComparisonComboBox.SelectedIndex,

            Words =
                (int)(WordsNumericUpDown.Value ?? 200),

            CheckBadLinks =
                BadLinksCheckBox.IsChecked == true,

            CheckNoBoldTitle =
                NoBoldTitleCheckBox.IsChecked == true,

            CheckCiteTemplateDates =
                CiteTemplateDatesCheckBox.IsChecked == true,

            CheckReorderReferences =
                ReorderReferencesCheckBox.IsChecked == true,

            CheckPeopleCategories =
                PeopleCategoriesCheckBox.IsChecked == true,

            CheckUnbalancedBrackets =
                UnbalancedBracketsCheckBox.IsChecked == true,

            CheckSimpleLinks =
                SimpleLinksCheckBox.IsChecked == true,

            CheckHtmlEntities =
                HtmlEntitiesCheckBox.IsChecked == true,

            CheckSectionErrors =
                SectionErrorsCheckBox.IsChecked == true,

            CheckUnbulletedLinks =
                UnbulletedLinksCheckBox.IsChecked == true,

            CheckTypos =
               TypoCheckBox.IsChecked == true,

            CheckMissingDefaultSort =
                MissingDefaultSortCheckBox.IsChecked == true
        };
    }

    private MainProcess CreateMainProcess(
    DatabaseScannerOptions options)
    {
        List<Scan> scanners =
            DatabaseScannerProcessor.CreateScanners(options);

        MainProcess mainProcess =
            new(
                scanners,
                options.FileName,
                options.Priority,
                options.IgnoreComments,
                options.StartFrom)
            {
                ResultLimit = options.ResultLimit,
                Message = false
            };

        return mainProcess;
    }

    private async void BrowseButton_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        StartButton.IsEnabled = false;
        try
        {
            IReadOnlyList<Avalonia.Platform.Storage.IStorageFile> files =
                await StorageProvider.OpenFilePickerAsync(
                    new Avalonia.Platform.Storage.FilePickerOpenOptions
                    {
                        Title = "Open MediaWiki XML database dump",
                        AllowMultiple = false,
                        FileTypeFilter =
                        [
                            new Avalonia.Platform.Storage.FilePickerFileType(
                            "XML database dump")
                        {
                            Patterns = ["*.xml"]
                        }
                        ]
                    });

            if (files.Count == 0)
                return;

            string? fileName =
                files[0].TryGetLocalPath();

            if (string.IsNullOrEmpty(fileName))
                throw new IOException("Select a local XML file.");

            FileInfo fileInfo =
                new(fileName);

            if (!fileInfo.Exists ||
                fileInfo.Length == 0)
            {
                throw new IOException("The selected dump is missing or empty.");
            }

            DatabaseDumpMetadata metadata =
                await Task.Run(() => DatabaseScannerProcessor.ReadDumpMetadata(fileName));
            DumpLocationTextBox.Text = fileName;
            ScanStatusTextBlock.Text = "Dump loaded.";
            if (Uri.TryCreate(metadata.BaseUrl, UriKind.Absolute, out Uri? uri) &&
                !string.Equals(uri.Host, Variables.Host, StringComparison.OrdinalIgnoreCase))
                ScanStatusTextBlock.Text = "Warning: dump project differs from the current wiki. Check namespace settings.";

            DumpSiteNameTextBox.Text =
                metadata.SiteName;

            DumpBaseUrlTextBox.Text =
                metadata.BaseUrl;

            DumpGeneratorTextBox.Text =
                metadata.Generator;

            DumpCaseTextBox.Text =
                metadata.Case;

        }
        catch (Exception ex)
        {
            ScanStatusTextBlock.Text = ex.Message;
        }
        finally
        {
            _busy = false;
            StartButton.IsEnabled = _mainProcess is null || !_mainProcess.IsCancellationRequested;
            if (_closeRequested && _mainProcess is null) Close();
        }
    }

    private void CompleteScan(MainProcess scanner, DatabaseScanResult result)
    {
        if (!ReferenceEquals(_mainProcess, scanner)) return;
        _progressTimer.Stop();
        EstimatedTimeTextBlock.Text = string.Empty;
        DrainOutputQueue(scanner);
        ScanStatisticsTextBlock.Text = $"{result.ArticlesScanned:N0} scanned | {result.MatchesFound:N0} matches | {result.ElapsedTime:hh\\:mm\\:ss}";
        if (result.IsSuccessful || result.Reason == DatabaseScanCompletionReason.StartArticleNotFound)
        {
            ScanProgressBar.Value = 100;
            ProgressTextBlock.Text = "100%";
        }
        ScanStatusTextBlock.Text = result.Reason switch
        {
            DatabaseScanCompletionReason.Completed => "Scan completed.",
            DatabaseScanCompletionReason.ResultLimitReached => "Result limit reached.",
            DatabaseScanCompletionReason.Cancelled => "Scan cancelled.",
            DatabaseScanCompletionReason.StartArticleNotFound => "Starting article not found.",
            _ => $"Scan failed: {result.Error?.Message}"
        };
        _mainProcess = null;
        scanner.Dispose();
        SetScanningState(false);
        if (_closeRequested) Close();
    }

    private void DrainOutputQueue(
        MainProcess scanner,
        int maximum = int.MaxValue)
    {
        for (int i = 0;
             i < maximum && scanner.OutputQueue.TryRemove(out string? title);
             i++)
        {
            _results.Add(title);
        }

        UpdateResultCount();
    }

    private void UpdateResultCount() => ResultCountTextBlock.Text = $"{_results.Count:N0} matches";

    private static DateTime EndOfDay(DateTime? date) => date is null || date.Value.Date == DateTime.MaxValue.Date
        ? DateTime.MaxValue : date.Value.Date.AddDays(1).AddTicks(-1);

    private void RequestCancellation()
    {
        if (_mainProcess is null) return;
        _mainProcess.RequestStop();
        StartButton.IsEnabled = false;
        ScanStatusTextBlock.Text = "Stopping scan...";
    }

    private void CloseButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Close();

    private void StartButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_mainProcess is not null) { RequestCancellation(); return; }
        if (_busy) return;
        MainProcess? scanner = null;
        try
        {
            DatabaseScannerOptions options = CreateOptions();
            if (string.IsNullOrWhiteSpace(options.FileName))
                throw new InvalidOperationException("Select a database dump first.");
            if (options.SearchDates && options.DateFrom > options.DateTo)
                throw new InvalidOperationException("The starting date must precede the ending date.");
            _busy = true;
            SetScanningState(true);
            StartButton.IsEnabled = false;
            ScanStatusTextBlock.Text = "Preparing scan...";
            scanner = CreateMainProcess(options);
            if (_closeRequested) { scanner.Dispose(); return; }
            _results.Clear();
            _resultsBaseUrl = DumpBaseUrlTextBox.Text;
            UpdateResultCount();
            WikiListTextBox.Text = string.Empty;
            ScanProgressBar.Value = 0;
            ProgressTextBlock.Text = "0%";
            ScanStatisticsTextBlock.Text = string.Empty;
            _mainProcess = scanner;
            MainProcess activeScanner = scanner;
            scanner.ScanCompleted += result => Dispatcher.UIThread.Post(() => CompleteScan(activeScanner, result));
            scanner.Start();
            ScannerTabs.SelectedIndex = ScannerTabs.ItemCount - 1;
            ScanStatusTextBlock.Text = "Scanning...";
            StartButton.IsEnabled = true;
            _progressTimer.Start();
        }
        catch (Exception ex)
        {
            _progressTimer.Stop();
            _mainProcess = null;
            scanner?.Dispose();
            ScanStatusTextBlock.Text = $"Unable to start scan: {ex.Message}";
        }
        finally
        {
            _busy = false;
            if (_mainProcess is null)
            {
                SetScanningState(false);
                if (_closeRequested) Close();
            }
        }
    }

    private void SetScanningState(bool isScanning)
    {
        foreach (TabItem tab in ScannerTabs.Items.OfType<TabItem>())
            if (tab.Content is Control content && tab.Header?.ToString() != "Results")
                content.IsEnabled = !isScanning;
        DumpLocationTextBox.IsEnabled = !isScanning;
        BrowseButton.IsEnabled = !isScanning;
        StartFromTextBox.IsEnabled = !isScanning;
        IgnoreRedirectsCheckBox.IsEnabled = !isScanning;
        PriorityComboBox.IsEnabled = !isScanning;
        ResultLimitNumericUpDown.IsEnabled = !isScanning;
        ResetButton.IsEnabled = FilterButton.IsEnabled = !isScanning;
        AddSelectedButton.IsEnabled = AddAllButton.IsEnabled = !isScanning;
        ClearResultsButton.IsEnabled = RemoveSelectedButton.IsEnabled = !isScanning;
        SaveResultsButton.IsEnabled = GenerateWikiListButton.IsEnabled = !isScanning;
        StartButton.Content = isScanning ? "Stop" : "Start";
        StartButton.IsEnabled = true;
    }

    private void ResetButton_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        ArticleContainsCheckBox.IsChecked = false;
        ArticleContainsTextBox.Text = string.Empty;

        ArticleDoesNotContainCheckBox.IsChecked = false;
        ArticleDoesNotContainTextBox.Text = string.Empty;

        ArticleRegexCheckBox.IsChecked = false;
        ArticleCaseSensitiveCheckBox.IsChecked = false;
        ArticleSinglelineCheckBox.IsChecked = false;
        ArticleMultilineCheckBox.IsChecked = false;

        TitleContainsCheckBox.IsChecked = false;
        TitleContainsTextBox.Text = string.Empty;

        TitleDoesNotContainCheckBox.IsChecked = false;
        TitleDoesNotContainTextBox.Text = string.Empty;

        TitleRegexCheckBox.IsChecked = false;
        TitleCaseSensitiveCheckBox.IsChecked = false;

        SearchDatesCheckBox.IsChecked = false;
        DateFromPicker.SelectedDate = null;
        DateToPicker.SelectedDate = null;

        CheckProtectionCheckBox.IsChecked = false;
        ProtectionControl.Reset();

        LengthComparisonComboBox.SelectedIndex = 0;
        LengthNumericUpDown.Value = 1000;

        LinksComparisonComboBox.SelectedIndex = 0;
        LinksNumericUpDown.Value = 5;

        WordsComparisonComboBox.SelectedIndex = 0;
        WordsNumericUpDown.Value = 200;

        NoBoldTitleCheckBox.IsChecked = false;
        PeopleCategoriesCheckBox.IsChecked = false;
        UnbalancedBracketsCheckBox.IsChecked = false;
        SimpleLinksCheckBox.IsChecked = false;
        ReorderReferencesCheckBox.IsChecked = false;
        BadLinksCheckBox.IsChecked = false;
        HtmlEntitiesCheckBox.IsChecked = false;
        SectionErrorsCheckBox.IsChecked = false;
        UnbulletedLinksCheckBox.IsChecked = false;
        CiteTemplateDatesCheckBox.IsChecked = false;
        TypoCheckBox.IsChecked = false;
        MissingDefaultSortCheckBox.IsChecked = false;

        NamespacesControl.Reset();

        WikiHeadingCheckBox.IsChecked = false;
        WikiHeadingSpacingNumericUpDown.Value = 25;
        WikiAlphabeticalHeaderCheckBox.IsChecked = false;
        WikiNumberedListCheckBox.IsChecked = true;

        WikiListTextBox.Text = string.Empty;

        StartFromTextBox.Text = string.Empty;
        IgnoreRedirectsCheckBox.IsChecked = true;
        IgnoreCommentsCheckBox.IsChecked = false;
        PriorityComboBox.SelectedIndex = 2;

        DumpLocationTextBox.Text = string.Empty;
        DumpSiteNameTextBox.Text = string.Empty;
        DumpBaseUrlTextBox.Text = string.Empty;
        DumpGeneratorTextBox.Text = string.Empty;
        DumpCaseTextBox.Text = string.Empty;

        ResultLimitNumericUpDown.Value = 30000;
    }

    private void ClearResultsButton_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        _results.Clear();

        ResultCountTextBlock.Text = "0 matches";
    }

    private async void SaveResultsButton_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        StartButton.IsEnabled = false;
        try
        {
            if (ResultsListBox.ItemCount == 0)
                return;

            Avalonia.Platform.Storage.IStorageFile? file =
                await StorageProvider.SaveFilePickerAsync(
                    new Avalonia.Platform.Storage.FilePickerSaveOptions
                    {
                        Title = "Save article list",
                        SuggestedFileName = "DatabaseScannerResults.txt",
                        DefaultExtension = "txt",
                        FileTypeChoices =
                        [
                            new Avalonia.Platform.Storage.FilePickerFileType(
                            "Text file")
                        {
                            Patterns = ["*.txt"]
                        }
                        ]
                    });

            if (file is null)
                return;

            string? fileName =
                file.TryGetLocalPath();

            if (string.IsNullOrEmpty(fileName))
                return;

            IEnumerable<string> results =
                ResultsListBox.Items
                    .OfType<string>();

            File.WriteAllLines(
                fileName,
                results);

        }
        catch (Exception ex)
        {
            ScanStatusTextBlock.Text = ex.Message;
        }
        finally
        {
            _busy = false;
            StartButton.IsEnabled = _mainProcess is null || !_mainProcess.IsCancellationRequested;
            if (_closeRequested && _mainProcess is null) Close();
        }
    }

    private void RemoveSelectedButton_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        List<object?> selectedItems =
            ResultsListBox.SelectedItems?
                .Cast<object?>()
                .ToList()
            ?? [];

        foreach (object? item in selectedItems)
        {
            if (item is string title) _results.Remove(title);
        }

        int matchCount =
            ResultsListBox.ItemCount;

        ResultCountTextBlock.Text =
            $"{matchCount} matches";
    }

    private async void CopySelectedButton_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        StartButton.IsEnabled = false;
        try
        {
            List<string> selectedItems =
                ResultsListBox.SelectedItems?
                    .OfType<string>()
                    .ToList()
                ?? [];

            if (selectedItems.Count == 0)
                return;

            string text =
                string.Join(
                    Environment.NewLine,
                    selectedItems);

            Avalonia.Input.Platform.IClipboard? clipboard =
                TopLevel.GetTopLevel(this)?.Clipboard;

            if (clipboard is null)
                return;

            await clipboard.SetTextAsync(text);

        }
        catch (Exception ex)
        {
            ScanStatusTextBlock.Text = ex.Message;
        }
        finally
        {
            _busy = false;
            StartButton.IsEnabled = _mainProcess is null || !_mainProcess.IsCancellationRequested;
            if (_closeRequested && _mainProcess is null) Close();
        }
    }

    private void GenerateWikiListButton_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        StartButton.IsEnabled = false;
        try
        {
            List<Article> articles =
                ResultsListBox.Items
                    .OfType<string>()
                    .Select(title => new Article(title))
                    .ToList();

            WikiListTextBox.Text =
                DatabaseScannerProcessor.CreateWikiList(
                    articles,
                    WikiNumberedListCheckBox.IsChecked == true,
                    WikiHeadingCheckBox.IsChecked == true,
                    (int)(WikiHeadingSpacingNumericUpDown.Value ?? 25),
                    WikiAlphabeticalHeaderCheckBox.IsChecked == true);

        }
        catch (Exception ex)
        {
            ScanStatusTextBlock.Text = ex.Message;
        }
        finally
        {
            _busy = false;
            StartButton.IsEnabled = _mainProcess is null || !_mainProcess.IsCancellationRequested;
            if (_closeRequested && _mainProcess is null) Close();
        }
    }

    private void WikiHeadingCheckBox_IsCheckedChanged(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        WikiHeadingSpacingNumericUpDown.IsEnabled =
            WikiHeadingCheckBox.IsChecked == true;
        if (WikiHeadingCheckBox.IsChecked == true && WikiAlphabeticalHeaderCheckBox is not null)
            WikiAlphabeticalHeaderCheckBox.IsChecked = false;
    }

    private void ClearWikiListButton_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        WikiListTextBox.Text = string.Empty;
    }

    private async void CopyWikiListButton_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        StartButton.IsEnabled = false;
        try
        {
            string text =
                WikiListTextBox.Text ?? string.Empty;

            if (string.IsNullOrEmpty(text))
                return;

            var clipboard =
                TopLevel.GetTopLevel(this)?.Clipboard;

            if (clipboard is null)
                return;

            await clipboard.SetTextAsync(text);

        }
        catch (Exception ex)
        {
            ScanStatusTextBlock.Text = ex.Message;
        }
        finally
        {
            _busy = false;
            StartButton.IsEnabled = _mainProcess is null || !_mainProcess.IsCancellationRequested;
            if (_closeRequested && _mainProcess is null) Close();
        }
    }

    private async void SaveWikiListButton_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        StartButton.IsEnabled = false;
        try
        {
            string text =
                WikiListTextBox.Text ?? string.Empty;

            if (string.IsNullOrEmpty(text))
                return;

            Avalonia.Platform.Storage.IStorageFile? file =
                await StorageProvider.SaveFilePickerAsync(
                    new Avalonia.Platform.Storage.FilePickerSaveOptions
                    {
                        Title = "Save wiki list",
                        SuggestedFileName = "DatabaseScannerWikiList.txt",
                        DefaultExtension = "txt",
                        FileTypeChoices =
                        [
                            new Avalonia.Platform.Storage.FilePickerFileType(
                            "Text file")
                        {
                            Patterns = ["*.txt"]
                        }
                        ]
                    });

            if (file is null)
                return;

            string? fileName =
                file.TryGetLocalPath();

            if (string.IsNullOrEmpty(fileName))
                return;

            await File.WriteAllTextAsync(
                fileName,
                text);

        }
        catch (Exception ex)
        {
            ScanStatusTextBlock.Text = ex.Message;
        }
        finally
        {
            _busy = false;
            StartButton.IsEnabled = _mainProcess is null || !_mainProcess.IsCancellationRequested;
            if (_closeRequested && _mainProcess is null) Close();
        }
    }

    private async void FilterButton_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        StartButton.IsEnabled = false;
        try
        {
            if (_results.Count == 0)
            {
                ScanStatusTextBlock.Text = "There are no articles to filter. Run a database scan first.";
                return;
            }

            ListFilterWindow filterWindow =
                new(_filterConfiguration);

            bool? result =
                await filterWindow.ShowDialog<bool?>(this);

            if (result != true)
                return;

            List<Article> articles =
                ResultsListBox.Items
                    .OfType<string>()
                    .Select(title => new Article(title))
                    .ToList();

            List<Article> comparisonArticles =
                _filterConfiguration.ComparisonArticleTitles
                    .Select(title => new Article(title))
                    .ToList();

            List<Article> filteredArticles =
                ArticleListFilterProcessor.Apply(
                    articles,
                    comparisonArticles,
                    _filterConfiguration.NamespaceIds,
                    _filterConfiguration.ContainsText,
                    _filterConfiguration.DoesNotContainText,
                    _filterConfiguration.FilterTitlesThatContain &&
                        !string.IsNullOrEmpty(_filterConfiguration.ContainsText),
                    _filterConfiguration.FilterTitlesThatDoNotContain &&
                        !string.IsNullOrEmpty(_filterConfiguration.DoesNotContainText),
                    _filterConfiguration.UseRegex,
                    _filterConfiguration.RemoveDuplicates,
                    comparisonArticles.Count > 0,
                    _filterConfiguration.ComparisonOperation,
                    _filterConfiguration.SortAscending);

            _results.Clear();
            foreach (Article article in filteredArticles) _results.Add(article.Name);
            WikiListTextBox.Text = string.Empty;

            ResultCountTextBlock.Text =
                $"{filteredArticles.Count} matches";

        }
        catch (Exception ex)
        {
            ScanStatusTextBlock.Text = ex.Message;
        }
        finally
        {
            _busy = false;
            StartButton.IsEnabled = _mainProcess is null || !_mainProcess.IsCancellationRequested;
            if (_closeRequested && _mainProcess is null) Close();
        }
    }

    private void WikiAlphabeticalHeaderCheckBox_IsCheckedChanged(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (WikiAlphabeticalHeaderCheckBox.IsChecked == true && WikiHeadingCheckBox is not null)
            WikiHeadingCheckBox.IsChecked = false;
    }
}
