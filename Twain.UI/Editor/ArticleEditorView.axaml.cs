using Avalonia.Controls;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Twain.Core.Alerts;
using Twain.Core.Editing;
using Twain.Core.Parse;
using Twain.Core.Parse.Wikilinks;
using Twain.UI.PasteMore;
using Twain.UI.Themes;

namespace Twain.UI.Editor;

/// <summary>
/// Displays the editable text of the active article document.
/// </summary>
/// <remarks>
/// Hosts the Monaco editor while retaining the existing pane, view-model,
/// and shared-document boundaries.
/// </remarks>
public partial class ArticleEditorView : UserControl
{
    private ArticleDocumentViewModel? _subscribedDocument;

    private ArticleEditorViewModel? _subscribedViewModel;

    private bool _updatingDocumentFromMonaco;

    private readonly PasteMoreConfiguration _pasteMore = new();

    private bool _monacoReady;

    /// <summary>
    /// Tracks the pending synchronization of document text
    /// to the Monaco editor.
    /// </summary>
    private Task _documentSynchronizationTask =
        Task.CompletedTask;

    /// <summary>
    /// Identifies the most recent wikilink decoration request.
    /// Prevents superseded requests from applying stale decorations.
    /// </summary>
    private long _wikilinkDecorationGeneration;

    /// <summary>
    /// Initializes the article editor view.
    /// </summary>
    public ArticleEditorView()
    {
        InitializeComponent();

        EditorWebView.AdapterCreated +=
            EditorWebView_AdapterCreated;

        EditorWebView.WebMessageReceived +=
            EditorWebView_WebMessageReceived;

        EditToolbar.FormattingRequested +=
            EditToolbar_FormattingRequested;

        EditorSearch.SearchRequested +=
            EditorSearch_SearchRequested;

        AttachedToVisualTree += ArticleEditorView_AttachedToVisualTree;
        DetachedFromVisualTree += ArticleEditorView_DetachedFromVisualTree;
    }

    /// <summary>
    /// Subscribes to application theme changes while the editor is displayed.
    /// </summary>
    private void ArticleEditorView_AttachedToVisualTree(
        object? sender,
        Avalonia.VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.ThemeChanged -= ThemeManager_ThemeChanged;
        ThemeManager.ThemeChanged += ThemeManager_ThemeChanged;

        _ = ApplyMonacoThemeAsync();
    }

    /// <summary>
    /// Stops listening for theme changes when the editor is detached.
    /// </summary>
    private void ArticleEditorView_DetachedFromVisualTree(
        object? sender,
        Avalonia.VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.ThemeChanged -= ThemeManager_ThemeChanged;
    }

    /// <summary>
    /// Updates Monaco when Twain's application theme changes.
    /// </summary>
    private void ThemeManager_ThemeChanged(
        object? sender,
        EventArgs e)
    {
        _ = ApplyMonacoThemeAsync();
    }

    /// <summary>
    /// Applies Twain's current theme to Monaco without reloading the editor.
    /// </summary>
    private async Task ApplyMonacoThemeAsync()
    {
        if (!_monacoReady)
        {
            return;
        }

        string themeJson =
            JsonSerializer.Serialize(
                ThemeManager.CurrentTheme.ToString());

        await EditorWebView.InvokeScript(
            $"window.twainEditor.setTheme({themeJson});");
    }

    /// <summary>
    /// Executes a formatting action requested by the Edit Bar.
    /// </summary>
    private async void EditToolbar_FormattingRequested(
        object? sender,
        string actionId)
    {
        await RunEditorActionAsync(actionId);
    }

    /// <summary>
    /// Executes a search action requested by the editor search controls.
    /// </summary>
    private async void EditorSearch_SearchRequested(
        object? sender,
        string actionId)
    {
        await RunEditorActionAsync(actionId);
    }

    /// <summary>
    /// Executes the specified action in the active Monaco editor.
    /// </summary>
    private async Task RunEditorActionAsync(string actionId)
    {
        if (!_monacoReady ||
            string.IsNullOrWhiteSpace(actionId))
        {
            return;
        }

        string actionJson =
            JsonSerializer.Serialize(actionId);

        await EditorWebView.InvokeScript(
            $"window.twainEditor.runEditorAction({actionJson});");
    }

    /// <summary>
    /// Loads Monaco after the native web view adapter has been initialized.
    /// </summary>
    private void EditorWebView_AdapterCreated(
        object? sender,
        WebViewAdapterEventArgs e)
    {
        EditorWebView.AdapterCreated -=
            EditorWebView_AdapterCreated;

        LoadMonacoEditor();
    }

    /// <summary>
    /// Loads the bundled Monaco editor shell into the native web view.
    /// </summary>
    private void LoadMonacoEditor()
    {
        string editorPath =
            Path.Combine(
                AppContext.BaseDirectory,
                "Monaco",
                "MonacoEditor.html");

        Uri editorUri =
            new Uri(
                editorPath,
                UriKind.Absolute);

        EditorWebView.Navigate(editorUri);
    }

    /// <summary>
    /// Handles messages sent from the Monaco editor.
    /// </summary>
    private async void EditorWebView_WebMessageReceived(
        object? sender,
        WebMessageReceivedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(e.Body))
        {
            return;
        }

        using JsonDocument message =
            JsonDocument.Parse(e.Body);

        string? messageType =
            message.RootElement
                .GetProperty("type")
                .GetString();

        if (messageType == "ready")
        {
            _monacoReady = true;

            _documentSynchronizationTask =
                LoadDocumentTextAsync();

            await _documentSynchronizationTask;
            await ApplyEditorAppearanceAsync();
            await ApplyMonacoThemeAsync();

            return;
        }

        if (messageType == "configurePasteMore")
        {
            await ConfigurePasteMoreAsync();

            return;
        }

        if (messageType == "saveTextToFile")
        {
            await SaveTextToFileAsync();
            return;
        }

        if (messageType == "removeExcessWhitespace")
        {
            if (DataContext is ArticleEditorViewModel)
            {
                string originalText =
                    message.RootElement
                        .GetProperty("text")
                        .GetString()
                    ?? string.Empty;

                // The legacy parser expects CRLF line endings.
                string normalizedText = originalText
                    .Replace("\r\n", "\n")
                    .Replace("\r", "\n")
                    .Replace("\n", "\r\n");

                string processedText =
                    Parsers.RemoveExcessWhitespace(normalizedText);

                // Monaco uses LF line endings.
                processedText = processedText
                    .Replace("\r\n", "\n");

                string originalJson =
                    JsonSerializer.Serialize(originalText);

                string processedJson =
                    JsonSerializer.Serialize(processedText);

                await EditorWebView.InvokeScript(
                    $"window.twainEditor.applyProcessedText({originalJson}, {processedJson});");
            }

            return;
        }

        if (messageType == "unicodify")
        {
            string originalText =
                message.RootElement
                    .GetProperty("text")
                    .GetString()
                ?? string.Empty;

            int startLine =
                message.RootElement.GetProperty("startLine").GetInt32();

            int startColumn =
                message.RootElement.GetProperty("startColumn").GetInt32();

            int endLine =
                message.RootElement.GetProperty("endLine").GetInt32();

            int endColumn =
                message.RootElement.GetProperty("endColumn").GetInt32();

            Parsers parser = new();

            string processedText =
                parser.Unicodify(originalText);

            string originalJson =
                JsonSerializer.Serialize(originalText);

            string processedJson =
                JsonSerializer.Serialize(processedText);

            await EditorWebView.InvokeScript(
                $"window.twainEditor.applyProcessedSelection(" +
                $"{originalJson}, {processedJson}, " +
                $"{startLine}, {startColumn}, {endLine}, {endColumn});");

            return;
        }

        if (messageType == "textChanged" &&
            DataContext is ArticleEditorViewModel viewModel)
        {
            string text =
                message.RootElement
                    .GetProperty("text")
                    .GetString()
                ?? string.Empty;

            _updatingDocumentFromMonaco = true;

            try
            {
                viewModel.Document.CurrentText = text;
            }
            finally
            {
                _updatingDocumentFromMonaco = false;
            }
        }
    }

    /// <summary>
    /// Applies the shared editor appearance preferences to Monaco.
    /// </summary>
    private async Task ApplyEditorAppearanceAsync()
    {
        if (!_monacoReady ||
            DataContext is not ArticleEditorViewModel viewModel ||
            viewModel.Preferences is null)
        {
            return;
        }

        var general = viewModel.Preferences.General;

        var appearance = new
        {
            fontFamily = general.TextBoxFont,
            fontSize = general.TextBoxSize,
            wordWrap = general.WordWrap,
            lineNumbers = general.EditorLineNumbers,
            syntaxHighlighting = general.syntaxHighlightEditBox
        };

        string json = JsonSerializer.Serialize(appearance);

        System.Diagnostics.Debug.WriteLine($"Monaco appearance: {json}");

        await EditorWebView.InvokeScript(
            $"window.twainEditor.setAppearance({json});");
    }

    /// <summary>
    /// Loads the current document text into Monaco.
    /// </summary>
    private async Task LoadDocumentTextAsync()
    {
        if (!_monacoReady ||
            DataContext is not ArticleEditorViewModel viewModel)
        {
            return;
        }

        string jsonText =
            JsonSerializer.Serialize(
                viewModel.Document.CurrentText);

        bool focusAtEnd =
            viewModel.Preferences?.General.FocusAtEndOfEditBox == true;

        string focusAtEndJson =
            JsonSerializer.Serialize(focusAtEnd);

        await EditorWebView.InvokeScript(
            $"window.twainEditor.setText({jsonText}, {focusAtEndJson});");
    }

    /// <summary>
    /// Selects the specified range of article text in the Monaco editor.
    /// </summary>
    /// <param name="start">
    /// The zero-based character offset at which the selection begins.
    /// </param>
    /// <param name="length">
    /// The number of characters to select.
    /// </param>
    public async Task SelectTextAsync(
        int start,
        int length)
    {
        if (start < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(start));
        }

        if (length < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(length));
        }

        await EditorWebView.InvokeScript(
            $"window.twainEditor.selectText({start}, {length});");
    }


    /// <summary>
    /// Navigates to an article issue and selects its text.
    /// </summary>
    /// <param name="offset">
    /// The zero-based character offset of the issue.
    /// </param>
    /// <param name="length">
    /// The number of characters to select.
    /// </param>
    public async Task NavigateToIssueAsync(
        int offset,
        int length)
    {
        if (DataContext is not ArticleEditorViewModel viewModel)
        {
            return;
        }

        string articleText = viewModel.Document.CurrentText;

        if (offset < 0 || offset >= articleText.Length)
        {
            return;
        }

        int selectionLength = Math.Clamp(
            length,
            1,
            articleText.Length - offset);

        await SelectTextAsync(offset, selectionLength);
    }

    /// <summary>
    /// Displays diagnostic markers for the evaluated article text.
    /// </summary>
    public async Task SetArticleAlertMarkersAsync(
        string evaluatedText,
        IReadOnlyList<ArticleAlertMarker> markers)
    {
        ArgumentNullException.ThrowIfNull(evaluatedText);
        ArgumentNullException.ThrowIfNull(markers);

        if (!_monacoReady)
        {
            return;
        }

        // Wait until the current document has been loaded.
        await _documentSynchronizationTask;

        if (DataContext is not ArticleEditorViewModel viewModel ||
            !string.Equals(
                evaluatedText,
                viewModel.Document.CurrentText,
                StringComparison.Ordinal))
        {
            return;
        }

        string textJson =
            JsonSerializer.Serialize(evaluatedText);

        string markersJson =
            JsonSerializer.Serialize(
                markers.Select(marker => new
                {
                    alertId = (int)marker.AlertId,
                    severity = (int)marker.Severity,
                    message = marker.Message,
                    offset = marker.Offset,
                    length = marker.Length
                }));

        await EditorWebView.InvokeScript(
            $"window.twainEditor.setArticleAlertMarkers(" +
            $"{textJson}, {markersJson});");
    }

    /// <summary>
    /// Clears diagnostic markers associated with article alerts.
    /// </summary>
    public async Task ClearArticleAlertMarkersAsync()
    {
        if (!_monacoReady)
        {
            return;
        }

        await EditorWebView.InvokeScript(
            "window.twainEditor.clearArticleAlertMarkers();");
    }

    /// <summary>
    /// Displays enabled wikilink decoration categories
    /// using the current article analysis.
    /// </summary>
    public async Task SetWikilinkDecorationsAsync(
        ArticleWikilinkAnalysis analysis)
    {
        ArgumentNullException.ThrowIfNull(analysis);

        long decorationGeneration =
            ++_wikilinkDecorationGeneration;

        if (!_monacoReady)
        {
            return;
        }

        await _documentSynchronizationTask;

        if (decorationGeneration != _wikilinkDecorationGeneration ||
            DataContext is not ArticleEditorViewModel viewModel ||
            viewModel.Preferences is null ||
            !analysis.MatchesArticleText(
                viewModel.Document.CurrentText))
        {
            return;
        }

        var general = viewModel.Preferences.General;

        string textJson =
            JsonSerializer.Serialize(analysis.OriginalText);

        string wikilinksJson =
            JsonSerializer.Serialize(
                analysis.Results
                    .Where(result =>
                        (general.HighlightRedLinks &&
                         result.IsRedlink) ||
                        (general.HighlightNormalWikilinks &&
                         result.IsNormalWikilink) ||
                        (general.HighlightRedirects &&
                         result.IsRedirect))
                    .Select(result => new
                    {
                        offset = result.Occurrence.StartIndex,
                        length = result.Occurrence.Length,

                        kind = result.IsRedlink
                            ? "redlink"
                            : result.IsRedirect
                                ? "redirect"
                                : "normal",

                        hoverMessage =
                            BuildWikilinkHoverMessage(result)
                    }));

        await EditorWebView.InvokeScript(
            $"window.twainEditor.setWikilinkDecorations(" +
            $"{textJson}, {wikilinksJson});");
    }

    /// <summary>
    /// Builds contextual hover information for an analyzed
    /// wikilink occurrence.
    /// </summary>
    /// <remarks>
    /// Uses existing analysis results without performing
    /// additional destination resolution or API requests.
    /// </remarks>
    private static string BuildWikilinkHoverMessage(
        WikilinkAnalysisResult result)
    {
        string target = result.Occurrence.TargetTitle;

        if (result.IsRedlink)
        {
            return $"Destination page does not exist: {target}";
        }

        if (result.IsRedirect)
        {
            return BuildRedirectHoverMessage(result);
        }

        if (result.IsNormalWikilink)
        {
            return $"Existing page: {target}";
        }

        return $"Wikilink: {target}";
    }

    /// <summary>
    /// Builds contextual hover information for a redirect,
    /// including observed resolution problems.
    /// </summary>
    private static string BuildRedirectHoverMessage(
        WikilinkAnalysisResult result)
    {
        List<string> lines = new()
    {
        $"Redirect: {result.Occurrence.TargetTitle}"
    };

        string? destination = result.Resolution?.FullTarget;

        if (!string.IsNullOrWhiteSpace(destination))
        {
            lines.Add(
                result.IsResolved
                    ? $"Destination: {destination}"
                    : $"Observed target: {destination}");
        }

        if (result.IsMultipleLevelRedirect)
        {
            lines.Add($"Redirect steps: {result.RedirectCount}");
        }

        if (result.IsBrokenRedirect)
        {
            lines.Add("Warning: Destination page does not exist.");
        }

        if (result.IsCircularRedirect)
        {
            lines.Add("Warning: Circular redirect detected.");
        }

        if (result.IsInvalidDestination)
        {
            lines.Add("Warning: Invalid destination title.");
        }

        if (result.IsCrossNamespaceRedirect)
        {
            lines.Add("Cross-namespace redirect.");
        }

        if (result.IsSectionRedirect)
        {
            lines.Add("Redirect targets a page section.");
        }

        if (result.HasAmbiguousFragment)
        {
            lines.Add("Warning: Conflicting section fragments.");
        }

        if (result.HasNamespaceConflict)
        {
            lines.Add("Warning: Conflicting namespace information.");
        }

        if (result.IsIncomplete || result.IsUnconfirmed)
        {
            lines.Add("Warning: Destination resolution is unconfirmed.");
        }

        if (result.IsInterwiki)
        {
            lines.Add("Interwiki destination.");
        }

        return string.Join("\n\n", lines);
    }

    /// <summary>
    /// Removes wikilink decorations from the article editor
    /// and invalidates pending decoration requests.
    /// </summary>
    private async Task ClearWikilinkDecorationsAsync()
    {
        _wikilinkDecorationGeneration++;

        if (!_monacoReady)
        {
            return;
        }

        await EditorWebView.InvokeScript(
            "window.twainEditor.clearWikilinkDecorations();");
    }

    /// <summary>
    /// Applies processed article text through Monaco's undoable
    /// replacement mechanism.
    /// </summary>
    public async Task ApplyProcessedTextAsync(
        string originalText,
        string processedText)
    {
        if (DataContext is not ArticleEditorViewModel viewModel)
            return;

        if (!string.Equals(
                viewModel.Document.CurrentText,
                originalText,
                StringComparison.Ordinal))
            return;

        if (string.Equals(
                originalText,
                processedText,
                StringComparison.Ordinal))
            return;

        string originalJson =
            JsonSerializer.Serialize(originalText);

        string processedJson =
            JsonSerializer.Serialize(processedText);

        await EditorWebView.InvokeScript(
            $"window.twainEditor.applyProcessedText({originalJson}, {processedJson});");
    }

    /// <summary>
    /// Gets the current zero-based caret offset in the Monaco editor.
    /// </summary>
    /// <returns>
    /// The current character offset within the article text.
    /// </returns>
    public async Task<int> GetCaretOffsetAsync()
    {
        string? result =
            await EditorWebView.InvokeScript(
                "window.twainEditor.getCaretOffset();");

        return int.TryParse(
            result,
            out int offset)
                ? offset
                : 0;
    }

    /// <summary>
    /// Updates document subscriptions and editor callbacks
    /// when the editor data context changes.
    /// </summary>
    protected override void OnDataContextChanged(
        EventArgs e)
    {
        _wikilinkDecorationGeneration++;

        if (_subscribedViewModel is not null)
        {
            if (_subscribedViewModel.SetWikilinkDecorationsRequested ==
                SetWikilinkDecorationsAsync)
            {
                _subscribedViewModel.SetWikilinkDecorationsRequested =
                    null;
            }

            if (_subscribedViewModel.ClearWikilinkDecorationsRequested ==
                ClearWikilinkDecorationsAsync)
            {
                _subscribedViewModel.ClearWikilinkDecorationsRequested =
                    null;
            }
        }

        if (_subscribedDocument is not null)
        {
            _subscribedDocument.PropertyChanged -=
                Document_PropertyChanged;
        }

        _subscribedDocument = null;
        _subscribedViewModel = null;

        if (DataContext is ArticleEditorViewModel viewModel)
        {
            _subscribedViewModel = viewModel;
            _subscribedDocument = viewModel.Document;

            _subscribedDocument.PropertyChanged +=
                Document_PropertyChanged;

            viewModel.GoToLineRequested =
                GoToLineAsync;

            viewModel.ApplyAppearanceRequested =
                ApplyEditorAppearanceAsync;

            viewModel.SetArticleAlertMarkersRequested =
                SetArticleAlertMarkersAsync;

            viewModel.ClearArticleAlertMarkersRequested =
                ClearArticleAlertMarkersAsync;

            viewModel.SetWikilinkDecorationsRequested =
                SetWikilinkDecorationsAsync;

            viewModel.ClearWikilinkDecorationsRequested =
                ClearWikilinkDecorationsAsync;
        }

        base.OnDataContextChanged(e);

        if (_monacoReady)
        {
            _documentSynchronizationTask =
                SynchronizeEditorContextAsync();
        }
    }

    /// <summary>
    /// Synchronizes Monaco with the current editor context
    /// after invalidating decorations from the previous context.
    /// </summary>
    private async Task SynchronizeEditorContextAsync()
    {
        try
        {
            await ClearWikilinkDecorationsAsync();

            await LoadDocumentTextAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Editor context synchronization failed: {ex}");
        }
    }

    /// <summary>
    /// Synchronizes document text changes to the Monaco editor
    /// and invalidates outdated wikilink decoration requests.
    /// </summary>
    private async void Document_PropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName !=
            nameof(ArticleDocumentViewModel.CurrentText))
        {
            return;
        }

        _wikilinkDecorationGeneration++;

        if (_updatingDocumentFromMonaco)
        {
            return;
        }

        _documentSynchronizationTask =
            LoadDocumentTextAsync();

        await _documentSynchronizationTask;
    }

    /// <summary>
    /// Moves the editor caret to the specified zero-based article line.
    /// </summary>
    /// <param name="line">
    /// The zero-based line number to navigate to.
    /// </param>
    public async Task GoToLineAsync(
        int line)
    {
        if (line < 0)
        {
            return;
        }

        await EditorWebView.InvokeScript(
            $"window.twainEditor.goToLine({line});");
    }

    /// <summary>
    /// Opens the Paste More configuration dialog and applies accepted changes.
    /// </summary>
    private async Task ConfigurePasteMoreAsync()
    {
        Window? owner =
            TopLevel.GetTopLevel(this) as Window;

        if (owner is null)
        {
            return;
        }

        ConfigurePasteMoreItemsWindow window =
            new(_pasteMore);

        bool accepted =
            await window.ShowDialog<bool>(owner);

        if (!accepted)
        {
            return;
        }

        _pasteMore.Replace(window.Items);

        string itemsJson =
            JsonSerializer.Serialize(_pasteMore.Items);

        await EditorWebView.InvokeScript(
            $"window.twainEditor.setPasteMoreItems({itemsJson})");
    }

    /// <summary>
    /// Shows or hides the Edit Bar.
    /// </summary>
    public void SetEditToolbarVisibility(bool visible)
    {
        EditToolbar.IsVisible = visible;
    }

    /// <summary>
    /// Applies the selected Edit Bar button display mode.
    /// </summary>
    public void SetEditToolbarDisplayMode(
        EditToolbarDisplayMode mode)
    {
        EditToolbar.SetDisplayMode(mode);
    }

    /// <summary>
    /// Saves the current article text to a local text file.
    /// </summary>
    private async Task SaveTextToFileAsync()
    {
        if (DataContext is not ArticleEditorViewModel viewModel)
        {
            return;
        }

        TopLevel? topLevel =
            TopLevel.GetTopLevel(this);

        if (topLevel is null)
        {
            return;
        }

        var file =
            await topLevel.StorageProvider.SaveFilePickerAsync(
                new Avalonia.Platform.Storage.FilePickerSaveOptions
                {
                    Title = "Save Article Text",
                    SuggestedFileName = "Article.txt",
                    DefaultExtension = "txt",
                    FileTypeChoices =
                    [
                        new Avalonia.Platform.Storage.FilePickerFileType(
                        "Text files")
                    {
                        Patterns = ["*.txt"]
                    }
                    ]
                });

        if (file is null)
        {
            return;
        }

        await using Stream stream =
            await file.OpenWriteAsync();

        await using StreamWriter writer =
            new(stream);

        await writer.WriteAsync(
            viewModel.Document.CurrentText);
    }
}