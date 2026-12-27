
using System.Xml;

namespace Twain.Core.Lists.Providers;

// TODO: Consolidate category-name normalization helpers so list providers use
// one consistent implementation for decoding titles, removing fragments,
// adjusting capitalization, and stripping namespace prefixes.

/// <summary>
/// Retrieves pages contained directly in one or more named categories.
/// Subcategories are not traversed.
/// </summary>
public class CategoryListProvider : CategoryProviderBase
{
    /// <summary>
    /// Initializes a category list provider with its required wiki session.
    /// </summary>
    /// <param name="session">
    /// The wiki session used to retrieve category members.
    /// </param>
    public CategoryListProvider(Session session)
        : base(session)
    {
    }

    /// <inheritdoc />
    public override List<Article> MakeList(
        params string[] searchCriteria)
    {
        List<Article> list = new();

        foreach (string category in PrepareCategories(searchCriteria))
        {
            list.AddRange(
                GetListing(category, list.Count));
        }

        return list;
    }

    /// <inheritdoc />
    public override string DisplayText => "Category";
}

/// <summary>
/// Retrieves pages from one or more named categories and recursively
/// traverses their subcategories.
/// </summary>
public class CategoryRecursiveListProvider : CategoryProviderBase
{
    /// <summary>
    /// The maximum supported category recursion depth.
    /// </summary>
    public const int MaxDepth = 30;

    private int _depth = MaxDepth;

    /// <summary>
    /// Gets or sets the maximum number of subcategory levels traversed
    /// during a category scan.
    /// </summary>
    public int Depth
    {
        get => _depth;
        set => _depth = Math.Clamp(value, 0, MaxDepth);
    }

    /// <summary>
    /// Initializes a provider using the maximum recursion depth.
    /// </summary>
    /// <param name="session">
    /// The wiki session used to retrieve category members.
    /// </param>
    public CategoryRecursiveListProvider(Session session)
        : this(session, MaxDepth)
    {
    }

    /// <summary>
    /// Initializes a provider using the specified recursion depth.
    /// </summary>
    /// <param name="session">
    /// The wiki session used to retrieve category members.
    /// </param>
    /// <param name="depth">
    /// The number of subcategory levels to traverse.
    /// </param>
    public CategoryRecursiveListProvider(
        Session session,
        int depth)
        : base(session)
    {
        Depth = depth;
        Limit = 200000;
    }

    /// <inheritdoc />
    public override List<Article> MakeList(
        params string[] searchCriteria)
    {
        List<Article> list = new();

        lock (Visited)
        {
            Visited.Clear();

            try
            {
                foreach (string category in
                         PrepareCategories(searchCriteria))
                {
                    list.AddRange(
                        RecurseCategory(
                            category,
                            list.Count,
                            Depth));
                }
            }
            finally
            {
                Visited.Clear();
            }
        }

        return list;
    }

    /// <inheritdoc />
    public override string DisplayText =>
        "Category (recursive)";
}

/// <summary>
/// Retrieves pages from named categories and traverses one level of
/// subcategories.
/// </summary>
public class CategoryRecursiveOneLevelListProvider
    : CategoryRecursiveListProvider
{
    /// <summary>
    /// Initializes a provider configured to traverse one subcategory level.
    /// </summary>
    /// <param name="session">
    /// The wiki session used to retrieve category members.
    /// </param>
    public CategoryRecursiveOneLevelListProvider(Session session)
        : base(session, 1)
    {
    }

    /// <inheritdoc />
    public override string DisplayText =>
        "Category (recurse 1 level)";
}


/// <summary>
/// Retrieves pages from named categories using a recursion depth selected
/// by the user.
/// </summary>
/// <remarks>
/// The calling application must configure the inherited
/// <see cref="CategoryRecursiveListProvider.Depth"/> property before
/// generating the list.
/// </remarks>
public class CategoryRecursiveUserDefinedLevelListProvider
    : CategoryRecursiveListProvider
{
    /// <summary>
    /// Initializes a provider with a default recursion depth of one level.
    /// </summary>
    /// <param name="session">
    /// The wiki session used to retrieve category members.
    /// </param>
    public CategoryRecursiveUserDefinedLevelListProvider(Session session)
        : base(session, 1)
    {
    }

    /// <inheritdoc />
    public override string DisplayText =>
        "Category (recurse user defined level)";
}


/// <summary>
/// Retrieves categories associated with the specified pages.
/// </summary>
public class CategoriesOnPageListProvider : ApiListProviderBase
{
    /// <summary>
    /// Initializes a provider that retrieves categories
    /// associated with the specified pages.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public CategoriesOnPageListProvider(Session session)
        : base(session)
    {
    }

    protected string clshow;

    #region Tags: <categories>/<cl>
    static readonly List<string> pe = new(["cl"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["categories"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        searchCriteria = Tools.FirstToUpperAndRemoveHashOnArray(searchCriteria);

        List<Article> list = new();

        foreach (string page in searchCriteria)
        {
            string url =
                "prop=categories&cllimit=max&titles=" +
                WebUtility.UrlEncode(page) +
                "&clshow=" +
                clshow;

            list.AddRange(ApiMakeList(url, list.Count));
        }

        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "Categories on page"; } }

    public override string UserInputTextBoxText
    { get { return "Pages:"; } }

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public override void Selected()
    {
    }
    #endregion
}


/// <summary>
/// Gets a List of Categories on a page, excluding hidden categories, includes categories provided to page by a template
/// </summary>
public class CategoriesOnPageNoHiddenListProvider : CategoriesOnPageListProvider
{
    /// <summary>
    /// Initializes a provider that excludes hidden categories.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public CategoriesOnPageNoHiddenListProvider(Session session)
        : base(session)
    {
        clshow = "!hidden";
    }

    public override string DisplayText
    { get { return base.DisplayText + " (no hidden cats)"; } }
}

/// <summary>
/// Gets a List of only hidden Categories on a page
/// </summary>
public class CategoriesOnPageOnlyHiddenListProvider : CategoriesOnPageListProvider
{
    /// <summary>
    /// Initializes a provider that retrieves only hidden categories.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public CategoriesOnPageOnlyHiddenListProvider(Session session)
        : base(session)
    {
        clshow = "hidden";
    }

    public override string DisplayText
    { get { return base.DisplayText + " (only hidden cats)"; } }
}

/// <summary>
/// Gets a list of pages which link to the Named Pages
/// </summary>
public class WhatLinksHereListProvider : ApiListProviderBase, ISpecialPageProvider
{
    /// <summary>
    /// Initializes a backlinks provider with its required wiki session.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public WhatLinksHereListProvider(Session session)
        : base(session)
    {
    }

    /// <summary>
    /// Initializes a backlinks provider with a specified result limit.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    /// <param name="limit">The maximum number of results.</param>
    public WhatLinksHereListProvider(Session session, int limit)
        : this(session)
    {
        Limit = limit;
    }

    #region Tags: <backlinks>/<bl>
    static readonly List<string> pe = new(["bl"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["backlinks"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    protected bool IncludeWhatLinksToRedirects;
    protected string Blfilterredir;
    public string ForceQueryLimit { get; set; }

    public List<Article> MakeList(int Namespace, params string[] searchCriteria)
    {
        return MakeList(Namespace.ToString(), searchCriteria);
    }

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(Namespace.Article, searchCriteria);
    }

    protected List<Article> MakeList(
        string Namespace,
        params string[] searchCriteria)
    {
        searchCriteria = Tools.FirstToUpperAndRemoveHashOnArray(searchCriteria);

        List<Article> list = new();

        foreach (string page in searchCriteria)
        {
            string url =
                "list=backlinks&bltitle=" +
                WebUtility.UrlEncode(page) +
                "&blnamespace=" +
                Namespace;

            if (!string.IsNullOrEmpty(ForceQueryLimit))
            {
                url += "&bllimit=" + ForceQueryLimit;
            }
            else
            {
                url += "&bllimit=max";
            }

            if (IncludeWhatLinksToRedirects)
            {
                url += "&blredirect";
            }

            if (!string.IsNullOrEmpty(Blfilterredir))
            {
                url += "&blfilterredir=" + Blfilterredir;
            }

            list.AddRange(ApiMakeList(url, list.Count));
        }

        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "What links here"; } }

    public override string UserInputTextBoxText
    { get { return "What links to:"; } }

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public override void Selected()
    {
    }
    #endregion

    #region ISpecialPageProvider Members

    public bool PagesNeeded
    {
        get { return false; }
    }

    public bool NamespacesEnabled
    {
        get { return true; }
    }

    #endregion
}


/// <summary>
/// Gets a list of pages from all namespaces that link to the named pages.
/// </summary>
public class WhatLinksHereAllNSListProvider : WhatLinksHereListProvider
{
    /// <summary>
    /// Initializes a backlinks provider covering all namespaces.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public WhatLinksHereAllNSListProvider(Session session)
        : base(session)
    {
    }

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList("", searchCriteria);
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "What links here (all NS)"; } }
    #endregion
}

/// <summary>
/// Gets a list of pages from all namespaces that link to the named pages,
/// including pages that link through redirects.
/// </summary>
public class WhatLinksHereAndToRedirectsAllNSListProvider
    : WhatLinksHereAllNSListProvider
{
    /// <summary>
    /// Initializes an all-namespace backlinks provider including redirects,
    /// with a specified result limit.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    /// <param name="limit">The maximum number of results.</param>
    public WhatLinksHereAndToRedirectsAllNSListProvider(
        Session session,
        int limit)
        : this(session)
    {
        Limit = limit;
    }

    /// <summary>
    /// Initializes an all-namespace backlinks provider including redirects.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public WhatLinksHereAndToRedirectsAllNSListProvider(Session session)
        : base(session)
    {
        IncludeWhatLinksToRedirects = true;
    }

    public override string DisplayText
    { get { return base.DisplayText + " (and to redirects)"; } }
}


/// <summary>
/// Gets a list of pages which link to the Named Pages
/// (If linking page is a redirect, get pages which link to that also)
/// </summary>
public class WhatLinksHereAndToRedirectsListProvider : WhatLinksHereListProvider
{
    /// <summary>
    /// Initializes a backlinks provider including redirects,
    /// with a specified result limit.
    /// </summary>
    public WhatLinksHereAndToRedirectsListProvider(
        Session session,
        int limit)
        : this(session)
    {
        Limit = limit;
    }

    /// <summary>
    /// Initializes a backlinks provider including redirects.
    /// </summary>
    public WhatLinksHereAndToRedirectsListProvider(Session session)
        : base(session)
    {
        IncludeWhatLinksToRedirects = true;
    }

    public override string DisplayText
    { get { return base.DisplayText + " (and to redirects)"; } }
}

/// <summary>
/// Gets a list of non redirect pages which link to the Named Pages
/// (If linking page is a redirect, get pages which link to that also)
/// </summary>
public class WhatLinksHereAndPageRedirectsExcludingTheRedirectsListProvider : WhatLinksHereListProvider
{
    /// <summary>
    /// Initializes a direct backlinks provider with a specified result limit.
    /// </summary>
    public WhatLinksHereAndPageRedirectsExcludingTheRedirectsListProvider(
        Session session,
        int limit)
        : this(session)
    {
        Limit = limit;
    }

    /// <summary>
    /// Initializes a direct backlinks provider excluding redirect pages.
    /// </summary>
    public WhatLinksHereAndPageRedirectsExcludingTheRedirectsListProvider(
        Session session)
        : base(session)
    {
        Blfilterredir = "nonredirects";
        IncludeWhatLinksToRedirects = true;
    }

    public override string DisplayText
    { get { return base.DisplayText + " directly"; } }

    protected override bool EvaluateXmlElement(XmlReader xml)
    {
        return !xml.MoveToAttribute("redirect");
    }
}

/// <summary>
/// Gets a list of pages (excluding any redirects) which link to the Named Pages
/// </summary>
public class WhatLinksHereExcludingPageRedirectsListProvider : WhatLinksHereListProvider
{
    /// <summary>
    /// Initializes a backlinks provider excluding redirects,
    /// with a specified result limit.
    /// </summary>
    public WhatLinksHereExcludingPageRedirectsListProvider(
        Session session,
        int limit)
        : this(session)
    {
        Limit = limit;
    }

    /// <summary>
    /// Initializes a backlinks provider excluding redirects.
    /// </summary>
    public WhatLinksHereExcludingPageRedirectsListProvider(Session session)
        : base(session)
    {
        Blfilterredir = "nonredirects";
    }

    public override string DisplayText
    { get { return base.DisplayText + " (no redirects)"; } }
}

/// <summary>
/// Gets a list of pages which redirect to the Named Pages
/// </summary>
public class RedirectsListProvider : WhatLinksHereListProvider
{
    /// <summary>
    /// Initializes a provider that retrieves redirects to specified pages.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public RedirectsListProvider(Session session)
        : base(session)
    {
        Blfilterredir = "redirects";
    }

    public override string DisplayText
    { get { return "What redirects here"; } }

    public override string UserInputTextBoxText
    { get { return "Redirects to:"; } }
}

/// <summary>
/// Gets a list of pages which redirect to the Named Pages (in all NS's)
/// </summary>
public class RedirectsAllNSListProvider : WhatLinksHereAllNSListProvider
{
    /// <summary>
    /// Initializes a provider that retrieves redirects across all namespaces.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public RedirectsAllNSListProvider(Session session)
        : base(session)
    {
        Blfilterredir = "redirects";
    }

    public override string DisplayText
    { get { return "What redirects here (all NS)"; } }

    public override string UserInputTextBoxText
    { get { return "Redirects to:"; } }
}

/// <summary>
/// Gets a list of pages which transclude the Named Pages
/// </summary>
public class WhatTranscludesPageListProvider : ApiListProviderBase, ISpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves pages transcluding
    /// the specified pages.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public WhatTranscludesPageListProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <embeddedin>/<ei>
    static readonly List<string> pe = new(["ei"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["embeddedin"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(Namespace.Article, searchCriteria);
    }

    public virtual List<Article> MakeList(int Namespace, params string[] searchCriteria)
    {
        return MakeList(Namespace.ToString(), searchCriteria);
    }

    protected List<Article> MakeList(
        string Namespace,
        params string[] searchCriteria)
    {
        List<Article> list = new();

        foreach (string page in searchCriteria)
        {
            string url =
                "list=embeddedin&eititle=" +
                WebUtility.UrlEncode(page) +
                "&eilimit=max&einamespace=" +
                Namespace;

            list.AddRange(ApiMakeList(url, list.Count));
        }

        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "What transcludes page"; } }

    public override string UserInputTextBoxText
    { get { return "What embeds:"; } }

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public override void Selected()
    { }
    #endregion

    public virtual bool PagesNeeded
    { get { return true; } }

    public bool NamespacesEnabled
    { get { return true; } }
}

/// <summary>
/// Retrieves pages from all namespaces that transclude
/// the specified pages.
/// </summary>
public class WhatTranscludesPageAllNSListProvider
    : WhatTranscludesPageListProvider
{
    /// <summary>
    /// Initializes an all-namespace transclusion provider.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public WhatTranscludesPageAllNSListProvider(Session session)
        : base(session)
    {
    }

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList("", searchCriteria);
    }

    public override string DisplayText
    { get { return "What transcludes page (all NS)"; } }
}

/// <summary>
/// Retrieves all outgoing page links, including redlinks and bluelinks,
/// from the specified pages.
/// </summary>
public class LinksOnPageListProvider : ApiListProviderBase
{
    /// <summary>
    /// Initializes a provider that retrieves outgoing page links.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public LinksOnPageListProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <links>/<pl>
    static readonly List<string> pe = new(["pl"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["links"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        searchCriteria = Tools.FirstToUpperAndRemoveHashOnArray(searchCriteria);

        List<Article> list = new();

        foreach (string page in searchCriteria)
        {
            string url = "prop=links&titles="
                         + WebUtility.UrlEncode(page) + "&pllimit=max";

            list.AddRange(ApiMakeList(url, list.Count));
        }

        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "Links on page"; } }

    public override string UserInputTextBoxText
    { get { return "Links on:"; } }

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public override void Selected()
    {
    }
    #endregion
}

/// <summary>
/// Gets a list of all red links on the Named Pages
/// </summary>
public class LinksOnPageOnlyRedListProvider : ApiListProviderBase
{
    /// <summary>
    /// Initializes a provider that retrieves only missing page links.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public LinksOnPageOnlyRedListProvider(Session session)
        : base(session)
    {
        Limit = 5000;
    }

    #region Tags: <pages>/<page>
    static readonly List<string> pe = new(["page"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["pages"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        searchCriteria = Tools.FirstToUpperAndRemoveHashOnArray(searchCriteria);

        List<Article> list = new();

        foreach (string page in searchCriteria)
        {
            string url = "generator=links&titles="
                         + WebUtility.UrlEncode(page) + "&gpllimit=max";

            list.AddRange(ApiMakeList(url, list.Count));
        }

        return list;
    }

    protected override bool EvaluateXmlElement(XmlReader xml)
    {
        return xml.MoveToAttribute("missing");
    }

    public override string DisplayText
    {
        get { return "Links on page (only redlinks)"; }
    }

    public override string UserInputTextBoxText
    {
        get { return "Links on:"; }
    }

    public override bool UserInputTextBoxEnabled
    {
        get { return true; }
    }

    public override void Selected()
    {
    }
}

/// <summary>
/// Retrieves links to existing pages from the specified pages.
/// </summary>
public class LinksOnPageOnlyBlueListProvider
    : LinksOnPageOnlyRedListProvider
{
    /// <summary>
    /// Initializes a provider that retrieves only existing page links.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public LinksOnPageOnlyBlueListProvider(Session session)
        : base(session)
    {
    }

    protected override bool EvaluateXmlElement(XmlReader xml)
    {
        return !base.EvaluateXmlElement(xml);
    }

    public override string DisplayText
    {
        get { return "Links on page (only bluelinks)"; }
    }
}


/// <summary>
/// Gets a list of all Images on the Named Pages
/// </summary>
public class FilesOnPageListProvider : ApiListProviderBase
{
    /// <summary>
    /// Initializes a provider that retrieves files used on pages.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public FilesOnPageListProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <images>/<im>
    static readonly List<string> pe = new(["im"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["images"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        searchCriteria = Tools.FirstToUpperAndRemoveHashOnArray(searchCriteria);

        List<Article> list = new();

        foreach (string page in searchCriteria)
        {
            string url = "prop=images&titles="
                         + WebUtility.UrlEncode(page) + "&imlimit=max";

            list.AddRange(ApiMakeList(url, list.Count));
        }
        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "Files on page"; } }

    public override string UserInputTextBoxText
    { get { return "Files on:"; } }

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public override void Selected()
    {
    }
    #endregion
}

/// <summary>
/// Gets a list of all the transclusions on the Named Pages
/// </summary>
public class TransclusionsOnPageListProvider : ApiListProviderBase
{
    /// <summary>
    /// Initializes a provider that retrieves transclusions
    /// used on the specified pages.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public TransclusionsOnPageListProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <templates>/<tl>
    static readonly List<string> pe = new(["tl"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["templates"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        searchCriteria = Tools.FirstToUpperAndRemoveHashOnArray(searchCriteria);

        List<Article> list = new();

        foreach (string page in searchCriteria)
        {
            string url = "prop=templates&titles="
                         + WebUtility.UrlEncode(page) + "&tllimit=max";

            list.AddRange(ApiMakeList(url, list.Count));
        }
        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "Transclusions on page"; } }

    public override string UserInputTextBoxText
    { get { return "Transclusions on:"; } }

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public override void Selected()
    {
    }
    #endregion
}

/// <summary>
/// Gets the user contributions of the Named Users
/// </summary>
public class UserContribsListProvider : ApiListProviderBase, ISpecialPageProvider
{
    /// <summary>
    /// Removes the specified user namespace prefix from a username.
    /// </summary>
    /// <param name="username">The supplied username.</param>
    /// <param name="userNamespace">
    /// The localized user namespace prefix, including its colon.
    /// </param>
    /// <returns>The username without its user namespace prefix.</returns>
    public static string NormalizeUsername(
        string username,
        string userNamespace)
    {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentException.ThrowIfNullOrEmpty(userNamespace);

        if (username.StartsWith(
            userNamespace,
            StringComparison.OrdinalIgnoreCase))
        {
            return username[userNamespace.Length..].TrimStart();
        }

        return username;
    }

    /// <summary>
    /// Initializes a provider that retrieves user contributions.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public UserContribsListProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <usercontribs>/<item>
    static readonly List<string> pe = new(["item"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["usercontribs"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    protected string uclimit = "max";

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList("", searchCriteria);
    }

    /// <summary>
    /// Retrieves contributions from the specified users,
    /// optionally restricted to a namespace.
    /// </summary>
    /// <param name="namespace">The contribution namespace filter.</param>
    /// <param name="searchCriteria">The usernames to query.</param>
    /// <returns>Articles edited by the specified users.</returns>
    public virtual List<Article> MakeList(
        string @namespace,
        string[] searchCriteria)
    {
        searchCriteria =
            Tools.FirstToUpperAndRemoveHashOnArray(searchCriteria);

        List<Article> list = new();

        string userNamespace =
            Variables.Namespaces[Namespace.User];

        foreach (string page in searchCriteria)
        {
            string username =
                NormalizeUsername(page, userNamespace);

            string url =
                "list=usercontribs&ucuser=" +
                Tools.WikiEncode(username) +
                "&uclimit=" + uclimit +
                "&ucnamespace=" + @namespace;

            list.AddRange(ApiMakeList(url, list.Count));
        }

        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "User contribs"; } }

    public override string UserInputTextBoxText
    { get { return Variables.Namespaces[Namespace.User]; } }

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public override void Selected()
    {
    }

    public override bool RunOnSeparateThread
    { get { return true; } }
    #endregion

    #region ISpecialPageProvider Members

    public List<Article> MakeList(int @namespace, params string[] searchCriteria)
    {
        return MakeList(@namespace.ToString(), searchCriteria);
    }

    public bool PagesNeeded
    {
        get { return true; }
    }

    public bool NamespacesEnabled
    {
        get { return true; }
    }

    #endregion
}

/// <summary>
/// Retrieves a user-defined number of contributions from the
/// specified users.
/// </summary>
/// <remarks>
/// The calling application must configure the contribution count
/// before generating the list.
/// </remarks>
public class UserContribUserDefinedNumberListProvider
    : UserContribsListProvider
{
    /// <summary>
    /// Maximum number of contributions that can be requested.
    /// </summary>
    public const int UpperLimit = 25000;

    private int _contributionCount = 1;

    /// <summary>
    /// Gets or sets the requested number of contributions.
    /// </summary>
    /// <remarks>
    /// Values are restricted to the range from one through
    /// <see cref="UpperLimit"/>.
    /// </remarks>
    public int ContributionCount
    {
        get => _contributionCount;
        set => _contributionCount =
            Math.Clamp(value, 1, UpperLimit);
    }

    /// <summary>
    /// Initializes a provider that retrieves a configurable
    /// number of user contributions.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public UserContribUserDefinedNumberListProvider(Session session)
        : base(session)
    {
        Limit = ContributionCount;
    }

    /// <inheritdoc />
    public override List<Article> MakeList(
        string @namespace,
        string[] searchCriteria)
    {
        Limit = ContributionCount;

        uclimit = ContributionCount.ToString(
            System.Globalization.CultureInfo.InvariantCulture);

        return base.MakeList(@namespace, searchCriteria);
    }

    /// <inheritdoc />
    public override string DisplayText =>
        "User contribs (user defined number)";
}

/// <summary>
/// Gets a list of pages which link to the Named Images
/// </summary>
public class ImageFileLinksListProvider : ApiListProviderBase
{
    /// <summary>
    /// Initializes a provider that retrieves pages
    /// using specified image or media files.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public ImageFileLinksListProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <imageusage>/<iu>
    static readonly List<string> pe = new(["iu"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["imageusage"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        searchCriteria = Tools.FirstToUpperAndRemoveHashOnArray(searchCriteria);

        List<Article> list = new();

        foreach (string page in searchCriteria)
        {
            string image = Regex.Replace(page, "^" + Variables.Namespaces[Namespace.File],
                                         "", RegexOptions.IgnoreCase);
            image = WebUtility.UrlEncode(image);

            string url = "list=imageusage&iutitle=Image:"
                         + image + "&iulimit=max";

            list.AddRange(ApiMakeList(url, list.Count));
        }
        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "Image file links"; } }

    public override string UserInputTextBoxText
    { get { return Variables.Namespaces[Namespace.File]; } }

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public override void Selected()
    {
    }
    #endregion
}

/// <summary>
/// Gets a list of pages which are returned from a wiki search of the Named Pages
/// </summary>
/// <remarks>Slow query!!</remarks>
public class WikiSearchListProvider : ApiListProviderBase, ISpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that searches wiki page content.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public WikiSearchListProvider(Session session)
        : base(session)
    {
        Limit = 1000;
    }

    protected string SearchType = "text";
    protected string SearchPrefix = string.Empty;
    protected bool SearchAllNamespaces;

    #region Tags: <search>/<p>
    static readonly List<string> pe = new(["p"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["search"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(0, searchCriteria);
    }

    /// <summary>
    /// Builds the API query for the specified search criteria
    /// and namespace selection.
    /// </summary>
    protected string BuildSearchQuery(
        string searchText,
        int @namespace)
    {
        string namespaceFilter = SearchAllNamespaces
            ? "*"
            : @namespace.ToString(
                System.Globalization.CultureInfo.InvariantCulture);

        return "list=search" +
               "&srwhat=" + SearchType +
               "&srnamespace=" + namespaceFilter +
               "&srsearch=" +
               WebUtility.UrlEncode(SearchPrefix + searchText) +
               "&srlimit=max";
    }

    /// <inheritdoc />
    public List<Article> MakeList(
        int @namespace,
        params string[] searchCriteria)
    {
        List<Article> list = new();

        foreach (string page in searchCriteria)
        {
            string url = BuildSearchQuery(page, @namespace);

            list.AddRange(ApiMakeList(url, list.Count));
        }

        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "Wiki search (text)"; } }

    public override string UserInputTextBoxText
    { get { return "Wiki search:"; } }

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public virtual bool PagesNeeded
    { get { return true; } }

    public bool NamespacesEnabled
    { get { return true; } }

    public override void Selected()
    {
    }
    #endregion
}

/// <summary>
/// Gets a list of pages which are returned from a title wiki search of the Named Pages, across all namespaces
/// </summary>
public class WikiSearchAllNSListProvider : WikiSearchListProvider
{
    /// <summary>
    /// Initializes a search provider that searches all namespaces.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public WikiSearchAllNSListProvider(Session session)
        : base(session)
    {
        SearchAllNamespaces = true;
    }

    public override string DisplayText
    { get { return base.DisplayText + " (all NS)"; } }
}

/// <summary>
/// Gets a list of pages which are returned from a title wiki search of the Named Pages
/// </summary>
public class WikiTitleSearchListProvider : WikiSearchListProvider
{
    /// <summary>
    /// Initializes a provider that searches wiki page titles.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public WikiTitleSearchListProvider(Session session)
        : base(session)
    {
        SearchPrefix = "intitle:";
    }

    public override string DisplayText
    { get { return "Wiki search (title)"; } }
}

/// <summary>
/// Gets a list of pages which are returned from a title wiki search of the Named Pages, across all namespaces
/// </summary>
public class WikiTitleSearchAllNSListProvider : WikiTitleSearchListProvider
{
    /// <summary>
    /// Initializes a title search provider that searches all namespaces.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public WikiTitleSearchAllNSListProvider(Session session)
        : base(session)
    {
        SearchAllNamespaces = true;
    }

    public override string DisplayText
    { get { return base.DisplayText + " (all NS)"; } }
}

/// <summary>
/// Gets all the pages from the current user's watchlist
/// </summary>
public class MyWatchlistListProvider : ApiListProviderBase
{
    /// <summary>
    /// Initializes a provider that retrieves the active user's watchlist.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public MyWatchlistListProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <watchlistraw>/<wr>
    static readonly List<string> pe = new(["wr"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["watchlistraw"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return ApiMakeList("list=watchlistraw&wrlimit=max", 0);
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "My watchlist"; } }

    public override string UserInputTextBoxText
    { get { return string.Empty; } }

    public override bool UserInputTextBoxEnabled
    { get { return false; } }

    public override void Selected()
    {
    }
    #endregion
}

/// <summary>
/// Gets 100 random articles
/// </summary>
public class RandomPagesSpecialPageProvider : ApiListProviderBase, ISpecialPageProvider
{
    protected string Extra;

    /// <summary>
    /// Initializes a provider that retrieves random wiki pages.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public RandomPagesSpecialPageProvider(Session session)
        : base(session)
    {
        Limit = 100;
    }

    #region Tags: <random>/<page>
    static readonly List<string> pe = new(["page"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["random"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(Namespace.Article, searchCriteria);
    }

    public List<Article> MakeList(int Namespace, string[] searchCriteria)
    {
        List<Article> list = new();

        string url = "list=random&rnnamespace=" + Namespace +
                     "&rnlimit=max" + Extra;

        list.AddRange(ApiMakeList(url, list.Count));
        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "Random pages"; } }

    public override string UserInputTextBoxText
    { get { return string.Empty; } }

    public override bool UserInputTextBoxEnabled
    { get { return false; } }

    public override void Selected()
    {
    }
    #endregion

    public bool PagesNeeded
    { get { return false; } }

    public bool NamespacesEnabled
    { get { return true; } }
}

/// <summary>
/// Gets 100 random redirects
/// </summary>
public class RandomRedirectsSpecialPageProvider : RandomPagesSpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves random redirects.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public RandomRedirectsSpecialPageProvider(Session session)
        : base(session)
    {
        Extra = "&rnredirect";
    }

    public override string DisplayText
    { get { return "Random redirects"; } }
}

/// <summary>
/// Returns a list of "all pages" in a namespace
/// </summary>
public class AllPagesSpecialPageProvider : ApiListProviderBase, ISpecialPageProvider
{
    /// <summary>
    /// Prepares search criteria according to whether
    /// the provider requires user input.
    /// </summary>
    /// <param name="searchCriteria">The supplied search criteria.</param>
    /// <returns>The criteria to use for list generation.</returns>
    protected string[] PrepareSearchCriteria(
        string[] searchCriteria)
    {
        ArgumentNullException.ThrowIfNull(searchCriteria);

        string[] criteria = searchCriteria
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();

        if (criteria.Length == 0 && !PagesNeeded)
        {
            return new[] { string.Empty };
        }

        return criteria;
    }

    /// <summary>
    /// Initializes a provider that retrieves pages
    /// within a specified namespace.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public AllPagesSpecialPageProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <allpages>/<p>
    static readonly List<string> pe = new(["p"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["allpages"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    protected string From = "apfrom", Extra;

    #region ISpecialPageProvider Members

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(Namespace.Article, searchCriteria);
    }

    /// <summary>
    /// Retrieves pages within the specified namespace,
    /// optionally beginning at a specified title.
    /// </summary>
    /// <param name="Namespace">The namespace to query.</param>
    /// <param name="searchCriteria">
    /// Optional starting titles or required title prefixes,
    /// depending on the provider.
    /// </param>
    /// <returns>The retrieved pages.</returns>
    public virtual List<Article> MakeList(
        int Namespace,
        params string[] searchCriteria)
    {
        List<Article> list = new();

        foreach (string page in PrepareSearchCriteria(searchCriteria))
        {
            string url = "list=allpages";

            if (!string.IsNullOrEmpty(page))
            {
                url += "&" + From + "=" +
                       WebUtility.UrlEncode(page);
            }

            url += "&apnamespace=" +
                   Namespace.ToString(
                       System.Globalization.CultureInfo.InvariantCulture) +
                   "&aplimit=max" + Extra;

            list.AddRange(ApiMakeList(url, list.Count));
        }

        return list;
    }

    public override string UserInputTextBoxText
    { get { return DisplayText; } }

    public virtual bool PagesNeeded
    { get { return false; } }
    #endregion

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public override void Selected()
    {
    }

    public override string DisplayText
    { get { return "All Pages"; } }

    public virtual bool NamespacesEnabled
    { get { return true; } }
}

/// <summary>
/// Returns a list of "all categories"
/// </summary>
public class AllCategoriesSpecialPageProvider : AllPagesSpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves categories.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public AllCategoriesSpecialPageProvider(Session session)
        : base(session)
    {
    }

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(Namespace.Category, searchCriteria);
    }

    public override string DisplayText
    { get { return "All Categories"; } }

    public override string UserInputTextBoxText
    { get { return "Start Cat.:"; } }

    public override bool NamespacesEnabled
    { get { return false; } }
}

/// <summary>
/// Returns a list of "all files"
/// </summary>
public class AllFilesSpecialPageProvider : AllPagesSpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves files.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public AllFilesSpecialPageProvider(Session session)
        : base(session)
    {
    }

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(Namespace.File, searchCriteria);
    }

    public override string DisplayText
    { get { return "All Files"; } }

    public override string UserInputTextBoxText
    { get { return "Start File:"; } }

    public override bool NamespacesEnabled
    { get { return false; } }
}

/// <summary>
/// Returns a list of "all redirects"
/// </summary>
public class AllRedirectsSpecialPageProvider : AllPagesSpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves redirect pages.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public AllRedirectsSpecialPageProvider(Session session)
        : base(session)
    {
        Extra = "&apfilterredir=redirects";
    }

    public override string DisplayText
    { get { return "All Redirects"; } }

    public override string UserInputTextBoxText
    { get { return "Start Redirect:"; } }
}

/// <summary>
/// Returns a list of "all pages", without the redirects
/// </summary>
public class AllPagesNoRedirectsSpecialPageProvider : AllPagesSpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves pages,
    /// excluding redirects.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public AllPagesNoRedirectsSpecialPageProvider(Session session)
        : base(session)
    {
        Extra = "&apfilterredir=nonredirects";
    }

    public override string DisplayText
    { get { return base.DisplayText + " (no redirects)"; } }

    public override string UserInputTextBoxText
    { get { return "Start page:"; } }
}

/// <summary>
/// Retrieves pages matching the configured protection types
/// and protection levels.
/// </summary>
/// <remarks>
/// The calling application may configure the protection criteria
/// before generating the list.
/// </remarks>
public class ProtectedPagesSpecialPageProvider
    : AllPagesSpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves pages
    /// matching configured protection criteria.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public ProtectedPagesSpecialPageProvider(Session session)
        : base(session)
    {
    }

    /// <summary>
    /// Gets or sets the protection types used to filter pages.
    /// Multiple types may be separated by a pipe character.
    /// </summary>
    public string ProtectionType { get; set; } = "edit";

    /// <summary>
    /// Gets or sets the protection levels used to filter pages.
    /// Multiple levels may be separated by a pipe character.
    /// </summary>
    public string ProtectionLevel { get; set; } = "autoconfirmed";

    /// <inheritdoc />
    public override List<Article> MakeList(
        params string[] searchCriteria)
    {
        return MakeList(
            Namespace.Article,
            searchCriteria);
    }

    /// <inheritdoc />
    public override List<Article> MakeList(
        int Namespace,
        params string[] searchCriteria)
    {
        Extra =
            "&apprtype=" +
            WebUtility.UrlEncode(ProtectionType) +
            "&apprlevel=" +
            WebUtility.UrlEncode(ProtectionLevel);

        return base.MakeList(
            Namespace,
            searchCriteria);
    }

    /// <inheritdoc />
    public override string DisplayText =>
        "Protected Pages";

    /// <inheritdoc />
    public override string UserInputTextBoxText =>
        "Pages:";
}

/// <summary>
/// Returns a list of pages without language links
/// </summary>
public class PagesWithoutLanguageLinksSpecialPageProvider : AllPagesSpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves pages
    /// without language links.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public PagesWithoutLanguageLinksSpecialPageProvider(Session session)
        : base(session)
    {
        Extra = "&apfilterlanglinks=withoutlanglinks";
    }

    public override string DisplayText
    { get { return "Pages without Language Links"; } }

    public override string UserInputTextBoxText
    { get { return "Pages:"; } }
}

/// <summary>
/// Returns a list of pages without language links, with no redirects
/// </summary>
public class PagesWithoutLanguageLinksNoRedirectsSpecialPageProvider : PagesWithoutLanguageLinksSpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves pages
    /// without language links, excluding redirects.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public PagesWithoutLanguageLinksNoRedirectsSpecialPageProvider(Session session)
        : base(session)
    {
        Extra += "&apfilterredir=nonredirects";
    }

    public override string DisplayText
    { get { return base.DisplayText + " (no redirects)"; } }
}

/// <summary>
/// Returns a list of subpages for the specified page
/// </summary>
public class PrefixIndexSpecialPageProvider : AllPagesSpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves pages
    /// matching a specified title prefix.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public PrefixIndexSpecialPageProvider(Session session)
        : base(session)
    {
        From = "apprefix";
    }

    public override string DisplayText
    { get { return "All Pages with prefix (Prefixindex)"; } }

    public override bool PagesNeeded
    { get { return true; } }
}

/// <summary>
/// Returns a list of recent changes, by default in the 0 namespace
/// </summary>
public class RecentChangesSpecialPageProvider : ApiListProviderBase, ISpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves recent wiki changes.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public RecentChangesSpecialPageProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <recentchanges>/<rc>
    static readonly List<string> pe = new(["rc"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["recentchanges"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    #region ISpecialPageProvider Members
    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(Namespace.Article, searchCriteria);
    }

    /// <summary>
    /// Retrieves recent changes within the specified namespace.
    /// </summary>
    /// <param name="Namespace">The namespace to query.</param>
    /// <param name="searchCriteria">
    /// Unused because this provider does not require search criteria.
    /// </param>
    /// <returns>Recently changed pages.</returns>
    public List<Article> MakeList(
        int Namespace,
        params string[] searchCriteria)
    {
        return ApiMakeList(
            BuildRecentChangesQuery(Namespace),
            0);
    }

    /// <summary>
    /// Builds a MediaWiki API query for recent changes
    /// within the specified namespace.
    /// </summary>
    /// <param name="namespaceId">The namespace to query.</param>
    /// <returns>The API query.</returns>
    protected static string BuildRecentChangesQuery(
        int namespaceId)
    {
        return "list=recentchanges" +
               "&rcnamespace=" +
               namespaceId.ToString(
                   System.Globalization.CultureInfo.InvariantCulture) +
               "&rclimit=max";
    }

    public override string DisplayText
    { get { return "Recent Changes"; } }

    public bool PagesNeeded
    { get { return false; } }
    #endregion

    public override string UserInputTextBoxText
    { get { return DisplayText; } }

    public override bool UserInputTextBoxEnabled
    { get { return false; } }

    public override void Selected()
    {
    }

    public bool NamespacesEnabled
    { get { return true; } }
}

/// <summary>
/// Returns a list of all users (their user pages) on the wiki
/// </summary>
public class AllUsersSpecialPageProvider : ApiListProviderBase, ISpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves registered wiki users.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public AllUsersSpecialPageProvider(Session session)
        : base(session)
    {
        WantedAttribute = "name";
    }

    #region Tags: <allusers>/<u>
    static readonly List<string> pe = new(["u"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["allusers"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    #region ISpecialPageProvider Members
    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(Namespace.Article, searchCriteria);
    }

    public List<Article> MakeList(int NamespaceIn, params string[] searchCriteria)
    {
        List<Article> list = new();

        list.AddRange(Tools.ConvertNamespace(ApiMakeList("list=allusers&aulimit=max", list.Count), Namespace.User));

        return list;
    }

    public override string DisplayText
    { get { return "All Users"; } }

    public bool PagesNeeded
    { get { return false; } }
    #endregion

    public override string UserInputTextBoxText
    { get { return string.Empty; } }

    public override bool UserInputTextBoxEnabled
    { get { return false; } }

    public override void Selected()
    {
    }

    public bool NamespacesEnabled
    { get { return false; } }
}

/// <summary>
/// Returns a list of new pages, by default in the 0 namespace
/// </summary>
/// <remarks>
/// Slow(ish) query! Api has:
/// ApiBase::PARAM_MAX => ApiBase::LIMIT_BIG1
/// ApiBase::PARAM_MAX2 => ApiBase::LIMIT_BIG2
/// </remarks>
public class NewPagesListProvider : ApiListProviderBase, ISpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves recently created pages.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public NewPagesListProvider(Session session)
        : base(session)
    {
        Limit = 500;
    }

    #region Tags: <recentchanges>/<rc>
    static readonly List<string> pe = new(["rc"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["recentchanges"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(Namespace.Article, searchCriteria);
    }

    public List<Article> MakeList(int Namespace, params string[] searchCriteria)
    {
        List<Article> list = new();

        string url = "list=recentchanges"
                     + "&rclimit=max&rctype=new&rcshow=!redirect&rcnamespace=" + Namespace;

        list.AddRange(ApiMakeList(url, list.Count));

        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "New pages"; } }

    public override string UserInputTextBoxText
    { get { return string.Empty; } }

    public override bool UserInputTextBoxEnabled
    { get { return false; } }

    public override void Selected()
    {
    }
    #endregion

    public bool PagesNeeded
    { get { return false; } }

    public bool NamespacesEnabled
    { get { return true; } }
}

/// <summary>
/// Returns a list of pages that contain the specified URL
/// </summary>
public class LinkSearchSpecialPageProvider : ApiListProviderBase, ISpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves pages
    /// containing specified external links.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public LinkSearchSpecialPageProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <exturlusage>/<eu>
    static readonly List<string> pe = new(["eu"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["exturlusage"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return MakeList(Namespace.Article, searchCriteria);
    }

    public List<Article> MakeList(int Namespace, params string[] searchCriteria)
    {
        List<Article> list = new();

        foreach (string searchUrl in searchCriteria)
        {
            int index = searchUrl.IndexOf("://", StringComparison.Ordinal);

            string protocol, urlEnd;

            if (index > -1)
            {
                protocol = searchUrl.Substring(0, index);
                urlEnd = searchUrl.Substring(index + 3);
            }
            else
            {
                protocol = string.Empty;
                urlEnd = searchUrl;
            }

            string url = "list=exturlusage&euquery=" +
                         WebUtility.UrlEncode(urlEnd) + "&eunamespace=" + Namespace +
                           "&euprotocol=" + protocol + "&eulimit=max";

            list.AddRange(ApiMakeList(url, list.Count));
        }

        return list;
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "Link search"; } }

    public override string UserInputTextBoxText
    { get { return "URL:"; } }

    public override bool UserInputTextBoxEnabled
    { get { return true; } }

    public override void Selected()
    {
    }
    #endregion

    public bool PagesNeeded
    { get { return true; } }

    public bool NamespacesEnabled
    { get { return true; } }
}

/// <summary>
/// Returns a list of disambiguation pages
/// </summary>
public class DisambiguationPagesSpecialPageProvider : WhatTranscludesPageListProvider
{
    /// <summary>
    /// Initializes a provider that retrieves disambiguation pages.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public DisambiguationPagesSpecialPageProvider(Session session)
        : base(session)
    {
    }

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        return base.MakeList(Namespace.Article, new[] { "Template:Disambiguation" });
    }

    public override List<Article> MakeList(int @namespace, params string[] searchCriteria)
    {
        return base.MakeList(@namespace, new[] { "Template:Disambiguation" });
    }

    public override string DisplayText
    { get { return "Disambiguation Pages"; } }

    public override string UserInputTextBoxText
    { get { return string.Empty; } }

    public override bool UserInputTextBoxEnabled
    { get { return false; } }

    public override bool PagesNeeded
    { get { return false; } }
}

/// <summary>
/// Returns a list of new files
/// </summary>
/// <remarks>Slow query!</remarks>
public class GalleryNewFilesSpecialPageProvider : ApiListProviderBase, ISpecialPageProvider
{
    #region Tags: <logevents>/<item>
    static readonly List<string> pe = new(["item"]);
    protected override ICollection<string> PageElements
    {
        get { return pe; }
    }

    static readonly List<string> ac = new(["logevents"]);
    protected override ICollection<string> Actions
    {
        get { return ac; }
    }
    #endregion

    /// <summary>
    /// Initializes a provider that retrieves recently uploaded files.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public GalleryNewFilesSpecialPageProvider(Session session)
        : base(session)
    {
        Limit = 1000; // slow query
    }

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        List<Article> list = new();

        list.AddRange(ApiMakeList("list=logevents&letype=upload&lelimit=max", list.Count));

        return list;
    }

    public List<Article> MakeList(int @namespace, string[] searchCriteria)
    {
        return MakeList(string.Empty);
    }

    #region ListMaker properties
    public override string DisplayText
    { get { return "New files"; } }

    public override string UserInputTextBoxText
    { get { return string.Empty; } }

    public override bool UserInputTextBoxEnabled
    { get { return false; } }

    public override void Selected()
    {
    }
    #endregion

    public bool PagesNeeded
    { get { return false; } }

    public bool NamespacesEnabled
    { get { return false; } }
}

public class PagesWithPropListProvider : ApiListProviderBase, ISpecialPageProvider
{
    /// <summary>
    /// Initializes a provider that retrieves pages
    /// with specified MediaWiki page properties.
    /// </summary>
    /// <param name="session">The associated wiki session.</param>
    public PagesWithPropListProvider(Session session)
        : base(session)
    {
    }

    #region Tags: <pageswithprop>/<page>
    protected override ICollection<string> PageElements
    {
        get { return new[] { "page" }; }
    }

    protected override ICollection<string> Actions
    {
        get { return new[] { "pageswithprop" }; }
    }
    #endregion

    public override List<Article> MakeList(params string[] searchCriteria)
    {
        List<Article> list = new();

        foreach (string prop in searchCriteria)
        {
            string url = "list=pageswithprop&pwppropname="
                         + WebUtility.UrlEncode(prop) + "&pwplimit=max";

            list.AddRange(ApiMakeList(url, list.Count));
        }
        return list;
    }

    public List<Article> MakeList(int @namespace, params string[] searchCriteria)
    {
        return MakeList(searchCriteria);
    }

    #region ListMaker properties
    public override string DisplayText
    {
        get { return "Pages with a page property"; }
    }

    public override string UserInputTextBoxText
    {
        get { return "Property name:"; }
    }

    public override bool UserInputTextBoxEnabled
    {
        get { return true; }
    }

    public override void Selected()
    {
    }
    #endregion

    public bool PagesNeeded { get { return true; } }
    public bool NamespacesEnabled { get { return false; } }
}