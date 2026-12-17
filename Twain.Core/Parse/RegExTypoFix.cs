/*

Copyright (C) 2007 Martin Richards & Max Semenik

This program is free software; you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation; either version 2 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program; if not, write to the Free Software
Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
*/

using System.Threading;
using Twain.Core.Background;
using Twain.Core.Controls;

namespace Twain.Core.Parse;

/// <summary>
/// Interface for loading typo list
/// </summary>
public interface ITyposProvider
{
    /// <summary>
    /// Returns a list of RegExTypoFix rules
    /// </summary>
    /// <returns>Key is the find part, value is replace</returns>
    Dictionary<string, string> GetTypos();
}

/// <summary>
/// This is a default ITyposProvider implementation that downloads typos from
/// location specified in Variables.RetfPath
/// </summary>
public class TyposDownloader : ITyposProvider
{
    private static readonly Regex TypoRegex = new Regex("<(?:Typo)?\\s+(?:word=\"(.*?)\"\\s+)?find=\"(.*?)\"\\s+replace=\"(.*?)\"\\s*/?>", RegexOptions.Compiled);

    /// <summary>
    /// The standard English Wikipedia regex typo list URL.
    /// </summary>
    public const string EnglishWikipediaTypoListUrl =
        "https://en.wikipedia.org/w/index.php" +
        "?title=Wikipedia:AutoWikiBrowser/Typos&action=raw";

    private readonly string? _sourceUrl;

    /// <summary>
    /// Initializes a typo downloader using the configured wiki source.
    /// </summary>
    public TyposDownloader()
    {
    }

    /// <summary>
    /// Initializes a typo downloader using an explicitly resolved source.
    /// </summary>
    public TyposDownloader(string sourceUrl)
    {
        _sourceUrl = sourceUrl;
    }

    /// <summary>
    /// Resolves the configured typo-list source to an HTTP or HTTPS URL.
    /// Local wiki page titles are resolved against the current wiki.
    /// </summary>
    public static string Url
    {
        get
        {
            string typoListSource = Variables.RetfPath;

            if (Uri.TryCreate(
                    typoListSource,
                    UriKind.Absolute,
                    out Uri? absoluteUri) &&
                (absoluteUri.Scheme == Uri.UriSchemeHttp ||
                 absoluteUri.Scheme == Uri.UriSchemeHttps))
            {
                return absoluteUri.AbsoluteUri;
            }

            return Variables.GetPlainTextURL(typoListSource);
        }
    }

    private static bool IsEnglishWikipediaTypoList(string url)
    {
        return url.Equals(
            EnglishWikipediaTypoListUrl,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Downloads and validates regex typo rules from the
    /// configured typo list source.
    /// </summary>
    /// <returns>Dictionary of typo rules.</returns>
    public Dictionary<string, string> GetTypos()
    {
        Dictionary<string, string> typoStrings = new();

        string sourceUrl = _sourceUrl ?? Url;
        string text;

        try
        {
            text = Tools.GetHTML(
                sourceUrl,
                Encoding.UTF8);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Unable to download the configured typo list.",
                ex);
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException(
                "The configured typo list is empty.");
        }

        foreach (Match m in TypoRegex.Matches(text))
        {
            string find = m.Groups[2].Value;
            string replace = m.Groups[3].Value;

            if (!typoStrings.TryAdd(find, replace))
            {
                throw new InvalidOperationException(
                    $"Duplicate regex typo rule '{find}' found.");
            }
        }

        if (typoStrings.Count == 0)
        {
            throw new InvalidOperationException(
                "No valid regex typo rules found at the configured source.");
        }

        return typoStrings;
    }
}

/// <summary>
/// Represents a group of similar typo regexes
/// </summary>
class TypoGroup
{
    /// <summary>
    /// Creates a group that holds similar typos
    /// </summary>
    /// <param name="groupSize">Typos in a batch</param>
    /// <param name="match">Regex each typo should match, its first group will be used for extraction</param>
    /// <param name="dontMatch">Regex each typo shouldn't match</param>
    /// <param name="prefix"></param>
    /// <param name="postfix"></param>
    public TypoGroup(int groupSize, string match, string dontMatch, string prefix, string postfix)
    {
        GroupSize = groupSize;

        if (!string.IsNullOrEmpty(match))
            Allow = new Regex(match, RegexOptions.Compiled);
        if (!string.IsNullOrEmpty(dontMatch))
            Disallow = new Regex(dontMatch, RegexOptions.Compiled);

        Prefix = prefix;
        Postfix = postfix;
    }

    public readonly int GroupSize;
    private readonly Regex Allow, Disallow;
    private readonly string Prefix, Postfix;

    private List<Regex> Groups;

    public readonly List<KeyValuePair<Regex, string>> Typos = new List<KeyValuePair<Regex, string>>(20);

    public readonly List<TypoStat> Statistics = new List<TypoStat>();

    /// <summary>
    /// Returns whether typo is suitable for group: not suitable if Allow regex doesn't match typo,
    /// or Disallow regex matches typo
    /// </summary>
    /// <param name="typo"></param>
    /// <returns></returns>
    public bool IsSuitableTypo(string typo)
    {
        if (Allow != null && !Allow.IsMatch(typo)) return false;
        if (Disallow != null && Disallow.IsMatch(typo)) return false;

        return true;
    }

    /// <summary>
    /// Adds one typo regex to the list.
    /// </summary>
    public void Add(string typo, string replacement)
    {
        if (!IsSuitableTypo(typo))
        {
            throw new ArgumentException(
                "Typo \"" + typo +
                "\" is not suitable for this group.");
        }

        Regex r;

        try
        {
            r = new Regex(typo, RegexOptions.Compiled);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException(
                $"Invalid regex typo rule '{typo}': {ex.Message}",
                ex);
        }

        Typos.Add(
            new KeyValuePair<Regex, string>(r, replacement));
    }

    /// <summary>
    /// Makes grouped regexes
    /// </summary>
    public void MakeGroups()
    {
        if (GroupSize <= 1) return;

        Groups = new List<Regex>(5);
        for (int n = 0; n < (Typos.Count - 1) / GroupSize + 1; n++)
        {
            string s = string.Empty;
            for (int i = 0; i < Math.Min(GroupSize, Typos.Count - n * GroupSize); i++)
            {
                string typo = Typos[n * GroupSize + i].Key.ToString();
                if (Allow != null) typo = Allow.Match(typo).Groups[1].Value;
                s += (s.Length == 0 ? "" : "|") + typo;
            }
            if (s.Length > 0)
            {
                Groups.Add(new Regex(Prefix + "(" + s + ")" + Postfix, RegexOptions.Compiled));
            }
        }
    }

    /// <summary>
    /// Applies a given typo fix to the article, provided the typo does not also match the article title
    /// Updates edit summary based on the first match (value and replacement) of the typo and the total number of replacements
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="summary"></param>
    /// <param name="typo"></param>
    /// <param name="articleTitle">Title of the article</param>
    private void FixTypo(ref string articleText, ref string summary, KeyValuePair<Regex, string> typo, string articleTitle)
    {
        // don't apply the typo if it matches on the Article's title
        if (typo.Key.IsMatch(articleTitle))
            return;

        string comma = @", ";
        if (Variables.LangCode.Equals("ar") || Variables.LangCode.Equals("arz") || Variables.LangCode.Equals("fa"))
            comma = @"، ";

        MatchCollection matches = typo.Key.Matches(articleText);

        if (matches.Count > 0)
        {
            TypoStat stats = new TypoStat(typo) { Total = matches.Count };

            articleText = typo.Key.Replace(articleText, typo.Value);

            int count = 0;

            foreach (Match m in matches)
            {
                string res = m.Result(typo.Value);
                if (res != m.Value)
                {
                    count++;
                    if (1 == count)
                        summary += (summary.Length > 0 ? comma : "") + m.Value + FindReplace.GetSummaryArrow(
                            Variables.RTL) + res;
                }
            }
            if (count > 1)
                summary += " (" + count + ")";

            stats.SelfMatches = stats.Total - count;
            Statistics.Add(stats);
        }
    }

    /// <summary>
    /// Fixes typos
    /// </summary>
    /// <param name="articleText">The wiki text to update</param>
    /// <param name="articleTitle">The title of the wiki page</param>
    /// <param name="summary">The edit summary of the page changes</param>
    [Obsolete]
    public void FixTypos(ref string articleText, ref string summary, string articleTitle)
    {
        FixTypos(ref articleText, ref summary, articleTitle, articleText);
    }

    private static readonly Object obj = new Object();
    /// <summary>
    /// Fixes typos
    /// </summary>
    /// <param name="articleText">The wiki text to update</param>
    /// <param name="articleTitle">The title of the wiki page</param>
    /// <param name="originalArticleText">The wiki text of the page, without any typo fixes applied</param>
    /// <param name="summary">The edit summary of the page changes</param>
    public void FixTypos(ref string articleText, ref string summary, string articleTitle, string originalArticleText)
    {
        Statistics.Clear();
        if (Groups != null)
            for (int i = 0; i < Groups.Count; i++)
            {
                if (Groups[i].IsMatch(articleText))
                {
                    for (int j = 0; j < Math.Min(GroupSize, Typos.Count - i * GroupSize); j++)
                    {
                        // don't apply the typo if it matches on a link target in wikilink (but not image/interwiki/category link)
                        // T350636 1-minute timeout to guard against regex backtracking
                        if (!Regex.IsMatch(originalArticleText, @"\[\[[^[\]\n\|]*?" + Typos[i * GroupSize + j].Key + @"[^\[\]\r\n\|]*?(?<!\[\[[A-Z]?[a-z-]{2,}:[^[\]\n]+)(?:\]\]|\|)", RegexOptions.None, TimeSpan.FromSeconds(60)))
                            FixTypo(ref articleText, ref summary, Typos[i * GroupSize + j], articleTitle);
                    }
                }
            }
        else
            foreach (KeyValuePair<Regex, string> typo in Typos)
                FixTypo(ref articleText, ref summary, typo, articleTitle);
    }

    public void FixTypos2(string articleText, string summary, string articleTitle, string originalArticleText)
    {
        FixTypos(ref articleText, ref summary, articleTitle, originalArticleText);

        lock (obj)
        {
            RegExTypoFix.resultSummary.Add(GroupSize, summary);
            RegExTypoFix.resultArticleText.Add(GroupSize, articleText);
        }
    }
}

/// <summary>
///
/// </summary>
public class RegExTypoFix
{
    private readonly BackgroundRequest TypoThread;
    public event BackgroundRequestComplete Complete;

    private readonly ITyposProvider Source;

    /// <summary>
    /// Default constructor, typos will be loaded on a new thread from the default location
    /// </summary>
    public RegExTypoFix()
        : this(true, new TyposDownloader())
    {
    }

    /// <summary>
    /// Constructs an object that will load typos from the specified source in a separate thread
    /// </summary>
    /// <param name="provider">Typos provider to use</param>
    public RegExTypoFix(ITyposProvider provider)
        : this(true, provider)
    {
    }

    /// <summary>
    /// Constructs an object that
    /// </summary>
    /// <param name="loadThreaded"></param>
    public RegExTypoFix(bool loadThreaded)
        : this(loadThreaded, new TyposDownloader())
    {
    }

    /// <summary>
    /// Default constructor, typos being loaded on separate thread is optional
    /// </summary>
    /// <param name="loadThreaded">Whether to load typos on a new thread</param>
    /// <param name="provider">Typos provider to use</param>
    public RegExTypoFix(bool loadThreaded, ITyposProvider provider)
        : this(loadThreaded, provider, null)
    {
    }

    /// <summary>
    /// Initializes regex typo fixing with an optional completion
    /// handler registered before rule loading begins.
    /// </summary>
    public RegExTypoFix(
        bool loadThreaded,
        ITyposProvider provider,
        BackgroundRequestComplete? completionHandler)
    {
        Source = provider;

        if (completionHandler is not null)
        {
            Complete += completionHandler;
        }

        if (!loadThreaded)
        {
            MakeRegexes();
            return;
        }

        TypoThread = new BackgroundRequest(null);
        TypoThread.Execute(MakeRegexes);
    }

    /// <summary>
    /// Creates a RETF rule
    /// </summary>
    public static string CreateRule(string find, string replace, string name)
    {
        return "<Typo word=\"" + name + "\" find=\"" + find + "\" replace=\"" + replace + "\" />";
    }

    /// <summary>
    /// Creates a RETF rule with a placeholder name
    /// </summary>
    public static string CreateRule(string find, string replace)
    {
        return CreateRule(find, replace, "<enter a name>");
    }

    /// <summary>
    /// Number of typos loaded
    /// </summary>
    public int TypoCount { get; private set; }

    /// <summary>
    /// Whether the typos have been loaded successfully
    /// </summary>
    public bool TyposLoaded { get; private set; }

    /// <summary>
    /// Gets the reason why regex typo rule loading failed,
    /// or null if no loading error occurred.
    /// </summary>
    public string? LoadError { get; private set; }

    /// <summary>
    ///
    /// </summary>
    private static readonly Regex IgnoreRegex = new Regex("\\(sic\\)|\\[sic\\]|\\[''sic''\\]|\\{\\{sic\\}\\}|spellfixno", RegexOptions.Compiled);
    private static readonly Regex RemoveTail = new Regex(@"(\s|\n|\r|\*|#|:|⌊⌊⌊⌊M?\d*⌋⌋⌋⌋)+$", RegexOptions.Compiled);
    private readonly List<TypoGroup> Groups = new List<TypoGroup>();

    /// <summary>
    /// Clears the existing typo groups, loads typo rules from the configured source,
    /// assigns each rule to the first suitable <see cref="TypoGroup"/>, and builds
    /// the grouped regular expressions used for typo matching.
    /// </summary>
    private void MakeRegexes()
    {
        try
        {
            Groups.Clear();
            TypoCount = 0;
            TyposLoaded = false;
            LoadError = null;

            Groups.Add(new TypoGroup(20, @"^\\b(\(\[[A-M].*)\\b$", @"[^\\]\\\d", @"\b", @"\b"));
            Groups.Add(new TypoGroup(19, @"^\\b(\(\[[N-Z].*)\\b$", @"[^\\]\\\d", @"\b", @"\b"));
            Groups.Add(new TypoGroup(18, @"^\\b((\(|\[)?[A-Za-z].*)", @"[^\\]\\\d", @"\b", @""));
            Groups.Add(new TypoGroup(5, null, @"[^\\]\\\d", "", ""));
            Groups.Add(new TypoGroup(1, null, null, "", ""));

            Dictionary<string, string> typoStrings = Source.GetTypos();

            TyposLoaded = typoStrings.Count > 0;

            if (TyposLoaded)
            {
                foreach (KeyValuePair<string, string> rule in typoStrings)
                {
                    foreach (TypoGroup grp in Groups)
                    {
                        if (grp.IsSuitableTypo(rule.Key))
                        {
                            grp.Add(rule.Key, rule.Value);
                            TypoCount++;
                            break;
                        }
                    }
                }

                foreach (TypoGroup grp in Groups)
                    grp.MakeGroups();
            }
        }
        catch (Exception ex)
        {
            Groups.Clear();
            TypoCount = 0;
            TyposLoaded = false;
            LoadError = ex.Message;

            System.Diagnostics.Debug.WriteLine(ex);
        }
        finally
        {
            if (Complete != null)
                Complete(TypoThread);
        }
    }

    public static Dictionary<int, string> resultSummary = new();
    public static Dictionary<int, string> resultArticleText = new();

    /// <summary>
    /// Performs typo fixes against the article text in multi-threaded mode
    /// Typo fixes not performed if no typos loaded or any sic tags on page
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="noChange">True if no typos fixed</param>
    /// <param name="summary">Edit summary</param>
    /// <param name="articleTitle">Title of the article</param>
    /// <returns>Updated article text</returns>
    public string PerformTypoFixes(string articleText, out bool noChange, out string summary, string articleTitle)
    {
        string originalArticleText = articleText;
        summary = string.Empty;
        if (TypoCount == 0 || IgnoreRegex.IsMatch(articleText))
        {
            // Clear statistics from the previous article when typo
            // processing is bypassed before the rule groups execute.
            foreach (TypoGroup group in Groups)
            {
                group.Statistics.Clear();
            }

            noChange = true;
            return articleText;
        }

        HideText removeText = new HideText(true, false, true);

        articleText = removeText.HideMore(articleText, true);

        // remove newlines, whitespace and hide tokens from bottom
        // to avoid running 2K regexps on them
        Match m = RemoveTail.Match(articleText);
        string tail = m.Value;
        if (!string.IsNullOrEmpty(tail))
            articleText = articleText.Remove(m.Index);

        string originalText = articleText;
        string strSummary = string.Empty;
        /* Run typos threaded, one thread per group for better performance
         * http://stackoverflow.com/questions/13776846/pass-paramters-through-parameterizedthreadstart
         * http://www.dotnetperls.com/parameterizedthreadstart
         * http://stackoverflow.com/questions/831009/thread-with-multiple-parameters */
        resultSummary.Clear();
        resultArticleText.Clear();

        Thread[] array = new Thread[Groups.Count];
        int i = 0;
        foreach (TypoGroup tg in Groups)
        {
            array[i] =
                new Thread(
                    delegate ()
                    {
                        tg.FixTypos2(articleText, strSummary, articleTitle, originalArticleText);
                    });
            array[i].Start();
            i++;
        }

        // Join all the threads: wait for all to complete
        foreach (Thread t in array)
        {
            t.Join();
        }

        foreach (TypoGroup tg in Groups)
        {
            string groupSummary;
            resultSummary.TryGetValue(tg.GroupSize, out groupSummary);
            string groupArticleText;
            resultArticleText.TryGetValue(tg.GroupSize, out groupArticleText);

            if (groupSummary.Length > 0)
            {
                if (strSummary.Length > 0)
                {
                    // earlier thread had changes, so need to re-run this one
                    tg.FixTypos(ref articleText, ref strSummary, articleTitle, originalArticleText);
                }
                else
                {
                    strSummary = groupSummary;
                    articleText = groupArticleText;
                }
            }
        }

        noChange = originalText.Equals(articleText);

        summary = Variables.TypoSummaryTag + strSummary.Trim();

        return removeText.AddBackMore(articleText + tail);
    }

    /// <summary>
    /// Checks for known typos on the page
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="articleTitle">Title of the article</param>
    /// <returns>whether there are typos on the page</returns>
    public bool DetectTypo(string articleText, string articleTitle)
    {
        string originalArticleText = articleText;
        if (TypoCount == 0 || IgnoreRegex.IsMatch(articleText))
            return false;

        HideText removeText = new HideText(true, false, true);

        articleText = removeText.HideMore(articleText, true);

        // remove newlines, whitespace and hide tokens from bottom
        // to avoid running 2K regexps on them
        Match m = RemoveTail.Match(articleText);
        if (m.Success)
            articleText = articleText.Remove(m.Index);

        string strSummary = string.Empty;

        foreach (TypoGroup grp in Groups)
        {
            grp.FixTypos(ref articleText, ref strSummary, articleTitle, originalArticleText);

            if (strSummary.Length > 0)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Returns statistics of typos corrected in the past article
    /// </summary>
    public List<TypoStat> GetStatistics()
    {
        List<TypoStat> res = new();

        foreach (TypoGroup g in Groups)
        {
            res.AddRange(g.Statistics);
        }

        return res;
    }

    /// <summary>
    /// Returns a consolidated list of all typo correction rules from every
    /// <see cref="TypoGroup"/> in the collection.
    /// </summary>
    /// <returns>
    /// A <see cref="List{T}"/> containing all typo replacement rules as
    /// <see cref="KeyValuePair{TKey, TValue}"/> objects, where the key is the
    /// matching <see cref="Regex"/> pattern and the value is the replacement text.
    /// </returns>
    public List<KeyValuePair<Regex, string>> GetTypos()
    {
        List<KeyValuePair<Regex, string>> lst = new List<KeyValuePair<Regex, string>>();

        foreach (TypoGroup grp in Groups)
        {
            lst.AddRange(grp.Typos);
        }

        return lst;
    }
}

/// <summary>
/// Represents statistics for one typo rule
/// </summary>
public class TypoStat
{
    public readonly string Find, Replace;
    public int Total, SelfMatches, FalsePositives;

    public TypoStatsListViewItem ListViewItem;

    public TypoStat(KeyValuePair<Regex, string> typo)
        : this(typo.Key.ToString(), typo.Value)
    { }

    public TypoStat(string find, string replace)
    {
        Find = find;
        Replace = replace;
    }

    #region Inherited from Object
    public override string ToString()
    {
        return Find + " → " + Replace;
    }

    public override int GetHashCode()
    {
        return Find.GetHashCode() + Replace.GetHashCode();
    }

    public override bool Equals(object obj)
    {
        TypoStat item = (obj as TypoStat);

        if (item == null)
            return false;

        return ((item.Find == Find) && (item.Replace == Replace));
    }
    #endregion
}

public class TypoException : ApplicationException
{
    public TypoException()
    {
    }

    public TypoException(string message)
        : base(message) { }

    public TypoException(string message, Exception inner)
        : base(message, inner) { }
}