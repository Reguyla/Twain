/*

Copyright (C) 2007 Martin Richards
(C) 2007 Stephen Kennedy (Kingboyk) http://www.sdk-software.com/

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

using System.Windows.Forms;
using System.Xml.Serialization;
using Twain.Core.API;
using Twain.Core.Controls;
using Twain.Core.Disambiguation;
using Twain.Core.GeneralFixes;
using Twain.Core.Logging;
using Twain.Core.Parse;
using Twain.Core.Plugin;
using Twain.Core.Processing;
using Twain.Core.TalkPages;

namespace Twain.Core;

/// <summary>
/// Represents a handler that is invoked when an article is redirected.
/// </summary>
/// <param name="oldTitle">
/// The article's previous title.
/// </param>
/// <param name="newTitle">
/// The article's new title.
/// </param>
public delegate void ArticleRedirected(
    string oldTitle,
    string newTitle);

/// <summary>
/// Indicates whether a wiki article is known to exist.
/// </summary>
public enum Exists
{
    /// <summary>
    /// The article exists.
    /// </summary>
    Yes,

    /// <summary>
    /// The article does not exist.
    /// </summary>
    No,

    /// <summary>
    /// The article's existence has not been determined.
    /// </summary>
    Unknown
}

/// <summary>
/// Represents a handler that adds a trace listener using the specified key.
/// </summary>
/// <param name="key">
/// The key associated with the listener.
/// </param>
/// <param name="listener">
/// The trace listener to add.
/// </param>
public delegate void AddListenerDelegate(
    string key,
    IMyTraceListener listener);

/// <summary>
/// Represents a wiki article and its associated processing state.
/// </summary>
public class Article : IProcessArticleEventArgs, IComparable<Article>
{
    /// <summary>
    /// The log listener associated with this article.
    /// </summary>
    protected TwainLogListener mAWBLogListener;

    /// <summary>
    /// The current article text.
    /// </summary>
    protected string mArticleText = string.Empty;

    /// <summary>
    /// The original article text before processing or modification.
    /// </summary>
    protected string mOriginalArticleText = string.Empty;

    /// <summary>
    /// The edit-summary text supplied by a plugin.
    /// </summary>
    protected string mPluginEditSummary = string.Empty;

    /// <summary>
    /// Indicates whether a plugin has requested that the article be skipped.
    /// </summary>
    protected bool mPluginSkip;

    /// <summary>
    /// Information associated with the underlying wiki page.
    /// </summary>
    private readonly PageInfo mPage;

    /// <summary>
    /// Gets the trace listener associated with this article.
    /// </summary>
    public virtual ITwainTraceListener Trace
    {
        get
        {
            return mAWBLogListener;
        }
    }

    /// <summary>
    /// Indicates whether the article has completed preprocessing.
    /// </summary>
    public bool PreProcessed;

    #region Constructors
    /// <summary>
    /// Initializes a new instance of the <see cref="Article"/> class with an
    /// unknown existence state.
    /// </summary>
    public Article()
    {
        Exists = Exists.Unknown;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Article"/> class for the
    /// specified article name.
    /// </summary>
    /// <param name="name">
    /// The article title.
    /// </param>
    public Article(string name)
        : this(
            name,
            Namespace.Determine(name))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Article"/> class for the
    /// specified article name and namespace.
    /// </summary>
    /// <param name="name">
    /// The article title.
    /// </param>
    /// <param name="nameSpaceKey">
    /// The numeric namespace identifier associated with the article.
    /// </param>
    public Article(
        string name,
        int nameSpaceKey)
        : this()
    {
        Name = name.Contains("#")
            ? name.Substring(
                0,
                name.IndexOf('#'))
            : name;

        InitialiseLogListener();

        NameSpaceKey = nameSpaceKey;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Article"/> class with the
    /// specified article name and text.
    /// </summary>
    /// <param name="name">
    /// The article title.
    /// </param>
    /// <param name="text">
    /// The article text.
    /// </param>
    public Article(
        string name,
        string text)
        : this(name)
    {
        mOriginalArticleText =
            mArticleText =
                text;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Article"/> class from the
    /// supplied page information.
    /// </summary>
    /// <param name="page">
    /// The page information used to initialize the article.
    /// </param>
    public Article(PageInfo page)
        : this(
            page.Title,
            page.NamespaceID)
    {
        mPage = page;
        mArticleText = page.Text;
        Exists = page.Exists
            ? Exists.Yes
            : Exists.No;
        DisplayTitle = page.DisplayTitle;
    }

    /// <summary>
    /// Event raised to register an article log listener with additional trace
    /// infrastructure.
    /// </summary>
    private static event AddListenerDelegate addListener;

    /// <summary>
    /// Trace manager with which newly created article log listeners are registered.
    /// </summary>
    private static TraceManager currentTraceManager;

    /// <summary>
    /// Key used when registering article log listeners with the configured trace
    /// infrastructure.
    /// </summary>
    private static string whatName;

    /// <summary>
    /// Configures the listener callback and trace manager used when article log
    /// listeners are initialized.
    /// </summary>
    /// <param name="del">
    /// The listener callback to register.
    /// </param>
    /// <param name="trace">
    /// The trace manager that receives article log listeners.
    /// </param>
    /// <param name="what">
    /// The key used when adding listeners to the trace manager.
    /// </param>
    public static void SetAddListener(
        AddListenerDelegate del,
        TraceManager trace,
        string what)
    {
        addListener += del;
        currentTraceManager = trace;
        whatName = what;
    }

    /// <summary>
    /// Initializes the article's log listener and registers it with the configured
    /// trace infrastructure.
    /// </summary>
    public void InitialiseLogListener()
    {
        if (mAWBLogListener != null)
        {
            return;
        }

        // Initialize a log listener and add it to the configured trace collections.
        mAWBLogListener =
            new TwainLogListener(Name);

        if (currentTraceManager != null)
        {
            currentTraceManager.AddListener(
                whatName,
                mAWBLogListener);
        }

        if (addListener != null)
        {
            addListener(
                whatName,
                mAWBLogListener);
        }
    }
    #endregion

    #region Serialisable properties
    /// <summary>
    /// Gets or sets the full title of the article, including its namespace when
    /// applicable.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the display title of the article in HTML syntax.
    /// </summary>
    [XmlIgnore]
    public string DisplayTitle { get; set; }

    /// <summary>
    /// Gets the article title with its namespace prefix removed.
    /// </summary>
    [XmlIgnore]
    public string NamespacelessName =>
        Tools.RemoveNamespaceString(Name);

    /// <summary>
    /// Gets or sets the numeric namespace identifier of the article.
    /// </summary>
    [XmlAttribute]
    public int NameSpaceKey { get; set; }
    #endregion

    #region Non-serialisable properties
    // Read-write properties should be marked with the [XmlIgnore] attribute

    /// <summary>
    /// TwainLogListener object representing a log entry for the underlying article
    /// </summary>
    [XmlIgnore]
    public TwainLogListener LogListener
    { get { return mAWBLogListener; } } //set { mAWBLogListener = value; } }

    /// <summary>
    /// The name of the article, encoded ready for use in a URL
    /// </summary>
    [XmlIgnore]
    public string URLEncodedName
    { get { return Tools.WikiEncode(Name); } }

    /// <summary>
    /// The text of the article. This is deliberately readonly; set using methods
    /// </summary>
    [XmlIgnore]
    public string ArticleText
    { get { return mArticleText; } }

    /// <summary>
    /// Article text before this program manipulated it
    /// </summary>
    [XmlIgnore]
    public string OriginalArticleText
    {
        get { return mPage == null ? mOriginalArticleText : mPage.Text; }
    }

    /// <summary>
    /// Gets the accumulated edit summary for the current article.
    /// </summary>
    /// <remarks>
    /// The summary is built incrementally as processing steps contribute
    /// individual summary fragments. Fragments are combined using the
    /// appropriate language-specific separator.
    /// </remarks>
    [XmlIgnore]
    public string EditSummary
    {
        get { return summary.ToString(); }
    }

    /// <summary>
    /// Collects structured edit-summary contributions generated
    /// while processing the current article.
    /// </summary>
    /// <remarks>
    /// The collector is independent of the legacy edit summary.
    /// Both systems are maintained during the transition to
    /// structured edit-summary generation.
    /// </remarks>
    [XmlIgnore]
    public EditSummaryCollector EditSummaryCollector { get; } = new();

    /// <summary>
    /// Clears the accumulated edit summary and structured
    /// contributions before a new processing pass.
    /// </summary>
    public void ResetEditSummary()
    {
        summary.Length = 0;
        EditSummaryCollector.Clear();
    }

    /// <summary>
    /// Stores the incremental edit summary while it is being constructed.
    /// </summary>
    private readonly StringBuilder summary = new StringBuilder();

    /// <summary>
    /// Appends a summary fragment to the accumulated edit summary.
    /// </summary>
    /// <param name="newText">
    /// The summary fragment to append. Null, empty, or whitespace-only
    /// values are ignored.
    /// </param>
    /// <remarks>
    /// Summary fragments are separated using the standard comma for most
    /// languages and the Arabic comma for Arabic-language wikis.
    /// </remarks>
    private void AppendToSummary(string newText)
    {
        if (string.IsNullOrWhiteSpace(newText))
            return;

        string comma = Variables.LangCode is "ar" or "arz" or "fa"
            ? "، "
            : ", ";

        if (summary.Length > 0)
            summary.Append(comma);

        summary.Append(newText);
    }

    /// <summary>
    /// Returns true if the article is a stub (a very short article or an article tagged with a "stub template")
    /// </summary>
    [XmlIgnore]
    public bool IsStub { get { return Parsers.IsStub(mArticleText); } }

    /// <summary>
    /// returns whether the article's title contains any recognized diacritic(s)
    /// </summary>
    [XmlIgnore]
    public bool HasDiacriticsInTitle
    { get { return (Tools.RemoveDiacritics(Name) != Name); } }

    /// <summary>
    /// returns whether the article is about a person
    /// </summary>
    [XmlIgnore]
    public bool ArticleIsAboutAPerson
    {
        get
        {
            return Variables.Project == ProjectEnum.wikipedia
                && (Variables.LangCode.Equals("en") || Variables.LangCode.Equals("simple"))
                && Parsers.IsArticleAboutAPerson(mArticleText, Name, true);
        }
    }

    /// <summary>
    /// Returns true if the article contains a stub template
    /// </summary>
    [XmlIgnore]
    public bool HasStubTemplate
    { get { return Parsers.HasStubTemplate(mArticleText); } }

    /// <summary>
    /// Returns true if the article contains an infobox
    /// </summary>
    [XmlIgnore]
    public bool HasInfoBox
    { get { return Parsers.HasInfobox(mArticleText); } }

    /// <summary>
    /// Returns true if the article contains a template showing it as "in use"
    /// </summary>
    [XmlIgnore]
    public bool IsInUse
    { get { return Parsers.IsInUse(mArticleText); } }

    /// <summary>
    /// Returns true if the article contains a sic template or bracketed wording, indicating the presence of a deliberate typo
    /// </summary>
    [XmlIgnore]
    public bool HasSicTag
    { get { return Parsers.HasSicTag(mArticleText); } }

    /// <summary>
    /// Returns whether the article contains any {{dead link}} templates
    /// </summary>
    [XmlIgnore]
    public bool HasDeadLinks
    { get { return Parsers.HasDeadLinks(mArticleText); } }

    /// <summary>
    /// Returns whether the article contains any links with no target for example [[|linktext]]
    /// </summary>
    [XmlIgnore]
    public bool HasTargetLessLinks
    { get { return Parsers.HasTargetLessLinks(mArticleText); } }

    /// <summary>
    /// Returns whether the article contains any links with double pipes for example [[text|text2|text3]] or [[text||text3]]
    /// </summary>
    [XmlIgnore]
    public bool HasDoublePipeLinks
    { get { return Parsers.HasDoublePipeLinks(mArticleText); } }

    /// <summary>
    /// Returns true if the article contains a {{nofootnotes}} or {{morefootnotes}} template but has 5+ &lt;ref>...&lt;/ref> references
    /// </summary>
    [XmlIgnore]
    public bool HasMorefootnotesAndManyReferences
    { get { return Parsers.HasMorefootnotesAndManyReferences(mArticleText); } }

    /// <summary>
    /// Returns whether the article is a disambiguation page (en only)
    /// </summary>
    [XmlIgnore]
    public bool IsDisambiguationPage
    {
        get
        {
            return (Variables.LangCode.Equals("en") || Variables.LangCode.Equals("simple")) && NameSpaceKey == Namespace.Mainspace
            && Parsers.GetAllTemplates(mArticleText).Any(s => WikiRegexes.Disambigs.IsMatch(@"{{" + s + "|}}"))
            && WikiRegexes.Disambigs.IsMatch(string.Join("", Parsers.GetAllTemplateDetail(mArticleText).ToArray()));
        }
    }

    /// <summary>
    /// Returns whether the article is a SIA page (en only)
    /// </summary>
    [XmlIgnore]
    public bool IsSIAPage
    { get { return (Variables.LangCode.Equals("en") || Variables.LangCode.Equals("simple")) && NameSpaceKey == Namespace.Mainspace && WikiRegexes.SIAs.IsMatch(string.Join("", Parsers.GetAllTemplateDetail(mArticleText).ToArray())); } }

    /// <summary>
    /// Returns whether the article is a disambiguation page has references
    /// </summary>
    [XmlIgnore]
    public bool IsDisambiguationPageWithRefs
    { get { return IsDisambiguationPage && WikiRegexes.Refs.IsMatch(mArticleText); } }

    /// <summary>
    /// Returns the locations of references on a disambiguation page.
    /// </summary>
    /// <remarks>
    /// Locations are zero-based offsets into the original article text.
    /// Returns an empty dictionary when the article is not recognized
    /// as a disambiguation page.
    /// </remarks>
    public Dictionary<int, int> DisambiguationReferenceLocations()
    {
        Dictionary<int, int> locations = new();

        if (!IsDisambiguationPage)
        {
            return locations;
        }

        foreach (Match match in WikiRegexes.Refs.Matches(mArticleText))
        {
            locations[match.Index] = match.Length;
        }

        return locations;
    }

    /// <summary>
    /// Returns true if the article contains a &lt;ref>...&lt;/ref> reference after the {{reflist}} to show them
    /// </summary>
    // https://en.wikipedia.org/wiki/Wikipedia_talk:AutoWikiBrowser/Feature_requests#.28Yet.29_more_reference_related_changes.
    [XmlIgnore]
    public bool HasRefAfterReflist
    { get { return Parsers.HasRefAfterReflist(mArticleText); } }

    /// <summary>
    /// Returns true if the article uses named references ([[WP:REFNAME]]) in short format &lt;ref name=foo /&gt;
    /// </summary>
    [XmlIgnore]
    public bool HasNamedReferences
    { get { return Parsers.HasNamedReferences(mArticleText); } }

    /// <summary>
    /// Returns true if the article contains bare references (just the URL link on a line with no description/name)
    /// </summary>
    [XmlIgnore]
    public bool HasBareReferences
    { get { return Parsers.HasBareReferences(mArticleText); } }

    /// <summary>
    /// Returns true if the article contains ambiguous dates within a citation template
    /// </summary>
    [XmlIgnore]
    public bool HasAmbiguousCiteTemplateDates
    { get { return Parsers.AmbiguousCiteTemplateDates(mArticleText); } }

    /// <summary>
    /// Returns true if the article contains ambiguous dates within a citation template
    /// </summary>
    [XmlIgnore]
    public bool HasSeeAlsoAfterNotesReferencesOrExternalLinks
    { get { return (NameSpaceKey == Namespace.Article && Parsers.HasSeeAlsoAfterNotesReferencesOrExternalLinks(mArticleText)); } }

    /// <summary>
    /// Returns true if the article should be skipped; check after each call to a worker member.
    /// </summary>
    [XmlIgnore]
    public bool SkipArticle
    { get { return mAWBLogListener.Skipped; } }

    /// <summary>
    /// Returns true of article general fixes can be applied to the page: article, draft or category namespace, sandbox, template documentation page or Anexo namespace on es-wiki and pt-wiki
    /// </summary>
    [XmlIgnore]
    public bool CanDoGeneralFixes
    {
        get
        {
            return (NameSpaceKey == Namespace.Article
                    || NameSpaceKey == Namespace.Category
                    || NameSpaceKey == Namespace.Draft
                    || Name.Contains("Sandbox")
                    || Name.Contains("sandbox")
                    || Name.Contains("/doc")
                    || (Variables.LangCode.Equals("es") && NameSpaceKey == 104 /* Anexo */)
                    || (Variables.LangCode.Equals("ar") && NameSpaceKey == 104 /*  */)
                    || (Variables.LangCode.Equals("pt") && NameSpaceKey == 102 /* Anexo */));
        }
    }

    /// <summary>
    /// Returns whether talk page genfixes are enabled for the namespace
    /// </summary>
    [XmlIgnore]
    public bool CanDoTalkGeneralFixes
    {
        get
        {
            return (NameSpaceKey == Namespace.Talk
                    || NameSpaceKey == Namespace.CategoryTalk
                    || NameSpaceKey == Namespace.DraftTalk
                    || NameSpaceKey == Namespace.FileTalk
                    || NameSpaceKey == Namespace.TemplateTalk);
        }
    }

    /// <summary>
    /// Returns true if the article uses cite references but has no recognized template to display the references
    /// </summary>
    [XmlIgnore]
    public bool IsMissingReferencesDisplay
    { get { return Parsers.IsMissingReferencesDisplay(mArticleText); } }

    /// <summary>
    /// Returns the predominant date locale of the article (may be Undetermined)
    /// </summary>
    [XmlIgnore]
    public Parsers.DateLocale DateLocale
    { get { return Parsers.DeterminePredominantDateLocale(mArticleText); } }
    #endregion

    #region Twain worker subroutines
    /// <summary>
    /// Twain skips the article; passed through to the underlying TwainLogListener object
    /// </summary>
    /// <param name="reason">The reason for skipping</param>
    public void TwainSkip(string reason)
    { Trace.TwainSkipped(reason); }

    /// <summary>
    /// Returns whether any changes between current article text and parsed article text have an effect on rendering
    /// </summary>
    [XmlIgnore]
    public bool OnlyCosmeticChanged
    {
        get
        {
            ApiEdit parser = Variables.MainForm.TheSession.Editor.SynchronousEditor;

            if (!mPage.Exists) return false;

            // Send text to parser
            string[] parsebeforebits = parser.ParseApi(
                new Dictionary<string, string> { { "page", mPage.Title } })
                .Split(new[] { "</text>" },
                    StringSplitOptions.None
                );
            string[] parseafterbits =
                parser.ParseApi(
                    new Dictionary<string, string>
                    {{"title", mPage.Title}, {"text", mArticleText}, {"pst", null}, {"disablelimitreport", null}})
                    .Split(new[] { "</text>" },
                        StringSplitOptions.None
                    );

            // First half: interwiki and category links
            // The API will churn them out in the order they go in, so we'll need to sort them ourselves
            string[] beforecatslangs = parsebeforebits[1].Split(new[] { '<' });
            string[] aftercatslangs = parseafterbits[1].Split(new[] { '<' });
            Array.Sort(beforecatslangs);
            Array.Sort(aftercatslangs);
            if (beforecatslangs.Length != aftercatslangs.Length
                || String.CompareOrdinal(string.Join("", beforecatslangs), string.Join("", aftercatslangs)) != 0)
                return false;

            // Second half: cosmetic changes to text (such as template redirect bypassing)
            // We'll need to strip the text of the cache markers and metadata to make old and new comparable
            // and then remove some common whitespace changes for good measure
            parsebeforebits[0] = Regex.Replace(parsebeforebits[0],
                "&lt;!--(([^&]*?)(?:NewPP limit|Transclusion expansion time) report| Saved in parser cache)([^&]*?)--&gt;", "");
            const string whitespace1 = "&lt;p&gt;&lt;br /&gt;&lt;/p&gt;\n";
            parsebeforebits[0] = parsebeforebits[0].Replace(whitespace1, "");
            parseafterbits[0] = parseafterbits[0].Replace(whitespace1, "");

            return
                (String.CompareOrdinal(parsebeforebits[0].Trim(), parseafterbits[0].Trim()) == 0);
        }
    }

    /// <summary>
    /// Returns whether the only change between the current article text and the original article text is whitespace changes
    /// </summary>
    [XmlIgnore]
    public bool OnlyWhiteSpaceChanged
    {
        get
        {
            return
                (String.CompareOrdinal(WikiRegexes.WhiteSpace.Replace(OriginalArticleText, string.Empty),
                                WikiRegexes.WhiteSpace.Replace(mArticleText, string.Empty)) == 0);
        }
    }

    /// <summary>
    /// Does a case-insensitive comparison of the text, returning true if the same
    /// </summary>
    [XmlIgnore]
    public bool OnlyCasingChanged
    {
        get { return Tools.CaseInsensitiveStringCompare(OriginalArticleText, mArticleText); }
    }

    /// <summary>
    /// Returns whether the only change between the current article text and the original article text is whitespace and casing changes
    /// </summary>
    [XmlIgnore]
    public bool OnlyWhiteSpaceAndCasingChanged
    {
        get
        {
            return Tools.CaseInsensitiveStringCompare(WikiRegexes.WhiteSpace.Replace(OriginalArticleText, string.Empty),
                                                      WikiRegexes.WhiteSpace.Replace(mArticleText, string.Empty));
        }
    }

    /// <summary>
    /// Returns whether the only change between the current article text and the original article text was by the general fixes
    /// </summary>
    [XmlIgnore]
    public bool OnlyGeneralFixesChanged
    {
        get { return (_generalFixesCausedChange && !FindAndReplaceMadeChanges && !_customModuleMadeChanges && !_categorisationMadeChanges && (ArticleText == _afterGeneralFixesArticleText)); }
    }

    /// <summary>
    /// Returns whether Find & Replace made any changes
    /// </summary>
    [XmlIgnore]
    public bool FindAndReplaceMadeChanges
    {
        get
        {
            return (_after == FaRChange.MajorChange || _after == FaRChange.MinorChange
                     || _before == FaRChange.MinorChange || _before == FaRChange.MajorChange);
        }
    }

    /// <summary>
    /// Returns whether the only general fix changes are minor ones
    /// </summary>
    [XmlIgnore]
    public bool OnlyMinorGeneralFixesChanged
    {
        get { return (OnlyGeneralFixesChanged && !_generalFixesSignificantChange); }
    }

    /// <summary>
    /// Returns whether the current article text is the same as the original article text
    /// </summary>
    [XmlIgnore]
    public bool NoArticleTextChanged
    {
        get { return (String.CompareOrdinal(OriginalArticleText, mArticleText) == 0); }
    }

    /// <summary>
    /// Send the article to a plugin for processing
    /// </summary>
    /// <param name="plugin">The plugin</param>
    /// <param name="sender">The AWB instance</param>
    public void SendPageToPlugin(IAWBPlugin plugin, IAutoWikiBrowser sender)
    {
        string strTemp = plugin.ProcessArticle(sender, this);

        if (mPluginSkip)
        {
            if (!SkipArticle)
                /* plugin has told us to skip but didn't log any info about reason
                Calling Trace.SkippedArticle() should also result in SkipArticle becoming True
                and our caller - MainForm.ProcessPage() - can check this value */
                Trace.SkippedArticle(plugin.Name, "Skipped by plugin");
        }
        else
        {
            mAWBLogListener.Skipped = false;  // a bit of a hack, if plugin says not to skip I'm resetting the LogListener.Skipped value to False
            PluginChangeArticleText(strTemp);
            AppendPluginEditSummary();
        }
    }

    /// <summary>
    /// Convert HTML characters in the article to Unicode
    /// </summary>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    /// <param name="parsers">An initialized Parsers object</param>
    /// <param name="removeText"></param>
    public void Unicodify(bool skipIfNoChange, Parsers parsers, HideText removeText)
    {
        bool noChange;
        // performance: only run slow HideMore if unicodify of raw text results in changes
        parsers.Unicodify(mArticleText, out noChange);

        if (!noChange)
        {
            HideMoreText(removeText);
            string strTemp = parsers.Unicodify(mArticleText, out noChange);
            TwainChangeArticleText("Page Unicodified", strTemp, false);
            UnHideMoreText(removeText);
        }
        else if (skipIfNoChange)
            Trace.TwainSkipped("No Unicodification");
    }

    /// <summary>
    /// Checks the article text for unbalanced brackets, either square or curly
    /// For talk pages only the zeroth section of the article is checked
    /// </summary>
    /// <returns>Dictionary of any unbalanced brackets found</returns>
    public Dictionary<int, int> UnbalancedBrackets()
    {
        Dictionary<int, int> UnB = new();
        int bracketLength;

        string pageText = ArticleText;

        if (Namespace.IsTalk(Name))
            pageText = WikiRegexes.ZerothSection.Match(ArticleText).Value;

        int bracketIndex = Parsers.UnbalancedBrackets(pageText, out bracketLength);

        if (bracketIndex > -1)
            UnB.Add(bracketIndex, bracketLength);

        return UnB;
    }

    /// <summary>
    /// Returns a dictionary of the index and length of any invalid or unknown citation parameters within a citation template
    /// </summary>
    /// <returns></returns>
    public Dictionary<int, int> BadCiteParameters()
    {
        return Parsers.BadCiteParameters(ArticleText);
    }

    /// <summary>
    /// Returns a dictionary of the index and length of any links with no target
    /// </summary>
    /// <returns></returns>
    public Dictionary<int, int> TargetlessLinks()
    {
        return Parsers.TargetLessLinks(ArticleText);
    }

    /// <summary>
    /// Returns a dictionary of the index and length of any links with double pipes
    /// </summary>
    /// <returns></returns>
    public Dictionary<int, int> DoublepipeLinks()
    {
        return Parsers.DoublePipeLinks(ArticleText);
    }

    /// <summary>
    /// Returns a dictionary of the index and length of any user or user talk occurrence
    /// </summary>
    /// <returns></returns>
    public Dictionary<int, int> UserSignature()
    {
        return Parsers.UserSignature(ArticleText);
    }

    /// <summary>
    /// Returns a dictionary of the index and length of any duplicated parameters in any WikiProjectBannerShell template
    /// </summary>
    /// <returns></returns>
    public Dictionary<int, int> DuplicateWikiProjectBannerShellParameters()
    {
        Dictionary<int, int> Dupes = new();

        if (NameSpaceKey.Equals(Namespace.Talk))
            Dupes = Tools.DuplicateTemplateParameters(WikiRegexes.WikiProjectBannerShellTemplate.Match(ArticleText).Value);

        return Dupes;
    }

    /// <summary>
    /// Contains the parameter names recognized by the WikiProject Banner Shell
    /// template.
    /// </summary>
    private static readonly List<string> WikiProjectBannerShellKnowns =
    [
        "blp",
    "blpo",
    "activepol",
    "collapsed",
    "demo_page",
    "1",
    "living",
    "class",
    "listas",
    "vital"
    ];

    /// <summary>
    /// Returns a list of any unknown parameters in any WikiProject banner shell template
    /// </summary>
    /// <returns></returns>
    public List<string> UnknownWikiProjectBannerShellParameters()
    {
        List<string> Unknowns = new();

        if (NameSpaceKey.Equals(Namespace.Talk))
            Unknowns = Tools.UnknownTemplateParameters(WikiRegexes.WikiProjectBannerShellTemplate.Match(ArticleText).Value, WikiProjectBannerShellKnowns);
        return Unknowns;
    }

    /// <summary>
    /// Returns the article-relative locations of unknown parameters
    /// in the WikiProject banner shell template.
    /// </summary>
    public Dictionary<int, int> UnknownWikiProjectBannerShellParameterLocations()
    {
        Dictionary<int, int> locations = new();

        if (NameSpaceKey != Namespace.Talk)
            return locations;

        Match templateMatch =
            WikiRegexes.WikiProjectBannerShellTemplate.Match(ArticleText);

        if (!templateMatch.Success)
            return locations;

        Dictionary<int, int> relativeLocations =
            Tools.UnknownTemplateParameterLocations(
                templateMatch.Value,
                WikiProjectBannerShellKnowns);

        foreach (KeyValuePair<int, int> location in relativeLocations)
        {
            locations.Add(
                templateMatch.Index + location.Key,
                location.Value);
        }

        return locations;
    }

    /// <summary>
    /// Returns the article-relative locations of unknown parameters
    /// in the Multiple issues template.
    /// </summary>
    public Dictionary<int, int> UnknownMultipleIssuesParameterLocations()
    {
        Dictionary<int, int> locations = new();

        if (NameSpaceKey != Namespace.Mainspace)
            return locations;

        if (!WikiRegexes.MultipleIssues.IsMatch(
            string.Join("", Parsers.GetAllTemplateDetail(ArticleText))))
        {
            return locations;
        }

        Match templateMatch =
            WikiRegexes.MultipleIssues.Match(ArticleText);

        if (!templateMatch.Success)
            return locations;

        Dictionary<int, int> relativeLocations =
            Tools.UnknownTemplateParameterLocations(
                templateMatch.Value,
                MultipleIssuesKnowns);

        foreach (KeyValuePair<int, int> location in relativeLocations)
        {
            locations.Add(
                templateMatch.Index + location.Key,
                location.Value);
        }

        return locations;
    }

    /// <summary>
    /// Contains the parameter names recognized by the Multiple Issues template.
    /// </summary>
    private static readonly List<string> MultipleIssuesKnowns =
    [
        "section",
    "collapsed"
    ];

    /// <summary>
    /// Returns a list of any unknown parameters in any Multiple issues template
    /// </summary>
    /// <returns>List of unknown parameters</returns>
    public List<string> UnknownMultipleIssuesParameters()
    {
        List<string> Unknowns = new();

        if (NameSpaceKey.Equals(Namespace.Mainspace) && WikiRegexes.MultipleIssues.IsMatch(string.Join("", Parsers.GetAllTemplateDetail(ArticleText).ToArray())))
            Unknowns = Tools.UnknownTemplateParameters(WikiRegexes.MultipleIssues.Match(ArticleText).Value, MultipleIssuesKnowns);
        return Unknowns;
    }

    /// <summary>
    /// Matches wikilinks contained within wiki section headings.
    /// </summary>
    /// <remarks>
    /// Captures the heading markup and the displayed link text while excluding
    /// File and Image links.
    /// </remarks>
    private static readonly Regex LinksInHeadings =
        new(
            @"^((={1,4})[^\[\]\{\}\|=\r\n]*)\[\[(?:[^\[\]\{\}\|=\r\n]+\|)?([^\[\]\{\}\|\r\n]+)(?<!.*(?:File|Image):.*)\]\]([^\{\}=\r\n]*\2)",
            RegexOptions.Multiline);
    /// <summary>
    /// Returns a list of any headers containing wikilinks, mainspace articles only
    /// </summary>
    /// <returns></returns>
    public Dictionary<int, int> WikiLinkedHeaders()
    {
        Dictionary<int, int> linkedHeaders = new();

        if (NameSpaceKey.Equals(Namespace.Mainspace))
        {
            foreach (Match m in LinksInHeadings.Matches(ArticleText))
                linkedHeaders.Add(m.Index, m.Length);
        }

        return linkedHeaders;
    }

    /// <summary>
    /// Returns a dictionary of the index and length of any unclosed &lt;math&gt;, &lt;source&gt;, &lt;ref&gt;, &lt;code&gt;, &lt;nowiki&gt;, &lt;small&gt;, &lt;pre&gt; or &lt;gallery&gt; tags
    /// </summary>
    public Dictionary<int, int> UnclosedTags()
    {
        return Parsers.UnclosedTags(ArticleText);
    }

    /// <summary>
    /// Returns a dictionary of the index and length of any {{dead link}}s found
    /// </summary>
    /// <returns></returns>
    public Dictionary<int, int> DeadLinks()
    {
        return Parsers.DeadLinks(ArticleText);
    }

    /// <summary>
    /// Returns a dictionary of ambiguously formatted dates within citation templates
    /// </summary>
    /// <returns></returns>
    public Dictionary<int, int> AmbiguousCiteTemplateDates()
    {
        return Parsers.AmbigCiteTemplateDates(ArticleText);
    }

    /// <summary>
    /// Remove, replace or comment out a specified image
    /// </summary>
    /// <param name="option">The action to take</param>
    /// <param name="imageReplaceText">The text (image name) to look for</param>
    /// <param name="imageWithText">Replacement text (if applicable)</param>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    public void UpdateImages(ImageReplaceOptions option,
        string imageReplaceText, string imageWithText, bool skipIfNoChange)
    {
        string strTemp;
        bool noChange;

        imageReplaceText = imageReplaceText.Trim();
        imageWithText = imageWithText.Trim();

        if (string.IsNullOrEmpty(imageReplaceText))
        {
            return;
        }
        switch (option)
        {
            case ImageReplaceOptions.NoAction:
                return;

            case ImageReplaceOptions.Replace:
                if (string.IsNullOrEmpty(imageWithText))
                {
                    return;
                }
                strTemp = Parsers.ReplaceImage(imageReplaceText, imageWithText, mArticleText, out noChange);
                break;

            case ImageReplaceOptions.Remove:
                strTemp = Parsers.RemoveImage(imageReplaceText, mArticleText, false, imageWithText, out noChange);
                break;

            case ImageReplaceOptions.Comment:
                strTemp = Parsers.RemoveImage(imageReplaceText, mArticleText, true, imageWithText, out noChange);
                break;

            default:
                throw new ArgumentOutOfRangeException("option");
        }

        if (noChange && skipIfNoChange)
            Trace.TwainSkipped("No File Changed");
        else if (!noChange)
            TwainChangeArticleText("File replacement applied", strTemp, false);
    }

    /// <summary>
    /// Indicates whether categorization processing has modified the article.
    /// </summary>
    private bool _categorisationMadeChanges;

    /// <summary>
    /// Add, remove or replace a specified category
    /// </summary>
    /// <param name="option">The action to take</param>
    /// <param name="parsers">An initialized Parsers object</param>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    /// <param name="categoryText">The category to add or remove; or, when replacing, the name of the old category</param>
    /// <param name="categoryText2">The name of the replacement category (recat mode only)</param>
    /// <param name="removeSortKey"></param>
    public void Categorisation(CategorisationOptions option, Parsers parsers,
                               bool skipIfNoChange, string categoryText, string categoryText2, bool removeSortKey)
    {
        string strTemp, action = string.Empty;
        bool noChange;

        categoryText = categoryText.Trim();
        categoryText2 = categoryText2.Trim();
        if (string.IsNullOrEmpty(categoryText))
        {
            return;
        }

        switch (option)
        {
            case CategorisationOptions.NoAction:
                return;

            case CategorisationOptions.AddCat:
                strTemp = parsers.AddCategory(categoryText, mArticleText, Name, out noChange);
                action = "Added " + categoryText;
                break;

            case CategorisationOptions.ReCat:
                if (string.IsNullOrEmpty(categoryText2))
                {
                    return;
                }
                strTemp = Parsers.ReCategoriser(categoryText, categoryText2, mArticleText, out noChange, removeSortKey);
                break;

            case CategorisationOptions.RemoveCat:
                strTemp = Parsers.RemoveCategory(categoryText, mArticleText, out noChange);
                action = "Removed " + categoryText;
                break;

            default:
                throw new ArgumentOutOfRangeException("option");
        }

        if (noChange && skipIfNoChange)
            Trace.TwainSkipped("No Category Changed");
        else if (!noChange)
        {
            TwainChangeArticleText(action, strTemp, false);
            _categorisationMadeChanges = true;
        }
    }

    /// <summary>
    /// Applies the requested categorization operation and performs category cleanup
    /// when general fixes are not enabled.
    /// </summary>
    /// <param name="option">
    /// The categorization action to perform.
    /// </param>
    /// <param name="parsers">
    /// The parser used by categorization and category cleanup.
    /// </param>
    /// <param name="skipIfNoChange">
    /// <see langword="true"/> to skip the article when the categorization operation
    /// makes no changes; otherwise, <see langword="false"/>.
    /// </param>
    /// <param name="categoryText">
    /// The category to add or remove, or the existing category when replacing.
    /// </param>
    /// <param name="categoryText2">
    /// The replacement category when recategorizing.
    /// </param>
    /// <param name="removeSortKey">
    /// <see langword="true"/> to remove the existing sort key during recategorization.
    /// </param>
    /// <param name="generalFixesEnabled">
    /// <see langword="true"/> when general fixes will run later in the processing
    /// pipeline; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when processing may continue; otherwise,
    /// <see langword="false"/> when the article was skipped.
    /// </returns>
    public bool ApplyCategorisationChanges(
        CategorisationOptions option,
        Parsers parsers,
        bool skipIfNoChange,
        string categoryText,
        string categoryText2,
        bool removeSortKey,
        bool generalFixesEnabled)
    {
        if (option == CategorisationOptions.NoAction)
        {
            return true;
        }

        Categorisation(
            option,
            parsers,
            skipIfNoChange,
            categoryText,
            categoryText2,
            removeSortKey);

        if (SkipArticle)
        {
            return false;
        }

        if (!generalFixesEnabled)
        {
            TwainChangeArticleText(
                "Fix categories",
                Parsers.FixCategories(ArticleText),
                true);
        }

        return true;
    }

    /// <summary>
    /// Appends or prepends the specified text to the article and optionally sorts
    /// the resulting metadata.
    /// </summary>
    /// <param name="messageText">
    /// The text to append or prepend. Supported article keywords are expanded
    /// before the text is applied.
    /// </param>
    /// <param name="newlineCount">
    /// The number of newline characters inserted between the existing article text
    /// and the supplied message.
    /// </param>
    /// <param name="append">
    /// <see langword="true"/> to append the message to the article;
    /// <see langword="false"/> to prepend it.
    /// </param>
    /// <param name="sortMetaData">
    /// <see langword="true"/> to sort article metadata after applying the message;
    /// otherwise, <see langword="false"/>.
    /// </param>
    /// <param name="parser">
    /// The parser used when metadata sorting is requested.
    /// </param>
    public void ApplyAppendOrPrependText(
        string messageText,
        int newlineCount,
        bool append,
        bool sortMetaData,
        Parsers parser)
    {
        string newlines =
            new('\n', newlineCount);

        string message =
            Tools.ApplyKeyWords(
                Name,
                messageText);

        if (append)
        {
            TwainChangeArticleText(
                "Appended your message",
                ArticleText + newlines + message,
                false);
        }
        else
        {
            TwainChangeArticleText(
                "Prepended your message",
                message + newlines + ArticleText,
                false);
        }

        if (sortMetaData)
        {
            PerformMetaDataSort(parser);
        }
    }

    /// <summary>
    /// Performs skip checks for find & replace
    /// </summary>
    /// <param name="findAndReplace"></param>
    public void DoFaRSkips(FindandReplace findAndReplace)
    {
        if (_before == FaRChange.MajorChange || _after == FaRChange.MajorChange)
        {
            return;
        }
        if (_before == FaRChange.MinorChange || _after == FaRChange.MinorChange)
        {
            Trace.TwainSkipped("Only minor Find And Replace Changes");
        }
        else if ((_before == FaRChange.NoChange && !findAndReplace.HasAfterProcessingReplacements)
                 || (_before == FaRChange.NotRun && _after == FaRChange.NoChange)
                 || (_before == FaRChange.NoChange && _after == FaRChange.NoChange))
        {
            Trace.TwainSkipped("No Find And Replace Changes");
        }
    }

    /// <summary>
    /// Describes the degree of change made by Find and Replace processing.
    /// </summary>
    enum FaRChange
    {
        /// <summary>
        /// Find and Replace processing has not been run.
        /// </summary>
        NotRun,

        /// <summary>
        /// Find and Replace processing made no changes.
        /// </summary>
        NoChange,

        /// <summary>
        /// Find and Replace processing made a minor change.
        /// </summary>
        MinorChange,

        /// <summary>
        /// Find and Replace processing made a major change.
        /// </summary>
        MajorChange
    }

    /// <summary>
    /// The Find and Replace change state recorded before the main processing stage.
    /// </summary>
    private FaRChange _before = FaRChange.NotRun;

    /// <summary>
    /// The Find and Replace change state recorded after the main processing stage.
    /// </summary>
    private FaRChange _after = FaRChange.NotRun;

    /// <summary>
    /// Records the degree of change made by Find and Replace processing.
    /// </summary>
    /// <param name="after">
    /// <see langword="true"/> to record the result for the post-processing stage;
    /// otherwise, records the result for the pre-processing stage.
    /// </param>
    /// <param name="value">
    /// The degree of change to record.
    /// </param>
    private void SetFaRChange(
        bool after,
        FaRChange value)
    {
        if (after)
        {
            _after = value;
        }
        else
        {
            _before = value;
        }
    }

    /// <summary>
    /// Process a "find and replace"
    /// </summary>
    /// <param name="findAndReplace">A FindandReplace object</param>
    /// <param name="substTemplates">A SubstTemplates object</param>
    /// <param name="replaceSpecial">An MWB ReplaceSpecial object</param>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    /// <param name="skipIfOnlyMinorChange"></param>
    /// <param name="onlyApplyAfter">False if "before", true if "after"</param>
    public void PerformFindAndReplace(FindandReplace findAndReplace, TemplateSubstitutionProcessor substTemplates,
                                          ReplaceSpecial.ReplaceSpecial replaceSpecial, bool skipIfNoChange, bool skipIfOnlyMinorChange, bool onlyApplyAfter)
    {
        // return if no find&replace rules enabled
        if (!findAndReplace.HasProcessingReplacements(onlyApplyAfter) && !replaceSpecial.HasRules && !substTemplates.HasSubstitutions)
            return;

        string changedText = Tools.ConvertFromLocalLineEndings(mArticleText);
        string originalText = changedText, editSummary = string.Empty;

        bool majorChangesMade;
        changedText = findAndReplace.MultipleFindAndReplace(changedText, Name, onlyApplyAfter, ref editSummary, out majorChangesMade);

        bool farMadeMajorChanges = (majorChangesMade && !originalText.Equals(changedText));
        bool AdvFarMadeChanges = false;

        string changedTextByAdvFar = changedText;
        if (!onlyApplyAfter) // Only run "before"
        {
            changedTextByAdvFar = replaceSpecial.ApplyRules(changedText, Name);

            changedTextByAdvFar = substTemplates.SubstituteTemplates(changedTextByAdvFar, Name);

            AdvFarMadeChanges = !changedTextByAdvFar.Equals(changedText);

            if (!farMadeMajorChanges && AdvFarMadeChanges)
            {
                // override minor changes if advanced replacements did something, so we don't skip
                SetFaRChange(false, FaRChange.MajorChange);
            }
        }

        if (originalText.Equals(changedTextByAdvFar))
        {
            if (skipIfNoChange)
                SetFaRChange(onlyApplyAfter, FaRChange.NoChange);

            //No changes, so nothing to change in article text (but we're not skipping either)
            return;
        }
        // Do not skip for "minor change" if advanced find & replace made changes
        else if (!farMadeMajorChanges && !AdvFarMadeChanges && skipIfOnlyMinorChange)
        {
            SetFaRChange(onlyApplyAfter, FaRChange.MinorChange);
        }
        else
        {
            SetFaRChange(onlyApplyAfter, FaRChange.MajorChange);
        }

        TwainChangeArticleText("Find and replace applied" + editSummary,
                             Tools.ConvertToLocalLineEndings(changedTextByAdvFar), true);
        AppendToSummary(editSummary);
    }

    /// <summary>
    /// Applies regex-based typo corrections and records any resulting
    /// edit-summary contribution.
    /// </summary>
    /// <param name="regexTypos">
    /// The typo correction processor.
    /// </param>
    /// <param name="skipIfNoChange">
    /// Whether to skip the article when no typo corrections are made.
    /// </param>
    public void PerformTypoFixes(
        RegExTypoFix regexTypos,
        bool skipIfNoChange)
    {
        ArgumentNullException.ThrowIfNull(regexTypos);

        string originalText = mArticleText;

        string updatedText = regexTypos.PerformTypoFixes(
            originalText,
            out bool noChange,
            out string tmpEditSummary,
            Name);

        if (noChange && skipIfNoChange)
        {
            Trace.TwainSkipped("No typo fixes");
            return;
        }

        if (noChange)
        {
            return;
        }

        TwainChangeArticleText(
            tmpEditSummary,
            updatedText,
            false);

        // Preserve the existing legacy edit-summary behavior.
        AppendToSummary(tmpEditSummary);

        // Only record a structured contribution when the article text
        // actually changed and a description was supplied.
        if (!string.Equals(
                originalText,
                updatedText,
                StringComparison.Ordinal)
            && !string.IsNullOrWhiteSpace(tmpEditSummary))
        {
            EditSummaryCollector.Add(
                new EditSummaryContribution
                {
                    Category = EditSummaryCategory.TypoCorrections,
                    Description = tmpEditSummary.Trim()
                });
        }
    }

    /// <summary>
    /// "Auto tag" (Adds/removes wikify or stub tags if necessary)
    /// </summary>
    /// <param name="parsers">An initialized Parsers object</param>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    /// <param name="restrictOrphanTagging"></param>
    public void AutoTag(Parsers parsers, bool skipIfNoChange, bool restrictOrphanTagging)
    {
        string tmpEditSummary = string.Empty;
        bool noChange;
        string strTemp = parsers.Tagger(mArticleText, Name, restrictOrphanTagging, out noChange, ref tmpEditSummary);

        if (skipIfNoChange && noChange)
            Trace.TwainSkipped("No Tag changed");
        else if (!noChange)
        {
            TwainChangeArticleText("Auto tagger changes applied " + tmpEditSummary, strTemp, false);
            AppendToSummary(tmpEditSummary);
        }
    }

    /// <summary>
    /// Applies automatic tagging using the supplied wiki session.
    /// </summary>
    /// <param name="parsers">An initialized Parsers object.</param>
    /// <param name="skipIfNoChange">Whether to skip when no tags change.</param>
    /// <param name="restrictOrphanTagging">Whether orphan tagging is restricted.</param>
    /// <param name="session">The active wiki session.</param>
    public void AutoTag(
        Parsers parsers,
        bool skipIfNoChange,
        bool restrictOrphanTagging,
        Session session)
    {
        ArgumentNullException.ThrowIfNull(session);

        string tmpEditSummary = string.Empty;
        bool noChange;

        string strTemp = parsers.Tagger(
            mArticleText,
            Name,
            restrictOrphanTagging,
            out noChange,
            ref tmpEditSummary,
            session);

        if (skipIfNoChange && noChange)
            Trace.TwainSkipped("No Tag changed");
        else if (!noChange)
        {
            TwainChangeArticleText(
                "Auto tagger changes applied " + tmpEditSummary,
                strTemp,
                false);

            AppendToSummary(tmpEditSummary);
        }
    }


    /// <summary>
    /// Applies minor article corrections while preserving
    /// existing change detection and skip behavior.
    /// </summary>
    /// <param name="langCode">The wiki's language code.</param>
    /// <param name="skipIfNoChange">
    /// True if the article should be skipped when no qualifying
    /// changes are made.
    /// </param>
    /// <param name="enabledGeneralFixes">
    /// The enabled General Fixes selections.
    /// Null indicates catalog defaults.
    /// </param>
    protected bool MinorFixes(
        string langCode,
        bool skipIfNoChange,
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes)
    {
        bool noInterwikiChanges;

        TwainChangeArticleText(
            "Fixed interwikis",
            Parsers.InterwikiConversions(
                mArticleText,
                out noInterwikiChanges),
            true);

        if (langCode != "en" && langCode != "simple")
            return false;

        string originalText = mArticleText;
        string updatedText = mArticleText;

        // Preserve existing general conversion restrictions.
        if (ShouldApplyGeneralConversions())
        {
            updatedText = Parsers.Conversions(updatedText);
        }

        // Fix wiki syntax in mainspace.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixSyntax))
        {
            updatedText = Parsers.FixSyntaxMainspace(
                updatedText,
                Name);
        }

        // Fix living-things-related dates.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixLivingThingsRelatedDates))
        {
            updatedText =
                Parsers.FixLivingThingsRelatedDates(updatedText);
        }

        // Fix headings.
        bool noHeadingChanges = true;

        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixHeadings))
        {
            updatedText = Parsers.FixHeadings(
                updatedText,
                Name,
                out noHeadingChanges);
        }

        bool anyChanges = !string.Equals(
            originalText,
            updatedText,
            StringComparison.Ordinal);

        if (skipIfNoChange && !anyChanges)
        {
            Trace.TwainSkipped("No header errors");
            return false;
        }

        if (!noHeadingChanges)
        {
            TwainChangeArticleText(
                "Fixed header errors",
                updatedText,
                true);
        }
        else
        {
            TwainChangeArticleText(
                "Fixed minor formatting issues",
                updatedText,
                true);

            if (skipIfNoChange)
                Trace.TwainSkipped("No header errors");
        }

        return anyChanges;
    }


    /// <summary>
    /// Determines whether general article conversions should be applied to the
    /// current page.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when general conversions should be applied;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// General conversions are excluded for template documentation and sandbox
    /// subpages, and for category pages on Wikimedia Commons.
    /// </remarks>
    private bool ShouldApplyGeneralConversions()
    {
        int pageNamespace =
            Namespace.Determine(Name);

        bool isTemplateDocumentationOrSandbox =
            pageNamespace.Equals(Namespace.Template) &&
            (Name.EndsWith("/doc") ||
             Name.EndsWith("/sandbox"));

        bool isCommonsCategory =
            Variables.IsCommons &&
            pageNamespace.Equals(Namespace.Category);

        return !isTemplateDocumentationOrSandbox &&
            !isCommonsCategory;
    }

    /// <summary>
    /// Sets Default Sort on Article if Necessary / clean diacritics
    /// </summary>
    /// <param name="langCode">The wiki's language code</param>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    /// <param name="restrictDefaultsortAddition"></param>
    public void SetDefaultSort(string langCode, bool skipIfNoChange, bool restrictDefaultsortAddition)
    {
        if ((langCode.Equals("en") || langCode.Equals("simple")) && Variables.IsWikimediaProject && !Variables.IsWikimediaMonolingualProject)
        {
            bool noChange;
            string strTemp = Parsers.ChangeToDefaultSort(mArticleText, Name, out noChange, restrictDefaultsortAddition);

            if (skipIfNoChange && noChange)
                Trace.TwainSkipped("No DefaultSort Added");
            else if (!noChange)
                TwainChangeArticleText("DefaultSort Added/Diacritics cleaned", strTemp, true);
        }
    }

    /// <summary>
    /// Sets Default Sort on Article if Necessary / clean diacritics, in restricted addition mode
    /// </summary>
    /// <param name="langCode">The wiki's language code</param>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    public void SetDefaultSort(string langCode, bool skipIfNoChange)
    {
        SetDefaultSort(langCode, skipIfNoChange, true);
    }

    /// <summary>
    /// Corrects common formatting errors in dates in external reference citation templates (doesn't link/delink dates)
    /// </summary>
    /// <param name="parsers"></param>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    public void CiteTemplateDates(Parsers parsers, bool skipIfNoChange)
    {
        bool noChange;
        string strTemp = parsers.CiteTemplateDates(mArticleText, out noChange);

        if (skipIfNoChange && noChange)
            Trace.TwainSkipped("No Citation template dates fixed");
        else if (!noChange)
            TwainChangeArticleText("Citation template dates fixed", strTemp, true);
    }

    /// <summary>
    /// Adds [[Category:XXXX births]], [[Category:XXXX deaths]], [[Category:Living people]] etc. to articles about people where available, for en-wiki only
    /// Removes Date of birth missing/Date of birth missing (living people) category if full DOB in {{birth date and age}}
    /// </summary>
    /// <param name="parsers"></param>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    public void FixPeopleCategories(Parsers parsers, bool skipIfNoChange)
    {
        bool noChange, noChange2;
        string strTemp = parsers.FixPeopleCategories(mArticleText, Name, true, out noChange);

        strTemp = Parsers.LivingPeople(strTemp, Name, out noChange2);

        // call conversions if FixPeopleCategories made changes as may now require {{multiple issues}} template updates etc.
        if (!noChange)
            strTemp = Parsers.Conversions(strTemp);

        if (!noChange2)
            noChange = false;

        if (skipIfNoChange && noChange)
            Trace.TwainSkipped("No human category changes");
        else if (!noChange)
            TwainChangeArticleText("Human category changes", strTemp, true);
    }

    /// <summary>
    /// Fix link syntax
    /// </summary>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    public void FixLinks(bool skipIfNoChange)
    {
        bool noChange;
        string strTemp = Parsers.FixLinks(mArticleText, Name, out noChange);
        if (noChange && skipIfNoChange)
            Trace.TwainSkipped("No bad links");
        else if (!noChange)
            TwainChangeArticleText("Fixed links", strTemp, false);
    }

    /// <summary>
    /// Add bullet points to external links, if necessary
    /// </summary>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    public void BulletExternalLinks(bool skipIfNoChange)
    {
        bool noChange;
        string strTemp = Parsers.BulletExternalLinks(mArticleText, out noChange);
        if (skipIfNoChange && noChange)
            Trace.TwainSkipped("No missing bulleted links");
        else if (!noChange)
            TwainChangeArticleText("Bulleted external links", strTemp, false);
    }

    /// <summary>
    /// '''Emboldens''' the first occurrence of the article title, if not already bold
    /// </summary>
    /// <param name="parsers"></param>
    /// <param name="skipIfNoChange">True if the article should be skipped if no changes are made</param>
    public void EmboldenTitles(Parsers parsers, bool skipIfNoChange)
    {
        bool noChange;
        string strTemp = parsers.BoldTitle(mArticleText, Name, out noChange);
        if (skipIfNoChange && noChange)
            Trace.TwainSkipped("No Titles to embolden");
        else if (!noChange)
            TwainChangeArticleText("Emboldened titles", strTemp, false);
    }

    /// <summary>
    /// Indicates whether custom module processing has modified the article.
    /// </summary>
    private bool _customModuleMadeChanges;

    /// <summary>
    /// Sends the current article to a custom module for processing and applies
    /// the returned article text and edit summary.
    /// </summary>
    /// <param name="module">The custom module to execute.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="module"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the module returns invalid article text or appears to return
    /// article content as its edit summary.
    /// </exception>
    public void SendPageToCustomModule(IModule module)
    {
        if (module == null)
            throw new ArgumentNullException(nameof(module));

        IProcessArticleEventArgs processArticleEventArgs = this;

        // Prevent values from an earlier plugin or module invocation
        // from being reused during the current processing pass.
        mPluginEditSummary = string.Empty;
        mPluginSkip = false;

        string originalArticleText = processArticleEventArgs.ArticleText;

        string updatedArticleText = module.ProcessArticle(
            originalArticleText,
            processArticleEventArgs.ArticleTitle,
            NameSpaceKey,
            out string editSummary,
            out bool skipArticle);

        ValidateCustomModuleEditSummary(
            editSummary,
            originalArticleText,
            updatedArticleText);

        _customModuleMadeChanges =
            !string.Equals(
                updatedArticleText,
                originalArticleText,
                StringComparison.Ordinal);

        // Take updated article text even when skipArticle is true so that
        // re-parse mode retains changes made by the custom module.
        TwainChangeArticleText(
            "Custom module changes",
            updatedArticleText,
            false);


        string effectiveEditSummary =
            _customModuleMadeChanges && !skipArticle &&
            string.IsNullOrWhiteSpace(editSummary)
                ? "Custom module: Changes made"
                : editSummary;


        if (!string.IsNullOrWhiteSpace(effectiveEditSummary))
        {
            string moduleSummary = effectiveEditSummary.Trim();

            if (!moduleSummary.StartsWith(
                    "Custom Module:",
                    StringComparison.OrdinalIgnoreCase))
            {
                moduleSummary = $"Custom Module: {moduleSummary}";
            }

            processArticleEventArgs.EditSummary = moduleSummary;
        }
        else
        {
            processArticleEventArgs.EditSummary = string.Empty;
        }


        processArticleEventArgs.Skip = skipArticle;

        if (!skipArticle)
        {
            if (_customModuleMadeChanges)
            {
                EditSummaryCollector.Add(
                    new EditSummaryContribution
                    {
                        Category = EditSummaryCategory.CustomModule,
                        Description = effectiveEditSummary.Trim()
                    });
            }

            AppendPluginEditSummary();
        }
    }

    /// <summary>
    /// Validates the edit summary returned by a custom module before it is
    /// incorporated into the article's accumulated edit summary.
    /// </summary>
    /// <param name="editSummary">
    /// The edit summary returned by the custom module.
    /// </param>
    /// <param name="originalArticleText">
    /// The article text supplied to the custom module before processing.
    /// </param>
    /// <param name="updatedArticleText">
    /// The article text returned by the custom module after processing.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the custom module appears to have returned article text through
    /// its edit-summary output parameter instead of supplying a brief description
    /// of the changes it made.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Custom modules communicate two independent pieces of information:
    /// </para>
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// The updated article text is returned as the method's return value.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// The edit summary is returned through the <c>Summary</c> output parameter.
    /// </description>
    /// </item>
    /// </list>
    /// <para>
    /// This helper detects cases where the article text has been mistakenly
    /// assigned to the edit summary. Performing this validation before the
    /// summary is stored prevents article content from being appended to the
    /// final edit summary and provides a diagnostic that identifies the contract
    /// violation.
    /// </para>
    /// </remarks>
    private static void ValidateCustomModuleEditSummary(
        string editSummary,
        string originalArticleText,
        string updatedArticleText)
    {
        // Empty or whitespace-only summaries are valid. A module is not required
        // to contribute an edit summary when no summary text is appropriate.
        if (string.IsNullOrWhiteSpace(editSummary))
            return;

        string trimmedSummary = editSummary.Trim();

        // Compare the returned summary against both the original and updated article
        // text. A match (or embedded match) strongly indicates that the module
        // accidentally returned article content through its Summary output parameter.
        bool equalsOriginalArticle =
            string.Equals(
                trimmedSummary,
                originalArticleText?.Trim(),
                StringComparison.Ordinal);

        bool equalsUpdatedArticle =
            string.Equals(
                trimmedSummary,
                updatedArticleText?.Trim(),
                StringComparison.Ordinal);

        bool containsOriginalArticle =
            !string.IsNullOrEmpty(originalArticleText)
            && trimmedSummary.Contains(
                originalArticleText,
                StringComparison.Ordinal);

        bool containsUpdatedArticle =
            !string.IsNullOrEmpty(updatedArticleText)
            && trimmedSummary.Contains(
                updatedArticleText,
                StringComparison.Ordinal);

        if (equalsOriginalArticle
            || equalsUpdatedArticle
            || containsOriginalArticle
            || containsUpdatedArticle)
        {
            // Extremely long edit summaries are usually unintended. Although length
            // alone is not proof of a contract violation, rejecting unusually large
            // values helps identify modules that may be returning processed article
            // text instead of a concise summary.
            throw new InvalidOperationException(
                "The custom module returned article text through its edit-summary "
                + $"output. The returned summary contains {trimmedSummary.Length:N0} "
                + "characters. Custom modules must return updated article text as "
                + "the ProcessArticle return value and place only a brief edit "
                + "description in the Summary output parameter.");
        }

        const int diagnosticLengthLimit = 1_000;

        if (trimmedSummary.Length > diagnosticLengthLimit)
        {
            throw new InvalidOperationException(
                "The custom module returned an unusually long edit summary of "
                + $"{trimmedSummary.Length:N0} characters. Verify that the module "
                + "assigns a brief description to Summary rather than assigning "
                + "processed article text.");
        }
    }
    #endregion

    /// <summary>
    /// Applies the result of a disambiguation operation to the article
    /// and records the associated edit-summary contributions.
    /// </summary>
    /// <param name="dabLinkText">
    /// The disambiguation link that was processed.
    /// </param>
    /// <param name="articleText">
    /// The article text produced by the disambiguation operation.
    /// </param>
    /// <param name="noChange">
    /// Whether the disambiguation operation left the article unchanged.
    /// </param>
    /// <param name="skipIfNoChange">
    /// Whether the article should be skipped when no disambiguation
    /// change was made.
    /// </param>
    /// <param name="corrections">
    /// The individual corrections produced by the disambiguation
    /// operation, when available.
    /// </param>
    public void ApplyDisambiguationResult(
        string dabLinkText,
        string articleText,
        bool noChange,
        bool skipIfNoChange,
        IReadOnlyList<
            DisambiguationProcessor.DisambiguationCorrection>? corrections = null)
    {
        if (noChange)
        {
            if (skipIfNoChange)
            {
                Trace.TwainSkipped("No disambiguation");
            }

            return;
        }

        string fallbackSummary =
            "Disambiguation: " + dabLinkText;

        IReadOnlyList<EditSummaryContribution> contributions =
            corrections is not null
                ? DisambiguationProcessor.CreateSummaryContributions(
                    corrections)
                : Array.Empty<EditSummaryContribution>();

        TwainChangeArticleText(
            fallbackSummary,
            articleText,
            false);

        if (contributions.Count == 0)
        {
            AppendToSummary(fallbackSummary);

            EditSummaryCollector.Add(
                new EditSummaryContribution
                {
                    Category = EditSummaryCategory.Disambiguation,
                    Description = fallbackSummary,
                    ShortDescription = "Disambiguation"
                });

            return;
        }

        foreach (EditSummaryContribution contribution in contributions)
        {
            AppendToSummary(contribution.Description);

            EditSummaryCollector.Add(contribution);
        }
    }

    #region Article text modifiers
    /// <summary>
    /// Modify the article text, and log the reason
    /// </summary>
    /// <param name="changedBy">Which application or module changed the text</param>
    /// <param name="reason">Why the text was changed</param>
    /// <param name="newText">The new text</param>
    /// <param name="checkIfChanged">Check if the new text does differ from the existing text before logging it; exits silently if this param is true and there was no change</param>
    public void ChangeArticleText(string changedBy, string reason, string newText, bool checkIfChanged)
    {
        if (checkIfChanged && newText.Equals(mArticleText)) return;

        mArticleText = newText;
        mAWBLogListener.WriteLine(reason, changedBy);
    }

    /// <summary>
    /// A subroutine allowing Twain to modify the article text. Passes through to ChangeArticleText()
    /// </summary>
    public void TwainChangeArticleText(string reason, string newText, bool checkIfChanged)
    {
        ChangeArticleText("Twain", reason, newText, checkIfChanged);
    }

    /// <summary>
    /// A subroutine allowing Twain to modify the article text. Passes through to ChangeArticleText()
    /// </summary>
    /// <param name="reason">Why the text was changed</param>
    /// <param name="newText">The new text</param>
    /// <param name="checkIfChanged">Check if the new text does differ from the existing text before logging it; exits silently if this param is true and there was no change</param>
    /// <param name="performsSignificantChanges">indicates whether the general fix function makes 'significant' changes</param>
    public void TwainChangeArticleText(string reason, string newText, bool checkIfChanged, bool performsSignificantChanges)
    {
        if (performsSignificantChanges && (newText != mArticleText))
            _generalFixesSignificantChange = true;

        TwainChangeArticleText(reason, newText, checkIfChanged);
    }

    /// <summary>
    /// Allows plugins to modify the article text.
    /// Plugins should set their own log entry using the object passed in ProcessArticle()
    /// </summary>
    /// <param name="newText"></param>
    public void PluginChangeArticleText(string newText)
    {
        mArticleText = newText;
    }
    #endregion

    #region Misc subroutines
    /// <summary>
    /// Appends the pending plugin edit summary to the article's edit summary and
    /// clears the pending plugin summary.
    /// </summary>
    public void AppendPluginEditSummary()
    {
        if (mPluginEditSummary.Length > 0)
        {
            AppendToSummary(
                mPluginEditSummary.Trim());

            mPluginEditSummary = string.Empty;
        }
    }

    /// <summary>
    /// Hides supported portions of the article text from subsequent processing.
    /// </summary>
    /// <param name="removeText">
    /// The text-hiding processor to apply to the article text.
    /// </param>
    public void HideText(HideText removeText)
    {
        mArticleText =
            removeText.Hide(mArticleText);
    }

    /// <summary>
    /// Restores article text previously hidden by <see cref="HideText(HideText)"/>.
    /// </summary>
    /// <param name="removeText">
    /// The text-hiding processor used to restore the hidden article text.
    /// </param>
    public void UnHideText(HideText removeText)
    {
        mArticleText =
            removeText.AddBack(mArticleText);
    }

    /// <summary>
    /// Hides additional portions of the article text from subsequent processing.
    /// </summary>
    /// <param name="removeText">
    /// The text-hiding processor to apply to the article text.
    /// </param>
    public void HideMoreText(HideText removeText)
    {
        mArticleText =
            removeText.HideMore(mArticleText);
    }

    /// <summary>
    /// Restores article text previously hidden by
    /// <see cref="HideMoreText(HideText)"/>.
    /// </summary>
    /// <param name="removeText">
    /// The text-hiding processor used to restore the additional hidden article
    /// text.
    /// </param>
    public void UnHideMoreText(HideText removeText)
    {
        mArticleText =
            removeText.AddBackMore(mArticleText);
    }
    #endregion

    #region Overrides
    /// <summary>
    /// Returns the article's full title.
    /// </summary>
    /// <returns>
    /// The article title.
    /// </returns>
    public override string ToString()
    {
        return Name;
    }

    /// <summary>
    /// Returns a hash code based on the article title.
    /// </summary>
    /// <returns>
    /// A hash code for the article.
    /// </returns>
    public override int GetHashCode()
    {
        return Name.GetHashCode();
    }

    /// <summary>
    /// Determines whether this article has the same title as another article or
    /// as the supplied string.
    /// </summary>
    /// <param name="obj">
    /// The object to compare with this article.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="obj"/> is an
    /// <see cref="Article"/> with the same title or a matching title string;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public override bool Equals(object obj)
    {
        Article article = obj as Article;

        if (article == null)
        {
            if (obj is string)
            {
                return Name == obj as string;
            }

            return false;
        }

        return this == article;
    }

    /// <summary>
    /// Determines whether this article has the same title as another article.
    /// </summary>
    /// <param name="article">
    /// The article to compare with this article.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the articles have the same title; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    public bool Equals(Article article)
    {
        return this == article;
    }

    /// <summary>
    /// Compares this article with another article by title using ordinal string
    /// comparison.
    /// </summary>
    /// <param name="other">
    /// The article to compare with this article.
    /// </param>
    /// <returns>
    /// A value less than zero if this article sorts before
    /// <paramref name="other"/>, zero if their titles are equal, or a value
    /// greater than zero if this article sorts after <paramref name="other"/>.
    /// </returns>
    /// <remarks>
    /// Ordinal comparison sorts by Unicode code point to match MediaWiki's
    /// expected article-title sorting behavior.
    /// </remarks>
    public int CompareTo(Article other)
    {
        return string.CompareOrdinal(
            Name,
            other.Name);
    }

    #endregion

    /// <summary>
    /// Determines whether two articles have the same title.
    /// </summary>
    /// <param name="a">
    /// The first article to compare.
    /// </param>
    /// <param name="b">
    /// The second article to compare.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when both references are the same instance, both
    /// are <see langword="null"/>, or their titles are equal; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    public static bool operator ==(
        Article a,
        Article b)
    {
        // If both are null, or both reference the same instance, return true.
        if (ReferenceEquals(a, b))
        {
            return true;
        }

        if ((object)a == null ||
            (object)b == null)
        {
            return false;
        }

        return a.Name == b.Name;
    }

    public static bool operator !=(Article a, Article b)
    {
        return !(a == b);
    }

    #region Interfaces

    // IMyTraceListener IProcessArticleEventArgs.AWBLogItem
    // { get { return mAWBLogListener; } }

    string IProcessArticleEventArgs.ArticleTitle
    { get { return Name; } }

    string IProcessArticleEventArgs.EditSummary
    {
        get => mPluginEditSummary;
        set => mPluginEditSummary = value?.Trim() ?? string.Empty;
    }

    bool IProcessArticleEventArgs.Skip
    { get { return mPluginSkip; } set { mPluginSkip = value; } }

    [XmlIgnore]
    public Exists Exists { get; protected set; }
    #endregion

    #region General fixes
    private bool _generalFixesCausedChange, _textAlreadyChanged, _generalFixesSignificantChange, _universalGeneralFixesCausedChange;
    private string _afterGeneralFixesArticleText;
    private readonly HideText HiderHideExtLinksImages = new HideText(true, true, true);


    /// <summary>
    /// Performs the configured general fixes on the article.
    /// </summary>
    /// <param name="parsers">The parser used for general fixes.</param>
    /// <param name="removeText">The text-hiding helper.</param>
    /// <param name="skip">The configured skip options.</param>
    /// <param name="replaceReferenceTags">
    /// Whether to replace legacy reference-list markup.
    /// </param>
    /// <param name="restrictDefaultsortAddition">
    /// Whether to restrict automatic DEFAULTSORT changes.
    /// </param>
    /// <param name="noMOSComplianceFixes">
    /// Whether to exclude Manual of Style compliance fixes.
    /// </param>
    /// <param name="enabledGeneralFixes">
    /// The individual general fixes enabled for this processing pass.
    /// Null indicates catalog defaults.
    /// </param>
    public void PerformGeneralFixes(
        Parsers parsers,
        HideText removeText,
        ISkipOptions skip,
        bool replaceReferenceTags,
        bool restrictDefaultsortAddition,
        bool noMOSComplianceFixes,
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes = null)
    {
        // TODO: Review which general fixes should be labeled significant.
        BeforeGeneralFixesTextChanged();

        // Preserve the original date-context flags before initial fixes.
        string zeroth = WikiRegexes.ZerothSection.Match(ArticleText).Value;

        bool circaLink = WikiRegexes.CircaLinkTemplate.IsMatch(ArticleText);

        bool floruit =
            !zeroth.Contains(@"[[floruit|fl.]]") &&
            WikiRegexes.UnlinkedFloruit.IsMatch(zeroth);

        // Initial general fixes.
        HideMoreText(HiderHideExtLinksImages);
        Variables.Profiler.Profile("HideMoreText");

        ApplyInitialGeneralFixes(
            parsers,
            noMOSComplianceFixes,
            circaLink,
            floruit,
            enabledGeneralFixes);

        UnHideMoreText(HiderHideExtLinksImages);
        Variables.Profiler.Profile("UnHideMoreText");

        // Hide protected text before redirect or article processing.
        HideText(removeText);
        Variables.Profiler.Profile("HideText");

        if (Tools.IsRedirect(ArticleText))
        {
            ApplyRedirectGeneralFixes(enabledGeneralFixes);
        }
        else
        {
            // Link, syntax, and template processing.
            ApplyLinkAndTemplateGeneralFixes(
                skip,
                enabledGeneralFixes);

            // Article formatting and MinorFixes.
            ApplyArticleFormattingGeneralFixes(
                parsers,
                skip,
                enabledGeneralFixes);

            // Categories and images.
            ApplyCategoryAndImageGeneralFixes(
                parsers,
                skip,
                enabledGeneralFixes);

            // Citation, link, and template processing.
            ApplyCitationAndLinkGeneralFixes(
                parsers,
                skip,
                replaceReferenceTags,
                enabledGeneralFixes);

            // Reference processing.
            ApplyReferenceGeneralFixes(enabledGeneralFixes);
        }

        // Restore hidden article text.
        UnHideText(removeText);
        Variables.Profiler.Profile("UnHideText");

        ApplyFinalGeneralFixes(
            parsers,
            skip,
            restrictDefaultsortAddition,
            enabledGeneralFixes);

        AfterGeneralFixesTextChanged();

        Variables.Profiler.Profile("End of general fixes");
    }

    private void ApplyInitialGeneralFixes(
        Parsers parsers,
        bool noMOSComplianceFixes,
        bool circaLink,
        bool floruit,
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes)
    {
        // Temperature fixes are independent of MOS restrictions.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixTemperatures))
        {
            TwainChangeArticleText(
                "Fix temperatures",
                Parsers.FixTemperatures(ArticleText),
                true);

            Variables.Profiler.Profile("FixTemperatures");
        }

        // Preserve the existing MOS compliance restriction.
        if (!noMOSComplianceFixes)
        {
            if (IsGeneralFixEnabled(
                    enabledGeneralFixes,
                    GeneralFixId.FixNonBreakingSpaces))
            {
                TwainChangeArticleText(
                    "Fix non-breaking spaces",
                    parsers.FixNonBreakingSpaces(ArticleText),
                    true);

                Variables.Profiler.Profile("FixNonBreakingSpaces");
            }

            // Normalize dashes and related punctuation.
            if (IsGeneralFixEnabled(
                    enabledGeneralFixes,
                    GeneralFixId.Mdashes))
            {
                TwainChangeArticleText(
                    "Mdashes",
                    parsers.Mdashes(ArticleText, Name),
                    true);

                Variables.Profiler.Profile("Mdashes");
            }

            // Normalize date ordinals and "of" expressions.
            if (IsGeneralFixEnabled(
                    enabledGeneralFixes,
                    GeneralFixId.FixDateOrdinalsAndOf))
            {
                TwainChangeArticleText(
                    "Fix Date Ordinals/Of",
                    parsers.FixDateOrdinalsAndOf(ArticleText, Name),
                    true,
                    true);

                Variables.Profiler.Profile("FixDateOrdinalsAndOf");
            }
        }

        // Normalize paragraph breaks.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixBrParagraphs))
        {
            TwainChangeArticleText(
                "FixBrParagraphs",
                parsers.FixBrParagraphs(ArticleText).Trim(),
                true);

            Variables.Profiler.Profile("FixBrParagraphs");
        }

        // Date normalization for non-redirect articles.
        if (!Tools.IsRedirect(ArticleText) &&
            IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixDatesB))
        {
            TwainChangeArticleText(
                "Fix dates 1",
                parsers.FixDatesB(
                    ArticleText,
                    circaLink,
                    floruit).Trim(),
                true);

            Variables.Profiler.Profile("FixDates1");
        }
    }


    private void ApplyRedirectGeneralFixes(
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes)
    {
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.RedirectTagger))
        {
            TwainChangeArticleText(
                "Redirect tagger",
                Parsers.RedirectTagger(ArticleText, Name),
                true);

            Variables.Profiler.Profile("RedirectTagger");
        }

        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixSyntaxRedirects))
        {
            TwainChangeArticleText(
                "Fix syntax redirects",
                Parsers.FixSyntaxRedirects(ArticleText),
                true);

            Variables.Profiler.Profile("FixSyntaxRedirects");
        }

        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.SimplifyLinks))
        {
            TwainChangeArticleText(
                "Simplify links",
                Parsers.SimplifyLinks(ArticleText),
                true);

            Variables.Profiler.Profile("SimplifyLinks");
        }
    }

    private void ApplyLinkAndTemplateGeneralFixes(
        ISkipOptions skip,
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes)
    {
        if (IsGeneralFixEnabled(
            enabledGeneralFixes,
            GeneralFixId.FixLinkWhitespace))
        {
            TwainChangeArticleText(
                "Fix whitespace in links",
                Parsers.FixLinkWhitespace(ArticleText, Name),
                true);
        }

        if (IsGeneralFixEnabled(
            enabledGeneralFixes,
            GeneralFixId.BulletExternalLinks))
        {
            BulletExternalLinks(skip.SkipNoBulletedLink);
            Variables.Profiler.Profile("BulletExternalLinks");
        }

        // Does significant fixes; call before MinorFixes.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixSyntax))
        {
            TwainChangeArticleText(
                "Fix syntax",
                Parsers.FixSyntax(ArticleText),
                true,
                true);

            Variables.Profiler.Profile("FixSyntax");
        }

        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.TemplateRedirects))
        {
            TwainChangeArticleText(
                "Template redirects",
                Parsers.TemplateRedirects(
                    ArticleText,
                    WikiRegexes.TemplateRedirects),
                true);

            Variables.Profiler.Profile("TemplateRedirects");
        }

        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.RenameTemplateParameters))
        {
            TwainChangeArticleText(
                "Rename Template Parameters",
                Parsers.RenameTemplateParameters(
                    ArticleText,
                    WikiRegexes.RenamedTemplateParameters),
                true);

            Variables.Profiler.Profile("RenameTemplateParameters");
        }

    }


    private void ApplyArticleFormattingGeneralFixes(
        Parsers parsers,
        ISkipOptions skip,
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes)
    {
        // Must run before MinorFixes.
        // This fix applies only to English Wikipedia.
        if (Variables.IsWikipediaEN &&
            IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.MultipleIssues))
        {
            TwainChangeArticleText(
                "Fixes for {{Multiple issues}}",
                parsers.MultipleIssues(ArticleText),
                true);

            Variables.Profiler.Profile("MultipleIssues");
        }

        // Must run before FixLinks.
        if (NameSpaceKey != Namespace.Category &&
            IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.EmboldenTitles))
        {
            EmboldenTitles(parsers, skip.SkipNoBoldTitle);
            Variables.Profiler.Profile("EmboldenTitles");
        }

        bool changesByMF =
            MinorFixes(
                Variables.LangCode,
                skip.SkipNoHeaderError,
                enabledGeneralFixes);

        Variables.Profiler.Profile("MinorFixes");

        if (changesByMF)
        {
            if (IsGeneralFixEnabled(
                    enabledGeneralFixes,
                    GeneralFixId.EmboldenTitles))
            {
                EmboldenTitles(parsers, false);
                Variables.Profiler.Profile("EmboldenTitles");
            }

            if (IsGeneralFixEnabled(
                    enabledGeneralFixes,
                    GeneralFixId.BulletExternalLinks))
            {
                BulletExternalLinks(skip.SkipNoBulletedLink);
                Variables.Profiler.Profile("BulletExternalLinks");
            }
        }
    }


    private void ApplyCategoryAndImageGeneralFixes(
        Parsers parsers,
        ISkipOptions skip,
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes)
    {
        // Fix people categories.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixPeopleCategories))
        {
            FixPeopleCategories(
                parsers,
                skip.SkipNoPeopleCategoriesFixed);

            Variables.Profiler.Profile("FixPeopleCategories");
        }

        // Fix categories.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixCategories))
        {
            TwainChangeArticleText(
                "Fix categories",
                Parsers.FixCategories(ArticleText),
                true);

            Variables.Profiler.Profile("FixCategories");
        }

        // Fix images.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixImages))
        {
            TwainChangeArticleText(
                "Fix images",
                Parsers.FixImages(ArticleText),
                true);

            Variables.Profiler.Profile("FixImages");
        }
    }

    private void ApplyCitationAndLinkGeneralFixes(
        Parsers parsers,
        ISkipOptions skip,
        bool replaceReferenceTags,
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes)
    {
        // Citation dates.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.CiteTemplateDates))
        {
            CiteTemplateDates(
                parsers,
                skip.SkipNoCiteTemplateDatesFixed);

            Variables.Profiler.Profile("CiteTemplateDates");
        }

        // Link processing.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixLinks))
        {
            FixLinks(skip.SkipNoBadLink);
            Variables.Profiler.Profile("FixLinks");
        }

        // Simplify links.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.SimplifyLinks))
        {
            TwainChangeArticleText(
                "Simplify links",
                Parsers.SimplifyLinks(ArticleText),
                true);

            Variables.Profiler.Profile("SimplifyLinks");
        }

        // Citation templates.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixCitationTemplates))
        {
            TwainChangeArticleText(
                "Fix citation templates",
                Parsers.FixCitationTemplates(ArticleText),
                true,
                true);

            Variables.Profiler.Profile("FixCitationTemplates");
        }

        // Main article templates.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixMainArticle))
        {
            TwainChangeArticleText(
                "Fix main article",
                Parsers.FixMainArticle(ArticleText),
                true);

            Variables.Profiler.Profile("FixMainArticle");
        }

        // Reference list tags.
        if (replaceReferenceTags &&
            !Variables.LangCode.Equals("de") &&
            IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixReferenceListTags))
        {
            TwainChangeArticleText(
                "Fix reference tags",
                Parsers.FixReferenceListTags(ArticleText),
                true);

            Variables.Profiler.Profile("FixReferenceListTags");
        }

        // Empty links and templates.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixEmptyLinksAndTemplates))
        {
            TwainChangeArticleText(
                "Fix empty links and templates",
                Parsers.FixEmptyLinksAndTemplates(ArticleText),
                true);

            Variables.Profiler.Profile("FixEmptyLinksAndTemplates");
        }
    }

    private void ApplyReferenceGeneralFixes(
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes)
    {
        // Simplify reference tags.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.SimplifyReferenceTags))
        {
            TwainChangeArticleText(
                "Fix empty references",
                Parsers.SimplifyReferenceTags(ArticleText),
                true);

            Variables.Profiler.Profile("FixEmptyReferences");
        }

        // Fix reference tags.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixReferenceTags))
        {
            TwainChangeArticleText(
                "FixReferenceTags",
                Parsers.FixReferenceTags(ArticleText),
                true);

            Variables.Profiler.Profile("FixReferenceTags");
        }

        // Consolidate duplicate named references.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.DuplicateNamedReferences))
        {
            TwainChangeArticleText(
                "DuplicateNamedReferences",
                Parsers.DuplicateNamedReferences(ArticleText),
                true);

            Variables.Profiler.Profile("DuplicateNamedReferences");
        }

        // Consolidate duplicate unnamed references.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.DuplicateUnnamedReferences))
        {
            TwainChangeArticleText(
                "DuplicateUnnamedReferences",
                Parsers.DuplicateUnnamedReferences(ArticleText),
                true);

            Variables.Profiler.Profile("DuplicateUnnamedReferences");
        }

        // Consolidate identical references with different names.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.SameRefDifferentName))
        {
            TwainChangeArticleText(
                "SameRefDifferentName",
                Parsers.SameRefDifferentName(ArticleText),
                true);

            Variables.Profiler.Profile("SameRefDifferentName");
        }

        // Move references after punctuation.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.RefsAfterPunctuation))
        {
            TwainChangeArticleText(
                "Refs after punctuation",
                Parsers.RefsAfterPunctuation(ArticleText),
                true);

            Variables.Profiler.Profile("RefsAfterPunctuation");
        }

        // Preserve wiki-specific restrictions.
        // T154089, T387784, T418701
        if (!Variables.IsWikipediaEN &&
            Variables.LangCode != "uk" &&
            Variables.LangCode != "ru" &&
            IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.ReorderReferences))
        {
            TwainChangeArticleText(
                "ReorderReferences",
                Parsers.ReorderReferences(ArticleText),
                true);

            Variables.Profiler.Profile("ReorderReferences");
        }

        // Significant fix: add missing reference list.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.AddMissingReflist))
        {
            TwainChangeArticleText(
                "Add missing {{reflist}}",
                Parsers.AddMissingReflist(ArticleText),
                true,
                true);

            Variables.Profiler.Profile("AddMissingReflist");
        }
    }

    private void ApplyFinalGeneralFixes(
        Parsers parsers,
        ISkipOptions skip,
        bool restrictDefaultsortAddition,
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes)
    {
        // Final date processing for non-redirect articles.
        if (!Tools.IsRedirect(ArticleText) &&
            IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixDatesA))
        {
            // FixDates performs its own hiding.
            TwainChangeArticleText(
                "Fix dates 2",
                parsers.FixDatesA(ArticleText).Trim(),
                true);

            Variables.Profiler.Profile("FixDates2");
        }

        // Run for both redirects and non-redirects.
        // Must execute after FixPeopleCategories.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.SetDefaultSort))
        {
            SetDefaultSort(
                Variables.LangCode,
                skip.SkipNoDefaultSortAdded,
                restrictDefaultsortAddition);

            Variables.Profiler.Profile("SetDefaultSort");
        }

        // Requires unhidden text.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.FixImageSelfLinks))
        {
            TwainChangeArticleText(
                "FixImageSelfLinks",
                parsers.FixImageSelfLinks(ArticleText),
                true);
        }

        // Metadata sorting requires unhidden text.
        if (IsGeneralFixEnabled(
                enabledGeneralFixes,
                GeneralFixId.SortMetaData))
        {
            TwainChangeArticleText(
                "Sort meta data",
                parsers.SortMetaData(ArticleText, Name),
                true);

            Variables.Profiler.Profile("SortMetaData");
        }
    }

    private static bool IsGeneralFixEnabled(
        IReadOnlySet<GeneralFixId>? enabledGeneralFixes,
        GeneralFixId fixId)
    {
        return enabledGeneralFixes?.Contains(fixId)
            ?? GeneralFixCatalog.IsEnabledByDefault(fixId);
    }

    /// <summary>
    /// Preforms general fixes suitable for all pages: trims whitespace
    /// </summary>
    public void PerformUniversalGeneralFixes()
    {
        if (!mArticleText.Trim().Equals(mArticleText))
        {
            _universalGeneralFixesCausedChange = true;
            mArticleText = mArticleText.Trim();
        }
    }

    /// <summary>
    /// Calls the MetaDataSorter on the article if it is on mainspace
    /// </summary>
    /// <param name="parsers"></param>
    public void PerformMetaDataSort(Parsers parsers)
    {
        if (!Globals.UnitTestMode && NameSpaceKey.Equals(Namespace.Mainspace))
            mArticleText = parsers.SortMetaData(ArticleText, Name);
    }
    #endregion

    /// <summary>
    /// Check if the article text has already been changed when the code reaches this point
    /// </summary>
    private void BeforeGeneralFixesTextChanged()
    {
        _textAlreadyChanged = (ArticleText != OriginalArticleText);
    }

    /// <summary>
    /// If the text hasn't been changed prior to starting general fixes, see if the general fixes have made a change,
    /// if it has, make a copy of the article text post general fix changes
    /// </summary>
    private void AfterGeneralFixesTextChanged()
    {
        if (!_textAlreadyChanged)
        {
            _generalFixesCausedChange = (ArticleText != OriginalArticleText);
        }

        if (_universalGeneralFixesCausedChange)
            _generalFixesCausedChange = true;

        if (_generalFixesCausedChange)
            _afterGeneralFixesArticleText = ArticleText;
    }

    /// <summary>
    /// Performs the general fixes for user talk pages (ie user talk template substitution)
    /// </summary>
    /// <param name="removeText"></param>
    /// <param name="userTalkTemplatesRegex">Regex of user talk templates to substitute</param>
    /// <param name="skipIfNoChange"></param>
    public void PerformUserTalkGeneralFixes(HideText removeText, Regex userTalkTemplatesRegex, bool skipIfNoChange)
    {
        string originalText = ArticleText;
        HideText(removeText);
        Variables.Profiler.Profile("HideText");

        TwainChangeArticleText("Subst user talk warnings",
                             Parsers.SubstUserTemplates(ArticleText, Name, userTalkTemplatesRegex), true);

        Variables.Profiler.Profile("SubstUserTemplates");

        UnHideText(removeText);
        Variables.Profiler.Profile("UnHideText");

        if (skipIfNoChange && (originalText.Equals(ArticleText)))
        {
            Trace.TwainSkipped("No user talk templates subst'd");
        }
    }

    /// <summary>
    /// Executes general fixes specific to article talk pages
    /// </summary>
    public void PerformTalkGeneralFixes(HideText removeText)
    {
        BeforeGeneralFixesTextChanged();

        HideText(removeText);
        string articleText = ArticleText;
        TalkPageFixes.ProcessTalkPage(ref articleText, DEFAULTSORT.NoChange);

        if (articleText != ArticleText)
        {
            TwainChangeArticleText("Talk Page general fixes", articleText, false);
        }

        UnHideText(removeText);

        AfterGeneralFixesTextChanged();
    }

    /// <summary>
    /// Returns <see langword="true"/> if the article is a redirect page
    /// </summary>
    [XmlIgnore]
    public bool IsRedirect
    {
        get { return Tools.IsRedirect(ArticleText); }
    }

    private static string _lastMove = "", _lastDelete = "", _lastProtect = string.Empty;

    /// <summary>
    ///
    /// </summary>
    /// <param name="session"></param>
    /// <param name="newTitle"></param>
    /// <returns></returns>
    public bool Move(Session session, out string newTitle)
    {
        using (ArticleActionDialog dlgArticleAction = new ArticleActionDialog(ArticleAction.Move))
        {
            dlgArticleAction.NewTitle = Name;
            dlgArticleAction.Summary = _lastMove;

            if (dlgArticleAction.ShowDialog() == DialogResult.OK
                && Name != dlgArticleAction.NewTitle)
            {
                _lastMove = dlgArticleAction.Summary;

                session.Editor.Move(
                    Name,
                    dlgArticleAction.NewTitle,
                    ArticleActionSummary(dlgArticleAction),
                    dlgArticleAction.DealWithAssocTalkPage,
                    dlgArticleAction.NoRedirect,
                    dlgArticleAction.Watch);

                session.Editor.Wait();

                if (session.Editor.State != AsyncApiEdit.EditState.Ready)
                {
                    newTitle = string.Empty;
                    return false;
                }

                newTitle = dlgArticleAction.NewTitle;

                return true;
            }
            newTitle = string.Empty;
            return false;
        }
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="session"></param>
    /// <returns></returns>
    public bool Delete(Session session)
    {
        using (ArticleActionDialog dlgArticleAction = new ArticleActionDialog(ArticleAction.Delete))
        {
            dlgArticleAction.Summary = _lastDelete;

            if (dlgArticleAction.ShowDialog() == DialogResult.OK)
            {
                _lastDelete = dlgArticleAction.Summary;

                session.Editor.Delete(
                    Name,
                    ArticleActionSummary(dlgArticleAction),
                    dlgArticleAction.Watch);

                session.Editor.Wait();

                return session.Editor.State == AsyncApiEdit.EditState.Ready;
            }

            return false;
        }
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="session"></param>
    /// <returns></returns>
    public bool Protect(Session session)
    {
        using (ArticleActionDialog dlgArticleAction = new ArticleActionDialog(ArticleAction.Protect))
        {
            dlgArticleAction.Summary = _lastProtect;

            if (!string.IsNullOrEmpty(session.Page.EditProtection))
            {
                dlgArticleAction.EditProtectionLevel = session.Page.EditProtection;
            }
            if (!string.IsNullOrEmpty(session.Page.MoveProtection))
            {
                dlgArticleAction.MoveProtectionLevel = session.Page.MoveProtection;
            }

            if (dlgArticleAction.ShowDialog() == DialogResult.OK)
            {
                _lastProtect = dlgArticleAction.Summary;

                session.Editor.Protect(
                    Name,
                    ArticleActionSummary(dlgArticleAction),
                    dlgArticleAction.ProtectExpiry,
                    dlgArticleAction.EditProtectionLevel,
                    dlgArticleAction.MoveProtectionLevel,
                    dlgArticleAction.CascadingProtection,
                    dlgArticleAction.Watch);

                session.Editor.Wait();

                return session.Editor.State == AsyncApiEdit.EditState.Ready;
            }

            return false;
        }
    }

    /// <summary>
    /// Setting: Add "Using Twain" to the summary when deleting or protecting an article?
    /// </summary>
    public static bool AddUsingTwainOnArticleAction;

    private static string ArticleActionSummary(ArticleActionDialog dlgArticleAction)
    {
        return AddUsingTwainOnArticleAction
            ? dlgArticleAction.Summary + " (" + Variables.SummaryTag.Trim() + ")"
            : dlgArticleAction.Summary;
    }
}