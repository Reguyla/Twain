namespace Twain.Core.Lists.Providers;

/// <summary>
/// Retrieves article titles by scraping line-based content from the body
/// of one or more HTML pages.
/// </summary>
public class HTMLPageScraperListProvider : IListProvider
{
    /// <inheritdoc />
    public virtual List<Article> MakeList(
        params string[] searchCriteria)
    {
        List<Article> list = new();

        foreach (string url in searchCriteria)
        {
            string urlBuilt =
                Uri.TryCreate(url, UriKind.Absolute, out Uri absoluteUri) &&
                (absoluteUri.Scheme == Uri.UriSchemeHttp ||
                 absoluteUri.Scheme == Uri.UriSchemeHttps)
                    ? absoluteUri.AbsoluteUri
                    : $"http://{url}";

            if (!WikiRegexes.UrlValidator.IsMatch(urlBuilt))
            {
                throw new ArgumentException(
                    $"URL \"{urlBuilt}\" is not valid.",
                    nameof(searchCriteria));
            }

            string pageBody = Tools.StringBetween(
                Tools.GetHTML(urlBuilt),
                "<body>",
                "</body>");

            string[] entries = pageBody.Split(
                new[] { "\r\n", "\n" },
                StringSplitOptions.RemoveEmptyEntries);

            foreach (string entry in entries)
            {
                if (entry.Length > 0 && CheckExtra(entry))
                {
                    list.Add(
                        new Article(
                            ModifyArticleName(entry)));
                }
            }
        }

        return list;
    }

    /// <summary>
    /// Determines whether a scraped entry should be included.
    /// </summary>
    /// <param name="entry">The scraped HTML entry to evaluate.</param>
    /// <returns>
    /// <c>true</c> if the entry should be included; otherwise, <c>false</c>.
    /// </returns>
    protected virtual bool CheckExtra(string entry) =>
        !entry.StartsWith(
            "<h1>",
            StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Converts a scraped HTML entry into an article title.
    /// </summary>
    /// <param name="title">The scraped title text.</param>
    /// <returns>The normalized article title.</returns>
    protected virtual string ModifyArticleName(string title)
    {
        Parse.Parsers parser = new();

        title = parser.Unicodify(title);
        title = title.Replace("&amp;", "&");
        title = title.Replace("&quot;", "\"");

        return title.Replace("<br />", string.Empty);
    }

    /// <inheritdoc />
    public virtual string DisplayText => "HTML Scraper";

    /// <inheritdoc />
    public virtual string UserInputTextBoxText => "URL:";

    /// <inheritdoc />
    public bool UserInputTextBoxEnabled => true;

    /// <inheritdoc />
    public void Selected()
    {
    }

    /// <inheritdoc />
    public bool RunOnSeparateThread => true;

    /// <inheritdoc />
    public virtual bool StripUrl => false;
}

/// <summary>
/// Retrieves article titles from an online CheckWiki output page.
/// </summary>
public class CheckWikiListProvider : HTMLPageScraperListProvider
{
    private static readonly Regex Apostrophe =
        new(
            @"&#0?39;|&#146;|&amp;#0?39;|&amp;#146;|[`’]",
            RegexOptions.Compiled);

    /// <inheritdoc />
    protected override bool CheckExtra(string entry) =>
        !entry.StartsWith(
            "<pre>",
            StringComparison.OrdinalIgnoreCase) &&
        !entry.EndsWith(
            "</pre>",
            StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    protected override string ModifyArticleName(string title)
    {
        title = Apostrophe.Replace(title, "'");
        title = title.Replace("&amp;", "&");
        title = title.Replace("&quot;", "\"");

        return title.Replace("<br />", string.Empty);
    }

    /// <inheritdoc />
    public override string DisplayText => "CheckWiki error";
}

/// <summary>
/// Retrieves article titles from a CheckWiki report selected by error number.
/// </summary>
public class CheckWikiWithNumberListProvider : CheckWikiListProvider
{
    /// <inheritdoc />
    public override List<Article> MakeList(
        params string[] searchCriteria)
    {
        List<Article> list = new();

        foreach (string errorNumber in searchCriteria)
        {
            string url =
                "https://checkwiki.toolforge.org/cgi-bin/checkwiki.cgi" +
                $"?project={WebUtility.UrlEncode(Variables.LangCode)}wiki" +
                $"&view=bots&id={WebUtility.UrlEncode(errorNumber)}" +
                "&offset=0";

            list.AddRange(
                base.MakeList(url));
        }

        return list;
    }

    /// <inheritdoc />
    public override string UserInputTextBoxText => "Error number:";

    /// <inheritdoc />
    public override string DisplayText =>
        "CheckWiki error (number)";
}

/// <summary>
/// Retrieves wiki article titles by scraping Google search results.
/// </summary>
/// <remarks>
/// This provider depends on Google's current HTML response structure and may
/// require maintenance when that structure changes.
/// </remarks>
public class GoogleSearchListProvider : IListProvider
{
    private static readonly Regex RegexGoogle =
        new(
            @"href\s*=\s*(?:""(?:/url\?q=)?(?<title>[^""]*)""|(?<title>\S+) class=l)",
            RegexOptions.IgnoreCase |
            RegexOptions.Compiled);

    /// <inheritdoc />
    public List<Article> MakeList(
        params string[] searchCriteria)
    {
        List<Article> list = new();

        foreach (string searchTerm in searchCriteria)
        {
            int start = 0;
            string encodedSearchTerm =
                WebUtility.UrlEncode(searchTerm);

            while (true)
            {
                string url =
                    "https://www.google.com/search" +
                    $"?q={encodedSearchTerm}+site:{Variables.URL}" +
                    $"&num=100&hl=en&lr=&start={start}" +
                    "&sa=N&filter=0";

                string googleText =
                    Tools.GetHTML(url, Encoding.Default);

                foreach (Match match in
                         RegexGoogle.Matches(googleText))
                {
                    string searchResult =
                        match.Groups["title"].Value;

                    int encodedParameterIndex =
                        searchResult.IndexOf(
                            "&amp;",
                            StringComparison.Ordinal);

                    if (encodedParameterIndex >= 0)
                    {
                        searchResult =
                            searchResult[..encodedParameterIndex];
                    }

                    string title =
                        Tools.GetTitleFromURL(searchResult);

                    if (string.IsNullOrEmpty(title))
                        continue;

                    // Some Google results are double encoded, so decode
                    // the title again before creating the article.
                    string decodedTitle =
                        Tools.WikiDecode(title);

                    decodedTitle = Regex.Replace(
                        decodedTitle,
                        @"\?\w+=.*",
                        string.Empty);

                    list.Add(
                        new Article(decodedTitle));
                }

                if (!googleText.Contains(
                        "img src=\"nav_next.gif\"",
                        StringComparison.Ordinal))
                {
                    break;
                }

                start += 100;
            }
        }

        return Tools.FilterSomeArticles(list);
    }

    /// <inheritdoc />
    public string DisplayText => "Google search";

    /// <inheritdoc />
    public string UserInputTextBoxText => "Google search:";

    /// <inheritdoc />
    public bool UserInputTextBoxEnabled => true;

    /// <inheritdoc />
    public void Selected()
    {
    }

    /// <inheritdoc />
    public bool RunOnSeparateThread => true;

    /// <inheritdoc />
    public virtual bool StripUrl => false;
}

/// <summary>
/// Retrieves article titles from one or more UTF-8 encoded text files.
/// </summary>
/// <remarks>
/// The class name retains the historic <c>UFT8</c> spelling for compatibility
/// with existing callers.
/// </remarks>
public class TextFileListProviderUFT8 : IListProvider
{
    private static readonly Regex RegexFromFile =
        new(
            "(^[a-z]{2,3}:)|(simple:)",
            RegexOptions.Compiled);

    private static readonly Regex LoadWikiLink =
        new(
            @"\[\[:?([^\|[\]]+)(?:\]\]|\|)",
            RegexOptions.Compiled);

    protected Encoding TargetEncoding = Encoding.UTF8;

    /// <summary>
    /// Creates an article list from the specified text files.
    /// </summary>
    /// <param name="fileNames">
    /// The text files to load.
    /// </param>
    /// <param name="validateTitles">
    /// <see langword="true"/> to validate article titles and extract wiki links;
    /// otherwise, each non-empty line is treated as an article title.
    /// </param>
    /// <returns>
    /// The articles loaded from the specified files.
    /// </returns>
    public List<Article> MakeList(
        IEnumerable<string> fileNames,
        bool validateTitles)
    {
        ArgumentNullException.ThrowIfNull(fileNames);

        List<Article> list = new();

        try
        {
            foreach (string fileName in fileNames)
            {
                string pageText =
                    File.ReadAllText(
                        fileName,
                        TargetEncoding);

                if (validateTitles)
                {
                    AddValidatedTitles(
                        list,
                        pageText);
                }
                else
                {
                    AddUnvalidatedLines(
                        list,
                        pageText);
                }
            }

            return list;
        }
        catch (Exception ex)
        {
            ErrorHandler.HandleException(ex);
            return list;
        }
    }

    /// <summary>
    /// Creates an article list from the supplied text-file paths
    /// with article title validation enabled.
    /// </summary>
    /// <param name="searchCriteria">
    /// The paths of the text files to load.
    /// </param>
    /// <returns>
    /// The articles loaded from the specified files.
    /// </returns>
    /// <remarks>
    /// File selection is the responsibility of the calling
    /// application. An empty collection of file paths produces
    /// an empty article list.
    ///
    /// Call the overload accepting a validation argument to
    /// load files without article title validation.
    /// </remarks>
    public List<Article> MakeList(
        params string[] searchCriteria)
    {
        return MakeList(
            searchCriteria,
            validateTitles: true);
    }

    private static void AddUnvalidatedLines(
        List<Article> list,
        string pageText)
    {
        IEnumerable<Article> articles =
            pageText
                .Split(
                    new[] { "\r\n", "\n" },
                    StringSplitOptions.RemoveEmptyEntries)
                .Select(line =>
                    new Article(
                        Tools.RemoveSyntax(
                            Tools.TurnFirstToUpper(
                                line.Trim()))));

        list.AddRange(articles);
    }

    private static void AddValidatedTitles(
        List<Article> list,
        string pageText)
    {
        if (LoadWikiLink.IsMatch(pageText))
        {
            IEnumerable<Article> linkedArticles =
                LoadWikiLink
                    .Matches(pageText)
                    .Cast<Match>()
                    .Select(match =>
                        match.Groups[1].Value)
                    .Where(title =>
                        !RegexFromFile.IsMatch(title) &&
                        !title.StartsWith(
                            "#",
                            StringComparison.Ordinal))
                    .Select(title =>
                        new Article(
                            Tools.RemoveSyntax(
                                Tools.TurnFirstToUpper(title))));

            list.AddRange(linkedArticles);
            return;
        }

        IEnumerable<Article> lineArticles =
            pageText
                .Split(
                    new[] { "\r\n", "\n" },
                    StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .Where(line =>
                    line.Length > 0 &&
                    Tools.IsValidTitle(line))
                .Select(line =>
                    new Article(
                        Tools.RemoveSyntax(
                            Tools.TurnFirstToUpper(line))));

        list.AddRange(lineArticles);
    }

    /// <inheritdoc />
    public virtual string DisplayText => "Text file (UTF-8)";

    /// <inheritdoc />
    public string UserInputTextBoxText => string.Empty;

    /// <inheritdoc />
    public bool UserInputTextBoxEnabled => false;

    /// <inheritdoc />
    public void Selected()
    {
    }

    /// <inheritdoc />
    public bool RunOnSeparateThread => false;

    /// <inheritdoc />
    public virtual bool StripUrl => false;
}

/// <summary>
/// Retrieves article titles from one or more Windows-1252 encoded text files.
/// </summary>
public class TextFileListProviderWindows1252
    : TextFileListProviderUFT8
{
    public TextFileListProviderWindows1252()
    {
        TargetEncoding =
            Encoding.GetEncoding("windows-1252");
    }

    /// <inheritdoc />
    public override string DisplayText =>
        "Text file (Windows 1252 / ANSI)";
}