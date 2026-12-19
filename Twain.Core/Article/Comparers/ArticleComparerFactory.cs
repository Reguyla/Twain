namespace Twain.Core;

/// <summary>
/// Creates article comparers based on the supplied
/// text or regular expression comparison criteria.
/// </summary>
public static class ArticleComparerFactory
{
    /// <summary>
    /// Creates an article comparer using the specified
    /// comparison criteria and matching options.
    /// </summary>
    /// <param name="comparator">
    /// The text or regular expression pattern to match.
    /// </param>
    /// <param name="isCaseSensitive">
    /// Whether matching is case sensitive.
    /// </param>
    /// <param name="isRegex">
    /// Whether to interpret the comparator as a regular expression.
    /// </param>
    /// <param name="isSingleLine">
    /// Whether to apply the regular expression Singleline option.
    /// </param>
    /// <param name="isMultiLine">
    /// Whether to apply the regular expression Multiline option.
    /// </param>
    /// <returns>
    /// An article comparer configured with the supplied criteria.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// The comparator is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The regular expression pattern is invalid.
    /// </exception>
    /// <remarks>
    /// Comparators containing keyword placeholders are handled
    /// by keyword-aware article comparers.
    ///
    /// Invalid comparison criteria are reported through exceptions.
    /// The calling application is responsible for presenting
    /// validation errors to the user.
    /// </remarks>
    public static IArticleComparer Create(
        string comparator,
        bool isCaseSensitive,
        bool isRegex,
        bool isSingleLine,
        bool isMultiLine)
    {
        ArgumentNullException.ThrowIfNull(comparator);

        if (isRegex)
        {
            RegexOptions opts = RegexOptions.None;

            if (!isCaseSensitive)
                opts |= RegexOptions.IgnoreCase;

            if (isSingleLine)
                opts |= RegexOptions.Singleline;

            if (isMultiLine)
                opts |= RegexOptions.Multiline;

            return comparator.Contains("%%")
                ? new DynamicRegexArticleComparer(comparator, opts)
                : new RegexArticleComparer(
                    new Regex(
                        comparator,
                        opts | RegexOptions.Compiled));
        }

        // Allow \n to match newline.
        comparator = comparator.Replace(@"\n", "\n");

        if (comparator.Contains("%%"))
        {
            return isCaseSensitive
                ? new CaseSensitiveArticleComparerWithKeywords(comparator)
                : new CaseInsensitiveArticleComparerWithKeywords(comparator);
        }

        return isCaseSensitive
            ? new CaseSensitiveArticleComparer(comparator)
            : new CaseInsensitiveArticleComparer(comparator);
    }
}

/// <summary>
/// Class for scanning an article for content
/// </summary>
public interface IArticleComparer
{
    /// <summary>
    /// Compares the article text against the criteria provided
    /// </summary>
    /// <param name="article">An article to check</param>
    /// <returns>Whether the article's text matches the criteria</returns>
    bool Matches(Article article);
}