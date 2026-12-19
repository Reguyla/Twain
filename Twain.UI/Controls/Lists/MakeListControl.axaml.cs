using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.Lists;
using Twain.Core.Lists.Providers;
using Twain.UI.Lists;
using Twain.UI.Lists.Providers;
using Twain.UI.ViewModels.Lists;

namespace Twain.UI.Controls.Lists;

public partial class MakeListControl : UserControl
{
    public MakeListControl()
    {
        InitializeComponent();

        DataContextChanged += MakeListControl_DataContextChanged;
    }

    /// <summary>
    /// Connects the article-list dialog requests to this control.
    /// </summary>
    private void MakeListControl_DataContextChanged(
        object? sender,
        EventArgs e)
    {
        if (DataContext is MakeListViewModel viewModel)
        {
            viewModel.ShowFilterRequested = ShowFilterDialog;

            viewModel.ShowSpecialPageDialogRequestedAsync =
                ShowSpecialPageDialogAsync;

            viewModel.ShowLevelNumberRequestedAsync =
                ShowLevelNumberDialogAsync;

            viewModel.ShowAdvancedRegexHtmlScraperRequestedAsync =
                ShowAdvancedRegexHtmlScraperDialogAsync;

            viewModel.ShowProtectionLevelRequestedAsync =
                ShowProtectionLevelDialogAsync;

            viewModel.SelectTextFilesRequestedAsync =
                SelectTextFilesAsync;
        }
    }

    /// <summary>
    /// Opens the existing article-list filtering dialog.
    /// </summary>
    private void ShowFilterDialog()
    {
        FilterMenuItem_Click(
            this,
            new Avalonia.Interactivity.RoutedEventArgs());
    }

    private void RemoveButton_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel)
            return;

        Article[] selectedArticles =
            ArticleListBox.SelectedItems?
                .OfType<Article>()
                .ToArray()
            ?? [];

        if (selectedArticles.Length == 0)
            return;

        viewModel.RemoveArticlesCommand.Execute(selectedArticles);
    }

    private void ArticleListBox_DoubleTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel ||
            viewModel.SelectedArticle is null)
        {
            return;
        }

        viewModel.OpenSelectedArticleCommand.Execute(null);
    }

    private async void ArticleListBox_KeyDown(
        object? sender,
        KeyEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel)
        {
            return;
        }

        if (e.KeyModifiers == KeyModifiers.Control)
        {
            switch (e.Key)
            {
                case Key.A:
                    ArticleListBox.SelectAll();
                    e.Handled = true;
                    return;

                case Key.C:
                    await CopySelectedArticlesAsync();
                    e.Handled = true;
                    return;

                case Key.X:
                    await CutSelectedArticlesAsync(viewModel);
                    e.Handled = true;
                    return;

                case Key.V:
                    await PasteArticlesAsync(viewModel);
                    e.Handled = true;
                    return;
            }
        }

        if (e.KeyModifiers == KeyModifiers.None &&
           e.Key == Key.Delete)
        {
            Article[] selectedArticles =
                GetSelectedArticles();

            if (selectedArticles.Length == 0)
            {
                return;
            }

            viewModel.RemoveArticlesCommand.Execute(
                selectedArticles);

            e.Handled = true;
            return;
        }

        if (viewModel.SelectedArticle is null ||
            e.KeyModifiers !=
                (KeyModifiers.Control | KeyModifiers.Shift))
        {
            return;
        }

        switch (e.Key)
        {
            case Key.P:
                viewModel.OpenSelectedArticleCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.H:
                viewModel.OpenSelectedArticleHistoryCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.T:
                viewModel.OpenSelectedArticleTalkCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }

    private Article[] GetSelectedArticles()
    {
        return ArticleListBox.SelectedItems?
            .OfType<Article>()
            .ToArray()
            ?? [];
    }

    private async Task<bool> CopySelectedArticlesAsync()
    {
        Article[] selectedArticles =
            GetSelectedArticles();

        if (selectedArticles.Length == 0)
        {
            return false;
        }

        TopLevel? topLevel =
            TopLevel.GetTopLevel(this);

        if (topLevel?.Clipboard is null)
        {
            return false;
        }

        string text =
            string.Join(
                Environment.NewLine,
                selectedArticles.Select(
                    article => article.Name));

        await topLevel.Clipboard.SetTextAsync(text);

        return true;
    }

    private async Task PasteArticlesAsync(
        MakeListViewModel viewModel)
    {
        TopLevel? topLevel =
            TopLevel.GetTopLevel(this);

        if (topLevel?.Clipboard is null)
        {
            return;
        }

        string? text =
            await topLevel.Clipboard.TryGetTextAsync();

        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        string[] titles =
            text.Split(
                ['\r', '\n'],
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

        viewModel.AddArticleTitles(
            titles);
    }

    private async Task CutSelectedArticlesAsync(
        MakeListViewModel viewModel)
    {
        Article[] selectedArticles =
            GetSelectedArticles();

        if (selectedArticles.Length == 0)
        {
            return;
        }

        if (!await CopySelectedArticlesAsync())
        {
            return;
        }

        viewModel.RemoveArticlesCommand.Execute(
            selectedArticles);
    }

    private async void CutMenuItem_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel)
        {
            return;
        }

        await CutSelectedArticlesAsync(
            viewModel);
    }

    private async void CopyMenuItem_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        await CopySelectedArticlesAsync();
    }

    private async void PasteMenuItem_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel)
        {
            return;
        }

        await PasteArticlesAsync(
            viewModel);
    }

    private void SelectAllMenuItem_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        ArticleListBox.SelectAll();
    }

    private void RemoveMenuItem_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel)
        {
            return;
        }

        Article[] selectedArticles =
            GetSelectedArticles();

        if (selectedArticles.Length == 0)
        {
            return;
        }

        viewModel.RemoveArticlesCommand.Execute(
            selectedArticles);
    }

    private void MoveToTopMenuItem_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel)
        {
            return;
        }

        Article[] selectedArticles =
            GetSelectedArticles();

        if (selectedArticles.Length == 0)
        {
            return;
        }

        viewModel.MoveArticlesToTopCommand.Execute(
            selectedArticles);
    }

    private void MoveToBottomMenuItem_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel)
        {
            return;
        }

        Article[] selectedArticles =
            GetSelectedArticles();

        if (selectedArticles.Length == 0)
        {
            return;
        }

        viewModel.MoveArticlesToBottomCommand.Execute(
            selectedArticles);
    }

    private async void SaveListMenuItem_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel ||
            viewModel.Articles.Count == 0)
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
                    Title = "Save Article List",
                    SuggestedFileName = "ArticleList.txt",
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

        foreach (Article article in viewModel.Articles)
        {
            await writer.WriteLineAsync(article.Name);
        }
    }

    private async void AddSelectedFromProviderMenuItem_Click(
        object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel ||
            sender is not MenuItem menuItem ||
            menuItem.DataContext is not IListProvider provider)
        {
            return;
        }

        Article[] selectedArticles =
            GetSelectedArticles();

        if (selectedArticles.Length == 0)
            return;

        await viewModel.AddFromSelectedArticlesAsync(
            provider,
            selectedArticles);
    }

    private async Task<SpecialPageListService.DialogSelection?>
    ShowSpecialPageDialogAsync(
        SpecialPageListService.DialogRequest request)
    {
        Window? owner = TopLevel.GetTopLevel(this) as Window;

        if (owner is null)
        {
            return null;
        }

        SpecialPageListProviderWindow dialog = new(request);

        bool accepted = await dialog.ShowDialog<bool>(owner);

        return accepted
            ? dialog.CreateSelection()
            : null;
    }

    /// <summary>
    /// Displays the numeric selection dialog for category recursion
    /// depth or user contribution count.
    /// </summary>
    /// <param name="edits">
    /// Whether the dialog requests a contribution count rather than
    /// a category recursion depth.
    /// </param>
    /// <param name="max">
    /// The maximum permitted numeric value.
    /// </param>
    /// <returns>
    /// The selected numeric value, or null when cancelled.
    /// </returns>
    private async Task<int?> ShowLevelNumberDialogAsync(
        bool edits,
        int max)
    {
        Window? owner = TopLevel.GetTopLevel(this) as Window;

        if (owner is null)
        {
            return null;
        }

        LevelNumberWindow dialog = new(edits, max);

        bool accepted = await dialog.ShowDialog<bool>(owner);

        return accepted
            ? dialog.Levels
            : null;
    }

    /// <summary>
    /// Displays the Advanced Regex HTML Scraper configuration dialog.
    /// </summary>
    /// <param name="settings">
    /// The previously accepted scraper settings, if available.
    /// </param>
    /// <returns>
    /// The selected scraper settings, or null when cancelled
    /// or no owner window is available.
    /// </returns>
    private async Task<AdvancedRegexHtmlScraper.ScraperSettings?>
        ShowAdvancedRegexHtmlScraperDialogAsync(
            AdvancedRegexHtmlScraper.ScraperSettings? settings)
    {
        Window? owner = TopLevel.GetTopLevel(this) as Window;

        if (owner is null)
        {
            return null;
        }

        AdvancedRegexHtmlScraperWindow dialog =
            new(settings);

        bool accepted =
            await dialog.ShowDialog<bool>(owner);

        return accepted
            ? dialog.CreateSettings()
            : null;
    }

    /// <summary>
    /// Opens a file picker for selecting one or more local
    /// article-list files.
    /// </summary>
    /// <returns>
    /// The selected local file paths, or null when no files
    /// are selected or the file picker is unavailable.
    /// </returns>
    private async Task<string[]?> SelectTextFilesAsync()
    {
        TopLevel? topLevel = TopLevel.GetTopLevel(this);

        if (topLevel is null ||
            !topLevel.StorageProvider.CanOpen)
        {
            return null;
        }

        IReadOnlyList<IStorageFile> files =
            await topLevel.StorageProvider.OpenFilePickerAsync(
                new FilePickerOpenOptions
                {
                    Title = "Open article list",
                    AllowMultiple = true,
                    FileTypeFilter =
                    [
                        new FilePickerFileType("Text files")
                    {
                        Patterns = ["*.txt"]
                    },
                    FilePickerFileTypes.All
                    ]
                });

        if (files.Count == 0)
            return null;

        List<string> fileNames = new();

        foreach (IStorageFile file in files)
        {
            string? fileName = file.TryGetLocalPath();

            if (!string.IsNullOrEmpty(fileName))
            {
                fileNames.Add(fileName);
            }
        }

        return fileNames.Count > 0
            ? fileNames.ToArray()
            : null;
    }

    /// <summary>
    /// Displays the protection type and level selection dialog.
    /// </summary>
    /// <returns>
    /// The selected protection type and level, or null when
    /// cancelled or no owner window is available.
    /// </returns>
    private async Task<(string Type, string Level)?>
        ShowProtectionLevelDialogAsync()
    {
        Window? owner = TopLevel.GetTopLevel(this) as Window;

        if (owner is null)
        {
            return null;
        }

        ProtectionLevelWindow dialog = new();

        bool accepted =
            await dialog.ShowDialog<bool>(owner);

        if (!accepted ||
            string.IsNullOrEmpty(dialog.Type) ||
            string.IsNullOrEmpty(dialog.Level))
        {
            return null;
        }

        return (dialog.Type, dialog.Level);
    }

    private async void FilterMenuItem_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MakeListViewModel viewModel ||
            viewModel.Articles.Count < 2)
        {
            return;
        }

        ArticleListFilterConfiguration configuration = new();

        ListFilterWindow window =
            new(configuration);

        if (TopLevel.GetTopLevel(this) is not Window owner)
            return;

        bool applied =
            await window.ShowDialog<bool>(owner);

        if (!applied)
            return;

        List<Article> comparisonArticles =
            configuration.ComparisonArticleTitles
                .Select(title => new Article(title))
                .ToList();

        List<Article> filteredArticles =
            ArticleListFilterProcessor.Apply(
                viewModel.Articles,
                comparisonArticles,
                configuration.NamespaceIds,
                configuration.ContainsText,
                configuration.DoesNotContainText,
                configuration.FilterTitlesThatContain &&
                    !string.IsNullOrEmpty(configuration.ContainsText),
                configuration.FilterTitlesThatDoNotContain &&
                    !string.IsNullOrEmpty(configuration.DoesNotContainText),
                configuration.UseRegex,
                configuration.RemoveDuplicates,
                configuration.ComparisonArticleTitles.Count > 0,
                configuration.ComparisonOperation,
                configuration.SortAscending);

        viewModel.ReplaceArticles(filteredArticles);
    }
}