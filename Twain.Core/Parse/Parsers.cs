/*

Copyright (C) 2007 Martin Richards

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

namespace Twain.Core.Parse;

//TODO:Move Regexes to WikiRegexes as required
//TODO:Move Regexes declared in method bodies (if not dynamic based on article title, etc), into class body

/// <summary>
/// Provides functions for editing wiki text, such as formatting and re-categorization.
/// </summary>
public partial class Parsers
{
    #region constructor etc.
    public Parsers()
    {
    }

    /// <summary>
    /// Re-organizes the Person Data, stub/disambig templates, categories and interwikis
    /// </summary>
    /// <param name="stubWordCount">The number of maximum number of words for a stub.</param>
    /// <param name="addHumanKey"></param>
    public Parsers(int stubWordCount, bool addHumanKey)
    {
        StubMaxWordCount = stubWordCount;
        Sorter.AddCatKey = addHumanKey;
    }

    /// <summary>
    /// Initializes the regular expressions used to preserve problematic
    /// Unicode entities, normalize wiki markup, and process selected HTML tags.
    /// </summary>
    static Parsers()
    {
        // Preserve entities whose decoded characters may display or behave
        // incorrectly when changed.
        RegexUnicode.Add(
            new("&(apos|ndash|mdash|minus|times|lt|gt|nbsp|thinsp|zwnj|shy|lrm|rlm|[Pp]rime|ensp|emsp|#x2011|#820[13]|#8239);"),
            "&amp;$1;");

        // Preserve entities that legacy Internet Explorer versions do not
        // handle correctly.
        RegexUnicode.Add(
            new("&#(705|803|596|620|699|700|8652|9408|9848|12288|160|61|x27|39);"),
            "&amp;#$1;");

        // Preserve entities that the decoder does not handle correctly.
        RegexUnicode.Add(
            new("&#(x109[0-9A-Z]{2});"),
            "&amp;#$1;");

        RegexUnicode.Add(
            new("&#((?:277|119|84|x1D|x100)[A-Z0-9a-z]{2,3});"),
            "&amp;#$1;");

        RegexUnicode.Add(
            new("&#(x12[A-Za-z0-9]{3}|65536|769);"),
            "&amp;#$1;");

        // Preserve five-digit hexadecimal entities because
        // WebUtility.HtmlDecode does not handle them correctly in this
        // normalization path.
        RegexUnicode.Add(
            new("&#(x[A-Fa-f0-9]{5});"),
            "&amp;#$1;");

        // Preserve entities whose decoded characters could interfere with
        // wiki syntax.
        RegexUnicode.Add(
            new(
                "&#(0?13|126|x5[BD]|x7[bcd]|0?9[13]|0?12[345]|0?0?3[92]);",
                RegexOptions.IgnoreCase),
            "&amp;#$1;");

        // Preserve characters that MediaWiki's server-side WebRequest Unicode
        // normalization can transform, which may otherwise produce a badmd5 API error.
        RegexUnicode.Add(
            new("&#(x232[A9]);"),
            "&amp;#$1;");

        // Preserve Unicode characters that .NET may remove from the edit box.
        // See: https://en.wikipedia.org/wiki/Wikipedia_talk:AutoWikiBrowser/Bugs/Greedy_regex_for_unicode_characters
        RegexUnicode.Add(
            new("&#(x2[0-9AB][0-9A-Fa-f]{3});"),
            "&amp;#$1;");

        // Remove a duplicated Commons category parameter.
        // See: https://en.wikipedia.org/wiki/Wikipedia_talk:AutoWikiBrowser/Feature_requests#Commons_category
        RegexConversion.Add(
            new(@"({{[Cc]ommons cat(?:egory)?\|\s*)([^{}\|]+?)\s*\|\s*\2\s*}}"),
            @"$1$2}}");

        // Remove a duplicated date parameter from citation-needed templates.
        RegexConversion.Add(
            new(
                @"({{\s*[Cc]itation needed\s*\|)\s*(?:[Dd]ate:)?([A-Z][a-z]+ 20\d\d)\s*\|\s*(date\s*=\s*\2\s*}})",
                RegexOptions.IgnoreCase),
            @"$1$3");

        SmallTagRegexes.Add(WikiRegexes.SupSub);
        SmallTagRegexes.Add(WikiRegexes.FileNamespaceLink);
        SmallTagRegexes.Add(WikiRegexes.Refs);
        SmallTagRegexes.Add(WikiRegexes.Small);
    }

    /// <summary>
    /// Regular-expression mappings used to temporarily preserve HTML-encoded
    /// character entities that should not be converted during Unicode
    /// normalization.
    /// </summary>
    /// <remarks>
    /// The dictionary is populated during parser initialization and is used by
    /// the Unicode conversion routines to protect specific HTML entities from
    /// being altered.
    /// </remarks>
    private static readonly Dictionary<Regex, string> RegexUnicode = new();

    /// <summary>
    /// Regular-expression mappings used to perform legacy template and markup
    /// conversions.
    /// </summary>
    /// <remarks>
    /// Each entry associates a regular expression with its replacement text.
    /// These conversions are applied by <see cref="Conversions(string)"/> when
    /// the corresponding templates or markup are present in an article.
    /// </remarks>
    private static readonly Dictionary<Regex, string> RegexConversion = new();

    /// <summary>
    /// Helper used to temporarily hide portions of article text while parser
    /// operations are performed.
    /// </summary>
    /// <remarks>
    /// This instance uses the default hiding behavior.
    /// </remarks>
    private readonly HideText Hider = new();

    /// <summary>
    /// Helper used to temporarily hide portions of article text, including
    /// external links and images, during parser operations.
    /// </summary>
    /// <remarks>
    /// This instance is configured to hide additional content types that would
    /// otherwise interfere with specific parsing operations.
    /// </remarks>
    private readonly HideText HiderHideExtLinksImages = new(true, true, true);

    /// <summary>
    /// The maximum number of words an article may contain before it is no longer
    /// considered a stub.
    /// </summary>
    /// <remarks>
    /// This value is used by parser routines that evaluate or update stub-related
    /// templates.
    /// </remarks>
    public static int StubMaxWordCount = 500;

    /// <summary>
    /// Gets or sets whether interwiki links are reordered into the configured
    /// interwiki sequence.
    /// </summary>
    /// <remarks>
    /// This property delegates to the underlying <see cref="MetaDataSorter"/>
    /// instance.
    /// </remarks>
    public bool SortInterwikis
    {
        get { return Sorter.SortInterwikis; }
        set { Sorter.SortInterwikis = value; }
    }

    /// <summary>
    /// Gets or sets the ordering strategy used when sorting interwiki links.
    /// </summary>
    /// <remarks>
    /// This property delegates to the underlying <see cref="MetaDataSorter"/>
    /// instance.
    /// </remarks>
    public InterWikiOrderEnum InterWikiOrder
    {
        get { return Sorter.InterWikiOrder; }
        set { Sorter.InterWikiOrder = value; }
    }

    /// <summary>
    /// Backing field for the lazily initialized <see cref="Sorter"/> property.
    /// </summary>
    /// <remarks>
    /// Access this field through <see cref="Sorter"/> so the metadata sorter is
    /// created when first needed.
    /// </remarks>
    private MetaDataSorter metaDataSorter;

    /// <summary>
    /// Gets the metadata sorter used by this parser.
    /// </summary>
    /// <remarks>
    /// The sorter is created lazily on first access and reused for the lifetime
    /// of the parser instance. Consumers should access the sorter through this
    /// property rather than the backing field.
    /// </remarks>
    public MetaDataSorter Sorter
    {
        get { return metaDataSorter ?? (metaDataSorter = new MetaDataSorter()); }
    }

    #endregion

    #region General Parse

    /// <summary>
    /// Hides wiki markup that should be ignored during text processing.
    /// </summary>
    /// <param name="articleText">
    /// The wiki text to process.
    /// </param>
    /// <returns>
    /// The article text with supported markup temporarily replaced by placeholders.
    /// </returns>
    public string HideText(string articleText)
    {
        return Hider.Hide(articleText);
    }

    /// <summary>
    /// Restores markup previously hidden by <see cref="HideText"/>.
    /// </summary>
    /// <param name="articleText">
    /// The article text containing placeholder tokens.
    /// </param>
    /// <returns>
    /// The article text with the original markup restored.
    /// </returns>
    public string AddBackText(string articleText)
    {
        return Hider.AddBack(articleText);
    }

    /// <summary>
    /// Hides wiki markup, external links, and image-related markup.
    /// </summary>
    /// <param name="articleText">
    /// The wiki text to process.
    /// </param>
    /// <returns>
    /// The article text with supported markup temporarily replaced by placeholders.
    /// </returns>
    public string HideTextImages(string articleText)
    {
        return HiderHideExtLinksImages.Hide(articleText);
    }

    /// <summary>
    /// Restores markup previously hidden by <see cref="HideTextImages"/>.
    /// </summary>
    /// <param name="articleText">
    /// The article text containing placeholder tokens.
    /// </param>
    /// <returns>
    /// The article text with the original markup restored.
    /// </returns>
    public string AddBackTextImages(string articleText)
    {
        return HiderHideExtLinksImages.AddBack(articleText);
    }

    /// <summary>
    /// Hides additional wiki markup while optionally preserving only the display
    /// text of wiki links.
    /// </summary>
    /// <param name="articleText">
    /// The wiki text to process.
    /// </param>
    /// <param name="hideOnlyTargetOfWikilink">
    /// <see langword="true"/> to hide only the target portion of wiki links;
    /// otherwise, applies the default extended hiding behavior.
    /// </param>
    /// <returns>
    /// The processed article text with additional markup hidden.
    /// </returns>
    public string HideMoreText(
        string articleText,
        bool hideOnlyTargetOfWikilink)
    {
        return HiderHideExtLinksImages.HideMore(
            articleText,
            hideOnlyTargetOfWikilink);
    }

    /// <summary>
    /// Hides additional wiki markup using the default hiding behavior.
    /// </summary>
    /// <param name="articleText">
    /// The wiki text to process.
    /// </param>
    /// <returns>
    /// The processed article text with additional markup hidden.
    /// </returns>
    public string HideMoreText(string articleText)
    {
        return HiderHideExtLinksImages.HideMore(articleText);
    }

    /// <summary>
    /// Restores markup previously hidden by <see cref="HideMoreText"/>.
    /// </summary>
    /// <param name="articleText">
    /// The article text containing placeholder tokens.
    /// </param>
    /// <returns>
    /// The article text with the original markup restored.
    /// </returns>
    public string AddBackMoreText(string articleText)
    {
        return HiderHideExtLinksImages.AddBackMore(articleText);
    }

    // TODO Phase II: Review paragraph tag replacement logic.
    // Replacing adjacent <p> and </p> tags with CRLF pairs can
    // produce excessive blank lines when the source already
    // contains paragraph spacing. Preserve legacy behavior
    // for Phase I; investigate newline normalization and
    // add regression tests before changing this.
    /// <summary>
    /// Remove &lt;br /&gt;'s where not needed
    /// </summary>
    /// <param name="articleText"></param>
    /// <returns></returns>
    public string FixBrParagraphs(string articleText)
    {
        // Check for performance
        if (SyntaxRemoveBrQuick.IsMatch(articleText))
            articleText = SyntaxRemoveBr.Replace(articleText, "\r\n\r\n");

        articleText = SyntaxRemoveParagraphs.Replace(articleText, "\r\n\r\n");
        return SyntaxRegexListRowBrTagStart.Replace(articleText, "$1");
    }

    /// <summary>
    /// Matches a bolded article title immediately followed by an opening
    /// parenthesis.
    /// </summary>
    /// <remarks>
    /// Capture group 1 contains the bolded title and opening parenthesis.
    /// Capture group 2 contains the remaining parenthetical text.
    /// </remarks>
    private static readonly Regex BoldToBracket =
        new Regex(
            @"('''(?:[^']+|.*?[^'])'''\s*\()(.*)");

    /// <summary>
    /// Matches a death date introduced by <c>d.</c>.
    /// </summary>
    /// <remarks>
    /// Supports day-month and month-day formats with optional wiki markup.
    /// Capture groups identify the day component when present.
    /// </remarks>
    private static readonly Regex DiedDateRegex =
        new Regex(
            @"^d\.\s*(\[*(?:" + WikiRegexes.MonthsNoGroup + @"\s+0?([1-3]?\d)|0?([1-3]?\d)\s*" +
            WikiRegexes.MonthsNoGroup + @")?\]*,?\s*\[*[12]?\d{3}\]*[\),])",
            RegexOptions.IgnoreCase);

    /// <summary>
    /// Matches a birth date introduced by <c>born</c> or <c>b.</c>.
    /// </summary>
    /// <remarks>
    /// Supports day-month and month-day formats with optional wiki markup and
    /// optional trailing text such as <c>in</c>.
    /// Capture groups identify the day component when present.
    /// </remarks>
    private static readonly Regex DOBRegex =
        new Regex(
            @"^(?:b\.|[Bb]orn(?::+| +on)?)\s*(\[*(?:" + WikiRegexes.MonthsNoGroup + @"\s+0?([1-3]?\d)|0?([1-3]?\d)\s*" +
            WikiRegexes.MonthsNoGroup + @")?[\]\s,]*\[*[12]?\d{3}\]*(?:[\),]| +in +))",
            RegexOptions.IgnoreCase);

    /// <summary>
    /// Matches a birth date immediately followed by a dash indicating a missing
    /// or forthcoming death date.
    /// </summary>
    /// <remarks>
    /// Used for lead formats such as
    /// <c>'''Name''' (1 January 1900 – )</c>.
    /// </remarks>
    private static readonly Regex DOBRegexDash =
        new Regex(
            @"(?<![\*#].*)('''(?:[^']+|.*?[^'])'''\s*\()(\[*(?:" + WikiRegexes.MonthsNoGroup + @"\s+0?([1-3]?\d)|0?([1-3]?\d)\s*" +
            WikiRegexes.MonthsNoGroup + @")?\]*\s*\[*[12]?\d{3}\]*)\s*(?:\-|–|&ndash;)\s*\)",
            RegexOptions.IgnoreCase);

    /// <summary>
    /// Quickly detects a closing parenthesis following a birth-date dash pattern.
    /// </summary>
    /// <remarks>
    /// Used as a fast preliminary check before performing more detailed
    /// birth/death date parsing.
    /// </remarks>
    private static readonly Regex DOBRegexDashQuick =
        new Regex(
            @"(?<=(?:\-|–|&ndash;)\s*)\)");

    /// <summary>
    /// Matches combined birth and death date expressions introduced by
    /// <c>born</c>/<c>b.</c> and <c>died</c>/<c>d.</c>.
    /// </summary>
    /// <remarks>
    /// Supports common lead formats such as
    /// <c>Born 1 January 1900 – Died 2 February 1980</c>.
    /// Capture groups contain the parsed birth date, separator, and death date.
    /// </remarks>
    private static readonly Regex BornDeathRegex =
        new Regex(
            @"^(?:[Bb]orn|b\.)\s*(\[*(?:" + WikiRegexes.MonthsNoGroup +
            @"\s+0?(?:[1-3]?\d)|0?(?:[1-3]?\d)\s*" + WikiRegexes.MonthsNoGroup +
            @")?\]*,?\s*\[*[12]?\d{3}\]*)\s*(.|&.dash;)\s*(?:[Dd]ied|d\.)\s+(\[*(?:" + WikiRegexes.MonthsNoGroup +
            @"\s+0?(?:[1-3]?\d)|0?(?:[1-3]?\d)\s*" + WikiRegexes.MonthsNoGroup + @")\]*,?\s*\[*[12]?\d{3}\]*\)\s*)",
            RegexOptions.IgnoreCase);

    //Covered by: LinkTests.FixLivingThingsRelatedDates()
    /// <summary>
    /// Replace b. and d. for born/died, or date– for born per [[WP:BORN]]
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public static string FixLivingThingsRelatedDates(string articleText)
    {
        // Three born/died regexes wrapped like this for performance
        if (Regex.IsMatch(articleText, @"'''\s*\([BbDd]"))
            articleText = BoldToBracket.Replace(articleText, m =>
                                                {
                                                    string newvalue = m.Groups[2].Value;

                                                    newvalue = DiedDateRegex.Replace(newvalue, "died $1"); // date of death
                                                    newvalue = DOBRegex.Replace(newvalue, "born $1"); // date of birth
                                                    newvalue = BornDeathRegex.Replace(newvalue, "$1 – $3"); // birth and death
                                                    return m.Groups[1].Value + newvalue;
                                                });

        if (DOBRegexDashQuick.IsMatch(articleText) && !DOBRegexDash.IsMatch(WikiRegexes.InfoBox.Match(articleText).Value))
            articleText = DOBRegexDash.Replace(articleText, "$1born $2)"); // date of birth – dash

        return articleText;
    }

    /// <summary>
    /// Searches for {{dead link}}s
    /// </summary>
    /// <param name="articleText">The article text</param>
    /// <returns>Dictionary of dead links found</returns>
    public static Dictionary<int, int> DeadLinks(string articleText)
    {
        if (!TemplateExists(GetAllTemplates(articleText), WikiRegexes.DeadLink))
            return new Dictionary<int, int>();

        return DictionaryOfMatches(articleText, WikiRegexes.DeadLink);
    }

    /// <summary>
    /// Returns a dictionary of the match index and length of all matches of the input regex in the input text
    /// </summary>
    /// <returns>The of matches.</returns>
    /// <param name="articleText">Article text.</param>
    /// <param name="r">The red component.</param>
    private static Dictionary<int, int> DictionaryOfMatches(string articleText, Regex r)
    {
        articleText = Tools.ReplaceWithSpaces(articleText, WikiRegexes.Comments);

        return r.Matches(articleText).Cast<Match>().ToDictionary(m => m.Index, m => m.Length);
    }

    /// <summary>
    /// Searches for wikilinks with no target e.g. [[|foo]]
    /// </summary>
    /// <param name="articleText">The article text</param>
    /// <returns>Dictionary of links with no target found</returns>
    public static Dictionary<int, int> TargetLessLinks(string articleText)
    {
        return DictionaryOfMatches(articleText, WikiRegexes.TargetLessLink);
    }

    /// <summary>
    /// Searches for wikilinks with double pipes
    /// </summary>
    /// <param name="articleText">The article text</param>
    /// <returns>Dictionary of links with double pipes found</returns>
    public static Dictionary<int, int> DoublePipeLinks(string articleText)
    {
        // Performance strategy: get list of all internal wikilinks, filter to those with two | in
        if (GetAllWikiLinks(articleText).Any(l => l.Count(s => s == '|') > 1))
            return DictionaryOfMatches(articleText, WikiRegexes.DoublePipeLink);

        return (new Dictionary<int, int>());
    }

    /// <summary>
    /// Checks position of See also section relative to level 2 Notes, references, external links sections
    /// </summary>
    /// <param name="articleText">The article text</param>
    /// <returns>Whether 'see also' is after any of the sections</returns>
    public static bool HasSeeAlsoAfterNotesReferencesOrExternalLinks(string articleText)
    {
        // Performance: filter articleText down to just the level 2 headings
        List<string> allHeadings = (from Match m in WikiRegexes.Headings.Matches(articleText) select m.Value).Where(h => !h.StartsWith("===")).ToList();

        articleText = "\r\n" + string.Join("\r\n", allHeadings.ToArray());

        int seeAlso = WikiRegexes.SeeAlso.Match(articleText).Index;
        if (seeAlso <= 0)
            return false;

        int externalLinks = WikiRegexes.ExternalLinksHeader.Match(articleText).Index;
        if (externalLinks > 0 && seeAlso > externalLinks)
            return true;

        int references = WikiRegexes.ReferencesHeader.Match(articleText).Index;
        if (references > 0 && seeAlso > references)
            return true;

        int notes = WikiRegexes.NotesHeader.Match(articleText).Index;
        if (notes > 0 && seeAlso > notes)
            return true;

        return false;
    }

    /// <summary>
    /// Matches page ranges that use an incorrect dash form in citation page or
    /// pages parameters.
    /// </summary>
    /// <remarks>
    /// Recognizes ranges following <c>page=</c>, <c>pages=</c>, <c>p.</c>, or
    /// <c>pp.</c> style prefixes and captures the start and end page numbers.
    /// </remarks>
    private static readonly Regex PageRangeIncorrectMdash =
        new Regex(
            @"(pages\s*=\s*|pp\.?\s*)((?:&nbsp;)?\d+\s*)(?:\-\-?|—|&mdash;|&#8212;)(\s*\d+)",
            RegexOptions.IgnoreCase);

    /// <summary>
    /// Matches numeric ranges followed by supported units when the range uses an
    /// incorrect dash form.
    /// </summary>
    /// <remarks>
    /// Recognized units include time periods, weights, distances, frequencies,
    /// percentages, and related measurements. The negative lookbehind prevents
    /// matching the middle portion of formats such as <c>55-66-77</c>.
    /// </remarks>
    private static readonly Regex UnitTimeRangeIncorrectMdash =
        new Regex(
            @"(?<!-)(\b[1-9]?\d+\s*)(?:-|—|&mdash;|&#8212;)(\s*[1-9]?\d+)(\s+|&nbsp;)((?:years|months|weeks|days|hours|minutes|seconds|[km]g|kb|[ckm]?m|[Gk]?Hz|miles|mi\.|%|feet|foot|ft|met(?:er|re)s)\b|in\))");

    /// <summary>
    /// Matches dollar-value ranges that use an incorrect dash form.
    /// </summary>
    /// <remarks>
    /// Supports an optional dollar sign on the second amount.
    /// </remarks>
    private static readonly Regex DollarAmountIncorrectMdash =
        new Regex(
            @"(\$[1-9]?\d{1,3}\s*)(?:-|—|&mdash;|&#8212;)(\s*\$?[1-9]?\d{1,3})");

    /// <summary>
    /// Matches AM/PM time ranges that use an incorrect dash form.
    /// </summary>
    /// <remarks>
    /// Supports common 12-hour time values such as
    /// <c>9:30 AM-10:45 AM</c>.
    /// </remarks>
    private static readonly Regex AMPMIncorrectMdash =
        new Regex(
            @"([01]?\d:[0-5]\d\s*([AP]M)\s*)(?:-|—|&mdash;|&#8212;)(\s*[01]?\d:[0-5]\d\s*([AP]M))",
            RegexOptions.IgnoreCase);

    /// <summary>
    /// Matches age ranges that use an incorrect dash form.
    /// </summary>
    /// <remarks>
    /// Recognizes forms beginning with <c>age</c> or <c>ages</c>, followed by two
    /// numeric age values.
    /// </remarks>
    private static readonly Regex AgeIncorrectMdash =
        new Regex(
            @"([Aa]ge[sd])\s([1-9]?\d\s*)(?:-|—|&mdash;|&#8212;)(\s*[1-9]?\d)");

    /// <summary>
    /// Matches double-hyphen separators used incorrectly between sentence or
    /// clause text.
    /// </summary>
    /// <remarks>
    /// Excludes punycode prefixes beginning with <c>xn--</c> and also supports the
    /// parser's internal marker format represented by the special marker sequence.
    /// </remarks>
    private static readonly Regex SentenceClauseIncorrectMdash =
        new Regex(
            @"(?!xn--)(\w{2}|⌊⌊⌊⌊M\d+⌋⌋⌋⌋)\s*--\s*(\w)");

    /// <summary>
    /// Matches hyphen, en-dash, or em-dash characters used as a minus sign inside
    /// superscript numeric markup.
    /// </summary>
    /// <remarks>
    /// Intended for forms such as <c>&lt;sup&gt;-2&lt;/sup&gt;</c>, where the
    /// punctuation represents a numeric sign rather than a textual dash.
    /// </remarks>
    private static readonly Regex SuperscriptMinus =
        new Regex(
            @"(<sup>)(?:-|–|—)(?=\d+</sup>)");

    /// <summary>
    /// Matches the {{birth date}} family of templates
    /// </summary>
    private static readonly Regex BirthDate = Tools.NestedTemplateRegex(new[] { "birth date", "birth-date", "dob", "bda", "birth date and age", "birthdate and age", "Date of birth and age", "BDA", "Birthdateandage",
        "Birth Date and age", "birthdate" }, true);

    /// <summary>
    /// Matches the {{death  date}} family of templates
    /// </summary>
    private static readonly Regex DeathDate = Tools.NestedTemplateRegex(new[] { "death date", "death-date", "dda", "death date and age", "deathdateandage", "deathdate" }, true);

    // Covered by: FormattingTests.TestMdashes()

    /// <summary>
    /// Normalizes dashes, ranges, ellipses, and minus signs according to supported
    /// Wikipedia formatting rules.
    /// </summary>
    /// <remarks>
    /// Converts applicable hyphens and em dashes to en dashes in numeric and other
    /// recognized ranges, synchronizes dash characters with the article title,
    /// converts qualifying double hyphens to en or em dashes, normalizes Unicode
    /// ellipses on English Wikipedia, and replaces applicable dash characters with
    /// the Unicode minus sign.
    /// </remarks>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="articleTitle">The title of the article being processed.</param>
    /// <returns>The article text after applicable dash and symbol normalization.</returns>
    public string Mdashes(string articleText, string articleTitle)
    {
        const int backlength = 12;

        // Performance: identify likely range fragments first so the more specific
        // regular expressions only need to be tested against those fragments.
        List<string> dashed =
            (from Match m in Regex.Matches(
                 articleText,
                 @"(?:—|-|&#8212;|&mdash;)+\s*[0-9].{0,12}")
             select m.Index > backlength
                 ? articleText.Substring(
                     m.Index - backlength,
                     m.Length + backlength)
                 : articleText.Substring(
                     0,
                     m.Length + m.Index))
            .ToList();

        dashed = Tools.DeduplicateList(dashed);

        // replace hyphen with dash and convert Pp. to pp.
        if (dashed.Any(s => PageRangeIncorrectMdash.IsMatch(s)))
        {
            articleText = PageRangeIncorrectMdash.Replace(
                articleText,
                m =>
                {
                    string pagespart = m.Groups[1].Value;

                    if (pagespart.Contains(@"Pp"))
                    {
                        pagespart = pagespart.ToLower();
                    }

                    return pagespart +
                           m.Groups[2].Value +
                           @"–" +
                           m.Groups[3].Value;
                });
        }

        if (dashed.Any(s => UnitTimeRangeIncorrectMdash.IsMatch(s)))
        {
            articleText =
                UnitTimeRangeIncorrectMdash.Replace(
                    articleText,
                    @"$1–$2$3$4");
        }

        if (dashed.Any(s => DollarAmountIncorrectMdash.IsMatch(s)))
        {
            articleText =
                DollarAmountIncorrectMdash.Replace(
                    articleText,
                    @"$1–$2");
        }

        if (dashed.Any(s => AMPMIncorrectMdash.IsMatch(s)))
        {
            articleText =
                AMPMIncorrectMdash.Replace(
                    articleText,
                    @"$1–$3");
        }

        if (dashed.Any(s => AgeIncorrectMdash.IsMatch(s)))
        {
            articleText =
                AgeIncorrectMdash.Replace(
                    articleText,
                    @"$1 $2–$3");
        }

        // Match dash characters used in the article title.
        articleText = MatchArticleTitleDashes(articleText, articleTitle);

        // Convert qualifying double hyphens to the appropriate dash character.
        articleText = ConvertDoubleHyphens(articleText, articleTitle);

        // T337532 MOS:ELLIPSIS replace Unicode ellipsis … with 3 dots
        if (Variables.IsWikipediaEN)
        {
            articleText = articleText.Replace("…", "...");
        }

        // https://en.wikipedia.org/wiki/Wikipedia_talk:AutoWikiBrowser/Feature_requests#minuses
        // replace hyphen or en-dash or emdash with Unicode minus (&minus;)
        // [[Wikipedia:MOSNUM#Common_mathematical_symbols]]
        return SuperscriptMinus.Replace(articleText, "$1−");
    }

    /// <summary>
    /// Replaces hyphenated occurrences of the article title with the title's
    /// existing en-dash or em-dash spelling.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="articleTitle">The article title containing the preferred dash characters.</param>
    /// <returns>
    /// The article text with matching hyphenated title occurrences normalized.
    /// </returns>
    private static string MatchArticleTitleDashes(
        string articleText,
        string articleTitle)
    {
        if (!articleTitle.Contains(@"–") &&
            !articleTitle.Contains(@"—"))
        {
            return articleText;
        }

        string hyphenatedTitle =
            articleTitle
                .Replace(@"–", @"-")
                .Replace(@"—", @"-");

        return Regex.Replace(
            articleText,
            Regex.Escape(hyphenatedTitle),
            articleTitle);
    }

    /// <summary>
    /// Converts qualifying double hyphens to en dashes or em dashes.
    /// </summary>
    /// <remarks>
    /// This conversion is applied only to mainspace articles. Double hyphens
    /// separating numeric values are converted to en dashes; all other qualifying
    /// double hyphens are converted to em dashes.
    /// </remarks>
    /// <param name="articleText">
    /// The wiki text of the article.
    /// </param>
    /// <param name="articleTitle">
    /// The title of the article.
    /// </param>
    /// <returns>
    /// The article text after applicable double-hyphen conversions have been
    /// performed.
    /// </returns>
    private static string ConvertDoubleHyphens(
        string articleText,
        string articleTitle)
    {
        // Performance: skip the regex unless the article actually contains
        // a double hyphen and is in the main namespace.
        if (Namespace.Determine(articleTitle) != Namespace.Mainspace ||
            !articleText.Contains("--"))
        {
            return articleText;
        }

        return SentenceClauseIncorrectMdash.Replace(
            articleText,
            m =>
                m.Groups[1].Value +
                (Regex.IsMatch(m.Groups[1].Value, @"^\d+$") &&
                 Regex.IsMatch(m.Groups[2].Value, @"^\d+$")
                    ? @"–"
                    : @"—") +
                m.Groups[2].Value);
    }

    /// <summary>
    /// Matches a line break element followed by two consecutive newline sequences.
    /// </summary>
    private static readonly Regex BrTwoNewlines =
        new("(?:<br */?> *)\r\n\r\n", RegexOptions.IgnoreCase);

    /// <summary>
    /// Matches runs of four or more consecutive newline sequences.
    /// </summary>
    private static readonly Regex FourOrMoreNewlines =
        new("(\r\n){4,}");

    /// <summary>
    /// Matches the start of the External links section when followed by optional
    /// whitespace and the first list item marker.
    /// </summary>
    private static readonly Regex NewlinesBelowExternalLinks =
        new(@"==External links==[\r\n\s]*\*");

    /// <summary>
    /// Matches a horizontal rule consisting of four or more hyphens at the end
    /// of a line.
    /// </summary>
    private static readonly Regex HorizontalRule =
        new("----+$");

    /// <summary>
    /// Matches runs of two or more consecutive spaces.
    /// </summary>
    /// <remarks>
    /// Despite the historical name, this expression matches spaces rather than
    /// tab characters.
    /// </remarks>
    private static readonly Regex MultipleTabs =
        new("  +", RegexOptions.Compiled);

    /// <summary>
    /// Matches spaces or non-breaking spaces immediately before two consecutive
    /// newline sequences.
    /// </summary>
    private static readonly Regex SpacesThenTwoNewline =
        new(@"[ \u00a0]+\r\n\r\n", RegexOptions.Compiled);

    /// <summary>
    /// Matches wiki list markers followed by multiple spaces at the beginning of
    /// a line.
    /// </summary>
    private static readonly Regex WikiListWithMultipleSpaces =
        new(@"^([\*#]+) +", RegexOptions.Compiled | RegexOptions.Multiline);

    /// <summary>
    /// Matches supported em-dash or en-dash representations surrounded by spaces.
    /// </summary>
    /// <remarks>
    /// Supports literal Unicode dashes and several decimal, hexadecimal, and named
    /// HTML entity forms.
    /// </remarks>
    private static readonly Regex SpacedDashes =
        new(" (—|&#15[01];|&mdash;|&#821[12];|&#x201[34];) ", RegexOptions.Compiled);

    /// <summary>
    /// Matches blank lines occurring between adjacent wiki list items.
    /// </summary>
    private static readonly Regex NewlinesWithinLists =
        new(@"(\r\n\*.*)\r\n[\t ]*\r\n\*", RegexOptions.Compiled);

    /// <summary>
    /// Matches two wiki list blocks separated by three consecutive newline
    /// sequences.
    /// </summary>
    private static readonly Regex TwoLists =
        new(@"\r\n\*.*\r\n\r\n\r\n\*");

    /// <summary>
    /// Applies/removes some excess whitespace from the article
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public static string RemoveWhiteSpace(string articleText)
    {
        return RemoveWhiteSpace(articleText, true);
    }

    // Covered by: FormattingTests.TestFixWhitespace(), incomplete

    // TODO: Determine whether fixOptionalWhitespace should control any of the
    // transformations in this method. The parameter is currently unused.
    /// <summary>
    /// Removes or normalizes excessive whitespace and blank lines in article text.
    /// </summary>
    /// <remarks>
    /// Normalizes redundant line breaks, removes unnecessary line breaks following
    /// certain markup, preserves whitespace in contexts such as poem blocks, avoids
    /// merging separate wiki lists, removes trailing horizontal rules, and performs
    /// final whitespace cleanup.
    /// </remarks>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="fixOptionalWhitespace">
    /// Indicates whether optional cosmetic whitespace should be normalized.
    /// </param>
    /// <returns>
    /// The article text after applicable whitespace normalization has been performed.
    /// </returns>
    /// <summary>
    /// Removes or normalizes excessive whitespace and blank lines in article text.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="fixOptionalWhitespace">
    /// Indicates whether optional cosmetic whitespace should be normalized.
    /// </param>
    /// <returns>The article text after whitespace normalization.</returns>
    public static string RemoveWhiteSpace(
        string articleText,
        bool fixOptionalWhitespace)
    {
        // Remove <br /> if followed by double newline, except in blockquotes.
        if (BrTwoNewlines.IsMatch(articleText) &&
            !WikiRegexes.Blockquote.IsMatch(articleText))
        {
            while (BrTwoNewlines.IsMatch(articleText))
            {
                articleText = BrTwoNewlines.Replace(
                    articleText.Trim(),
                    "\r\n\r\n");
            }
        }

        // Normalize spaces preceding consecutive newlines.
        while (SpacesThenTwoNewline.IsMatch(articleText))
        {
            articleText = SpacesThenTwoNewline.Replace(
                articleText,
                "\r\n\r\n");
        }

        // Normalize excessive blank lines.
        articleText = NormalizeExcessiveNewlines(articleText);

        // Correct spacing below External links headings.
        articleText = NewlinesBelowExternalLinks.Replace(
            articleText,
            "==External links==\r\n*");

        // Remove unnecessary blank lines within bulleted lists,
        // but preserve separators between two established list groups.
        // WP:LISTGAP
        while (NewlinesWithinLists.IsMatch(articleText))
        {
            string updated = NewlinesWithinLists.Replace(
                articleText,
                match =>
                {
                    // The existing regex includes the first list item
                    // and the marker of the second list item.
                    string before = articleText[..match.Index];

                    string after =
                        articleText[(match.Index + match.Length)..];

                    // Determine whether another list item immediately
                    // precedes the first matched item.
                    bool hasPreviousListItem =
                        Regex.IsMatch(
                            before,
                            @"(?:^|\r\n)\*[^\r\n]*$");

                    // Determine whether the second matched item is
                    // immediately followed by another list item.
                    bool hasFollowingListItem =
                        Regex.IsMatch(
                            after,
                            @"^[^\r\n]*\r\n\*[^\r\n]*");

                    // A blank line between two established list groups
                    // may separate independent lists. Preserve it.
                    if (hasPreviousListItem && hasFollowingListItem)
                    {
                        return match.Value;
                    }

                    // Otherwise, remove the unnecessary blank line.
                    return match.Groups[1].Value + "\r\n*";
                });

            // Stop when no additional changes are possible.
            if (updated == articleText)
            {
                break;
            }

            articleText = updated;
        }

        // Restore the original horizontal-rule cleanup.
        articleText = HorizontalRule.Replace(
            articleText.Trim(),
            "");

        // Restore the original final whitespace normalization.
        return articleText
            .Replace("\r\n|\r\n\r\n", "\r\n|\r\n")
            .Trim();
    }

    /// <summary>
    /// Collapses excessive consecutive newlines when doing so will not disturb
    /// protected poem content or merge formatting that requires additional spacing.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>
    /// The article text after applicable excessive-newline normalization.
    /// </returns>
    private static string NormalizeExcessiveNewlines(string articleText)
    {
        if (!articleText.Contains("\r\n\r\n\r\n"))
        {
            return articleText;
        }

        bool OK = true;
        int p =
            articleText.IndexOf(
                "poem",
                StringComparison.OrdinalIgnoreCase);

        if (p > -1)
        {
            foreach (Match m in
                     WikiRegexes.Poem.Matches(
                         articleText.Substring(Math.Max(p - 50, 0))))
            {
                if (m.Value.Contains("\r\n\r\n"))
                {
                    OK = false;
                    break;
                }
            }
        }

        if (!OK)
        {
            return articleText;
        }

        if (WikiRegexes.Stub.IsMatch(articleText) ||
            TwoLists.IsMatch(articleText))
        {
            return FourOrMoreNewlines.Replace(
                articleText,
                "\r\n\r\n");
        }

        return WikiRegexes.ThreeOrMoreNewlines.Replace(
            articleText,
            "\r\n\r\n");
    }

    // covered by RemoveAllWhiteSpaceTests
    /// <summary>
    /// Removes all excess whitespace from the article
    /// Not called by general fixes
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public static string RemoveAllWhiteSpace(string articleText)
    {
        articleText = articleText.Replace("\t", " ");
        articleText = RemoveWhiteSpace(articleText);

        articleText = articleText.Replace("\r\n\r\n*", "\r\n*");

        articleText = MultipleTabs.Replace(articleText, " ");

        articleText = articleText.Replace("==\r\n\r\n", "==\r\n");
        articleText = NewlinesBelowExternalLinks.Replace(articleText, "==External links==\r\n*");

        // fix bullet points – one space after them not multiple
        // https://en.wikipedia.org/wiki/Wikipedia_talk:AutoWikiBrowser/Feature_requests#Remove_arbitrary_spaces_after_bullet
        articleText = WikiListWithMultipleSpaces.Replace(articleText, "$1 ");

        //fix dash spacing
        articleText = SpacedDashes.Replace(articleText, "$1");

        return articleText.Trim();
    }

    /// <summary>
    /// Template parameter names that are expected to contain date values.
    /// </summary>
    /// <remarks>
    /// These parameter names are used by parser routines that identify or process
    /// date-related template arguments.
    /// </remarks>
    private static readonly List<string> DateFields =
    [
        "date",
    "accessdate",
    "access-date",
    "archivedate",
    "airdate"
    ];

    /// <summary>
    /// Updates dates in citation templates to use the strict predominant date format in the article (en wiki only)
    /// </summary>
    /// <param name="articleText">The article text</param>
    /// <returns>The updated article text</returns>
    public static string PredominantDates(string articleText)
    {
        if (!Variables.LangCode.Equals("en"))
            return articleText;

        DateLocale predominantLocale = DeterminePredominantDateLocale(articleText, true, true);

        if (predominantLocale.Equals(DateLocale.Undetermined))
            return articleText;

        foreach (Match m in WikiRegexes.CiteTemplate.Matches(articleText))
        {
            string newValue = m.Value;

            foreach (string field in DateFields)
            {
                string fvalue = Tools.GetTemplateParameterValue(newValue, field);

                if (WikiRegexes.ISODates.IsMatch(fvalue) || WikiRegexes.AmericanDates.IsMatch(fvalue) || WikiRegexes.InternationalDates.IsMatch(fvalue))
                    newValue = Tools.UpdateTemplateParameterValue(newValue, field, Tools.ConvertDate(fvalue, predominantLocale));
            }

            // merge changes to article text
            if (!m.Value.Equals(newValue))
                articleText = articleText.Replace(m.Value, newValue);
        }

        return articleText;
    }

    /// <summary>
    /// The in-use date formats on the English Wikipedia
    /// </summary>
    public enum DateLocale { International, American, ISO, Undetermined };

    /// <summary>
    /// Determines the predominant date format in the article text (American/International), if available
    /// </summary>
    /// <param name="articleText">the article text</param>
    /// <returns>The date locale determined</returns>
    public static DateLocale DeterminePredominantDateLocale(string articleText)
    {
        return DeterminePredominantDateLocale(articleText, false, false);
    }

    /// <summary>
    /// Determines the predominant date format in the article text (American/International/ISO), if available
    /// </summary>
    /// <param name="articleText">the article text</param>
    /// <param name="considerISO">whether to consider ISO as a possible predominant date format</param>
    /// <returns>The date locale determined</returns>
    public static DateLocale DeterminePredominantDateLocale(string articleText, bool considerISO)
    {
        return DeterminePredominantDateLocale(articleText, considerISO, false);
    }

    /// <summary>
    /// Determines the predominant date format used in article text.
    /// </summary>
    /// <remarks>
    /// Explicit date-format templates are checked first. When explicit-only
    /// detection is not requested, the method then compares American,
    /// international, and optionally ISO date occurrences before checking
    /// birth and death templates for explicit date-format parameters.
    /// </remarks>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="considerISO">
    /// Whether ISO-formatted dates should be considered when determining the
    /// predominant format.
    /// </param>
    /// <param name="explicitonly">
    /// Whether detection should be limited to an explicit date-format template.
    /// </param>
    /// <returns>
    /// The detected <see cref="DateLocale"/>, or
    /// <see cref="DateLocale.Undetermined"/> when no predominant format can be
    /// established.
    /// </returns>
    public static DateLocale DeterminePredominantDateLocale(
        string articleText,
        bool considerISO,
        bool explicitonly)
    {
        // Check first for an explicit date-format template.
        string DatesT =
            WikiRegexes.UseDatesTemplate
                .Match(articleText)
                .Groups[2]
                .Value
                .ToLowerInvariant();

        DatesT = DatesT.Replace("iso", "ymd");
        DatesT = Regex.Match(DatesT, @"(ymd|dmy|mdy)").Value;

        if (Variables.LangCode.Equals("en") && DatesT.Length > 0)
        {
            switch (DatesT)
            {
                case "dmy":
                    return DateLocale.International;

                case "mdy":
                    return DateLocale.American;

                case "ymd":
                    return DateLocale.ISO;
            }
        }

        if (explicitonly)
        {
            return DateLocale.Undetermined;
        }

        // Count American and international date occurrences.
        int Americans =
            WikiRegexes.MonthDay.Matches(articleText).Count;

        int Internationals =
            WikiRegexes.DayMonth.Matches(articleText).Count;

        if (considerISO)
        {
            int ISOs =
                WikiRegexes.ISODates.Matches(articleText).Count;

            if (ISOs > Americans && ISOs > Internationals)
            {
                return DateLocale.ISO;
            }
        }

        if (Americans != Internationals)
        {
            if ((Americans == 0 && Internationals > 0) ||
                (Internationals / Americans >= 2 && Internationals > 4))
            {
                return DateLocale.International;
            }

            if ((Internationals == 0 && Americans > 0) ||
                (Americans / Internationals >= 2 && Americans > 4))
            {
                return DateLocale.American;
            }
        }

        return DetermineBirthDeathTemplateDateLocale(articleText);
    }

    /// <summary>
    /// Determines whether birth or death templates explicitly request a date
    /// format through their <c>df</c> or <c>mf</c> parameters.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>
    /// The explicitly requested date locale, or
    /// <see cref="DateLocale.Undetermined"/> when none is specified.
    /// </returns>
    private static DateLocale DetermineBirthDeathTemplateDateLocale(
        string articleText)
    {
        if (Tools
                .GetTemplateParameterValue(
                    BirthDate.Match(articleText).Value,
                    "df")
                .StartsWith("y") ||
            Tools
                .GetTemplateParameterValue(
                    DeathDate.Match(articleText).Value,
                    "df")
                .StartsWith("y"))
        {
            return DateLocale.International;
        }

        if (Tools
                .GetTemplateParameterValue(
                    BirthDate.Match(articleText).Value,
                    "mf")
                .StartsWith("y") ||
            Tools
                .GetTemplateParameterValue(
                    DeathDate.Match(articleText).Value,
                    "mf")
                .StartsWith("y"))
        {
            return DateLocale.American;
        }

        return DateLocale.Undetermined;
    }

    /// <summary>
    /// Returns a URL-decoded, normalized link target while
    /// preserving titles when underscore metadata is unavailable.
    /// </summary>
    public static string CanonicalizeTitle(string title)
    {
        // Visible parts of links may contain text we should
        // not modify, such as refs and external links.
        if (!Tools.IsValidTitle(title) || title.Contains(":/"))
        {
            return title;
        }

        string normalizedTitle = CanonicalizeTitleRaw(title);

        if (!Variables.TryGetUnderscoredTitle(
                Tools.TurnFirstToUpper(normalizedTitle),
                out bool containsUnderscores))
        {
            return title;
        }

        if (containsUnderscores)
        {
            return WebUtility
                .UrlDecode(title.Replace("+", "%2B"))
                .Trim(new[] { '_' });
        }

        return normalizedTitle;
    }

    /// <summary>
    /// Turns a title into its canonical form, could be slow
    /// </summary>
    public static string CanonicalizeTitleAggressively(string title)
    {
        title = Tools.RemoveHashFromPageTitle(title);
        title = Tools.WikiDecode(title).Trim();
        title = Tools.TurnFirstToUpper(title);

        if (title.StartsWith(":"))
            title = title.Remove(0, 1).Trim();

        var pos = title.IndexOf(':');
        if (pos <= 0)
            return title;

        string titlePart = title.Substring(0, pos + 1);
        foreach (var regex in WikiRegexes.NamespacesCaseInsensitive)
        {
            var m = regex.Value.Match(titlePart);
            if (!m.Success || m.Index != 0)
                continue;

            title = Variables.Namespaces[regex.Key] + Tools.TurnFirstToUpper(title.Substring(pos + 1).Trim());
            break;
        }
        return title;
    }

    // covered by CanonicalizeTitleRawTests
    /// <summary>
    /// Performs URL-decoding of a page title, trimming all whitespace
    /// </summary>
    public static string CanonicalizeTitleRaw(string title)
    {
        return CanonicalizeTitleRaw(title, true);
    }

    // covered by CanonicalizeTitleRawTests
    /// <summary>
    /// performs URL-decoding of a page title
    /// </summary>
    /// <param name="title">title to normalize</param>
    /// <param name="trim">whether whitespace should be trimmed</param>
    public static string CanonicalizeTitleRaw(string title, bool trim)
    {
        title = WebUtility.UrlDecode(title.Replace("+", "%2B").Replace('_', ' '));
        return trim ? title.Trim() : title;
    }

    private static readonly Regex RegexMainArticle = new Regex(@"^:?'{0,5}Main article:\s?'{0,5}\[\[([^\|\[\]]*?)(\|([^\[\]]*?))?\]\]\.?'{0,5}\.?\s*?(?=($|[\r\n]))", RegexOptions.IgnoreCase | RegexOptions.Multiline);
    private static readonly Regex SeeAlsoLink = new Regex(@"^:?'{0,5}See also:\s?'{0,5}\[\[([^\|\[\]]*?)(\|([^\[\]]*?))?\]\]\.?'{0,5}\.?\s*?(?=($|[\r\n]))", RegexOptions.IgnoreCase | RegexOptions.Multiline);
    private static readonly Regex SeeAlsoMainArticleQuick = new Regex(@"\s*[:']*(See also|Main article):", RegexOptions.IgnoreCase);

    // Covered by: FixMainArticleTests
    /// <summary>
    /// Fixes instances of ''Main Article: xxx'' to use {{main|xxx}}, ''see also:'' to use {{see also|xxx}}
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns></returns>
    public static string FixMainArticle(string articleText)
    {
        // Performance: split article to check each line in text, filter to lines containing colon then check first 20 characters of line against regex
        List<string> articleTextLines = articleText.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
        articleTextLines = articleTextLines.FindAll(s => s.Contains(":"));
        articleTextLines = articleTextLines.Select(s => s.Substring(0, Math.Min(s.Length, 20))).ToList();
        articleTextLines = Tools.DeduplicateList(articleTextLines);

        if (articleTextLines.Any(s => SeeAlsoMainArticleQuick.IsMatch(s)))
        {
            articleText = SeeAlsoLink.Replace(articleText,
                m => m.Groups[2].Value.Length == 0
                    ? "{{See also|" + m.Groups[1].Value + "}}"
                    : "{{See also|" + m.Groups[1].Value + "|l1=" + m.Groups[3].Value + "}}");

            articleText = RegexMainArticle.Replace(articleText,
                m => m.Groups[2].Value.Length == 0
                    ? "{{Main|" + m.Groups[1].Value + "}}"
                    : "{{Main|" + m.Groups[1].Value + "|l1=" + m.Groups[3].Value + "}}");
        }

        return articleText;
    }

    // Covered by LinkTests.TestFixEmptyLinksAndTemplates()
    /// <summary>
    /// Removes Empty Links and Template Links
    /// Will Cater for [[]], [[Image:]], [[:Category:]], [[Category:]] and {{}}
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns></returns>
    public static string FixEmptyLinksAndTemplates(string articleText)
    {
        if (Tools.DeduplicateList(GetAllWikiLinks(articleText)).Any(link => WikiRegexes.EmptyLink.IsMatch(link)))
        {
            while (WikiRegexes.EmptyLink.IsMatch(articleText))
                articleText = WikiRegexes.EmptyLink.Replace(articleText, string.Empty);
        }

        articleText = WikiRegexes.EmptyTemplate.Replace(articleText, string.Empty);

        return articleText;
    }

    /// <summary>
    /// Matches positional template arguments within a wiki template.
    /// </summary>
    /// <remarks>
    /// Captures the argument value that follows a pipe (<c>|</c>) and precedes
    /// either the next pipe or the closing template braces. Named parameters
    /// containing an equals sign are intentionally excluded.
    /// </remarks>
    private static readonly Regex TemplateArg =
        new(@"\|([^=\|}}]+)(?:\||}})");

    /// <summary>
    /// Deduplicates maintenance templates that refer to the same template while
    /// preserving compatible parameters.
    /// </summary>
    /// <remarks>
    /// Duplicate templates are merged when their parameters can be reconciled.
    /// When duplicate date parameters differ, the earlier date is retained.
    /// If conflicting non-date parameters or incompatible positional arguments
    /// are encountered, the original collection is returned unchanged.
    /// </remarks>
    /// <param name="tags">The maintenance template strings to deduplicate.</param>
    /// <returns>
    /// A deduplicated list of maintenance templates, or the original list when
    /// conflicting parameters prevent a safe merge.
    /// </returns>
    public static List<string> DeduplicateMaintenanceTags(List<string> tags)
    {
        // Performance: no further processing is required when every template name
        // is already unique.
        List<string> templateNames =
            tags
                .Select(t => Tools.TurnFirstToLower(Tools.GetTemplateName(t)))
                .ToList();

        if (Tools.DeduplicateList(templateNames).Count == tags.Count)
        {
            return tags;
        }

        List<string> newtags = new();
        List<string> originalTags = tags;

        // If any template has an unnamed first argument, process templates with the
        // longest content before the first '=' first so that argument is retained.
        if (tags.Any(t => TemplateArg.IsMatch(t)))
        {
            tags =
                tags
                    .OrderByDescending(
                        s => s.Contains("=")
                            ? s.Substring(
                                0,
                                s.IndexOf("=", StringComparison.Ordinal)).Length
                            : s.Length)
                    .ToList();
        }

        foreach (string t in tags)
        {
            string templateName =
                Tools.TurnFirstToLower(
                    Tools.GetTemplateName(t));

            string existingTag =
                newtags.FirstOrDefault(
                    nt =>
                        Tools.TurnFirstToLower(
                            Tools.GetTemplateName(nt)) == templateName);

            if (existingTag != null)
            {
                // Check for conflicting first positional arguments.
                string eParam =
                    TemplateArg
                        .Match(existingTag)
                        .Groups[1]
                        .Value
                        .Trim();

                string tParam =
                    TemplateArg
                        .Match(t)
                        .Groups[1]
                        .Value
                        .Trim();

                if (tParam.Length > 0 &&
                    eParam.Length > 0 &&
                    eParam != tParam)
                {
                    return originalTags;
                }

                string existingTagOriginal = existingTag;

                Dictionary<string, string> tparams =
                    Tools.GetTemplateParameterValues(t);

                foreach (KeyValuePair<string, string> kvp in tparams)
                {
                    if (kvp.Value.Length == 0)
                    {
                        continue;
                    }

                    string existingParamValue =
                        Tools.GetTemplateParameterValue(
                            existingTag,
                            kvp.Key);

                    // Positional arguments and conflicting non-date named
                    // parameters cannot be safely merged.
                    if (eParam.Length > 0 && kvp.Key != "date")
                    {
                        return originalTags;
                    }

                    if (existingParamValue.Length == 0)
                    {
                        existingTag =
                            Tools.SetTemplateParameterValue(
                                existingTag,
                                kvp.Key,
                                kvp.Value);
                    }
                    else if (!existingParamValue.Equals(kvp.Value))
                    {
                        // Conflicting non-date parameter values cannot be safely
                        // reconciled.
                        if (kvp.Key != "date")
                        {
                            return originalTags;
                        }

                        // For conflicting date values, retain the earlier date.
                        if (!TryCompareMaintenanceTagDates(
                                existingParamValue,
                                kvp.Value,
                                out bool candidateIsEarlier))
                        {
                            return originalTags;
                        }

                        if (candidateIsEarlier)
                        {
                            existingTag =
                                Tools.SetTemplateParameterValue(
                                    existingTag,
                                    kvp.Key,
                                    kvp.Value);
                        }
                    }
                }

                newtags.Remove(existingTagOriginal);
                newtags.Add(existingTag);
            }
            else
            {
                newtags.Add(t);
            }
        }

        return newtags;
    }

    /// <summary>
    /// Determines whether a candidate maintenance-template date occurs before an
    /// existing date.
    /// </summary>
    /// <remarks>
    /// The legacy date parsing behavior is preserved by using
    /// <see cref="Convert.ToDateTime(string)"/>. If either value cannot be parsed,
    /// the comparison fails so the caller can preserve the original tags.
    /// </remarks>
    /// <param name="existingDateValue">The existing template date value.</param>
    /// <param name="candidateDateValue">The candidate template date value.</param>
    /// <param name="candidateIsEarlier">
    /// Receives whether the candidate date occurs before the existing date.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when both date values can be parsed; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    private static bool TryCompareMaintenanceTagDates(
        string existingDateValue,
        string candidateDateValue,
        out bool candidateIsEarlier)
    {
        try
        {
            DateTime existingDate =
                Convert.ToDateTime("1 " + existingDateValue);

            DateTime candidateDate =
                Convert.ToDateTime("1 " + candidateDateValue);

            candidateIsEarlier = candidateDate < existingDate;
            return true;
        }
        catch
        {
            candidateIsEarlier = false;
            return false;
        }
    }

    /// <summary>
    /// Adds bullet points to external links after "external links" header
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="noChange">Value that indicated whether no change was made.</param>
    /// <returns>The modified article text.</returns>
    public static string BulletExternalLinks(string articleText, out bool noChange)
    {
        string newText = BulletExternalLinks(articleText);

        noChange = newText.Equals(articleText);

        return newText;
    }

    /// <summary>
    /// Helper used to temporarily hide external links while leaving other wiki
    /// markup visible during parsing operations.
    /// </summary>
    /// <remarks>
    /// This instance is configured specifically for parsing scenarios that need
    /// to process bullet lists without modifying external link syntax.
    /// </remarks>
    private static readonly HideText BulletExternalHider =
        new(false, true, false);

    /// <summary>
    /// Matches an "External links" section heading.
    /// </summary>
    /// <remarks>
    /// Supports headings with or without the word "External" and performs a
    /// case-insensitive search from the end of the article for improved
    /// performance.
    /// </remarks>
    private static readonly Regex ExternalLinksSection =
        new(
            @"=\s*(?:external)?\s*links\s*=",
            RegexOptions.Compiled |
            RegexOptions.IgnoreCase |
            RegexOptions.RightToLeft);

    /// <summary>
    /// Matches blank lines immediately preceding HTTP or HTTPS external links.
    /// </summary>
    /// <remarks>
    /// Used when normalizing whitespace before external link entries.
    /// </remarks>
    private static readonly Regex NewlinesBeforeHTTP =
        new(
            "(\r\n|\n)?(\r\n|\n)(\\[?http)",
            RegexOptions.Compiled);

    /// <summary>
    /// Quickly identifies wiki section headings without performing full heading
    /// parsing.
    /// </summary>
    /// <remarks>
    /// Intended as a lightweight pre-check before more expensive heading
    /// processing.
    /// </remarks>
    private static readonly Regex HeadingQuick =
        new(
            @"^=+[^=\r\n]+=",
            RegexOptions.Multiline);

    // Covered by: LinkTests.TestBulletExternalLinks()
    /// <summary>
    /// Adds bullet points to external links after "external links" header
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public static string BulletExternalLinks(string articleText)
    {
        // Performance: get all headings, filter to any external link ones
        List<Match> h = (from Match m in HeadingQuick.Matches(articleText)
                         where m.Value.ToLower().Contains("external") && ExternalLinksSection.IsMatch(m.Value)
                         select m).ToList();

        if (h.Any())
        {
            int intStart = h.FirstOrDefault().Index;

            string articleTextSubstring = articleText.Substring(intStart);

            if (NewlinesBeforeHTTP.IsMatch(articleTextSubstring))
            {
                articleText = articleText.Substring(0, intStart);
                articleTextSubstring = BulletExternalHider.HideMore(articleTextSubstring);
                articleTextSubstring = NewlinesBeforeHTTP.Replace(articleTextSubstring, "$2* $3");

                return articleText + BulletExternalHider.AddBackMore(articleTextSubstring);
            }
        }

        return articleText;
    }

    /// <summary>
    /// Matches a word followed by trailing whitespace at the end of a line.
    /// </summary>
    /// <remarks>
    /// Used by whitespace normalization routines to identify removable trailing
    /// spaces while preserving the preceding word.
    /// </remarks>
    private static readonly Regex WordWhitespaceEndofline =
        new(@"(\w+)\s+$", RegexOptions.Compiled);

    /// <summary>
    /// Cached wiki-specific category namespace prefix.
    /// </summary>
    /// <remarks>
    /// Initialized from the current wiki configuration and used when constructing
    /// or matching category links.
    /// </remarks>
    private static string CategoryStart;

    /// <summary>
    /// Matches triple-brace numbered template parameters and the
    /// <c>{{#ifexist:}}</c> parser function.
    /// </summary>
    /// <remarks>
    /// Used to identify constructs that require special handling because they
    /// should not be processed by routines that assume ordinary template syntax.
    /// </remarks>
    private static readonly Regex TripleBraceNumIfExist =
        new(@"({{{\d}}}|{{#ifexist)", RegexOptions.Compiled);

    /// <summary>
    /// Returns whether the article text has a &lt;noinclude&gt; or &lt;includeonly&gt; or '{{{1}}}' etc. which should not appear on the mainspace
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns></returns>
    public static bool NoIncludeIncludeOnlyProgrammingElement(string articleText)
    {
        return WikiRegexes.IncludeonlyNoinclude.IsMatch(articleText) || TripleBraceNumIfExist.IsMatch(articleText);
    }

    // Covered by: ImageTests.BasicImprovements(), incomplete
    /// <summary>
    /// Fix common spacing/capitalization errors in images
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public static string FixImages(string articleText)
    {
        return WikiRegexes.LooseImage.Replace(articleText, FixImagesME);
    }

    /// <summary>
    /// Matches temperature-unit markers using degree or ordinal symbols followed
    /// by Celsius or Fahrenheit designators.
    /// </summary>
    /// <remarks>
    /// Supports common HTML entities and Unicode degree symbols, optional
    /// non-breaking spaces, and either upper- or lowercase <c>C</c> or <c>F</c>.
    /// The unit letter is captured in group 1.
    /// </remarks>
    private static readonly Regex Temperature =
        new(
            @"(?:&deg;|&ordm;|º|°)(?:&nbsp;)?\s*([CcFf])(?![A-Za-z])",
            RegexOptions.Compiled);

    /// <summary>
    /// Normalizes image links while preserving image names that contain encoded
    /// apostrophe pairs.
    /// </summary>
    /// <remarks>
    /// The image namespace and image title are normalized independently. URL or
    /// underscore normalization is applied only to the image name captured in
    /// group 2. Image names containing <c>%27%27</c> are preserved to avoid
    /// changing encoded apostrophe pairs.
    /// </remarks>
    /// <param name="m">
    /// The regular-expression match containing the image namespace in group 1,
    /// the image name in group 2, and the remaining image-link content in group 3.
    /// </param>
    /// <returns>The normalized image link.</returns>
    private static string FixImagesME(Match m)
    {
        string imageName = m.Groups[2].Value;

        // Only apply underscore/URL encoding fixes to the image name (group 2).
        // Do not convert %27%27; see Wikimedia Phabricator T10932.
        return "[[" +
               Namespace.Normalize(m.Groups[1].Value, 6) +
               (imageName.Contains("%27%27")
                   ? imageName
                   : CanonicalizeTitle(imageName).Trim()) +
               m.Groups[3].Value.Trim() +
               "]]";
    }

    /// <summary>
    /// Fix bad Temperatures
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public static string FixTemperatures(string articleText)
    {
        return Temperature.Replace(articleText, m => "°" + m.Groups[1].Value.ToUpper());
    }

    /// <summary>
    /// Apply non-breaking spaces for abbreviated SI units, imperial units, pp for pages. Remove incorrect space before % symbol
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public string FixNonBreakingSpaces(string articleText)
    {
        // Chinese do not use spaces to separate sentences/words
        if (!Variables.LangCode.Equals("zh"))
        {
            // only apply um (micrometre) fix on English wiki to avoid German word "um"
            // Check on number plus word for performance
            List<string> NumText = Tools.DeduplicateList((from Match m in Regex.Matches(articleText, @"\b[0-9]+[ \u00a0]*[B-Wc-zµ/°]{1,4}\b") select m.Value).ToList());

            if (NumText.Any(s => WikiRegexes.UnitsWithoutNonBreakingSpaces.IsMatch(s)))
                articleText = WikiRegexes.UnitsWithoutNonBreakingSpaces.Replace(articleText, m => (m.Groups[2].Value.StartsWith("um") && !Variables.LangCode.Equals("en")) ? m.Value : m.Groups[1].Value + "&nbsp;" + m.Groups[2].Value);

            if (NumText.Any(s => (s.EndsWith("in") || s.EndsWith("ft") || s.EndsWith("oz"))))
                articleText = WikiRegexes.ImperialUnitsInBracketsWithoutNonBreakingSpaces.Replace(articleText, "$1&nbsp;$2");

            if (articleText.Contains(@"&nbsp;ft")) // check for performance
                articleText = WikiRegexes.MetresFeetConversionNonBreakingSpaces.Replace(articleText, @"$1&nbsp;m");

            // https://en.wikipedia.org/wiki/Wikipedia_talk:AutoWikiBrowser/Feature_requests/Archive_5#Pagination
            // add non-breaking space after pp. abbreviation for pages.
            if (Regex.IsMatch(articleText, @"(p\.) *[0-9IVXCL][^S]")) // check for performance
                articleText = Regex.Replace(articleText, @"(\b[Pp]?p\.) *(?=[\dIVXCL][^S])", @"$1&nbsp;");
        }

        // Add non-breaking space to 12-hour clock times [[MOS:TIME]].
        // It works only for dotted lower-case a.m. or p.m.
        if (Variables.LangCode.Equals("en") || Variables.LangCode.Equals("simple"))
        {
            if (articleText.Contains(".m.")) // check for performance. Set &nbsp; and trim excess leading zero
                articleText = WikiRegexes.ClockTime.Replace(articleText, m => Regex.Replace(m.Groups[1].Value, @"^0(\d:)", "$1") + "&nbsp;" + m.Groups[2].Value);

            // Removes space or non-breaking space from percent per [[WP:PERCENT]].
            // Avoid doing this for more spaces to prevent false positives.
            // Don't fix space in all wikis. For instance sv:Procent requires a space in between
            if (Regex.IsMatch(articleText, @"%(\p{P}|\)?\s)")) // check for performance
                articleText = WikiRegexes.Percent.Replace(articleText, " $1%$3");

            // Removes space or non-breaking space from percent per [[WP:CURRENCY]]  if they consist of a non-alphabetic symbol only.
            // Avoid doing this for more spaces to prevent false positives.
            // Don't fix space in all wikis.
            articleText = WikiRegexes.Currency.Replace(articleText, "$1$3");
        }

        return articleText;
    }

    // Covered by: UtilityFunctionTests.RemoveEmptyComments()
    /// <summary>
    /// Removes HTML comments with nothing/only whitespace between tags
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text (removed empty comments).</returns>
    public static string RemoveEmptyComments(string articleText)
    {
        return WikiRegexes.EmptyComments.Replace(articleText, string.Empty);
    }
    #endregion

    #region other functions
    private static readonly Regex LineSeparatorZeroWidthSpaceStartOfLine = new Regex(@"^(\u2028|\u200B)+", RegexOptions.Multiline);
    //   private static readonly Regex ZeroWidthSpace = new Regex(@"^(\u200B)+", RegexOptions.Multiline);

    /// <summary>
    /// Performs transformations related to Unicode characters that may cause problems for different clients
    /// Removes line separator Unicode characters at start of paragraph, otherwise converts line separator, paragraph separator Unicode characters to spaces.
    /// </summary>
    public string FixUnicode(string articleText)
    {
        // https://en.wikipedia.org/wiki/Wikipedia_talk:AutoWikiBrowser/Bugs/Archive_15#Probably_odd_characters_being_treated_even_more_oddly
        articleText = articleText.Replace('\x2029', ' ');

        // https://en.wikipedia.org/wiki/Wikipedia:AWB/B#Line_break_insertion
        // most browsers handle Unicode line separators as whitespace, so should we
        // check if paragraph separators are properly converted by RichEdit itself
        // if line separator is at start of line, remove it, otherwise (within paragraph), convert it to space
        // remove zero width space - CHECKWIKI error 16
        // this character should not be used in domain names.
        // Browsers are blacklisting it because of the potential for phishing.
        articleText = LineSeparatorZeroWidthSpaceStartOfLine.Replace(articleText, string.Empty);
        return articleText.Replace('\x2028', ' ');

        //MOS:NBSP states that "A literal hard space, such as one of the Unicode non-breaking space characters, should not be used"
        //In an ideal situation we should remove unicode nbsp with space and then re-add html nbsp using FixSyntax where really needed
        //return articleText.Replace('\x00a0', ' ');
    }

    /// <summary>
    /// Converts HTML entities to unicode, with some deliberate exceptions
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="noChange">Value that indicated whether no change was made.</param>
    /// <returns>The modified article text.</returns>
    public string Unicodify(string articleText, out bool noChange)
    {
        string newText = Unicodify(articleText);

        noChange = newText.Equals(articleText);

        return newText;
    }

    /// <summary>
    /// Matches HTML entity representations of an en dash.
    /// </summary>
    /// <remarks>
    /// Supports decimal and hexadecimal numeric character references commonly
    /// encountered in wiki text.
    /// </remarks>
    private static readonly Regex NDash =
        new("&#150;|&#8211;|&#x2013;", RegexOptions.Compiled);

    /// <summary>
    /// Matches HTML entity representations of an em dash.
    /// </summary>
    /// <remarks>
    /// Supports decimal and hexadecimal numeric character references commonly
    /// encountered in wiki text.
    /// </remarks>
    private static readonly Regex MDash =
        new("&#151;|&#8212;|&#x2014;", RegexOptions.Compiled);

    /// <summary>
    /// Matches the beginning of <c>&lt;math&gt;</c> or <c>&lt;chem&gt;</c> tags.
    /// </summary>
    /// <remarks>
    /// Used to identify mathematical or chemical markup that requires special
    /// handling during parser operations.
    /// </remarks>
    private static readonly Regex MathTagStart =
        new("<[Mm]ath|[Cc]hem>", RegexOptions.Compiled);

    // Covered by: UnicodifyTests
    /// <summary>
    /// Converts HTML entities to unicode, with some deliberate exceptions
    /// Does not change 5-character HTML hex entities
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public string Unicodify(string articleText)
    {
        if (MathTagStart.IsMatch(articleText))
            return articleText;

        articleText = NDash.Replace(articleText, "&ndash;");
        articleText = MDash.Replace(articleText, "&mdash;");
        articleText = articleText.Replace(" &amp; ", " & ");
        articleText = articleText.Replace("&amp;", "&amp;amp;");
        articleText = articleText.Replace("&#153;", "™");
        articleText = articleText.Replace("&#149;", "•");
        // line starting ; ending : uses : as indent, so &#58; at end of line can't safely be converted
        articleText = articleText.Replace(@"&#58;
", @"&amp;#58;
");

        articleText = RegexUnicode.Aggregate(articleText, (current, k) => k.Key.Replace(current, k.Value));

        // This supports some 5-character HTML hex entities, such as
        // U+FB17 ARMENIAN SMALL LIGATURE MEN XEH (&#xFB17;).
        // Longer values such as &#x10A80; are not handled correctly by this path.
        articleText = WebUtility.HtmlDecode(articleText);

        return articleText;
    }

    /// <summary>
    /// Replaces an image in the article.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="oldImage">The old image to replace.</param>
    /// <param name="newImage">The new image.</param>
    /// <param name="noChange">Value that indicated whether no change was made.</param>
    /// <returns>The new article text.</returns>
    public static string ReplaceImage(string oldImage, string newImage, string articleText, out bool noChange)
    {
        string newText = ReplaceImage(oldImage, newImage, articleText);

        noChange = newText.Equals(articleText);

        return newText;
    }

    /// <summary>
    /// Replaces an image in the article.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="oldImage">The old image to replace.</param>
    /// <param name="newImage">The new image.</param>
    /// <returns>The new article text.</returns>
    public static string ReplaceImage(string oldImage, string newImage, string articleText)
    {
        articleText = FixImages(articleText);

        //remove image prefix
        oldImage = Tools.WikiDecode(Regex.Replace(oldImage, "^" + Variables.Namespaces[Namespace.File], "", RegexOptions.IgnoreCase));
        newImage = Tools.WikiDecode(Regex.Replace(newImage, "^" + Variables.Namespaces[Namespace.File], "", RegexOptions.IgnoreCase));

        oldImage = Regex.Escape(oldImage).Replace("\\ ", "[ _]");

        oldImage = "((?i:" + WikiRegexes.GenerateNamespaceRegex(Namespace.File, Namespace.Media)
            + @"))\s*:\s*" + Tools.FirstLetterCaseInsensitive(oldImage);
        newImage = "$1:" + newImage;

        return Regex.Replace(articleText, oldImage, newImage);
    }

    /// <summary>
    /// Removes an image from the article.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="image">The image to remove.</param>
    /// <param name="commentOut"></param>
    /// <param name="comment"></param>
    /// <returns>The new article text.</returns>
    public static string RemoveImage(string image, string articleText, bool commentOut, string comment)
    {
        if (image.Length == 0)
            return articleText;

        //remove image prefix
        image = Tools.WikiDecode(Regex.Replace(image, "^"
                    + Variables.NamespacesCaseInsensitive[Namespace.File], "", RegexOptions.IgnoreCase));

        // make image name first-letter case insensitive
        image = Tools.FirstLetterCaseInsensitive(
            WebUtility.UrlDecode(
                Regex.Escape(image).Replace("\\ ", "[ _]")));

        articleText = FixImages(articleText);

        // look for standard [[Image:blah...]] links
        Regex r = new Regex(@"\[\[\s*:?\s*(?i:"
                            + WikiRegexes.GenerateNamespaceRegex(Namespace.File, Namespace.Media)
                            + @")\s*:\s*" + image + @"((?>[^\[\]]+|\[\[(?<DEPTH>)|\]\](?<-DEPTH>))*(?(DEPTH)(?!)))\]\]", RegexOptions.Singleline);

        // fall back to Image:blah... syntax used in galleries etc., or just image name (infoboxes etc.)
        if (r.Matches(articleText).Count == 0)
            r = new Regex("(" + Variables.NamespacesCaseInsensitive[Namespace.File] + ")?" + image + @"(?: *\|[^\r\n=]+(?=\s*$))?", RegexOptions.Multiline);

        return r.Replace(articleText, m => (commentOut ? "<!-- " + comment + " " + m.Value + " -->" : ""));
    }

    /// <summary>
    /// Removes an image in the article.
    /// </summary>
    /// <param name="image">The image to remove.</param>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="comment"></param>
    /// <param name="noChange">Value that indicated whether no change was made.</param>
    /// <param name="commentOut"></param>
    /// <returns>The new article text.</returns>
    public static string RemoveImage(string image, string articleText, bool commentOut, string comment, out bool noChange)
    {
        string newText = RemoveImage(image, articleText, commentOut, comment);

        noChange = newText.Equals(articleText);

        return newText;
    }

    /// <summary>
    /// Matches nested <c>{{In-universe}}</c> templates.
    /// </summary>
    /// <remarks>
    /// Used to identify articles or sections that are explicitly written from an
    /// in-universe perspective.
    /// </remarks>
    private static readonly Regex InUniverse =
        Tools.NestedTemplateRegex(
            @"In-universe");

    /// <summary>
    /// Matches category links for fictional characters.
    /// </summary>
    /// <remarks>
    /// Used to identify pages categorized as characters, regardless of the
    /// specific franchise or work.
    /// </remarks>
    private static readonly Regex CategoryCharacters =
        new Regex(
            @"\[\[Category:[^\[\]]*?[Cc]haracters",
            RegexOptions.Compiled);

    /// <summary>
    /// Matches common navigation templates that introduce related-topic or main
    /// article links.
    /// </summary>
    /// <remarks>
    /// Recognized templates include <c>{{See also}}</c>,
    /// <c>{{Seealso}}</c>, and <c>{{Main}}</c>.
    /// </remarks>
    private static readonly Regex SeeAlsoOrMain =
        Tools.NestedTemplateRegex(
            new[]
            {
            "See also",
            "Seealso",
            "Main"
            });

    /// <summary>
    /// Matches nested <c>{{RefimproveBLP}}</c> templates.
    /// </summary>
    /// <remarks>
    /// Used to identify biographies of living persons that have been marked as
    /// requiring improved sourcing.
    /// </remarks>
    private static readonly Regex RefImproveBLP =
        Tools.NestedTemplateRegex(
            "RefimproveBLP");

    /// <summary>
    /// Matches common infobox templates used for musical artists.
    /// </summary>
    /// <remarks>
    /// Recognized templates include <c>{{Infobox musical artist}}</c> and
    /// <c>{{Infobox singer}}</c>.
    /// </remarks>
    private static readonly Regex IMA =
        Tools.NestedTemplateRegex(
            new[]
            {
            "Infobox musical artist",
            "Infobox singer"
            });

    /// <summary>
    /// determines whether the article is about a person by looking for birth death categories, bio stub etc. for en wiki only
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="articleTitle">Title of the article</param>
    /// <returns></returns>
    public static bool IsArticleAboutAPerson(string articleText, string articleTitle)
    {
        return IsArticleAboutAPerson(articleText, articleTitle, false);
    }

    /// <summary>
    /// Matches nested biography-of-living-person templates that indicate the
    /// article is unsourced or unreferenced.
    /// </summary>
    /// <remarks>
    /// Recognized templates include <c>{{BLP unsourced}}</c> and
    /// <c>{{BLP unreferenced}}</c>.
    /// </remarks>
    private static readonly Regex BLPUnsourced =
        Tools.NestedTemplateRegex(
            new[]
            {
            "BLP unsourced",
            "BLP unreferenced"
            });

    /// <summary>
    /// Matches nested section-level biography-of-living-person templates that
    /// indicate a section requires sourcing.
    /// </summary>
    /// <remarks>
    /// Recognized templates include <c>{{BLP unsourced section}}</c>,
    /// <c>{{BLP sources section}}</c>, and
    /// <c>{{BLP unreferenced section}}</c>.
    /// </remarks>
    private static readonly Regex BLPUnsourcedSection =
        Tools.NestedTemplateRegex(
            new[]
            {
            "BLP unsourced section",
            "BLP sources section",
            "BLP unreferenced section"
            });

    /// <summary>
    /// Matches article-title patterns that strongly suggest the page is not about
    /// a single person.
    /// </summary>
    /// <remarks>
    /// The expression excludes titles describing offices, events, disappearances,
    /// murders, deaths, groups, families, teams, discographies, filmographies,
    /// campaigns, and other subjects that may otherwise resemble biographical
    /// articles.
    /// </remarks>
    private static readonly Regex NotPersonArticles =
        new Regex(
            @"(^(((?:First )?(?:Premiership|Presidency|Governor|Mayoralty)|Murder|Atlanta murders|Disappearance|Suicide|Adoption) of|Deaths|The |Second |Brothers |Attack on|[12]\d{3}\b|\d{2,} )|Assembly of|(Birth|Death) rates|(discography|(?:film|bibli)ography| deaths| rebellion| haunting| native| children| campaign(?:, \d+)?| groups| (?:families|boom|case|syndrome|family|murders|people|sisters|brothers|quartet|team|twins|martyrs|mystery|center|\((?:artists|publisher|\w* ?(team|family))\)))(?: \(|$)|[^\(]*\w+,? (and|&|from) \w+|.* (in |Service))",
            RegexOptions.IgnoreCase);

    /// <summary>
    /// Provides metadata-sorting services used by category and article analysis
    /// within this parser.
    /// </summary>
    private static readonly MetaDataSorter MDS =
        new MetaDataSorter();

    /// <summary>
    /// Matches category links that identify noble or royal families, or family
    /// categories used to distinguish family topics from individual biographies.
    /// </summary>
    private static readonly Regex NobleFamilies =
        new Regex(
            @"\[\[Category:[^\[\]\|]*(([nN]oble|[Rr]oyal) families| families(\||\]\]))");

    /// <summary>
    /// Matches category links that strongly indicate an article is not about a
    /// single person.
    /// </summary>
    /// <remarks>
    /// Recognized categories include groups, organizations, companies, fictional
    /// subjects, presidencies, military careers, surnames, families, duos, trios,
    /// teams, bands, settlements, and other collective or non-biographical topics.
    /// </remarks>
    private static readonly Regex NotAboutAPersonCategories =
        new Regex(
            @"\[\[Category:(\d{4} (establishments|animal|introductions)|.*(?:Animation|Business|Comedy|Criminal|Entertainer|Filmmaking|Tribes|Screenwriting|Sibling|Sibling musical|Sports|Writing) (duos|trios)|Articles about multiple people|Positions |Groups |Married couples|Fictional|Presidencies|Companies|Military careers|Parables of|[^\[\]\|\r\n]*(?:[Mm]usic(?:al)? groups| bands| gods| groups| troupes| nicknames| given names| pageants| teams and stables| magazines| titles| populated places)|Internet memes|[^\[\]\|\r\n]*Diaspora|Performing groups|Military animals|Collective pseudonyms|Sibling filmmakers|Surnames|Baronies)",
            RegexOptions.IgnoreCase);

    /// <summary>
    /// Matches nested infobox and title-formatting templates that indicate the
    /// page is not about a single person.
    /// </summary>
    /// <remarks>
    /// Recognized templates include political-party, settlement, animal,
    /// racehorse, named-horse, and tour-biography infoboxes, along with
    /// <c>{{italic title}}</c>.
    /// </remarks>
    private static readonly Regex NotPersonInfoboxes =
        Tools.NestedTemplateRegex(
            new[]
            {
            "Infobox cricketer tour biography",
            "Infobox political party",
            "Infobox settlement",
            "italic title",
            "Infobox animal",
            "Infobox racehorse",
            "Infobox named horse"
            });

    // TODO: Determine whether parseTalkPage is still required; it is currently unused.
    /// <summary>
    /// Determines whether an English-wiki article is primarily about a single person.
    /// </summary>
    /// <remarks>
    /// The method excludes disambiguation pages, lists, organizations, fictional
    /// character pages, multi-person articles, and sub-articles such as career or
    /// early-life pages before evaluating person-specific categories, templates,
    /// infoboxes, and birth/death indicators.
    /// </remarks>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="articleTitle">The title of the article.</param>
    /// <param name="parseTalkPage">
    /// Indicates whether the caller is processing a talk page.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the article appears to be primarily about a
    /// single person; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool IsArticleAboutAPerson(
        string articleText,
        string articleTitle,
        bool parseTalkPage)
    {
        if (IsClearlyNotPersonArticle(articleText, articleTitle))
        {
            return false;
        }

        if (IsMusicalActRatherThanPerson(articleText))
        {
            return false;
        }

        string zerothSection = Tools.GetZerothSection(articleText);

        // not about a person if it's not the principle article on the subject
        if (SeeAlsoOrMain.IsMatch(zerothSection))
            return false;

        // Not about one person if multiple different birth or death date templates exist.
        if (HasConflictingTemplateInstances(BirthDate, articleText) ||
            HasConflictingTemplateInstances(DeathDate, articleText))
        {
            return false;
        }

        // fix for duplicate living people categories being miscounted as article about multiple people
        string cats = MDS.RemoveCats(ref articleText, articleTitle);
        articleText += cats;

        if (WikiRegexes.DeathsOrLivingCategory.Matches(cats).Count > 1)
            return false;

        if (HasStrongPersonIndicators(articleText, zerothSection, cats))
        {
            return true;
        }

        // Articles with bold text linking to another article may be sub-articles
        // pointing to the primary article about the person.
        if (HasBoldLinkToPrimaryArticle(zerothSection))
        {
            return false;
        }

        int dateBirthAndAgeCount = BirthDate.Matches(zerothSection).Count;
        int dateDeathCount = DeathDate.Matches(zerothSection).Count;

        if (dateBirthAndAgeCount == 1 || dateDeathCount == 1)
            return true;

        if (WikiRegexes.InfoBox.IsMatch(zerothSection) && !WikiRegexes.PeopleInfoboxTemplates.IsMatch(zerothSection))
            return false;

        return WikiRegexes.DeathsOrLivingCategory.IsMatch(cats)
            || WikiRegexes.LivingPeopleRegex2.IsMatch(articleText)
            || WikiRegexes.BirthsCategory.IsMatch(cats)
            || WikiRegexes.PeopleFromCategory.IsMatch(cats)
            || WikiRegexes.BLPSources.IsMatch(BLPUnsourcedSection.Replace(articleText, string.Empty))
            || RefImproveBLP.IsMatch(articleText);
    }

    /// <summary>
    /// Determines whether the article can be ruled out as a primary biography
    /// using broad title, namespace, category, template, and infobox checks.
    /// </summary>
    private static bool IsClearlyNotPersonArticle(
        string articleText,
        string articleTitle)
    {
        return
            !Variables.LangCode.Equals("en") ||
            Namespace.Determine(articleTitle).Equals(Namespace.Category) ||
            NotPersonArticles.IsMatch(articleTitle) ||
            ListOf.IsMatch(articleTitle) ||
            articleText.Contains(@"[[fictional character") ||
            WikiRegexes.Disambigs.IsMatch(articleText) ||
            InUniverse.IsMatch(articleText) ||
            NotAboutAPersonCategories.IsMatch(articleText) ||
            NobleFamilies.IsMatch(articleText) ||
            CategoryCharacters.IsMatch(articleText) ||
            WikiRegexes.InfoBox
                .Match(articleText)
                .Groups[1]
                .Value
                .ToLowerInvariant()
                .Contains("organization") ||
            NotPersonInfoboxes.IsMatch(articleText) ||
            WikiRegexes.SIAs.IsMatch(articleText) ||
            WikiRegexes.PeopleInfoboxTemplates.Matches(articleText).Count > 1;
    }

    /// <summary>
    /// Determines whether an infobox musical-artist template identifies the
    /// subject as a band, ensemble, or temporary musical act rather than a person.
    /// </summary>
    private static bool IsMusicalActRatherThanPerson(string articleText)
    {
        Match m2 = IMA.Match(articleText);

        if (!m2.Success)
        {
            return false;
        }

        string MABackground =
            Tools.GetTemplateParameterValue(
                m2.Value,
                "Background",
                true);

        return MABackground.Contains("band") ||
               MABackground.Contains("classical_ensemble") ||
               MABackground.Contains("temporary");
    }

    /// <summary>
    /// Determines whether a template occurs multiple times with differing values.
    /// </summary>
    /// <param name="templateRegex">
    /// The regular expression used to locate template instances.
    /// </param>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>
    /// <see langword="true"/> when multiple differing template instances are found;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    private static bool HasConflictingTemplateInstances(
        Regex templateRegex,
        string articleText)
    {
        List<string> matches = new();

        foreach (Match m in templateRegex.Matches(articleText))
        {
            if (matches.Any() && !matches.Contains(m.Value))
            {
                return true;
            }

            matches.Add(m.Value);
        }

        return false;
    }

    /// <summary>
    /// Adds [[Category:Living people]] to articles with a [[Category:XXXX births]] and no living people/deaths category, taking sortkey from births category if present
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="articleTitle">The page title of the article.</param>
    /// <param name="noChange"></param>
    /// <returns></returns>
    public static string LivingPeople(string articleText, string articleTitle, out bool noChange)
    {
        string newText = LivingPeople(articleText, articleTitle);

        noChange = newText.Equals(articleText);

        return newText;
    }

    /// <summary>
    /// Determines whether the article contains strong indicators that it is
    /// primarily about a person.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="zerothSection">The lead section of the article.</param>
    /// <param name="cats">The article category markup.</param>
    /// <returns>
    /// <see langword="true"/> when a strong person-specific indicator is present;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    private static bool HasStrongPersonIndicators(
        string articleText,
        string zerothSection,
        string cats)
    {
        return articleText.Contains(@"-bio-stub}}")
            || articleText.Contains(@"-politician-stub}}")
            || articleText.Contains(@"-writer-stub}}")
            || cats.Contains(CategoryLivingPeople)
            || WikiRegexes.PeopleInfoboxTemplates.Matches(zerothSection).Count == 1
            || CategoryMatch(cats, YearOfBirthMissingLivingPeople);
    }

    /// <summary>
    /// Determines whether the lead section contains a bolded link to another
    /// article, indicating that the current page may be a sub-article rather than
    /// the primary article about the person.
    /// </summary>
    /// <param name="zerothSection">The lead section of the article.</param>
    /// <returns>
    /// <see langword="true"/> when a bolded wiki link is found; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    private static bool HasBoldLinkToPrimaryArticle(string zerothSection)
    {
        string zerothSectionNoTemplates =
            WikiRegexes.Template.Replace(
                zerothSection,
                string.Empty);

        foreach (Match m in WikiRegexes.Bold.Matches(zerothSectionNoTemplates))
        {
            if (WikiRegexes.WikiLink.IsMatch(m.Value))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Matches numeric values containing three or more consecutive digits.
    /// </summary>
    /// <remarks>
    /// Used when extracting or validating year values without restricting the
    /// upper digit count.
    /// </remarks>
    private static readonly Regex ThreeOrMoreDigits =
        new Regex(
            @"[0-9]{3,}",
            RegexOptions.Compiled);

    /// <summary>
    /// Matches the sort key portion of a category link.
    /// </summary>
    /// <remarks>
    /// Used when examining or removing the <c>|sortkey</c> portion of category
    /// markup such as <c>[[Category:People|Smith, John]]</c>.
    /// </remarks>
    private static readonly Regex BirthsSortKey =
        new Regex(
            @"\|.*?\]\]",
            RegexOptions.Compiled);

    /// <summary>
    /// Adds [[Category:Living people]] to articles with a [[Category:XXXX births]] and no living people/deaths category, taking sortkey from births category if present
    /// When page is not mainspace, adds [[:Category rather than [[Category
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="articleTitle">The page title of the article.</param>
    /// <returns>The updated article text.</returns>
    public static string LivingPeople(string articleText, string articleTitle)
    {
        if (Variables.LangCode.Equals("sco") || Variables.IsWikimediaMonolingualProject)
            return articleText;

        Match m = WikiRegexes.BirthsCategory.Match(GetCats(articleText));

        // do not add living people category unless 'XXXX births' category is present
        if (!m.Success)
            return articleText;

        // do not add living people category if already dead, or thought to be dead
        if (WikiRegexes.DeathsOrLivingCategory.IsMatch(articleText) || WikiRegexes.LivingPeopleRegex2.IsMatch(articleText) ||
            Regex.IsMatch(articleText, BornDeathRegex.ToString().Replace("^", @"('''(?:[^']+|.*?[^'])'''\s*\()"))
            || Regex.IsMatch(articleText, DiedDateRegex.ToString().Replace("^", @"('''(?:[^']+|.*?[^'])'''\s*\()")))
            return articleText;

        string birthCat = m.Value;
        int birthYear = 0;

        string byear = m.Groups[1].Value;

        if (ThreeOrMoreDigits.IsMatch(byear))
            birthYear = int.Parse(byear);

        // per [[:Category:Living people]] and [[WP:BDP]], do not apply if born > 115 years ago
        if (birthYear < (DateTime.Now.Year - 115))
            return articleText;

        // use any sortkey from 'XXXX births' category
        string catKey = birthCat.Contains("|") ? BirthsSortKey.Match(birthCat).Value : "]]";

        return articleText + "[[" + (Namespace.IsMainSpace(articleTitle) ? "" : ":") + "Category:Living people" + catKey;
    }

    /// <summary>
    /// Matches wording and punctuation that indicate an uncertain, approximate, or
    /// otherwise non-exact biographical date or year.
    /// </summary>
    /// <remarks>
    /// Recognizes expressions such as <c>about</c>, <c>before</c>, <c>circa</c>,
    /// <c>between</c>, <c>probably</c>, <c>fl.</c>, question marks, ranges, and
    /// similar uncertainty markers.
    /// </remarks>
    private static readonly Regex UncertainWordings =
        new Regex(
            @"(?:\b(about|abt|approx\.?|before|\?\?\?|by|or \d+|later|after|near|either|probably|missing|prior to|around|late|[Cc]irca|between|be?tw\.?|[Bb]irth based on age as of date|\d{3,4}(?:\]\])?/(?:\[\[)?\d{1,4}|or +(?:\[\[)?\d{3,})\b|\d{3} *\?|\bca?(?:'')?\.|\b[Cc]a?\b|\b(bef|abt|est)\.|~|/|''fl''\.?)",
            RegexOptions.IgnoreCase);

    /// <summary>
    /// Matches biographical wording that makes a year unsuitable for confident
    /// birth- or death-year inference.
    /// </summary>
    /// <remarks>
    /// Recognizes reign, rule, floruit, activity, baptism, christening, and similar
    /// indicators that may describe a period or event rather than an exact birth or
    /// death date.
    /// </remarks>
    private static readonly Regex ReignedRuledUnsure =
        new Regex(
            @"(?:\?|[Rr](?:uled|eign(?:ed)?\b)|\br\.|(chr|fl(?:\]\])?)\.|\b(?:[Ff]lo(?:urished|ruit)|active|baptized)\b)");

    /// <summary>
    /// Matches an age expression appearing at the end of biographical text.
    /// </summary>
    /// <remarks>
    /// Supports optional line-break markup, punctuation, parentheses, and formats
    /// such as <c>aged 75</c> or <c>age 75 or 76</c>.
    /// </remarks>
    private static readonly Regex AgeBrackets =
        new Regex(
            @"(?:< *[Bb][Rr] */? *> *)?\s*[,;]?\s*\(? *[Aa]ged? +\d{1,3}(?: +or +\d{1,3})? *\)?$",
            RegexOptions.Compiled);

    /// <summary>
    /// takes input string of date and age e.g. "11 May 1990 (age 21)" and converts to {{birth date and age|1990|5|11}}
    /// </summary>
    /// <param name="dateandage"></param>
    /// <returns></returns>
    public static string FormatToBDA(string dateandage)
    {
        Parsers p = new Parsers();
        string original = dateandage;
        // clean up date format if possible
        dateandage = p.FixDateOrdinalsAndOf(" " + dateandage, "test");

        // remove date wikilinks
        dateandage = WikiRegexes.WikiLinksOnlyPossiblePipe.Replace(dateandage, "$1").Trim();

        // string must end with (age xx)
        if (!AgeBrackets.IsMatch(dateandage))
            return original;

        dateandage = AgeBrackets.Replace(dateandage, "");

        string ISODate = Tools.ConvertDate(dateandage, DateLocale.ISO);

        if (ISODate.Equals(dateandage) && !WikiRegexes.ISODates.IsMatch(dateandage))
            return original;

        bool AmericanDate = WikiRegexes.AmericanDates.IsMatch(dateandage);

        // we have ISO date, convert with {{birth date and age}}, American date, set mf=y
        return @"{{birth date and age|" + (AmericanDate ? "mf=y|" : "df=y|") + ISODate.Replace("-", "|") + @"}}";
    }

    /// <summary>
    /// Replaces legacy/deprecated language codes in interwikis with correct ones
    /// </summary>
    /// <param name="articleText"></param>
    /// <param name="noChange"></param>
    /// <returns></returns>
    public static string InterwikiConversions(string articleText, out bool noChange)
    {
        string newText = InterwikiConversions(articleText);

        noChange = newText.Equals(articleText);

        return newText;
    }

    /// <summary>
    /// Replaces legacy/deprecated language codes in interwikis with correct ones
    /// Only runs on wikimedia wikis
    /// </summary>
    /// <param name="articleText"></param>
    /// <returns>Page text</returns>
    public static string InterwikiConversions(string articleText)
    {
        if (!Variables.IsWikimediaProject)
            return articleText;

        List<string> possibleInterwiki = Tools.DeduplicateList(GetAllWikiLinks(articleText)).FindAll(l => l.Contains(":"));

        if (possibleInterwiki.Any(l => l.StartsWith(@"[[zh-tw:")))
            articleText = articleText.Replace("[[zh-tw:", "[[zh:");
        if (possibleInterwiki.Any(l => l.StartsWith(@"[[nb:")))
            articleText = articleText.Replace("[[nb:", "[[no:");
        if (possibleInterwiki.Any(l => l.StartsWith(@"[[dk:")))
            articleText = articleText.Replace("[[dk:", "[[da:");

        return articleText;
    }

    /// <summary>
    /// Converts/subst'd some deprecated templates
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="noChange">Value that indicated whether no change was made.</param>
    /// <returns>The new article text.</returns>
    public static string Conversions(string articleText, out bool noChange)
    {
        string newText = Conversions(articleText);

        noChange = newText.Equals(articleText);

        return newText;
    }

    /// <summary>
    /// Matches nested <c>{{No footnotes}}</c> templates.
    /// </summary>
    private static readonly Regex NoFootnotes =
        Tools.NestedTemplateRegex(
            "no footnotes");

    /// <summary>
    /// Matches nested templates related to citation-needed cleanup and Wikimedia
    /// Commons links or category links.
    /// </summary>
    /// <remarks>
    /// Recognized templates include <c>{{citation needed}}</c>,
    /// <c>{{commons}}</c>, <c>{{commons cat}}</c>, and
    /// <c>{{commons category}}</c>.
    /// </remarks>
    private static readonly Regex ConversionsCnCommons =
        Tools.NestedTemplateRegex(
            new[]
            {
            "citation needed",
            "commons",
            "commons cat",
            "commons category"
            });

    /// <summary>
    /// Defines the opening wiki markup for the
    /// <c>[[Category:Living people]]</c> category.
    /// </summary>
    private const string CategoryLivingPeople =
        @"[[Category:Living people";

    /// <summary>
    /// Matches a Commons template that explicitly references a Commons category
    /// and captures the category name.
    /// </summary>
    /// <remarks>
    /// The first capture group contains the Commons category name.
    /// </remarks>
    private static readonly Regex CommonsCategory =
        new Regex(
            @"\{\{\s*[Cc]ommons\s?\|\s*[Cc]ategory:\s*([^{}]+?)\s*\}\}");

    /// <summary>
    /// Applies supported template conversions and normalization rules to article text.
    /// </summary>
    /// <remarks>
    /// This method performs several legacy and compatibility conversions, including
    /// deprecated template replacement, BASEPAGENAME substitution, citation-template
    /// conversions, English Wikipedia BLP-specific conversions, portal merging,
    /// section-template merging, infobox-name normalization, and dablink cleanup.
    ///
    /// Many conversions are conditional on templates already being present in the
    /// article to avoid unnecessary parsing and regular-expression work.
    /// </remarks>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>
    /// The article text after applicable template conversions have been performed.
    /// </returns>
    public static string Conversions(string articleText)
    {
        articleText = articleText.Replace("{{msg:", "{{");

        // Performance: collect templates once so conversion routines are only
        // invoked when their relevant templates are present.
        List<string> alltemplates = GetAllTemplates(articleText);

        if (TemplateExists(alltemplates, ConversionsCnCommons))
        {
            articleText = ApplyLegacyTemplateConversions(articleText);
        }

        bool BASEPAGENAMEInRefs = false;

        if (TemplateExists(alltemplates, WikiRegexes.BASEPAGENAMETemplates))
        {
            BASEPAGENAMEInRefs =
                WikiRegexes.Refs
                    .Matches(articleText)
                    .OfType<Match>()
                    .Any(m => WikiRegexes.BASEPAGENAMETemplates.IsMatch(m.Value));

            if (!BASEPAGENAMEInRefs && !articleText.Contains("{{#ifeq:{"))
            {
                foreach (string T in WikiRegexes.BASEPAGENAMETemplatesL)
                {
                    articleText = Tools.RenameTemplate(
                        articleText,
                        T,
                        "subst:" + T);
                }
            }
        }

        // {{no footnotes}} --> {{more footnotes}}, if some <ref>...</ref> or
        // {{sfn}} references exist in the article. Does not change templates
        // containing section/reason parameters.
        if (TemplateExists(alltemplates, NoFootnotes) &&
            (TemplateExists(alltemplates, Footnote) ||
             TotalRefsNotGrouped(articleText) > 0))
        {
            articleText = NoFootnotes.Replace(
                articleText,
                m => OnlyArticleBLPTemplateME(m, "more footnotes needed"));
        }

        // {{foo|section|...}} --> {{foo section|...}} for templates such as
        // unreferenced, wikify, refimprove, BLPsources, expand, and BLP unsourced.
        if (TemplateExists(alltemplates, SectionTemplates))
        {
            articleText = SectionTemplates.Replace(
                articleText,
                SectionTemplateConversionsME);

            // Refresh the template list because subsequent checks depend on the
            // results of the section-template conversions above.
            alltemplates = GetAllTemplates(articleText);
        }

        if (Variables.IsWikipediaEN &&
            CategoryMatch(articleText, "Living people"))
        {
            articleText = ApplyLivingPersonTemplateConversions(
                articleText,
                alltemplates);
        }

        if (TemplateExists(alltemplates, WikiRegexes.PortalTemplate))
        {
            articleText = MergePortals(articleText);
        }

        if (alltemplates.Count(
                s => SectionMergedTemplatesR.IsMatch(@"{{" + s + "|}}")) > 1)
        {
            articleText = MergeTemplatesBySection(articleText);
        }

        // Normalize Template: prefixes and underscores in infobox names.
        if (TemplateExists(alltemplates, WikiRegexes.InfoBox))
        {
            articleText = NormalizeInfoboxTemplateNames(articleText);
        }

        if (TemplateExists(alltemplates, WikiRegexes.Dablinks))
        {
            articleText = Dablinks(articleText);
        }

        return articleText;
    }

    /// <summary>
    /// Applies English Wikipedia template conversions specific to articles about
    /// living people.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="alltemplates">
    /// The templates currently detected in the article.
    /// </param>
    /// <returns>
    /// The article text after applicable living-person template conversions have
    /// been performed.
    /// </returns>
    private static string ApplyLivingPersonTemplateConversions(
        string articleText,
        List<string> alltemplates)
    {
        if (alltemplates.Contains("Unreferenced"))
        {
            // {{unreferenced}} --> {{BLP unreferenced}} if article has
            // [[Category:Living people]], and no free-text first argument to {{unref}}.
            MatchCollection unrefm =
                Tools.NestedTemplateRegex("unreferenced").Matches(articleText);

            if (unrefm.Count == 1)
            {
                if (Tools
                        .TurnFirstToLower(
                            Tools.GetTemplateArgument(unrefm[0].Value, 1))
                        .StartsWith("date")
                    || Tools.GetTemplateArgumentCount(unrefm[0].Value) == 0)
                {
                    // If BLP unsourced already exists, remove the redundant
                    // unreferenced template.
                    if (BLPUnsourced.IsMatch(articleText))
                    {
                        articleText =
                            Tools.NestedTemplateRegex("unreferenced")
                                .Replace(articleText, string.Empty);

                        Parsers p = new();

                        articleText =
                            WikiRegexes.MultipleIssues.Replace(
                                articleText,
                                p.MultipleIssuesSingleTagME);
                    }
                    else
                    {
                        articleText =
                            Tools.RenameTemplate(
                                articleText,
                                "unreferenced",
                                "BLP unreferenced",
                                false);
                    }
                }
            }
        }

        if (alltemplates.Contains("Unreferenced section"))
        {
            articleText =
                Tools.RenameTemplate(
                    articleText,
                    "unreferenced section",
                    "BLP unreferenced section",
                    false);
        }

        if (alltemplates.Contains("Primary sources"))
        {
            articleText =
                Tools.RenameTemplate(
                    articleText,
                    "primary sources",
                    "BLP primary sources",
                    false);
        }

        if (alltemplates.Contains("One source"))
        {
            articleText =
                Tools.RenameTemplate(
                    articleText,
                    "one source",
                    "BLP one source",
                    false);
        }

        if (alltemplates.Contains("Self-published"))
        {
            articleText =
                Tools.RenameTemplate(
                    articleText,
                    "self-published",
                    "BLP self-published",
                    false);
        }

        if (alltemplates.Contains("No footnotes"))
        {
            articleText =
                Tools.RenameTemplate(
                    articleText,
                    "No footnotes",
                    "BLP no footnotes",
                    false);
        }

        if (alltemplates.Contains("More citations needed"))
        {
            // {{More citations needed}} --> {{BLP sources}} if article has
            // [[Category:Living people]], and no free-text first argument.
            MatchCollection mc =
                Tools.NestedTemplateRegex("More citations needed")
                    .Matches(articleText);

            if (mc.Count == 1)
            {
                string refimprove = mc[0].Value;

                if (Tools
                        .TurnFirstToLower(
                            Tools.GetTemplateArgument(refimprove, 1))
                        .StartsWith("date")
                    || Tools.GetTemplateArgumentCount(refimprove) == 0)
                {
                    // If BLP sources already exists, remove the redundant
                    // More citations needed template.
                    if (Tools
                        .NestedTemplateRegex("BLP sources")
                        .IsMatch(articleText))
                    {
                        articleText =
                            Tools.NestedTemplateRegex("More citations needed")
                                .Replace(articleText, string.Empty);

                        Parsers p = new();

                        articleText =
                            WikiRegexes.MultipleIssues.Replace(
                                articleText,
                                p.MultipleIssuesSingleTagME);
                    }
                    else
                    {
                        articleText =
                            Tools.RenameTemplate(
                                articleText,
                                "More citations needed",
                                "BLP sources",
                                false);
                    }
                }
            }
        }

        if (alltemplates.Contains("More citations needed section"))
        {
            articleText =
                Tools.RenameTemplate(
                    articleText,
                    "More citations needed section",
                    "BLP sources section",
                    false);
        }

        return articleText;
    }

    /// <summary>
    /// Substitutes supported BASEPAGENAME-dependent templates when doing so is
    /// safe for the current article text.
    /// </summary>
    /// <remarks>
    /// Templates are not substituted when a matching template occurs inside a
    /// reference or when the article contains the guarded parser-function pattern.
    /// </remarks>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>
    /// The article text after applicable BASEPAGENAME template substitutions have
    /// been performed.
    /// </returns>
    private static string SubstituteBasePageNameTemplates(string articleText)
    {
        bool BASEPAGENAMEInRefs =
            WikiRegexes.Refs
                .Matches(articleText)
                .OfType<Match>()
                .Any(m => WikiRegexes.BASEPAGENAMETemplates.IsMatch(m.Value));

        if (!BASEPAGENAMEInRefs && !articleText.Contains("{{#ifeq:{"))
        {
            foreach (string T in WikiRegexes.BASEPAGENAMETemplatesL)
            {
                articleText =
                    Tools.RenameTemplate(
                        articleText,
                        T,
                        "subst:" + T);
            }
        }

        return articleText;
    }

    // TODO (Future Refactoring):
    // Move maintenance template names into a dedicated, reusable configuration
    // collection and build the regex from that collection instead of embedding
    // the template list directly in this field.
    //
    // Benefits:
    // - Makes it easier to add or remove supported templates.
    // - Allows other maintenance-related logic to reuse the same template list.
    // - Separates configuration data from regex construction.
    // - Improves readability by keeping large template lists out of field
    //   declarations.
    //
    // Example:
    //
    // private static readonly string[] SectionMaintenanceTemplateNames =
    // {
    //     "unreferenced",
    //     "refimprove",
    //     "BLP sources",
    //     ...
    // };
    //
    // private static readonly Regex SectionTemplates =
    //     Tools.NestedTemplateRegex(SectionMaintenanceTemplateNames);
    /// <summary>
    /// Matches nested maintenance templates that apply to an entire article or
    /// section and indicate that additional sourcing or expansion is needed.
    /// </summary>
    /// <remarks>
    /// Recognized templates include <c>{{Unreferenced}}</c>,
    /// <c>{{Refimprove}}</c>, <c>{{BLP sources}}</c>,
    /// <c>{{Expand}}</c>, <c>{{BLP unsourced}}</c>,
    /// <c>{{BLP unreferenced}}</c>, and
    /// <c>{{More citations needed}}</c>.
    /// </remarks>
    private static readonly Regex SectionTemplates =
        Tools.NestedTemplateRegex(
            new[]
            {
            "unreferenced",
            "refimprove",
            "BLP sources",
            "expand",
            "BLP unsourced",
            "BLP unreferenced",
            "More citations needed"
            });

    /// <summary>
    /// Normalizes infobox template names by canonicalizing their titles.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>
    /// The article text with applicable infobox template names normalized.
    /// </returns>
    private static string NormalizeInfoboxTemplateNames(string articleText)
    {
        return WikiRegexes.InfoBox.Replace(
            articleText,
            m =>
            {
                string newName = CanonicalizeTitle(m.Groups[1].Value);

                return newName.Equals(m.Groups[1].Value)
                    ? m.Value
                    : Tools.RenameTemplate(m.Value, newName);
            });
    }

    /// <summary>
    /// Applies legacy and compatibility template conversions.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>
    /// The article text after applicable legacy template conversions have been
    /// performed.
    /// </returns>
    private static string ApplyLegacyTemplateConversions(string articleText)
    {
        if (Variables.IsWikimediaProject)
        {
            articleText = CommonsCategory.Replace(
                articleText,
                @"{{Commons category|$1}}");
        }

        foreach (KeyValuePair<Regex, string> k in RegexConversion)
        {
            articleText = k.Key.Replace(articleText, k.Value);
        }

        return articleText;
    }

    /// <summary>
    /// Converts templates such as {{foo|section|...}} to {{foo section|...}}
    /// </summary>
    /// <param name="m">Template call</param>
    /// <returns>The updated template call</returns>
    private static string SectionTemplateConversionsME(Match m)
    {
        string newValue = m.Value, existingName = Tools.GetTemplateName(newValue);
        if (Tools.GetTemplateArgument(newValue, 1).Equals("section") || Tools.GetTemplateArgument(newValue, 1).Equals("Section") || Tools.GetTemplateParameterValue(newValue, "type").ToLower().Equals("section"))
            newValue = Tools.RenameTemplate(Regex.Replace(newValue, @"\|\s*[Ss]ection\s*\|", "|"), existingName + " section");

        if (Tools.GetTemplateParameterValue(newValue, "type").ToLower().Equals("section"))
        {
            newValue = Tools.RemoveTemplateParameter(newValue, "section");
            newValue = Tools.RenameTemplate(Regex.Replace(newValue, @"\|\s*type\s*=\s*[Ss]ection\s*\|", "|"), existingName + " section");
        }

        // for {{Unreferenced}} additionally convert list parameter
        if (existingName.ToLower().Equals("unreferenced") && Tools.GetTemplateArgument(newValue, 1).Equals("list"))
            newValue = Tools.RenameTemplate(Regex.Replace(newValue, @"\|\s*list\s*\|", "|"), existingName + " section");

        // for {{Unreferenced}} auto=yes is deprecated parameter per [[Template:Unreferenced_stub#How_to_use]]
        if (existingName.ToLower().Equals("unreferenced") && Tools.GetTemplateParameterValue(newValue, "auto").ToLower().Equals("yes"))
            newValue = Tools.RemoveTemplateParameter(newValue, "auto");

        return newValue;
    }

    /// <summary>
    /// Renames template if the only name arguments are BLP=, date= and article=, or there are no arguments
    /// </summary>
    /// <param name="m"></param>
    /// <param name="newTemplateName"></param>
    /// <returns></returns>
    private static string OnlyArticleBLPTemplateME(Match m, string newTemplateName)
    {
        string newValue = Tools.RemoveTemplateParameter(m.Value, "BLP");
        newValue = Tools.RemoveTemplateParameter(newValue, "article");
        newValue = Tools.RemoveTemplateParameter(newValue, "date");

        if (Tools.GetTemplateArgumentCount(newValue) > 0)
            return m.Value;

        return Tools.RenameTemplate(m.Value, newTemplateName);
    }

    // TODO:
    // Consider parsing {{Bots}}/{{Nobots}} parameters instead of relying on a
    // single regex. A parser would correctly handle parameters in any order,
    // multiline templates, duplicate parameters, and escaped template content.
    /// <summary>
    /// Matches <c>{{Bots}}</c> and <c>{{Nobots}}</c> templates that specify an
    /// <c>allow=</c> parameter.
    /// </summary>
    /// <remarks>
    /// Capture group 1 contains the comma-separated list of bot names or bot groups
    /// permitted to edit the page.
    /// </remarks>
    private static readonly Regex BotsAllow =
        new Regex(
            @"{{\s*(?:[Nn]obots|[Bb]ots)\s*\|\s*allow\s*=(.*?)}}",
            RegexOptions.Singleline | RegexOptions.Compiled);

    // Covered by UtilityFunctionTests.NoBotsTests()
    /// <summary>
    /// checks if a user is allowed to edit this article
    /// using {{bots}} and {{nobots}} tags
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <param name="user">Name of this user</param>
    /// <returns>true if you can edit, false otherwise</returns>
    public static bool CheckNoBots(string articleText, string user)
    {
        articleText = WikiRegexes.UnformattedText.Replace(articleText, string.Empty);
        Match bot = BotsAllow.Match(articleText);

        if (bot.Success)
        {
            return
                (Regex.IsMatch(bot.Groups[1].Value,
                               @"(?:^|,)\s*(?:" + user.Normalize() + @"|awb)\s*(?:,|$)", RegexOptions.IgnoreCase));
        }

        return
            !Regex.IsMatch(articleText,
                           @"\{\{\s*(?:nobots|(nobots|bots)\|(allow=none|deny=(?!none).*(" + user.Normalize() +
                           @"|awb|all)|optout=all))\s*(?:\}\}|,)", RegexOptions.IgnoreCase);
    }

    // TODO:
    // Replace positional capture-group contracts with named groups so callers can
    // reference values such as language, project, page, and display text directly.
    // Also review whether the legacy Wikia-only HTTP pattern should be generalized
    // or retired as part of the broader Fandom/hosted-wiki modernization work.
    /// <summary>
    /// Matches external links to supported Wikimedia sister projects and captures
    /// the information needed to convert them into internal or interwiki links.
    /// </summary>
    /// <remarks>
    /// The expression recognizes project hosts such as Wiktionary, Wikinews,
    /// Wikibooks, Wikiquote, Wikisource, Wikiversity, and Wikipedia.
    /// Capture groups identify the language code, project type, target page, and
    /// displayed link text.
    /// </remarks>
    private static readonly Regex ExtToIn =
        new Regex(
            @"(?<![*#:;]{2})\[https?://([a-z0-9\-]{2})\.(?:(wikt)ionary|wiki(n)ews|wiki(b)ooks|wiki(q)uote|wiki(s)ource|wiki(v)ersity|(w)ikipedia)\.(?:com|net|org)/w(?:iki)?/([^][{|}\s""]*) +([^\n\]]+)\]",
            RegexOptions.Compiled);

    /// <summary>
    /// Matches external links to Meta-Wiki, Wikimedia Commons, Wikimedia
    /// Incubator, or the historical Wikimedia Quality site.
    /// </summary>
    /// <remarks>
    /// Capture groups identify the matched Wikimedia project, target page, and
    /// displayed link text for later conversion into an internal or interwiki
    /// link.
    /// </remarks>
    private static readonly Regex MetaCommonsIncubatorQualityExternalLink =
        new Regex(
            @"(?<![*#:;]{2})\[https?://(?:(m)eta|(commons)|(incubator)|(quality))\.wikimedia\.(?:com|net|org)/w(?:iki)?/([^][{|}\s""]*) +([^\n\]]+)\]",
            RegexOptions.Compiled);

    /// <summary>
    /// Matches legacy external links to Wikia-hosted wiki pages.
    /// </summary>
    /// <remarks>
    /// Capture group 1 contains the Wikia subdomain, capture group 2 contains the
    /// target page, and capture group 3 contains the displayed link text.
    /// </remarks>
    private static readonly Regex WikiaExternalLink =
        new Regex(
            @"(?<![*#:;]{2})\[http://([a-z0-9\-]+)\.wikia\.(?:com|net|org)/wiki/([^][{|}\s""]+) +([^\n\]]+)\]",
            RegexOptions.Compiled);

    // Covered by UtilityFunctionTests.ExternalURLToInternalLink(), incomplete
    /// <summary>
    /// Converts external links to Wikimedia projects into internal links
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns></returns>
    public static string ExternalURLToInternalLink(string articleText)
    {
        // TODO: wikitravel support?
        articleText = ExtToIn.Replace(articleText, "[[$2$3$4$5$6$7$8:$1:$9|$10]]");
        articleText = MetaCommonsIncubatorQualityExternalLink.Replace(articleText, "[[$1$2$3$4:$5|$6]]");
        articleText = WikiaExternalLink.Replace(articleText, "[[wikia:$1:$2|$3]]");

        Regex SameLanguageLink = new Regex(@"(\[\[(?:wikt|[nbqsvw]):)" + Variables.LangCode + @":([^\[\]\|]+\|[^\[\]\|]+\]\])");

        return SameLanguageLink.Replace(articleText, "$1$2");
    }

    // TODO (Future Refactoring):
    // Rename these expressions to reflect the COinS metadata they process.
    // For example:
    //
    // coinsR      -> CoinsMetadataRegex
    // coinsParam  -> CoinsParameterRegex
    //
    // Also consider replacing these regexes with a dedicated COinS parser if
    // additional metadata fields are supported in the future.
    /// <summary>
    /// Matches the value of a <c>"coins"</c> property in serialized metadata.
    /// </summary>
    /// <remarks>
    /// Capture group 1 contains the value assigned to the
    /// <c>"coins"</c> property.
    /// </remarks>
    private static readonly Regex coinsR =
        new Regex(
            @"""coins"": ""([^""]+)");

    /// <summary>
    /// Matches individual <c>rft.*</c> parameters within a COinS metadata string.
    /// </summary>
    /// <remarks>
    /// Capture group 1 contains the parameter name, and capture group 2 contains
    /// the corresponding parameter value.
    /// </remarks>
    private static readonly Regex coinsParam =
        new Regex(
            @"[&;]rft\.([a-z0-9]+)=([^&]+)");

    /// <summary>
    /// Returns a dictionary of COinS parameter and value from the input text
    /// Only first set of COinS data is processed
    /// </summary>
    /// <param name="text">Raw HTML containing COinS data</param>
    /// <returns></returns>
    public static Dictionary<string, string> ExtractCOinS(string text)
    {
        Dictionary<string, string> data =
            new Dictionary<string, string>();

        // Match only the COinS section of the text.
        text = coinsR.Match(text).Groups[1].Value;

        foreach (Match m in coinsParam.Matches(text))
        {
            string key = m.Groups[1].Value;

            if (!data.ContainsKey(key))
            {
                data.Add(
                    key,
                    WebUtility.UrlDecode(m.Groups[2].Value));
            }
        }

        return data;
    }

    #endregion

    #region Property checkers
    /// <summary>
    /// Checks if the article has a stub template
    /// </summary>
    public static bool HasStubTemplate(string articleText)
    {
        return WikiRegexes.Stub.IsMatch(articleText);
    }

    /// <summary>
    /// Checks if the article is classible as a 'Stub'
    /// </summary>
    public static bool IsStub(string articleText)
    {
        return (HasStubTemplate(articleText) || articleText.Length < StubMaxWordCount);
    }

    /// <summary>
    /// Checks if the article has an InfoBox (en wiki)
    /// </summary>
    public static bool HasInfobox(string articleText)
    {
        if (!Variables.LangCode.Equals("en"))
            return false;

        return WikiRegexes.InfoBox.IsMatch(WikiRegexes.UnformattedText.Replace(articleText, string.Empty));
    }

    /// <summary>
    /// Check if article has an 'in use' or 'in creation' tag
    /// </summary>
    public static bool IsInUse(string articleText)
    {
        return WikiRegexes.InUse.IsMatch(WikiRegexes.UnformattedText.Replace(articleText, string.Empty));
    }

    /// <summary>
    /// Matches nested <c>{{Sic}}</c> and <c>{{Typo}}</c> templates.
    /// </summary>
    /// <remarks>
    /// Used to identify explicit markup indicating that unusual or incorrect text
    /// is intentionally preserved or has been marked as a typo.
    /// </remarks>
    private static readonly Regex SicTypo =
        Tools.NestedTemplateRegex(
            new[]
            {
            "Sic",
            "Typo"
            });

    /// <summary>
    /// Matches bracketed <c>sic</c> markers such as <c>(sic)</c>,
    /// <c>[sic]</c>, <c>{sic}</c>, and their optional <c>sic!</c> forms.
    /// </summary>
    private static readonly Regex SicTag =
        new Regex(
            @"[\(\[{]\s*[Ss]ic!?\s*[\)\]}]");

    /// <summary>
    /// Check if the article contains a sic template or bracketed wording, indicating the presence of a deliberate typo
    /// </summary>
    public static bool HasSicTag(string articleText)
    {
        return TemplateExists(GetAllTemplates(articleText), SicTypo) || SicTag.IsMatch(articleText);
    }

    ///TODO: Consider moving the Alerts logic to an alerts folder/process dedicated to alerts
    /// <summary>
    /// Returns the source locations of SIC and Typo markers in article text.
    /// </summary>
    /// <remarks>
    /// Locations are zero-based offsets into the original article text.
    /// </remarks>
    public static Dictionary<int, int> GetSicTagLocations(string articleText)
    {
        Dictionary<int, int> locations = new();

        // Locate SIC and Typo templates in the original article text.
        foreach (Match match in WikiRegexes.NestedTemplates.Matches(articleText))
        {
            if (SicTypo.IsMatch(match.Value))
            {
                locations[match.Index] = match.Length;
            }
        }

        // Locate bracketed SIC markers.
        foreach (Match match in SicTag.Matches(articleText))
        {
            locations[match.Index] = match.Length;
        }

        return locations;
    }

    /// <summary>
    /// Returns whether the input article text contains any {{dead link}} templates, ignoring comments
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns></returns>
    public static bool HasDeadLinks(string articleText)
    {
        return WikiRegexes.DeadLink.IsMatch(WikiRegexes.Comments.Replace(articleText, string.Empty));
    }

    /// <summary>
    /// Returns whether the input article text contains any wikilinks with no target
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns></returns>
    public static bool HasTargetLessLinks(string articleText)
    {
        return WikiRegexes.TargetLessLink.IsMatch(WikiRegexes.Comments.Replace(articleText, string.Empty));
    }

    /// <summary>
    /// Returns whether the input article text contains any wikilinks with double pipes
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns></returns>
    public static bool HasDoublePipeLinks(string articleText)
    {
        return WikiRegexes.DoublePipeLink.IsMatch(WikiRegexes.Comments.Replace(articleText, string.Empty));
    }

    /// <summary>
    /// Check if the article contains a {{no footnotes}} or {{more footnotes needed}} template but has 5+ &lt;ref>...&lt;/ref> references
    /// </summary>
    public static bool HasMorefootnotesAndManyReferences(string articleText)
    {
        return (TemplateExists(GetAllTemplates(articleText), WikiRegexes.MoreNoFootnotes) && WikiRegexes.MoreNoFootnotes.IsMatch(WikiRegexes.Comments.Replace(string.Join("", GetAllTemplateDetail(articleText).ToArray()), "")) && WikiRegexes.Refs.Matches(articleText).Count > 4);
    }

    /// <summary>
    /// Returns the locations of No/More footnotes maintenance templates
    /// when the article contains more than four references.
    /// </summary>
    /// <remarks>
    /// Locations are zero-based offsets into the original article text.
    /// </remarks>
    public static Dictionary<int, int> GetMoreFootnotesTemplateLocations(
        string articleText)
    {
        Dictionary<int, int> locations = new();

        // Reuse the existing alert detection rules.
        if (!HasMorefootnotesAndManyReferences(articleText))
        {
            return locations;
        }

        foreach (Match match in WikiRegexes.NestedTemplates.Matches(articleText))
        {
            if (!WikiRegexes.MoreNoFootnotes.IsMatch(match.Value))
            {
                continue;
            }

            // Ignore templates inside HTML comments.
            bool insideComment = WikiRegexes.Comments
                .Matches(articleText)
                .Cast<Match>()
                .Any(comment =>
                    match.Index >= comment.Index &&
                    match.Index < comment.Index + comment.Length);

            if (!insideComment)
            {
                locations[match.Index] = match.Length;
            }
        }

        return locations;
    }

    /// <summary>
    /// Matches a <c>{{GR}}</c> template that specifies a single decimal digit.
    /// </summary>
    /// <remarks>
    /// Used when identifying or processing decimal-form GR templates.
    /// </remarks>
    private static readonly Regex GRTemplateDecimal =
        new Regex(
            @"{{GR\|\d}}",
            RegexOptions.Compiled);

    /// <summary>
    /// Matches common reference list templates used to display article references.
    /// </summary>
    /// <remarks>
    /// Recognized templates include <c>{{Reflist}}</c>,
    /// <c>{{Ref-list}}</c>, <c>{{RefLink}}</c>,
    /// <c>{{Reference}}</c>, and <c>{{Listaref}}</c>.
    /// The expression is intended as a fast preliminary check for the presence of
    /// a reference list template before performing more expensive processing.
    /// </remarks>
    private static readonly Regex ReflistQuick =
        new Regex(
            @"\{\{\s*(?:ref(?:-?li(?:st|nk)|erence)|[Ll]istaref)",
            RegexOptions.IgnoreCase);

    /// <summary>
    /// Searches for link to user and/or user talk namespace
    /// </summary>
    /// <param name="articleText">The article text</param>
    /// <returns>Dictionary of links to user or user talk namespace</returns>
    public static Dictionary<int, int> UserSignature(string articleText)
    {
        // check for performance
        if (GetAllWikiLinks(articleText).Any(l => WikiRegexes.UserSignature.IsMatch(l)))
            return DictionaryOfMatches(articleText, WikiRegexes.UserSignature);

        return new Dictionary<int, int>();
    }

    /// <summary>
    /// Check if the article uses cite references but has no recognized template to display the references; only for en-wiki
    /// </summary>
    // https://en.wikipedia.org/wiki/Wikipedia_talk:AutoWikiBrowser/Feature_requests#.28Yet.29_more_reference_related_changes.
    public static bool IsMissingReferencesDisplay(string articleText)
    {
        if (!Variables.LangCode.Equals("en") || TemplateExists(GetAllTemplates(articleText), ReflistQuick))
            return false;

        // list-defined references with unbalanced { or } in cite template can cause ReferencesTemplate not to match, hence quick check
        return !ReflistQuick.IsMatch(articleText) && !WikiRegexes.ReferencesTemplate.IsMatch(articleText) && (TotalRefsNotGrouped(articleText) > 0 | GRTemplateDecimal.IsMatch(articleText));
    }

    /// <summary>
    /// Determines whether an English-wiki article contains a reference after its
    /// references template.
    /// </summary>
    /// <remarks>
    /// The article is scanned from the end in chunks to avoid processing the full
    /// text when the references template is near the bottom of the page. Articles
    /// containing multiple references templates are not supported by this check.
    /// Comments occurring after the references template are ignored.
    /// </remarks>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>
    /// <see langword="true"/> when a reference is found after the references
    /// template; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool HasRefAfterReflist(string articleText)
    {
        if (!Variables.LangCode.Equals("en") || articleText.Length == 0)
        {
            return false;
        }

        int refstemplateindex = 0;
        int reflength = 0;
        int maxlen = Math.Min(articleText.Length, 1000);
        string articleTextoriginal = articleText;

        // Performance: {{reflist}} is normally near the end of the page, so scan
        // backward in chunks of up to 1000 characters before processing more text.
        for (int i = maxlen; i <= articleTextoriginal.Length; i += maxlen)
        {
            articleText =
                articleTextoriginal.Substring(
                    articleTextoriginal.Length - i,
                    i);

            foreach (Match m in WikiRegexes.ReferencesTemplate.Matches(articleText))
            {
                if (refstemplateindex > 0)
                {
                    // Multiple {{reflist}}-style templates are not supported by
                    // this check.
                    return false;
                }

                refstemplateindex = m.Index;
                reflength = m.Length;
            }

            articleText =
                articleText.Substring(
                    refstemplateindex + reflength);

            articleText =
                WikiRegexes.Comments.Replace(
                    articleText,
                    string.Empty);

            if (refstemplateindex > 0)
            {
                return Regex.IsMatch(
                    articleText,
                    WikiRegexes.ReferenceEnd);
            }
        }

        return false;
    }

    ///TODO: Determine if anything else uses this besides Alerts and if not consolidate this with Alerts logic
    /// <summary>
    /// Determines whether the references section contains bare external links.
    /// </summary>
    /// <remarks>
    /// A bare reference is an external URL appearing without descriptive link text.
    /// Only the references section is examined, ending at the external-links
    /// section when one follows it, or at the end of the article otherwise.
    /// </remarks>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>
    /// <see langword="true"/> when a bare external link is found in the references
    /// section; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool HasBareReferences(string articleText)
    {
        int referencesIndex =
            WikiRegexes.ReferencesHeader.Match(articleText).Index;

        if (referencesIndex < 2)
        {
            return false;
        }

        int externalLinksIndex =
            WikiRegexes.ExternalLinksHeader.Match(articleText).Index;

        // Extract the references section through the external-links section or
        // the end of the article, whichever comes first.
        string refsArea =
            externalLinksIndex > referencesIndex
                ? articleText.Substring(
                    referencesIndex,
                    externalLinksIndex - referencesIndex)
                : articleText.Substring(referencesIndex);

        return WikiRegexes.BareExternalLink.IsMatch(refsArea);
    }

    /// <summary>
    /// Returns the locations of bare external links in the references section.
    /// </summary>
    /// <remarks>
    /// Locations are zero-based offsets into the original article text.
    /// </remarks>
    public static Dictionary<int, int> GetBareReferenceLocations(string articleText)
    {
        Dictionary<int, int> locations = new();

        int referencesIndex =
            WikiRegexes.ReferencesHeader.Match(articleText).Index;

        if (referencesIndex < 2)
        {
            return locations;
        }

        int externalLinksIndex =
            WikiRegexes.ExternalLinksHeader.Match(articleText).Index;

        string refsArea =
            externalLinksIndex > referencesIndex
                ? articleText.Substring(
                    referencesIndex,
                    externalLinksIndex - referencesIndex)
                : articleText.Substring(referencesIndex);

        foreach (Match match in WikiRegexes.BareExternalLink.Matches(refsArea))
        {
            locations[referencesIndex + match.Index] = match.Length;
        }

        return locations;
    }

    /// <summary>
    /// Returns the locations of references appearing after the
    /// references-display template.
    /// </summary>
    /// <remarks>
    /// Locations are zero-based offsets into the original article text.
    /// </remarks>
    public static Dictionary<int, int> GetReferencesAfterReflistLocations(
        string articleText)
    {
        Dictionary<int, int> locations = new();

        // Preserve the existing alert detection rules.
        if (!HasRefAfterReflist(articleText))
        {
            return locations;
        }

        Match referencesTemplate =
            WikiRegexes.ReferencesTemplate.Match(articleText);

        if (!referencesTemplate.Success)
        {
            return locations;
        }

        int startIndex =
            referencesTemplate.Index + referencesTemplate.Length;

        foreach (Match match in WikiRegexes.Refs.Matches(
                     articleText.Substring(startIndex)))
        {
            int originalIndex = startIndex + match.Index;

            // Ignore references inside HTML comments.
            bool insideComment = WikiRegexes.Comments
                .Matches(articleText)
                .Cast<Match>()
                .Any(comment =>
                    originalIndex >= comment.Index &&
                    originalIndex < comment.Index + comment.Length);

            if (!insideComment)
            {
                locations[originalIndex] = match.Length;
            }
        }

        return locations;
    }
    #endregion

    /// <summary>
    /// Extracts user-talk template names from the supplied configuration text.
    /// </summary>
    /// <param name="text">
    /// The configuration text to parse.
    /// </param>
    /// <param name="userTalkTemplate">
    /// The regular expression used to locate template entries.
    /// </param>
    /// <returns>
    /// The extracted template names.
    /// </returns>
    public static List<string> ParseUserTalkTemplates(
        string text,
        Regex userTalkTemplate)
    {
        List<string> userTalkTemplates = new();

        foreach (Match match in
                 userTalkTemplate.Matches(text))
        {
            userTalkTemplates.Add(
                match.Groups[1].Value);
        }

        return userTalkTemplates;
    }

    /// <summary>
    /// Adds the specified category to article text and removes any
    /// Uncategorized maintenance template.
    /// </summary>
    /// <param name="articleText">
    /// The article text to update.
    /// </param>
    /// <param name="categoryName">
    /// The category page name to add.
    /// </param>
    /// <returns>
    /// The updated article text.
    /// </returns>
    public static string AddCategoryToArticleText(
        string articleText,
        string categoryName)
    {
        articleText +=
            "\r\n\r\n[[" +
            categoryName +
            "]]";

        // Remove any {{uncategorised}} tag now. The tagger still counts
        // categories based on the saved page revision.
        return WikiRegexes.Uncategorized.Replace(
            articleText,
            string.Empty);
    }

    /// <summary>
    /// Removes excess whitespace from article text while
    /// preserving protected wikitext regions.
    /// </summary>
    public static string RemoveExcessWhitespace(
        string articleText)
    {
        ArgumentNullException.ThrowIfNull(articleText);

        HideText hideText = new(false, true, true);

        string text = hideText.Hide(articleText);

        text = RemoveAllWhiteSpace(text);

        return hideText.AddBack(text);
    }
}