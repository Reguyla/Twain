namespace Twain.Core.Parse;

/// <summary>
/// Maintains the configured find and replace rules and
/// processes article text independently of the user interface.
/// </summary>
public sealed class FindReplaceProcessor
{
    private List<Replacement> _replacements = new();

    private bool _ignoreLinks;
    private bool _ignoreMore;

    /// <summary>
    /// Gets or sets whether links and other protected
    /// article content are ignored during replacement processing.
    /// </summary>
    public bool IgnoreLinks
    {
        get => _ignoreLinks;
        set => _ignoreLinks = value || IgnoreMore;
    }

    /// <summary>
    /// Gets or sets whether additional article content
    /// is protected during replacement processing.
    /// </summary>
    public bool IgnoreMore
    {
        get => _ignoreMore;
        set
        {
            _ignoreMore = value;

            if (value)
            {
                IgnoreLinks = true;
            }
        }
    }

    /// <summary>
    /// Gets or sets whether replacement changes contribute
    /// to the article's edit summary.
    /// </summary>
    public bool AppendToSummary { get; set; } = true;

    /// <summary>
    /// Gets the number of configured replacement rules.
    /// </summary>
    public int NoOfReplacements => _replacements.Count;

    /// <summary>
    /// Gets whether any replacement rules are configured.
    /// </summary>
    public bool HasReplacements => _replacements.Count > 0;

    /// <summary>
    /// Gets whether enabled replacement rules are configured
    /// to run after general article processing.
    /// </summary>
    public bool HasAfterProcessingReplacements =>
        HasProcessingReplacements(true);

    /// <summary>
    /// Determines whether enabled replacement rules exist
    /// for the specified processing stage.
    /// </summary>
    /// <param name="after">
    /// True for rules executed after general processing;
    /// otherwise, false.
    /// </param>
    public bool HasProcessingReplacements(bool after)
    {
        return FindReplace.HasProcessingReplacements(
            _replacements,
            after);
    }

    /// <summary>
    /// Replaces the currently configured rules with an
    /// independent copy of the supplied replacement rules.
    /// </summary>
    /// <param name="replacements">
    /// The replacement rules to configure.
    /// </param>
    public void LoadReplacements(
        IEnumerable<Replacement> replacements)
    {
        ArgumentNullException.ThrowIfNull(replacements);

        _replacements = replacements
            .Select(replacement => new Replacement(replacement))
            .ToList();
    }

    /// <summary>
    /// Returns an independent copy of the configured
    /// replacement rules.
    /// </summary>
    public List<Replacement> GetReplacements()
    {
        return _replacements
            .Select(replacement => new Replacement(replacement))
            .ToList();
    }

    /// <summary>
    /// Removes all configured replacement rules.
    /// </summary>
    public void Clear()
    {
        _replacements.Clear();
    }

    /// <summary>
    /// Applies the configured replacement rules for the
    /// specified article-processing stage.
    /// </summary>
    /// <param name="articleText">The article text to process.</param>
    /// <param name="strTitle">The article title.</param>
    /// <param name="beforeOrAfter">
    /// True to execute rules configured to run after general
    /// processing; otherwise, false.
    /// </param>
    /// <param name="editSummary">
    /// The accumulated article edit summary.
    /// </param>
    /// <param name="majorChangesMade">
    /// Indicates whether a non-minor replacement was made.
    /// </param>
    /// <returns>The processed article text.</returns>
    public string MultipleFindAndReplace(
        string articleText,
        string strTitle,
        bool beforeOrAfter,
        ref string editSummary,
        out bool majorChangesMade)
    {
        majorChangesMade = false;

        if (!HasReplacements)
        {
            return articleText;
        }

        var result = FindReplace.ProcessArticle(
            articleText,
            strTitle,
            _replacements,
            beforeOrAfter,
            IgnoreLinks,
            IgnoreMore,
            Variables.LangCode,
            Variables.RTL);

        majorChangesMade = result.MajorChangesMade;

        if (AppendToSummary)
        {
            editSummary = FindReplace.AppendEditSummary(
                editSummary,
                result.ReplacedSummary,
                result.RemovedSummary,
                Variables.LangCode);
        }

        return result.Text;
    }
}