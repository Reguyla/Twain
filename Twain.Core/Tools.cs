/*
(C) 2007 Martin Richards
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

using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Windows.Forms;
using Twain.Core.API;
using Twain.Core.Networking;
using Twain.Core.Parse;
using Twain.Core.Plugin;
using Twain.Core.Versioning;

namespace Twain.Core;

/// <summary>
/// Provides various tools as static methods, such as getting the HTML of a page
/// </summary>
public static class Tools
{
    static Tools()
    {
        string OSVersionString =
            Environment.OSVersion.VersionString;

        string releaseVersion =
            ApplicationVersionInfo.ReleaseVersion;

        DefaultUserAgentString = string.Format(
            "Twain.Core/{0} ({1}; .NET CLR {2})",
            releaseVersion,
            OSVersionString,
            Environment.Version);

        // https://foundation.wikimedia.org/wiki/Policy:Wikimedia_Foundation_User-Agent_Policy
        AuthUserAgentString = string.Format(
            "Twain.Core/{0} (###) {1} .NET CLR/{2}",
            releaseVersion,
            Regex.Replace(
                OSVersionString,
                @"^(.*) ([\d\.]+)$",
                "$1/$2"),
            Environment.Version);
    }

    /// <summary>
    /// Gets the default user-agent string used for HTTP requests.
    /// </summary>
    public static string DefaultUserAgentString
    {
        get;
        private set;
    }

    /// <summary>
    /// Gets the user-agent string used for authenticated HTTP requests.
    /// </summary>
    public static string AuthUserAgentString
    {
        get;
        private set;
    }

    // Covered by ToolsTests.IsRedirect()
    /// <summary>
    /// Tests article to see if it is a redirect
    /// </summary>
    /// <param name="articleText">The article text</param>
    public static bool IsRedirect(string articleText)
    {
        return RedirectTarget(articleText).Length > 0;
    }

    // see Category:Templates_for_soft_redirects
    private static readonly Regex SoftRedirect = NestedTemplateRegex(new[] { "Soft redirect", "SoftRedirect", "Soft Redirect", "Softredirect", "Softredir", "Soft link", "Soft redir", "Soft", "Category redirect", "Commons category redirect", "Deprecated shortcut", "Interwiki redirect", "Userrename", "Wikisource redirect", "Double soft redirect" });

    /// <summary>
    /// Tests article to see if it is a redirect OR a soft redirect using {{soft redirect}}
    /// </summary>
    /// <param name="articleText">The article text</param>
    public static bool IsRedirectOrSoftRedirect(string articleText)
    {
        return RedirectTarget(articleText).Length > 0 || SoftRedirect.IsMatch(articleText);
    }

    // Covered by ToolsTests.RedirectTarget()
    /// <summary>
    /// Gets the target of the redirect
    /// </summary>
    /// <param name="articleText">The text of the article</param>
    public static string RedirectTarget(string articleText)
    {
        Match m = WikiRegexes.Redirect.Match(WikiRegexes.UnformattedText.Replace(FirstChars(articleText, 512), ""));
        return WikiDecode(m.Groups[1].Value).Trim();
    }

    // Covered by ToolsTests.IsWikimediaProject()
    /// <summary>
    /// Returns true if given project belongs to Wikimedia
    /// </summary>
    public static bool IsWikimediaProject(ProjectEnum p)
    {
        return (p != ProjectEnum.custom && p != ProjectEnum.wikia);
    }

    /// <summary>
    /// Characters that are not permitted in valid wiki page titles.
    /// </summary>
    private static readonly char[] InvalidChars =
    {'[', ']', '{', '}', '|', '<', '>', '#'};

    // Covered by ToolsTests.IsValidTitle()
    /// <summary>
    /// Tests article title to see if it is valid
    /// </summary>
    /// <param name="articleTitle">The title.</param>
    public static bool IsValidTitle(string articleTitle)
    {
        articleTitle = WikiDecode(articleTitle).Trim();

        if (articleTitle.Length == 0 || articleTitle.IndexOfAny(InvalidChars) >= 0)
            return false;

        articleTitle = Parsers.CanonicalizeTitleAggressively(articleTitle);
        articleTitle = RemoveNamespaceString(articleTitle);
        return articleTitle.Length > 0 && !articleTitle.StartsWith(":");
    }

    // Covered by ToolsTests.RemoveInvalidChars()
    /// <summary>
    /// Removes Invalid Characters from an Article articleTitle
    /// </summary>
    /// <param name="articleTitle">Article Title</param>
    /// <returns>Article articleTitle with no invalid characters</returns>
    public static string RemoveInvalidChars(string articleTitle)
    {
        int pos;
        while ((pos = articleTitle.IndexOfAny(InvalidChars)) >= 0)
            articleTitle = articleTitle.Remove(pos, 1);

        return articleTitle;
    }

    // Covered by ToolsTests.StripNamespaceColon()
    /// <summary>
    /// Strips trailing colon from a namespace name, e.g. "User:" -> "User"
    /// </summary>
    /// <param name="ns">Namespace string to process</param>
    public static string StripNamespaceColon(string ns)
    {
        return ns.TrimEnd(':');
    }

    // Covered by ToolsTests.RegexMatchCount()
    /// <summary>
    /// Get the number of times the regex matches the input string
    /// </summary>
    /// <param name="regex">String to become a regex</param>
    /// <param name="input">Input string to search for matches</param>
    /// <returns>No. of Matches</returns>
    public static int RegexMatchCount(string regex, string input)
    {
        return RegexMatchCount(new Regex(regex), input);
    }

    // Covered by ToolsTests.RegexMatchCount()
    /// <summary>
    /// Get the number of times the regex matches the input string
    /// </summary>
    /// <param name="regex">Regex to try and match input against</param>
    /// <param name="input">Input string to search for matches</param>
    /// <param name="opts">Regex Options</param>
    /// <returns>No. of Matches</returns>
    public static int RegexMatchCount(string regex, string input, RegexOptions opts)
    {
        return RegexMatchCount(new Regex(regex, opts), input);
    }

    // Covered by ToolsTests.RegexMatchCount()
    /// <summary>
    /// Get the number of times the regex matches the input string
    /// </summary>
    /// <param name="regex">Regex to try and match input against</param>
    /// <param name="input">Input string to search for matches</param>
    /// <returns>No. of Matches</returns>
    public static int RegexMatchCount(Regex regex, string input)
    {
        return regex.Matches(input).Count;
    }

    /// <summary>
    /// Matches a name in the form "Person of Place", optionally including a
    /// Roman-numeral ordinal after the person's name.
    /// </summary>
    private static readonly Regex PersonOfPlace =
        new(
            @"^(?<person>\w+( +\w+)*?)(?<ordinal> [IXV]+)? of (?<place>(\w+ *)+)(?<![IVX]+)$",
            RegexOptions.Compiled);

    /// <summary>
    /// Matches text containing only word characters and spaces.
    /// </summary>
    private static readonly Regex WordsOnly =
        new(@"^[\w ]+$");

    // Covered by HumanCatKeyTests
    /// <summary>
    /// Returns Category key from article name e.g. "David Smith" returns "Smith, David".
    /// special case: "John Doe, Jr." turns into "Doe, Jonn Jr."
    /// https://en.wikipedia.org/wiki/Wikipedia:Categorization_of_people
    /// </summary>
    public static string MakeHumanCatKey(string name, string articletext)
    {
        name = RemoveNamespaceString(Regex.Replace(CleanSortKey(name), @"\(.*?\)$", "").Replace("'", "").Trim()).Trim();

        string origName = name;

        // ukwiki uses "Lastname Firstname Patronymic" convention, nothing more is needed
        // if page has {{Chinese name}} etc. then family name is already first
        if (!name.Contains(" ") || Variables.LangCode.Equals("uk") || WikiRegexes.SurnameClarificationTemplates.IsMatch(articletext))
            return FixupDefaultSort(origName);

        string suffix = "", presuffix = " ";
        int pos = name.IndexOf(',');

        // ruwiki has "Lastname, Firstname Patronymic" convention
        if (pos >= 0 && !Variables.LangCode.Equals("ru"))
        {
            suffix = name.Substring(pos + 1).Trim();
            presuffix = ", ";
            name = name.Substring(0, pos).Trim();
        }

        // https://en.wikipedia.org/wiki/Wikipedia_talk:AutoWikiBrowser/Bugs/Archive_11#Arabic_names
        // Arabic names etc. use "Full Name" format
        // find the most common of these names and use that format for them
        if (Regex.IsMatch(origName, @"(\b(Abd[au]ll?ah?|Ahmed|Mustaq|Merza|Kandah[a-z]*|Mohabet|Nasrat|Nazargul|Yasi[mn]|Husayn|Akram|M[ou]hamm?[ae]d\w*|Abd[eu]l|Razzaq|Adil|Anwar|Fahed|Habi[bdr]|Hafiz|Jawad|Hassan|Ibr[ao]him|Khal[ei]d|Karam|Majid|Mustafa|Rash[ie]d|Yusef|[Bb]in|Nasir|Aziz|Rahim|Kareem|Abu|Aminullah|Fahd|Fawaz|Ahmad|Rahman|Hasan|Nassar|A(?:zz|s)am|Jam[ai]l|Tariqe?|Yussef|Said|Wass?im|Wazir|Tarek|Umran|Mahmoud|Malik|Shoaib|Hizani|Abib|Raza|Salim|Iqbal|Saleh|Hajj|Brahim|Zahir|Wasm|Yo?usef|Yunis|Zakim|Shah|Yasser|Samil|Akh[dk]ar|Haji|Uthman|Khadr|Asiri|Rajab|Shakouri|Ishmurat|Anazi|Nahdi|Zaheed|Ramzi|Rasul|Muktar|Muhassen|Radhi|Rafat|Kadir|Zaman|Karim|Awal|Mahmud|Mohammon|Husein|Airat|Alawi|Ullah|Sayaf|Henali|Ismael|Salih|Mahnut|Faha|Hammad|Hozaifa|Ravil|Jehan|Abdah|Djamel|Sabir|Ruhani|Hisham|Rehman|Mesut|Mehdi|Lakhdar|Mourad|Fazal[a-z]*|Mukit|Jalil|Rustam|Jumm?a|Omar Ali)\b|(?:[bdfmtnrz]ullah|alludin|[hm]atulla|r[ao]llah|harudin|millah)\b|\b(?:Abd[aeu][lr]|Nazur| Al[- ][A-Z]| al-[A-Z]))"))
            return FixupDefaultSort(origName);

        // Person of Place --> Person Of Place, WP:NAMESORT
        // WordsOnly regex check to avoid backtracking issue
        if (WordsOnly.IsMatch(origName) && PersonOfPlace.IsMatch(origName))
        {
            origName = PersonOfPlace.Replace(origName,
                m =>
                    m.Groups["person"].Value +
                    (m.Groups["ordinal"].Length > 0 ? " " + RomanToInt(m.Groups["ordinal"].Value) : "") + " of " +
                    m.Groups["place"].Value
            );
            return FixupDefaultSort(origName);
        }

        int intLast = name.LastIndexOf(" ", StringComparison.Ordinal) + 1;
        string lastName = name.Substring(intLast).Trim();
        if (name.Length > 0)
            name = name.Remove(intLast).Trim();

        if (IsRomanNumber(lastName) || Regex.IsMatch(lastName, @"^[SJsj]n?r\.$"))
        {
            if (name.Contains(" "))
            {
                suffix += lastName; // and don't want extra comma before suffix so leave presuffix as only a space
                intLast = name.LastIndexOf(" ", StringComparison.Ordinal) + 1;
                lastName = name.Substring(intLast);
                name = name.Remove(intLast).Trim();
            }
            else
            {
                // We have something like "Peter" "II" "King of Spain" (first/last/suffix), so return what we started with
                // OR We have "Fred" "II", we don't want to return "II, Fred" so we must return "Fred II"
                return FixupDefaultSort(origName);
            }
        }

        name = (lastName + ", " + (name.Length > 0 ? name + presuffix : "") + suffix).Trim(" ,".ToCharArray());

        // set correct casing
        return FixupDefaultSort(name);
    }

    /// <summary>
    /// Converts Roman numerals in the range I to CCCCXCIX to Arabic number
    /// </summary>
    /// <param name="Roman">Roman numerals</param>
    /// <returns>Arabic number as string with leading zero for 1–9</returns>
    public static string RomanToInt(string Roman)
    {
        int converted = 0;

        if (Roman.Contains("IX"))
        {
            converted += 9;
            Roman = Roman.Replace("IX", "");
        }

        if (Roman.Contains("IV"))
        {
            converted += 4;
            Roman = Roman.Replace("IV", "");
        }

        if (Roman.Contains("XL"))
        {
            converted += 40;
            Roman = Roman.Replace("XL", "");
        }
        if (Roman.Contains("XC"))
        {
            converted += 90;
            Roman = Roman.Replace("XC", "");
        }

        converted += (Regex.Matches(Roman, "C").Count * 100);
        converted += (Regex.Matches(Roman, "L").Count * 50);
        converted += (Regex.Matches(Roman, "X").Count * 10);
        converted += (Regex.Matches(Roman, "V").Count * 5);
        converted += Regex.Matches(Roman, "I").Count;

        string convertedString = converted.ToString();
        if (converted < 10)
            convertedString = 0 + convertedString;

        return convertedString;
    }

    // Covered by ToolsTests.RemoveNamespaceString()
    /// <summary>
    /// Returns a string with the namespace removed
    /// </summary>
    /// <returns></returns>
    public static string RemoveNamespaceString(string title)
    {
        if (Namespace.IsMainSpace(title))
            return title;

        int pos = title.IndexOf(':');
        return pos < 0 ? title : title.Substring(pos + 1).Trim();
    }

    // Covered by ToolsTests.GetNamespaceString()
    /// <summary>
    /// Returns a string just including the namespace of the article
    /// </summary>
    /// <returns></returns>
    public static string GetNamespaceString(string title)
    {
        return GetNamespaceString(new Article(title));
    }

    // Covered by ToolsTests.GetNamespaceString()
    /// <summary>
    ///
    /// </summary>
    /// <param name="a"></param>
    /// <returns></returns>
    public static string GetNamespaceString(Article a)
    {
        int ns = a.NameSpaceKey;
        return (ns == 0) ? "" : Variables.Namespaces[ns].Replace(":", "");
    }

    // Covered by ToolsTests.BasePageName()
    /// <summary>
    /// Works like MediaWiki's {{BASEPAGENAME}} by retrieving page's parent name
    /// </summary>
    /// <param name="title">Title to process</param>
    /// <returns>For input like "Namespace:Foo/Bar/Boz", returns "Foo"</returns>
    public static string BasePageName(string title)
    {
        title = RemoveNamespaceString(title);
        int i = title.IndexOf('/');
        return (i < 0) ? title : title.Substring(0, i);
    }

    // Covered by ToolsTests.SubPageName()
    /// <summary>
    ///
    /// </summary>
    /// <param name="title"></param>
    /// <returns></returns>
    public static string SubPageName(string title)
    {
        title = RemoveNamespaceString(title);

        int i = title.LastIndexOf('/');
        return (i < 0) ? title : title.Substring(i + 1);
    }

    // Covered by ToolsTests.RomanNumbers()
    /// <summary>
    /// checks if given string represents a small Roman number
    /// </summary>
    public static bool IsRomanNumber(string s)
    {
        if (string.IsNullOrEmpty(s) || s.Length > 9)
            return false;
        foreach (char c in s)
        {
            if (c != 'I' && c != 'V' && c != 'X' && c != 'L' && c != 'C')
                return false;
        }
        return true;
    }

    /// <summary>
    /// Gets the HTML from the given web address.
    /// </summary>
    /// <param name="url">The URL of the webpage.</param>
    /// <returns>The HTML.</returns>
    public static string GetHTML(string url)
    {
        return GetHTML(url, Encoding.UTF8);
    }

    /// <summary>
    /// Gets the HTML from the given web address.
    /// </summary>
    /// <param name="url">The URL of the webpage.</param>
    /// <param name="enc">The encoding to use.</param>
    /// <returns>The HTML.</returns>
    public static string GetHTML(string url, Encoding enc)
    {
        return GetHTML(url, enc, out _);
    }

    /// <summary>
    /// Legacy API to get the HTML from the given web address without authentication
    /// </summary>
    /// <param name="url"></param>
    /// <param name="enc"></param>
    /// <param name="responseURL"></param>
    /// <returns>The HTML.</returns>
    public static string GetHTML(string url, Encoding enc, out string responseURL)
    {
        return GetHTML(url, enc, out responseURL, null);
    }

    /// <summary>
    /// Gets the HTML from the given web address.
    /// </summary>
    /// <param name="url">The URL of the webpage.</param>
    /// <param name="enc">The encoding to use.</param>
    /// <param name="responseURL">The resolved URL of the webpage.</param>
    /// <param name="awb">Optional AWB instance used for authenticated requests.</param>
    /// <returns>The HTML.</returns>
    public static string GetHTML(
        string url,
        Encoding enc,
        out string responseURL,
        IAutoWikiBrowser awb)
    {
        return AwbHttpClient.GetString(
            url,
            enc,
            out responseURL,
            awb);
    }

    /// <summary>
    /// Downloads and parses a JSON object from the specified URL.
    /// </summary>
    /// <param name="url">
    /// The URL to retrieve.
    /// </param>
    /// <returns>
    /// The parsed JSON object.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The response did not contain usable JSON content.
    /// </exception>
    /// <exception cref="JsonException">
    /// The response did not contain valid JSON or did not contain a JSON object.
    /// </exception>
    public static JsonObject GetJObjectFromUrl(string url)
    {
        return GetJObjectFromText(
            GetHTML(url));
    }

    /// <summary>
    /// Parses JSON text as an object using a bounded maximum depth.
    /// </summary>
    /// <param name="text">
    /// The JSON text to parse.
    /// </param>
    /// <returns>
    /// The parsed JSON object.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The supplied text is empty.
    /// </exception>
    /// <exception cref="JsonException">
    /// The supplied text is not valid JSON or does not contain a JSON object.
    /// </exception>
    public static JsonObject GetJObjectFromText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException(
                "JSON text cannot be empty.",
                nameof(text));
        }

        JsonNode? node =
            JsonNode.Parse(
                text,
                documentOptions:
                    new JsonDocumentOptions
                    {
                        MaxDepth = 32
                    });

        if (node is not JsonObject jsonObject)
        {
            throw new JsonException(
                "JSON text must contain an object.");
        }

        return jsonObject;
    }

    // Covered by ToolsTests.CaseInsensitiveStringCompare()
    /// <summary>
    /// Case-Insensitive String Comparison
    /// </summary>
    /// <param name="one">First String</param>
    /// <param name="two">Second String</param>
    /// <returns>If the strings are equal</returns>
    public static bool CaseInsensitiveStringCompare(string one, string two)
    {
        return String.Compare(one, two, StringComparison.OrdinalIgnoreCase) == 0;
    }

    // Partially Covered by ToolsTests.FirstLetterCaseInsensitive()
    /// <summary>
    /// Returns a regex case insensitive version of a string for the first letter only e.g. "Category" returns "[Cc]ategory"
    /// </summary>
    public static string FirstLetterCaseInsensitive(string input)
    {
        if (!string.IsNullOrEmpty(input) && char.IsLetter(input[0]) &&
            (char.ToUpper(input[0]) != char.ToLower(input[0])))
        {
            input = input.Trim();
            // escaping breaks many places that already escape their data
            return "[" + char.ToUpper(input[0]) + char.ToLower(input[0]) + "]" + input.Remove(0, 1);
        }

        return input;
    }

    // Covered by ToolsTests.AllCaseInsensitive()
    /// <summary>
    /// Returns a regex case insensitive version of an entire string e.g. "Category" returns "[Cc][Aa][Tt][Ee][Gg][Oo][Rr][Yy]"
    /// </summary>
    public static string AllCaseInsensitive(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        input = input.Trim();
        StringBuilder builder = new();
        for (int i = 0; i <= input.Length - 1; i++)
        {
            if (char.IsLetter(input[i]))
                builder.Append("[" + char.ToUpper(input[i]) + char.ToLower(input[i]) + "]");
            else
                builder.Append(input[i]);
        }
        return builder.ToString();
    }

    /// <summary>
    /// Applies the key words "%%title%%" etc.
    /// https://meta.wikimedia.org/wiki/Help:Magic_words
    /// </summary>
    public static string ApplyKeyWords(string title, string text)
    {
        return ApplyKeyWords(title, text, false);
    }

    // Covered by ToolsTests.ApplyKeyWords()
    /// <summary>
    /// Applies the key words "%%title%%" etc.
    /// https://meta.wikimedia.org/wiki/Help:Magic_words
    /// </summary>
    public static string ApplyKeyWords(string title, string text, bool escape)
    {
        if (!string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(title) && text.Contains("%%"))
        {
            string titleEncoded = WikiEncode(title);

            text = text.Replace("%%title%%", escape ? Regex.Escape(title) : title);
            text = text.Replace("%%titlee%%", titleEncoded);
            text = text.Replace("%%fullpagename%%", escape ? Regex.Escape(title) : title);
            text = text.Replace("%%fullpagenamee%%", titleEncoded);
            text = text.Replace("%%key%%", MakeHumanCatKey(title, text));

            string titleNoNamespace = RemoveNamespaceString(title);
            string basePageName = BasePageName(title);
            string subPageName = SubPageName(title);
            string theNamespace = GetNamespaceString(title);

            text = text.Replace("%%pagename%%", escape ? Regex.Escape(titleNoNamespace) : titleNoNamespace);
            text = text.Replace("%%pagenamee%%", WikiEncode(titleNoNamespace));

            text = text.Replace("%%basepagename%%", escape ? Regex.Escape(basePageName) : basePageName);
            text = text.Replace("%%basepagenamee%%", WikiEncode(basePageName));

            text = text.Replace("%%namespace%%", theNamespace);
            text = text.Replace("%%namespacee%%", WikiEncode(theNamespace));

            text = text.Replace("%%subpagename%%", subPageName);
            text = text.Replace("%%subpagenamee%%", WikiEncode(subPageName));

            // we need to use project's names, not user's
            // text = text.Replace("{{CURRENTDAY}}", DateTime.Now.Day.ToString());
            // text = text.Replace("{{CURRENTMONTHNAME}}", DateTime.Now.ToString("MMM"));
            // text = text.Replace("{{CURRENTYEAR}}", DateTime.Now.Year.ToString());

            text = text.Replace("%%server%%", Variables.URL);
            text = text.Replace("%%scriptpath%%", Variables.ScriptPath);
            text = text.Replace("%%servername%%", ServerName(Variables.URL));
        }

        return text;
    }

    // Covered by ToolsTests.TurnFirstToUpper()
    /// <summary>
    /// Returns version of the string with first character in upper case but not on wikis that have $wgCapitalLinks = false
    /// </summary>
    public static string TurnFirstToUpper(string input)
    {
        if (!Variables.CapitalizeFirstLetter)
            return input;

        return TurnFirstToUpperNoProjectCheck(input);
    }

    // Covered by ToolsTests.TurnFirstToUpper()
    /// <summary>
    /// Returns version of the string with first character in upper case
    /// </summary>
    public static string TurnFirstToUpperNoProjectCheck(string input)
    {
        return string.IsNullOrEmpty(input)
            ? ""
            : char.ToUpper(input[0]) + input.Remove(0, 1);
    }

    // Covered by ToolsTests.TurnFirstToLower()
    /// <summary>
    /// Returns version of the string with first character in lower case
    /// </summary>
    public static string TurnFirstToLower(string input)
    {
        return (string.IsNullOrEmpty(input)) ? "" : (char.ToLower(input[0]) + input.Remove(0, 1));
    }

    /// <summary>
    /// English (United Kingdom) culture used for culture-specific text operations.
    /// </summary>
    private static readonly CultureInfo EnglishCulture =
        new("en-GB");

    /// <summary>
    /// Text information associated with <see cref="EnglishCulture"/>.
    /// </summary>
    private static readonly TextInfo EnglishCultureTextInfo =
        EnglishCulture.TextInfo;

    /// <summary>
    /// Returns the trimmed input string in Title Case if:
    /// string all upper case
    /// string all lower case
    /// Otherwise returns lower/mixed case words in Title Case and UPPER case in UPPER
    /// </summary>
    /// <param name="text">the input text</param>
    /// <returns>the text in Title Case</returns>
    public static string TitleCaseEN(string text)
    {
        if (text.ToUpper().Equals(text))
            text = text.ToLower();

        return (EnglishCultureTextInfo.ToTitleCase(text.Trim()));
    }

    /// <summary>
    /// Prepends a newline to the string, only if string not empty
    /// </summary>
    /// <param name="s">The input string</param>
    /// <returns>The input string with newline prepended</returns>
    public static string Newline(string s)
    {
        return Newline(s, 1);
    }

    /// <summary>
    /// Prepends the specified number of newlines to the string, only if string not empty
    /// </summary>
    /// <param name="s">Input string</param>
    /// <param name="n">Number of newlines to prepend</param>
    /// <returns>(n x newlines) + Input string</returns>
    public static string Newline(string s, int n)
    {
        if (s.Length == 0)
            return s;

        StringBuilder sb = new StringBuilder(s);

        for (int i = 0; i < n; i++)
            sb.Insert(0, "\r\n");

        return sb.ToString();
    }

    /// <summary>
    /// Matches wiki table markup for exclusion from word-count calculations.
    /// </summary>
    private static readonly Regex RegexWordCountTable =
        new(
            @"\{\|.*?\|\}",
            RegexOptions.Compiled | RegexOptions.Singleline);

    /// <summary>
    /// Counts the words in the specified text.
    /// </summary>
    /// <param name="text">
    /// The text whose words should be counted.
    /// </param>
    /// <returns>
    /// The number of words found in <paramref name="text"/>.
    /// </returns>
    /// <remarks>
    /// This overload uses the default maximum word-count limit.
    /// </remarks>
    public static int WordCount(string text)
    {
        return WordCount(
            text,
            999999);
    }

    // Covered by ToolsTests.WordCount()
    /// <summary>
    /// Returns word count of the string
    /// </summary>
    public static int WordCount(string text, int limit)
    {
        text = RegexWordCountTable.Replace(text, "");
        text = WikiRegexes.NestedTemplates.Replace(text, " ");
        text = WikiRegexes.Comments.Replace(text, "");

        int words = 0;
        int i = 0;

        while (i < text.Length)
        {
            if (!char.IsLetterOrDigit(text[i]))
            {
                do
                    i++;
                while (i < text.Length && !char.IsLetterOrDigit(text[i]));
            }
            else
            {
                words++;
                do
                {
                    i++;
                } while (i < text.Length && char.IsLetterOrDigit(text[i]));

                if (words == limit)
                    return words;
            }
        }

        return words;
    }

    // Covered by ToolsTests.InterwikiCount
    /// <summary>
    /// Returns number of interwiki links in the text
    /// </summary>
    public static int InterwikiCount(string text)
    {
        // Performance: faster to get all wikilinks and filter on interwiki matches than simply run the regex on the whole article text
        List<string> allWikiLinks = Parsers.GetAllWikiLinks(text).FindAll(l => l.Contains(":"));
        return allWikiLinks.Count(s => SiteMatrix.Languages.Contains(WikiRegexes.PossibleInterwikis.Match(s + "]]").Groups[1].Value.ToLower()));
    }

    /// <summary>
    /// Matches templates that can generate wikilinks in their rendered output.
    /// </summary>
    private static readonly Regex TemplatesGeneratingWikilinks =
        NestedTemplateRegex(
            new[]
            {
            "flagIOC",
            "speciesbox",
            "automatic taxobox"
            });

    // Covered by ToolsTests.LinkCountTests
    /// <summary>
    /// Returns the number of mainspace wikilinks i.e. [[links]] in the string, capped at the input limit
    /// </summary>
    public static int LinkCount(string text, int limit)
    {
        int res = 0;

        if (Parsers.TemplateExists(Parsers.GetAllTemplates(text), TemplatesGeneratingWikilinks))
        {
            res = TemplatesGeneratingWikilinks.Matches(text).Count;

            if (res >= limit)
                return limit;
        }

        List<string> allWikiLinks = Parsers.GetAllWikiLinks(text);

        // extract link target by substring to pipe if present, and trim square brackets
        allWikiLinks = allWikiLinks.Select(l => (l.Contains('|') ? l.Substring(0, l.IndexOf('|')) : l).Trim("[]".ToCharArray())).ToList();

        // Performance: group & count the links by target so we only derive namespace once per repeated links
        Dictionary<string, int> LinksGrouped = allWikiLinks.GroupBy(x => x).ToDictionary(x => x.Key, y => y.Count());

        // count only mainspace links, not image/category/interwiki/template links
        res += LinksGrouped.Where(l => Namespace.IsMainSpace(l.Key)).Sum(x => x.Value);

        if (res >= limit)
            return limit;

        return res;
    }

    // Covered by ToolsTests.LinkCountTests
    /// <summary>
    /// Returns the number of mainspace wikilinks i.e. [[links]] in the string
    /// </summary>
    public static int LinkCount(string text)
    {
        return LinkCount(text, 9999999);
    }

    /// <summary>
    /// Counts the number of dates of International/American/ISO format in the text
    /// </summary>
    /// <returns>The count per date type</returns>
    /// <param name="text">Text</param>
    public static Dictionary<Parsers.DateLocale, int> DatesCount(string text)
    {
        // Performance: split article to list and filter down to items containing numbers, faster than running each regex on whole text
        List<string> possibleDates = text.Split("|=\r\n()".ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();

        possibleDates = possibleDates.FindAll(d => d.Length > 4 && d.IndexOfAny("123456789".ToCharArray()) > -1);

        int iso = possibleDates.Select(d => WikiRegexes.ISODatesQuick.Matches(d).Count).Sum();
        int international = possibleDates.Select(d => WikiRegexes.DayMonth.Matches(d).Count).Sum();
        int american = possibleDates.Select(d => WikiRegexes.MonthDay.Matches(d).Count).Sum();

        Dictionary<Parsers.DateLocale, int> results = new Dictionary<Parsers.DateLocale, int>
            {
                {Parsers.DateLocale.ISO, iso},
                {Parsers.DateLocale.International, international},
                {Parsers.DateLocale.American, american}
            };

        return results;
    }

    /// <summary>
    /// Returns a sorted list of duplicate wikilinks in the input text (links converted to first letter upper) in format: name (count)
    /// </summary>
    public static List<string> DuplicateWikiLinks(string text)
    {
        List<string> allWikiLinks = Parsers.GetAllWikiLinks(text);

        // If any links in commented out text etc. need to ignore these
        // For performance, extract all unformatted text, then extract links from these and remove from list of all links
        List<string> allUnformattedText = (from Match m in WikiRegexes.UnformattedText.Matches(text)
                                           select m.Value).ToList();

        List<string> linksInUnformattedText =
            (from Match m in WikiRegexes.SimpleWikiLink.Matches(string.Join(" ", allUnformattedText.ToArray()))
             select m.Value).ToList();

        foreach (string l in linksInUnformattedText)
            allWikiLinks.Remove(l);

        // Make first character uppercase so that [[proton]] and [[Proton]] are marked as duplicate
        allWikiLinks = allWikiLinks.Select(l =>
            Tools.TurnFirstToUpper(
                (l.Contains('|') ? l.Substring(0, l.IndexOf('|')) : l).Trim("[] ".ToCharArray()))).ToList();

        // Take all links found and generate dictionary of link name and count for those with more than one link
        Dictionary<string, int> dupeLinks = allWikiLinks.GroupBy(x => x).Where(g => g.Count() > 1)
            .ToDictionary(x => x.Key, y => y.Count());

        // create list of "Name (count)" from Dictionary
        // don't count wikilinked dates or targetless links as duplicate links
        List<string> dupeWikiLinks = dupeLinks
            .Where(x => x.Key.Length > 0 && !WikiRegexes.Dates.IsMatch(x.Key) && !WikiRegexes.Dates2.IsMatch(x.Key))
            .Select(x => x.Key + @" (" + x.Value + @")").ToList();

        // ensure list is sorted
        dupeWikiLinks.Sort();

        return dupeWikiLinks;
    }

    /// <summary>
    /// Returns the original text positions and lengths of wikilinks
    /// pointing to a duplicated target.
    /// </summary>
    public static Dictionary<int, int> GetDuplicateWikiLinkLocations(
        string text,
        string target)
    {
        Dictionary<int, int> locations = new();

        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(target))
            return locations;

        // Use the existing detection logic to confirm that the
        // requested target is actually duplicated.
        if (!DuplicateWikiLinks(text).Any(entry =>
                entry.StartsWith(target + " (", StringComparison.Ordinal)))
            return locations;

        // Identify regions that must not contribute to link detection.
        List<Match> excludedRegions = WikiRegexes.UnformattedText
            .Matches(text)
            .Cast<Match>()
            .ToList();

        foreach (Match match in WikiRegexes.SimpleWikiLink.Matches(text))
        {
            // Ignore links inside comments and other unformatted regions.
            if (excludedRegions.Any(region =>
                    match.Index >= region.Index &&
                    match.Index < region.Index + region.Length))
                continue;

            string linkTarget = match.Value;

            // Remove brackets and any piped display text.
            int pipeIndex = linkTarget.IndexOf('|');

            if (pipeIndex >= 0)
                linkTarget = linkTarget.Substring(0, pipeIndex);

            linkTarget = TurnFirstToUpper(
                linkTarget.Trim("[] ".ToCharArray()));

            if (!string.Equals(
                    linkTarget,
                    target,
                    StringComparison.Ordinal))
                continue;

            locations.Add(match.Index, match.Length);
        }

        return locations;
    }

    // Covered by ToolsTests.RemoveSyntax
    /// <summary>
    /// Removes underscores and wiki syntax from links
    /// </summary>
    public static string RemoveSyntax(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        text = text.Trim();

        if (string.IsNullOrEmpty(text))
            return text;

        if (text[0] == '#' || text[0] == '*')
            text = text.Substring(1);

        text = text.Replace("_", " ").Trim();
        text = text.Trim('[', ']');
        text = text.Replace(@"&amp;", @"&");
        text = text.Replace(@"&quot;", @"""");
        text = text.Replace(@"�", "");

        return text.TrimStart(':').Trim();
    }

    /// <summary>
    /// Returns the value of an HTML meta tag
    /// </summary>
    /// <param name="pagesource">page source HTML</param>
    /// <param name="metaname">meta content name</param>
    /// <returns>The meta tag value</returns>
    public static string GetMetaContentValue(string pagesource, string metaname)
    {
        if (pagesource.Length == 0 || metaname.Length == 0)
            return string.Empty;

        pagesource = pagesource.Replace("data-meta-updatable", "");
        pagesource = pagesource.Replace(@"data-ephemeral=""true""", "");
        pagesource = pagesource.Replace(@"data-react-helmet=""true""", "");
        pagesource = Regex.Replace(pagesource, @"< *meta id *= *""[^""]+""", "<meta ");
        pagesource = Regex.Replace(pagesource, @"\bng\-attr\-content *= *""{{[^""]+}}""", "");

        Regex metaContent = new Regex(@"< *meta +(?:xmlns=""http://www\.w3\.org/1999/xhtml"" +)?(?:name|property|itemprop) *= *(?:""|')" + Regex.Escape(metaname) + @"(?:""|')[^<>/]+content *= *(?:""|')([^""<>]+?)(?:""|') */? *>", RegexOptions.IgnoreCase);
        Regex metaContent2 = new Regex(@"< *meta +(?:xmlns=""http://www\.w3\.org/1999/xhtml"" +)?[^<>/]*content *= *(?:""|')([^""<>]+?)(?:""|') *(?:name|property) *= *(?:""|')" + Regex.Escape(metaname) + @"(?:""|') */? *>", RegexOptions.IgnoreCase);

        if (metaContent.IsMatch(pagesource))
            return metaContent.Match(pagesource).Groups[1].Value.Trim();

        return metaContent2.Match(pagesource).Groups[1].Value.Trim();
    }

    // Covered by ToolsTests.SplitToSections()
    /// <summary>
    /// Splits wikitext to sections based on any level wiki heading. Includes zeroth section
    /// </summary>
    /// <param name="articleText">Page text</param>
    /// <returns>Array of strings, each represents a section with its heading (if any)</returns>
    public static string[] SplitToSections(string articleText)
    {
        List<string> sections = new();

        int lastmatchpos = 0;
        foreach (Match m in WikiRegexes.Headings.Matches(articleText))
        {
            if (m.Index > 0) // Don't add empty first section if page starts with heading
                sections.Add(articleText.Substring(lastmatchpos, m.Index - lastmatchpos));
            lastmatchpos = m.Index;
        }

        // Add text of final section, plus extra newline at end
        sections.Add(articleText.Substring(lastmatchpos) + "\r\n");

        return sections.ToArray();
    }

    /// <summary>
    /// Matches a level-two wiki heading at the beginning of a line.
    /// </summary>
    private static readonly Regex HeadingStart =
        new(
            @"^==",
            RegexOptions.Multiline);

    /// <summary>
    /// Matches the first section of an article, if the article has sections, else the whole article
    /// </summary>
    public static string GetZerothSection(string articleText)
    {
        Match m = HeadingStart.Match(articleText);

        if (m.Success)
            return articleText.Substring(0, m.Index);

        return articleText;
    }

    /// <summary>
    /// returns how much of the given text starts with only items matched by the given regex, allowing for whitespace only
    /// E.g. whether a portion of text starts only with one or more wiki templates
    /// </summary>
    /// <param name="text">Article text or section to check</param>
    /// <param name="items">Regex to match one or more items e.g. wiki templates</param>
    /// <param name="allowHeading">Whether to also allow text to start with a heading then only the matched items</param>
    /// <returns>Length</returns>
    public static int HowMuchStartsWith(string text, Regex items, bool allowHeading)
    {
        int heading = 0;

        if (allowHeading)
        {
            Match m = WikiRegexes.Headings.Match(text);

            if (m.Index == 0)
            {
                text = WikiRegexes.Headings.Replace(text, "", 1);
                heading = m.Length;
            }
        }

        MatchCollection mc = items.Matches(text);

        if (mc.Count == 0)
            return 0;

        string replaced = ReplaceWithSpaces(text, mc).TrimStart();

        return (text.Length - replaced.Length + heading);
    }

    // Covered by ToolsTests.RemoveMatches()
    /// <summary>
    /// Removes every matched pattern. To be used only if MatchCollection is needed for something else,
    /// otherwise Regex.Replace(foo, "") will be faster
    /// </summary>
    /// <param name="str">String to process</param>
    /// <param name="matches">Matches of a regex on this string</param>
    public static string RemoveMatches(string str, MatchCollection matches)
    {
        if (matches.Count == 0) return str;

        StringBuilder sb = new StringBuilder(str);

        for (int i = matches.Count - 1; i >= 0; i--)
        {
            sb.Remove(matches[i].Index, matches[i].Value.Length);
        }

        return sb.ToString();
    }

    // Not Covered
    /// <summary>
    /// Removes every matched pattern. To be used only if MatchCollection is needed for something else,
    /// otherwise Regex.Replace(foo, "") will be faster
    /// </summary>
    /// <param name="str">String to process</param>
    /// <param name="matches">List of matches of a regex on this string</param>
    public static string RemoveMatches(string str, IList<Match> matches)
    {
        if (matches.Count == 0) return str;

        StringBuilder sb = new StringBuilder(str);

        for (int i = matches.Count - 1; i >= 0; i--)
        {
            sb.Remove(matches[i].Index, matches[i].Value.Length);
        }

        return sb.ToString();
    }

    #region boring chars

    public static readonly string[][] Diacritics =
    {
            new[] {"Ɯ", "W"},
            new[] {"ß", "ss"},
            new[] {"Ŀ", "L"},
            new[] {"ŀ", "l"},
            new[] {"Ð", "D"},
            new[] {"ð", "d"},
            new[] {"Þ", "Th"},
            new[] {"þ", "th"},
            new[] {"Œ", "Oe"},
            new[] {"œ", "oe"},
            new[] {"Æ", "Ae"},
            new[] {"æ", "ae"},
            new[] {"Ə", "E"},
            new[] {"ə", "e"},
            new[] {"ĸ", "k"},
            new[] {"ŉ", "n"},
            new[] {"ſ", "s"},
            new[] {"Ё", "E"},
            new[] {"ё", "e"},
            new[] {"б", "b"},
            new[] {"л", "l"},
            new[] {"К", "K"},
            new[] {"к", "k"},
            new[] {"М", "M"},
            new[] {"м", "m"},
            new[] {"Ӳ", "Y"},
            new[] {"ӳ", "y"},
            new[] {"о", "o"},
            new[] {"О", "O"},
            new[] {"а", "a"},
            new[] {"А", "A"},
            new[] {"с", "c"},
            new[] {"С", "C"},
            new[] {"е", "e"},
            new[] {"Е", "E"},
            new[] {"і", "i"},
            new[] {"І", "I"},
            new[] {"х", "x"},
            new[] {"Х", "X"},
            new[] {"Đ", "D"},
            new[] {"đ", "d"},
            new[] {"Ǣ", "Ae"},
            new[] {"ǣ", "ae"},
            new[] {"Ǽ", "Ae"},
            new[] {"ǽ", "ae"},
            new[] {"Ǿ", "O"},
            new[] {"ǿ", "o"},
            new[] {"ı", "i"},
            new[] {"Ⱥ", "A"},
            new[] {"ⱥ", "a"},
            new[] {"Ƀ", "B"},
            new[] {"ƀ", "b"},
            new[] {"Ȼ", "C"},
            new[] {"ȼ", "c"},
            new[] {"Ɇ", "E"},
            new[] {"ɇ", "e"},
            new[] {"Ǥ", "G"},
            new[] {"ǥ", "g"},
            new[] {"Ħ", "H"},
            new[] {"ħ", "h"},
            new[] {"Ɨ", "I"},
            new[] {"ɨ", "i"},
            new[] {"Ɉ", "J"},
            new[] {"ɉ", "j"},
            new[] {"Ł", "L"},
            new[] {"ł", "l"},
            new[] {"Ø", "O"},
            new[] {"ø", "o"},
            new[] {"Ᵽ", "P"},
            new[] {"ᵽ", "p"},
            new[] {"Ɍ", "R"},
            new[] {"ɍ", "r"},
            new[] {"Ŧ", "T"},
            new[] {"ŧ", "t"},
            new[] {"Ʉ", "U"},
            new[] {"ʉ", "u"},
            new[] {"Ɏ", "Y"},
            new[] {"ɏ", "y"},
            new[] {"Ƶ", "Z"},
            new[] {"ƶ", "z"},
            new[] {"Ɓ", "B"},
            new[] {"ɓ", "b"},
            new[] {"Ƈ", "C"},
            new[] {"ƈ", "c"},
            new[] {"Ɗ", "D"},
            new[] {"ɗ", "d"},
            new[] {"Ƒ", "F"},
            new[] {"ƒ", "f"},
            new[] {"Ɠ", "G"},
            new[] {"ɠ", "g"},
            new[] {"ɦ", "h"},
            new[] {"Ƙ", "K"},
            new[] {"ƙ", "k"},
            new[] {"Ɲ", "N"},
            new[] {"ɲ", "n"},
            new[] {"Ƥ", "P"},
            new[] {"ƥ", "p"},
            new[] {"ʠ", "q"},
            new[] {"Ƭ", "T"},
            new[] {"ƭ", "t"},
            new[] {"Ʋ", "V"},
            new[] {"ʋ", "v"},
            new[] {"Ⱳ", "W"},
            new[] {"ⱳ", "w"},
            new[] {"Ƴ", "Y"},
            new[] {"ƴ", "y"},
            new[] {"ᶀ", "b"},
            new[] {"ᶁ", "d"},
            new[] {"ᶂ", "f"},
            new[] {"ᶃ", "g"},
            new[] {"ᶄ", "k"},
            new[] {"ᶅ", "l"},
            new[] {"ᶆ", "m"},
            new[] {"ᶇ", "n"},
            new[] {"ᶈ", "p"},
            new[] {"ᶉ", "r"},
            new[] {"ᶊ", "s"},
            new[] {"ƫ", "t"},
            new[] {"ᶌ", "y"},
            new[] {"ᶍ", "x"},
            new[] {"ᶎ", "z"},
            new[] {"Ʈ", "T"},
            new[] {"ʈ", "t"},
            new[] {"ʐ", "z"},
            new[] {"ƌ", "d"},
            new[] {"ƚ", "l"},
            new[] {"ƞ", "n"},
            new[] {"ȡ", "d"},
            new[] {"ȥ", "z"},
            new[] {"ȴ", "l"},
            new[] {"ȵ", "n"},
            new[] {"ȶ", "t"},
            new[] {"ȿ", "s"},
            new[] {"ɀ", "z"},
            new[] {"Ɖ", "D"},
            new[] {"ɖ", "d"},
            new[] {"Ƌ", "D"},
            new[] {"Ǝ", "E"},
            new[] {"Ɛ", "E"},
            new[] {"Ɵ", "O"},
            new[] {"ɵ", "o"},
            new[] {"ǅ", "Dz"},
            new[] {"ǈ", "Lj"},
            new[] {"ǋ", "Nj"},
            new[] {"ǝ", "e"},
            new[] {"ǲ", "Dz"},
            new[] {"Ƞ", "N"},
            new[] {"Ȥ", "Z"},
            new[] {"Ƚ", "L"},
            new[] {"Ⱦ", "T"},
            new[] {"Ⱡ", "L"},
            new[] {"ⱡ", "l"},
            new[] {"Ɫ", "L"},
            new[] {"Ɽ", "R"},
            new[] {"ⱦ", "t"},
            new[] {"Ⱨ", "H"},
            new[] {"ⱨ", "h"},
            new[] {"Ⱪ", "K"},
            new[] {"ⱪ", "k"},
            new[] {"Ⱬ", "Z"},
            new[] {"ⱬ", "z"},
            new[] {"ⱴ", "v"},
            new[] {"ẚ", "a"},
            new[] {"²", "2"},
            new[] {"Ŋ", "N"},
            new[] {"ŋ", "n"},
            new[] {"ﬂ", "fl"},
            new[] {"ǉ", "lg"},
            new[] {"ǌ", "ng"},
            new[] {"№", "No"}
        };

    public static readonly string[][] SortKeyChars =
    {
            //per WP:SORTKEY "&" needs to change to "and"
            new[] {"&", "and"},
            //per WP:SORTKEY replace / with space
            new[] {"/", " "},
            //per WP:SORTKEY replace multiplication sign with x letter
            new[] {"×", "x"},
            //remove weird "ǀ" character
            new[] {"ǀ", ""},
            //other weird characters
            new[] {"…", "..."},
            new[] {"·", " "},

            new[] {"’", "'"}, // apostrophe
            new[] {"‘", "'"}, // quotation mark
            new[] {"ʻ", "'"}, // okina
            new[] {"`", "'"}, // grave accent
            new[] {"´", "'"}, // acute accent
            new[] {"′", "'"}, // prime
            new[] {"ʹ", "'"}, // greek numeral

            new[] {"“", "'"}, // double quotes (curly)
            new[] {"”", "'"}, // double quotes (curly)
            new[] {"„", "'"}, // double low-9 quotation mark
            new[] {"‟", "'"}, // double reversed comma, quotation mark

            new[] {"–", "-"}, // endash
            new[] {"—", "-"}, // emdash
            new[] {"‐", "-"}, // hyphen
            new[] {"‑", "-"}, // hyphen-minus
            new[] {"‒", "-"}, // figure dash
            new[] {"−", "-"}, // minus

            new[] {"¡", ""}, // inverted exclamation mark
            new[] {"¿", ""}, // inverted question mark
            new[] {"ʾ", "'"}, // modifier letter right half ring
            new[] {"ʿ", "'"}, // modifier letter left half ring

            new[] {"̧ ", ""} // cedilla
        };
    #endregion

    // Covered by HumanCatKeyTests.RemoveDiacritics()
    /// <summary>
    /// substitutes characters with diacritics with their Latin equivalents
    /// </summary>
    public static string RemoveDiacritics(string s)
    {
        foreach (var p in Diacritics)
        {
            s = s.Replace(p[0], p[1]);
        }

        return new string(
            s
                .Normalize(NormalizationForm.FormD)
                .ToCharArray()
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .ToArray()
        );
    }

    // Covered by HumanCatKeyTests.HasDiacritics
    /// <summary>
    /// Returns whether the given string contains recognized diacritics
    /// </summary>
    public static bool HasDiacritics(string s)
    {
        return s != RemoveDiacritics(s);
    }

    /// <summary>
    /// Removes recognized diacritics and double quotes, converts to Proper Case per [[WP:CAT]]
    /// </summary>
    public static string FixupDefaultSort(string s)
    {
        return FixupDefaultSort(s, false);
    }

    private static readonly Regex BadDsChars = new Regex(@"[\""º]");

    //Covered by HumanCatKeyTests.FixUpDefaultSortTests()
    /// <summary>
    /// Removes recognized diacritics and double quotes, converts to Proper Case per [[WP:CAT]]
    /// </summary>
    public static string FixupDefaultSort(string defaultsort, bool isArticleAboutAPerson)
    {
        defaultsort = CleanSortKey(defaultsort);

        defaultsort = BadDsChars.Replace(defaultsort, "");

        if (isArticleAboutAPerson)
        {
            defaultsort = defaultsort.Replace("'", "");
            defaultsort = Regex.Replace(defaultsort, @"(\w) *,(\w)", "$1, $2"); // ensure space after comma between names
        }

        if (Variables.IsWikipediaEN && defaultsort.StartsWith("List of "))
            defaultsort = TurnFirstToUpperNoProjectCheck(defaultsort.Replace("List of ", ""));

        return defaultsort.Trim();
    }

    /// <summary>
    /// Cleans sortkeys: removes diacritics, except for ru, fr, pl wikis
    /// Cleans up/removes specific characters per WP:SORTKEY
    /// </summary>
    /// <param name="defaultsort"></param>
    /// <returns></returns>
    public static string CleanSortKey(string defaultsort)
    {
        // no diacritic removal in sortkeys on wikis using uca- / Unicode sorting (e.g. fr/pl/ru wiki)
        if (!Variables.UnicodeCategoryCollation)
            defaultsort = RemoveDiacritics(defaultsort);

        defaultsort = defaultsort.Replace("&ndash;", "–");
        defaultsort = defaultsort.Replace("&mdash;", "—");

        // normalization - simplify double spaces to a single one
        while (defaultsort.Contains("  "))
            defaultsort = defaultsort.Replace("  ", " ");

        // tags check to avoid e.g. removing forward slash in tag close
        if (!WikiRegexes.AllTags.IsMatch(defaultsort))
        {
            foreach (var p in SortKeyChars)
            {
                defaultsort = defaultsort.Replace(p[0], p[1]);
            }
        }

        return defaultsort;
    }

    /// <summary>
    /// Returns a de-duplicated list
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    public static List<string> DeduplicateList(List<string> input)
    {
        return input.Distinct().ToList();
    }

    /// <summary>
    /// Writes a message to the given file in the specified location.
    /// </summary>
    /// <param name="message">The message to write.</param>
    /// <param name="file">The name of the file, e.g. "Log.txt".</param>
    /// <param name="append"></param>
    public static void WriteTextFileAbsolutePath(string message, string file, bool append)
    {
        using (StreamWriter writer = new StreamWriter(file, append, Encoding.UTF8))
        {
            writer.Write(message);
            writer.Close();
        }
    }

    /// <summary>
    /// Writes a message to the given file in the directory of the application.
    /// </summary>
    /// <param name="message">The message to write.</param>
    /// <param name="file">The name of the file, e.g. "Log.txt".</param>
    /// <param name="append"></param>
    public static void WriteTextFile(string message, string file, bool append)
    {
        if (file.Contains(":")) //If another drive, don't append startup path
            WriteTextFileAbsolutePath(message, file, append);
        else
            WriteTextFileAbsolutePath(message, Application.StartupPath + DirectoryDelimiter() + file, append);
    }

    /// <summary>
    /// Returns directory delimiter: normally \ but / if running under Mono
    /// </summary>
    /// <returns></returns>
    private static string DirectoryDelimiter()
    {
        return Globals.UsingMono ? "/" : "\\";
    }

    /// <summary>
    /// Matches the complete contents of each non-blank line.
    /// </summary>
    private static readonly Regex WholeLine =
        new(
            @"^(.*)$(?<!^\s*$)",
            RegexOptions.Multiline);

    /// <summary>
    /// Turns an HTML list into a wiki-style list using the specified bullet style.
    /// Preserves blank lines between entries.
    /// </summary>
    /// <param name="text">HTML text to convert to a list.</param>
    /// <param name="bullet">List style to use (# or *).</param>
    /// <returns>The converted wiki-style list.</returns>
    public static string HTMLListToWiki(string text, string bullet)
    {
        // Remove HTML line breaks.
        text = Regex.Replace(
            text,
            @"<br ?/?>",
            "",
            RegexOptions.IgnoreCase);

        // Remove HTML list tags.
        text = Regex.Replace(
            text,
            @"</?(ol|ul|li)>",
            "",
            RegexOptions.IgnoreCase);

        text = Regex.Replace(
            text,
            @"^</?(ol|ul|li)>\r\n",
            "",
            RegexOptions.Multiline | RegexOptions.IgnoreCase);

        // Remove existing list markers and numbering.
        text = Regex.Replace(
            text,
            @"^(:|\*|#|\(\s*\d{1,3}\s*\)|\d{1,3}[.)]|\d{1,3}(?!\d)\s+)",
            "",
            RegexOptions.Multiline);

        // Add the requested bullet only to nonempty lines.
        return WholeLine.Replace(
            text,
            m => bullet + " " + m.Groups[1].Value.TrimStart());
    }

    /// <summary>
    /// Indicates whether debug output is enabled.
    /// </summary>
    public static bool WriteDebugEnabled;

    /// <summary>
    /// Writes debug log message with timestamp to nearest millisecond
    /// </summary>
    public static void WriteDebug(string @object, string text)
    {
        if (!WriteDebugEnabled)
            return;

        for (int a = 0; a < 100; a++)
        {
            try
            {
                WriteTextFile(string.Format(
                    @"object: {0}
Time: {1}
Message: {2}

", @object, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture), text), "Log.txt", true);
                break;
            }
            catch
            {
                System.Threading.Thread.Sleep(50); // prevents errors over log file being 'in use by other application'
            }
        }
    }

    /// <summary>
    /// Checks whether given string is a valid IP address
    /// </summary>
    public static bool IsIP(string s)
    {
        IPAddress dummy;
        return IPAddress.TryParse(s, out dummy);
    }

    // Covered by ToolsTests.StringBetween
    /// <summary>
    /// returns content of a given string that lies between two other strings
    /// where there are multiple matches for one or more of the other strings, the shortest matching portion of the source string is returned
    /// </summary>
    public static string StringBetween(string source, string start, string end)
    {
        int startPos = source.IndexOf(start, StringComparison.Ordinal) + start.Length;
        int endPos = source.IndexOf(end, StringComparison.Ordinal);

        if (startPos >= 0 && endPos >= 0 && startPos <= endPos)
            return source.Substring(startPos, endPos - startPos);

        return string.Empty;
    }

    // Covered by ToolsTests.ReplacePartOfString()
    /// <summary>
    /// For disambiguation - replaces part of a string with another string
    /// </summary>
    /// <param name="source">String</param>
    /// <param name="position"></param>
    /// <param name="length"></param>
    /// <param name="replace"></param>
    /// <returns></returns>
    public static string ReplacePartOfString(string source, int position, int length, string replace)
    {
        return source.Substring(0, position) + replace + source.Substring(position + length);
    }

    // Covered by ToolsTests.ReplaceOnce()
    /// <summary>
    /// Replaces first occurrence of a given text within a StringBuilder
    /// </summary>
    /// <param name="text">Text to be processed</param>
    /// <param name="oldValue">Text to be replaced</param>
    /// <param name="newValue">Replacement text</param>
    /// <returns>Whether the replacement has been made</returns>
    public static bool ReplaceOnce(StringBuilder text, string oldValue, string newValue)
    {
        int index = text.ToString().IndexOf(oldValue, StringComparison.Ordinal);
        if (index < 0)
            return false;

        text.Replace(oldValue, newValue, index, oldValue.Length);
        return true;
    }

    /// <summary>
    /// Replaces first occurrence of a given text within a string
    /// </summary>
    /// <param name="text">Text to be processed</param>
    /// <param name="oldValue">Text to be replaced</param>
    /// <param name="newValue">Replacement text</param>
    /// <returns>Whether the replacement has been made</returns>
    public static bool ReplaceOnce(ref string text, string oldValue, string newValue)
    {
        int index = text.IndexOf(oldValue, StringComparison.Ordinal);
        if (index < 0)
            return false;

        text = text.Remove(index, oldValue.Length);
        text = text.Insert(index, newValue);
        return true;
    }

    // Covered by ToolsTests.FirstChars()
    /// <summary>
    /// Returns substring at the start of a given string
    /// </summary>
    /// <param name="str">String to process</param>
    /// <param name="count">Number of chars at the beginning of str to process</param>
    /// <returns>String of maximum count chars from the beginning of str</returns>
    public static string FirstChars(string str, int count)
    {
        return (str.Length <= count) ? str : str.Substring(0, count);
    }

    /// <summary>
    /// Converts all line endings are the environment default
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    public static string ConvertToLocalLineEndings(string input)
    {
        return input.Replace("\n", Environment.NewLine);
    }

    /// <summary>
    /// Converts all line endings to \n
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    public static string ConvertFromLocalLineEndings(string input)
    {
        return input.Replace(Environment.NewLine, "\n");
    }

    // TODO: Replace with SiteInfo.OpenPageInBrowser() wherever possible.

    /// <summary>
    /// Opens the specified wiki article in the user's default web browser.
    /// </summary>
    /// <param name="title">
    /// The title of the article to open.
    /// </param>
    public static void OpenArticleInBrowser(string title)
    {
        OpenURLInBrowser(
            Variables.NonPrettifiedURL(title));
    }

    /// <summary>
    /// Path to the web browser executable used when running under Wine.
    /// </summary>
    private static string WineBrowserPath;

    /// <summary>
    /// Opens a URL in the default browser on Windows, or in a detected
    /// Firefox, Chromium, or Konqueror browser when running under Wine.
    /// Any launch failure is logged and otherwise suppressed.
    /// </summary>
    public static void OpenURLInBrowser(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || Globals.UnitTestMode)
        {
            return;
        }

        // For Wine, attempt to determine an available browser and cache the result.
        if (WineBrowserPath == null)
        {
            if (File.Exists(@"Z:\usr\bin\firefox"))
            {
                WineBrowserPath = @"Z:\usr\bin\firefox";
            }
            else if (File.Exists("/usr/bin/firefox"))
            {
                WineBrowserPath = "/usr/bin/firefox";
            }
            else if (File.Exists("/usr/bin/chromium-browser"))
            {
                WineBrowserPath = "/usr/bin/chromium-browser";
            }
            else if (File.Exists("/usr/bin/konqueror"))
            {
                WineBrowserPath = "/usr/bin/konqueror";
            }
            else
            {
                // Windows, or Wine without a supported browser.
                WineBrowserPath = string.Empty;
            }

            WriteDebug("WineBrowserPath", WineBrowserPath);
        }

        try
        {
            if (WineBrowserPath.Length > 0)
            {
                Process.Start(
                    new ProcessStartInfo
                    {
                        FileName = WineBrowserPath,
                        Arguments = "\"" + url + "\"",
                        UseShellExecute = true
                    });
            }
            else
            {
                Process.Start(
                    new ProcessStartInfo
                    {
                        FileName = url,
                        UseShellExecute = true
                    });
            }
        }
        catch (Exception ex)
        {
            WriteDebug(
                "OpenURLInBrowser",
                "Unable to open URL: " + ex.Message);
        }
    }

    /// <summary>
    /// Forces the loading of a page in En.Wiki
    /// Used for 'static' links to the english Wikipedia
    /// </summary>
    public static void OpenENArticleInBrowser(string title, bool userspace)
    {
        if (userspace)
            OpenURLInBrowser("https://en.wikipedia.org/wiki/User:" + WikiEncode(title));
        else
            OpenURLInBrowser("https://en.wikipedia.org/wiki/" + WikiEncode(title));
    }

    /// <summary>
    /// Opens the specified article's history in the browser
    /// </summary>
    public static void OpenArticleHistoryInBrowser(string title)
    {
        OpenURLInBrowser(Variables.GetArticleHistoryURL(title));
    }

    /// <summary>
    /// Opens the specified diff in the browser to the specified project
    /// </summary>
    public static void OpenDiffInBrowser(string URLLong, int newId)
    {
        OpenURLInBrowser(URLLong + "index.php?diff=" + newId);
    }

    /// <summary>
    /// Opens the specified user's talk page in the browser
    /// </summary>
    public static void OpenUserTalkInBrowser(string username)
    {
        OpenURLInBrowser(Variables.GetUserTalkURL(username));
    }

    public static void OpenArticleLogInBrowser(string page)
    {
        OpenURLInBrowser(Variables.URLLong +
                         "index.php?title=Special:Log&type=&user=&page=" + page +
                         "&year=&month=-1&tagfilter=&hide_patrol_log=1");
    }

    /// <summary>
    /// Opens the specified articles edit page
    /// </summary>
    public static void EditArticleInBrowser(string title)
    {
        OpenURLInBrowser(Variables.GetEditURL(title));
    }

    // Covered by ToolsTests.WikiEncode()
    /// <summary>
    /// Replaces spaces with underscores for article title names
    /// </summary>
    /// <param name="title">Article title to encode</param>
    public static string WikiEncode(string title)
    {
        string encodedTitle =
            WebUtility.UrlEncode(title.Replace(' ', '_'));

        encodedTitle = Regex.Replace(
            encodedTitle,
            "%[0-9A-F]{2}",
            match => match.Value.ToLowerInvariant());

        return encodedTitle
            .Replace("%2f", "/")
            .Replace("%3a", ":");
    }

    // Not Covered
    /// <summary>
    /// Decodes URL-encoded page titles into a normal string
    /// </summary>
    /// <param name="title">Page title to decode</param>
    public static string WikiDecode(string title)
    {
        return WebUtility.UrlDecode(title.Replace("+", "%2B"))
            .Replace('_', ' ');
    }

    // Covered by ToolsTests.RemoveHashFromPageTitle()
    /// <summary>
    /// Removes the # and text after from a page title. Some redirects redirect to sections, the API doesn't like this
    /// </summary>
    /// <param name="title">Page Title</param>
    /// <returns>Title without # and proceeding, if appropriate</returns>
    public static string RemoveHashFromPageTitle(string title)
    {
        return !title.Contains("#") ? title : (title.Substring(0, title.IndexOf('#')));
    }

    // Covered by ToolsTests.ServerName()
    /// <summary>
    /// Returns URL stripped of protocol and subdirectories, e.g. http://en.wikipedia.org/wiki/ --> en.wikipedia.org
    /// </summary>
    /// <param name="url">URL to process</param>
    public static string ServerName(string url)
    {
        return new Uri(url).Host;
    }

    /// <summary>
    /// Expands matching template calls through the MediaWiki API.
    /// </summary>
    /// <param name="articleText">The text of the article.</param>
    /// <param name="articleTitle">The title of the article.</param>
    /// <param name="regexes">Dictionary of templates to substitute.</param>
    /// <param name="includeComment">
    /// Whether the original template call should be appended as an HTML comment.
    /// </param>
    /// <returns>The updated article text.</returns>
    public static string ExpandTemplate(
        string articleText,
        string articleTitle,
        Dictionary<Regex, string> regexes,
        bool includeComment)
    {
        foreach (KeyValuePair<Regex, string> entry in regexes)
        {
            string originalArticleText = string.Empty;

            while (!originalArticleText.Equals(articleText))
            {
                originalArticleText = articleText;

                Match match =
                    entry.Key.Match(
                        ReplaceWithSpaces(
                            articleText,
                            WikiRegexes.Comments));

                if (!match.Success)
                {
                    continue;
                }

                string templateCall = match.Value;

                if (!TryExpandTemplateCall(
                        templateCall,
                        articleTitle,
                        out string expandedText))
                {
                    continue;
                }

                bool skipArticle;

                expandedText =
                    new Parsers().Unicodify(
                        expandedText,
                        out skipArticle);

                if (includeComment)
                {
                    expandedText +=
                        "<!-- " +
                        templateCall +
                        " -->";
                }

                articleText =
                    articleText.Replace(
                        templateCall,
                        expandedText);
            }
        }

        return articleText;
    }

    /// <summary>
    /// Expands a single template call through the MediaWiki
    /// <c>expandtemplates</c> API.
    /// </summary>
    /// <param name="templateCall">
    /// The complete template invocation to expand.
    /// </param>
    /// <param name="articleTitle">
    /// The title of the article used as the expansion context.
    /// </param>
    /// <param name="expandedText">
    /// Contains the expanded and HTML-decoded template text when successful.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the template was expanded successfully;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    private static bool TryExpandTemplateCall(
        string templateCall,
        string articleTitle,
        out string expandedText)
    {
        if (Globals.UnitTestMode)
        {
            expandedText =
                "Expanded template test return";

            return true;
        }

        string expandUri =
            Variables.URLApi +
            "?action=expandtemplates&prop=wikitext&format=json&title=" +
            WikiEncode(articleTitle) +
            "&text=" +
            WebUtility.UrlEncode(templateCall);

        try
        {
            JsonObject responseJson =
                GetJObjectFromUrl(expandUri);

            JsonNode? wikitextNode =
                responseJson["expandtemplates"]?["wikitext"];

            if (wikitextNode is not JsonValue wikitextValue ||
                !wikitextValue.TryGetValue(
                    out string? wikitext) ||
                string.IsNullOrEmpty(wikitext))
            {
                Tools.WriteDebug(
                    nameof(ExpandTemplate),
                    "The expandtemplates API response did not contain a valid wikitext value.");

                expandedText = string.Empty;
                return false;
            }

            expandedText =
                WebUtility.HtmlDecode(wikitext);

            return true;
        }
        catch (JsonException ex)
        {
            Tools.WriteDebug(
                nameof(ExpandTemplate),
                "The expandtemplates API returned invalid JSON: " +
                ex.Message);
        }
        catch (Exception ex)
            when (ex is WebException or HttpRequestException)
        {
            Tools.WriteDebug(
                nameof(ExpandTemplate),
                "The expandtemplates API request failed: " +
                ex.Message);
        }
        catch (ArgumentException ex)
        {
            Tools.WriteDebug(
                nameof(ExpandTemplate),
                "The expandtemplates API returned no usable JSON content: " +
                ex.Message);
        }

        expandedText = string.Empty;
        return false;
    }



    // Covered by ToolsTests.GetTitleFromURL()
    /// <summary>
    /// Extracts page title from URL
    /// </summary>
    /// <param name="link">Link to process</param>
    /// <returns>Page title or null if failed</returns>
    public static string GetTitleFromURL(string link)
    {
        link = WikiRegexes.ExtractTitle.Match(link).Groups[1].Value;

        return string.IsNullOrEmpty(link) ? null : WikiDecode(link);
    }

    // Not Covered
    /// <summary>
    ///
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    public static string[] FirstToUpperAndRemoveHashOnArray(string[] input)
    {
        if (input == null)
            return null;

        for (int i = 0; i < input.Length; i++)
        {
            input[i] = TurnFirstToUpper(RemoveHashFromPageTitle(input[i].Trim('[', ']', ' ', '\t')));
        }
        return input;
    }

    #region Copy

    /// <summary>
    /// Copies text to the clipboard and keeps it available after Twain exits.
    /// </summary>
    /// <param name="text">The text to copy.</param>
    public static void CopyToClipboard(string text)
    {
        CopyToClipboard(text, true);
    }

    /// <summary>
    /// Copies data to the clipboard.
    /// </summary>
    /// <param name="data">The data to place on the clipboard.</param>
    /// <param name="copy">
    /// Whether the clipboard data should remain available after Twain exits.
    /// </param>
    public static void CopyToClipboard(object data, bool copy)
    {
        if (data == null)
            return;

        try
        {
            Clipboard.SetDataObject(data, copy);
        }
        catch (ExternalException)
        {
            // Another process may temporarily have the clipboard locked.
        }
    }
    #endregion

    /// <summary>
    /// Carriage-return character used when processing line breaks.
    /// </summary>
    private const char ReturnLine = '\r';

    /// <summary>
    /// Line-feed character used when processing line breaks.
    /// </summary>
    private const char NewLine = '\n';

    /// <summary>
    /// Characters used to separate lines when processing text.
    /// </summary>
    private static readonly char[] Separators =
    {
    ReturnLine,
    NewLine
};

    // Covered by ToolsTests.SplitLines()
    /// <summary>
    /// Splits a string of text to separate lines. Supports every line ending possible - CRLF, CR, LF
    /// </summary>
    /// <param name="source">String to split</param>
    /// <returns>Array of lines</returns>
    public static string[] SplitLines(string source)
    {
        List<string> res = new();

        int pos = 0;
        int sourceLength = source.Length;

        while (pos < sourceLength)
        {
            int eol = source.IndexOfAny(Separators, pos);
            string s;
            if (eol < 0)
            {
                s = source.Substring(pos);
                pos = sourceLength;
            }
            else
            {
                s = source.Substring(pos, eol - pos);
                char ch = source[eol];
                eol++;
                if (ch == ReturnLine && eol < sourceLength)
                {
                    if (source[eol] == NewLine) eol++;
                }
                pos = eol;
            }
            res.Add(s);
        }

        return res.ToArray();
    }

    // Covered by ToolsTests.FindDifference()
    /// <summary>
    /// Returns index of first character different between strings
    /// </summary>
    /// <param name="a">First string</param>
    /// <param name="b">Second string</param>
    public static int FirstDifference(string a, string b)
    {
        for (int i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            if (a[i] != b[i]) return i;
        }

        return Math.Min(a.Length, b.Length);
    }

    /// <summary>
    /// Returns whether the unformatted text content is the same in the two strings
    /// Rule is: unformatted text must be entirely missing in new string, or present exactly as before
    /// </summary>
    /// <param name="originalArticleText">the first string to search</param>
    /// <param name="articleText">the second string to search</param>
    /// <returns>whether the unformatted text content is the same in the two strings</returns>
    public static bool UnformattedTextNotChanged(string originalArticleText, string articleText)
    {
        if (originalArticleText.Equals(articleText))
            return true;

        List<string> after = (from Match m in WikiRegexes.UnformattedText.Matches(articleText)
                              select m.Value).ToList();

        if (!after.Any())
            return true;

        List<string> before = (from Match m in WikiRegexes.UnformattedText.Matches(originalArticleText)
                               select m.Value).ToList();

        foreach (string s in before)
        {
            after.Remove(s);
        }

        return (after.Count == 0);
    }

    /// <summary>
    /// Turns an article into its associated talk page
    /// </summary>
    public static string ConvertToTalk(string a)
    {
        return ConvertToTalk(new Article(a));
    }

    // Covered by NamespaceFunctions.ConvertToTalk()
    /// <summary>
    /// Turns an article into its associated talk page
    /// </summary>
    /// <param name="a">The Article</param>
    /// <returns>Article Title</returns>
    public static string ConvertToTalk(Article a)
    {
        if (Namespace.IsSpecial(a.NameSpaceKey) || Namespace.IsTalk(a.NameSpaceKey))
            return a.Name;

        if (a.NameSpaceKey == Namespace.Article)
            return (Variables.Namespaces[Namespace.Talk] + a.Name);

        return Variables.Namespaces[a.NameSpaceKey + 1] + a.NamespacelessName;
    }

    // Covered by NamespaceFunctions.ToTalkOnList()
    /// <summary>
    /// Turns a list of articles into  list of the associated talk pages.
    /// </summary>
    /// <param name="list">The list of articles.</param>
    /// <returns>The list of the talk pages.</returns>
    public static List<Article> ConvertToTalk(List<Article> list)
    {
        List<Article> newList = new(list.Count);

        foreach (Article a in list)
        {
            string s = ConvertToTalk(a);
            newList.Add(a.Equals(s) ? a : new Article(s));
        }
        return newList;
    }

    /// <summary>
    /// Turns a talk page into its associated article
    /// </summary>
    public static string ConvertFromTalk(string a)
    {
        return ConvertFromTalk(new Article(a));
    }

    // Covered by NamespaceFunctions.ConvertFromTalk()
    /// <summary>
    /// Turns a talk page into its associated article
    /// </summary>
    /// <param name="a">The Article</param>
    /// <returns>Article Title</returns>
    public static string ConvertFromTalk(Article a)
    {
        if (Namespace.IsTalk(a.NameSpaceKey))
        {
            if (a.NameSpaceKey == Namespace.Talk)
                return a.NamespacelessName;

            return Variables.Namespaces[a.NameSpaceKey - 1] + a.NamespacelessName;
        }
        return a.Name;
    }

    // Covered by NamespaceFunctions.FromTalkOnList
    /// <summary>
    /// Turns a list of talk pages into a list of the associated articles.
    /// </summary>
    /// <param name="list">The list of talk pages.</param>
    /// <returns>The list of articles.</returns>
    public static List<Article> ConvertFromTalk(List<Article> list)
    {
        List<Article> newList = new(list.Count);

        foreach (Article a in list)
        {
            string s = ConvertFromTalk(a);
            newList.Add(a.Equals(s) ? a : new Article(s));
        }
        return newList;
    }

    /// <summary>
    /// Turns a list of pages into a list of pages in the input namespace
    /// Does not convert Special pages
    /// </summary>
    /// <param name="list">The list of  pages.</param>
    /// <param name="NewNamespace">New namespace number</param>
    /// <returns>The list of articles.</returns>
    public static List<Article> ConvertNamespace(List<Article> list, int NewNamespace)
    {
        List<Article> newList = new(list.Count);

        foreach (Article a in list)
        {
            string s = ConvertNamespace(a, NewNamespace);
            newList.Add(a.Equals(s) ? a : new Article(s));
        }
        return newList;
    }

    /// <summary>
    /// Turns a list of pages into a list of pages in the input namespace
    /// Does not convert Special pages
    /// </summary>
    /// <param name="a">The article</param>
    /// <param name="NewNamespace">New namespace number</param>
    /// <returns>The list of articles.</returns>
    public static string ConvertNamespace(Article a, int NewNamespace)
    {
        if (Namespace.IsSpecial(a.NameSpaceKey) || !Variables.Namespaces.ContainsKey(NewNamespace))
            return a.Name;

        return Variables.Namespaces[NewNamespace] + a.NamespacelessName;
    }

    // Covered by ToolsTests.FilterSomeArticles()
    /// <summary>
    /// Filter out articles which we definitely do not want to edit and remove duplicates.
    /// (Filters MediaWiki (and talk) NS, Commons, and where NS is less than 0)
    /// </summary>
    /// <param name="unfilteredArticles">Original unfiltered article list</param>
    /// <returns>Filtered article list</returns>
    /// <summary>
    /// Filters a collection of articles to include only eligible content
    /// namespaces and removes duplicate articles.
    /// </summary>
    /// <param name="unfilteredArticles">
    /// The articles to filter.
    /// </param>
    /// <returns>
    /// A list containing unique articles from supported content namespaces.
    /// </returns>
    public static List<Article> FilterSomeArticles(
        List<Article> unfilteredArticles)
    {
        ArgumentNullException.ThrowIfNull(unfilteredArticles);

        HashSet<Article> filteredArticles = new();

        foreach (Article article in unfilteredArticles)
        {
            if (article.NameSpaceKey >= Namespace.Article &&
                article.NameSpaceKey != Namespace.MediaWiki &&
                article.NameSpaceKey != Namespace.MediaWikiTalk &&
                !article.Name.StartsWith(
                    "Commons:",
                    StringComparison.Ordinal))
            {
                filteredArticles.Add(article);
            }
        }

        return filteredArticles.ToList();
    }

    /// <summary>
    /// Performs HTTP post of given variables to given URL
    /// </summary>
    /// <param name="postvars"></param>
    /// <param name="url"></param>
    /// <returns></returns>
    public static string PostData(
        NameValueCollection postvars,
        string url)
    {
        return AwbHttpClient.PostForm(postvars, url);
    }

    /// <summary>
    /// Converts a NameValueCollection of parameter names and values into an API command string
    /// </summary>
    /// <param name="postvars"></param>
    /// <returns></returns>
    public static string BuildPostDataString(NameValueCollection postvars)
    {
        StringBuilder ret = new StringBuilder();

        for (int i = 0; i < postvars.Keys.Count; i++)
        {
            if (i > 0)
            {
                ret.Append("&");
            }

            string key = postvars.Keys[i];

            ret.Append(key);
            ret.Append("=");
            ret.Append(WebUtility.UrlEncode(postvars[key]));
        }

        return ret.ToString();
    }

    /// <summary>
    /// Shows the user an input box to select a number
    /// </summary>
    /// <param name="edits">Is the thing being counted, user edits?</param>
    /// <param name="max">The maximum value the user can choose</param>
    /// <returns>-1 if cancel clicked, else the number they chose</returns>
    public static int GetNumberFromUser(bool edits, int max)
    {
        using (Controls.LevelNumber num = new Controls.LevelNumber(edits, max))
        {
            if (num.ShowDialog() != DialogResult.OK) return -1;
            return num.Levels;
        }
    }

    /// <summary>
    /// Replaces the values of all matches with spaces
    /// </summary>
    /// <param name="input">The article text to update</param>
    /// <param name="matches">Collection of matches to replace with spaces</param>
    /// <returns>The updated article text</returns>
    public static string ReplaceWithSpaces(string input, MatchCollection matches)
    {
        return ReplaceWith(input, matches, ' ');
    }

    /// <summary>
    /// Replaces the values of all matches with spaces
    /// </summary>
    /// <param name="input">The article text to update</param>
    /// <param name="matches">Collection of matches to replace with spaces</param>
    /// <param name="keepGroup">Regex match group to keep text of in replacement</param>
    /// <returns>The updated article text</returns>
    public static string ReplaceWithSpaces(string input, MatchCollection matches, int keepGroup)
    {
        return ReplaceWith(input, matches, ' ', keepGroup);
    }

    /// <summary>
    /// Replaces the values of all matches with a given character
    /// </summary>
    /// <param name="input">The article text to update</param>
    /// <param name="matches">Collection of matches to replace with spaces</param>
    /// <param name="rwith">The character to use</param>
    /// <returns>The updated article text</returns>
    public static string ReplaceWith(string input, MatchCollection matches, char rwith)
    {
        return ReplaceWith(input, matches, rwith, 0);
    }

    /// <summary>
    /// Replaces the values of all matches with a given character
    /// </summary>
    /// <param name="input">The article text to update</param>
    /// <param name="matches">Collection of matches to replace with spaces</param>
    /// <param name="rwith">The character to use</param>
    /// <param name="keepGroup">Regex match group to keep text of in replacement</param>
    /// <returns>The updated article text</returns>
    public static string ReplaceWith(string input, MatchCollection matches, char rwith, int keepGroup)
    {
        StringBuilder sb = new StringBuilder(input.Length);
        foreach (Match m in matches)
        {
            sb.Append(input, sb.Length, m.Index - sb.Length);
            if (keepGroup < 1 || m.Groups[keepGroup].Value.Length == 0)
                sb.Append(rwith, m.Length);
            else
            {
                sb.Append(rwith, m.Groups[keepGroup].Index - m.Index);
                sb.Append(m.Groups[keepGroup].Value);
                sb.Append(rwith, m.Index + m.Length - m.Groups[keepGroup].Index - m.Groups[keepGroup].Length);
            }
        }

        if (input.Length > sb.Length)
            sb.Append(input, sb.Length, input.Length - sb.Length);
        return sb.ToString();
    }

    /// <summary>
    /// Replaces all matches of a given regex in a string with space characters
    /// such that the length of the string remains the same
    /// </summary>
    /// <param name="input">The article text to update</param>
    /// <param name="regex">The regex to replace all matches of</param>
    /// <returns>The updated article text</returns>
    public static string ReplaceWithSpaces(string input, Regex regex)
    {
        return ReplaceWithSpaces(input, regex.Matches(input));
    }

    /// <summary>
    /// Replaces all matches of a given regex in a string with space characters
    /// such that the length of the string remains the same
    /// </summary>
    /// <param name="input">The article text to update</param>
    /// <param name="regex">The regex to replace all matches of</param>
    /// <param name="keepGroup">Regex match group to keep text of in replacement</param>
    /// <returns>The updated article text</returns>
    public static string ReplaceWithSpaces(string input, Regex regex, int keepGroup)
    {
        return ReplaceWithSpaces(input, regex.Matches(input), keepGroup);
    }

    /// <summary>
    /// Replaces all matches of a given regex in a string with a character
    /// such that the length of the string remains the same
    /// </summary>
    /// <param name="input">The article text to update</param>
    /// <param name="regex">The regex to replace all matches of</param>
    /// <param name="rwith">The character to use</param>
    /// <returns>The updated article text</returns>
    public static string ReplaceWith(string input, Regex regex, char rwith)
    {
        return ReplaceWith(input, regex.Matches(input), rwith);
    }

    /// <summary>
    /// Replaces all matches of a given regex in a string with a character
    /// such that the length of the string remains the same
    /// </summary>
    /// <param name="input">The article text to update</param>
    /// <param name="regex">The regex to replace all matches of</param>
    /// <param name="rwith">The character to use</param>
    /// <param name="keepGroup">Regex match group to keep text of in replacement</param>
    /// <returns>The updated article text</returns>
    public static string ReplaceWith(string input, Regex regex, char rwith, int keepGroup)
    {
        return ReplaceWith(input, regex.Matches(input), rwith, keepGroup);
    }

    /// <summary>
    /// British English culture used to produce English-language date values.
    /// </summary>
    private static readonly CultureInfo BritishEnglish =
        new("en-GB");

    /// <summary>
    /// American English culture used to produce English-language date values.
    /// </summary>
    private static readonly CultureInfo AmericanEnglish =
        new("en-US");

    /// <summary>
    /// Matches a year and numeric month in YYYY-MM format.
    /// </summary>
    private static readonly Regex YearMon =
        new(
            @"^\d{4}\-[0-3]\d$",
            RegexOptions.Compiled);

    /// <summary>
    /// Matches a month name followed by a four-digit year.
    /// </summary>
    private static readonly Regex MonthYear =
        new(
            @"^\w+ \d{4}$",
            RegexOptions.Compiled);

    /// <summary>
    /// Returns the input date in the requested format (American or International). If another Locale is passed in the input date is returned. For en-wiki only.
    /// </summary>
    /// <param name="inputDate">string representing a date, any format that C# can parse</param>
    /// <param name="locale">Locale of output date required (American/International/ISO)</param>
    /// <returns>The English-language (American or International) date</returns>
    public static string ConvertDate(string inputDate, Parsers.DateLocale locale)
    {
        return ConvertDate(inputDate, locale, false);
    }

    /// <summary>
    /// Returns the input date in the requested format (American or International). If another Locale is passed in the input date is returned. For en-wiki only.
    /// </summary>
    /// <param name="inputDate">string representing a date, any format that C# can parse</param>
    /// <param name="locale">Locale of output date required (American/International/ISO)</param>
    /// <param name="AmericanInputDate">Whether the input date is in American MM/DD/YYYY format</param>
    /// <returns>The English-language (American or International) date</returns>
    public static string ConvertDate(string inputDate, Parsers.DateLocale locale, bool AmericanInputDate)
    {
        inputDate = inputDate.Trim();
        if (!Variables.LangCode.Equals("en") || YearMon.IsMatch(inputDate) || MonthYear.IsMatch(inputDate))
            return inputDate;

        DateTime dt;

        try
        {
            dt = Convert.ToDateTime(inputDate, AmericanInputDate ? AmericanEnglish : BritishEnglish);
        }
        catch
        {
            return inputDate;
        }

        switch (locale)
        {
            case Parsers.DateLocale.American:
                return dt.ToString("MMMM d, yyy", BritishEnglish);
            case Parsers.DateLocale.International:
                return dt.ToString("d MMMM yyy", BritishEnglish);
            case Parsers.DateLocale.ISO:
                return dt.ToString("yyy-MM-dd", BritishEnglish);
            default:
                return inputDate;
        }
    }

    /// <summary>
    /// Attempts to parse the input string as a date, if parsed returns whether the date is before the system date
    /// Otherwise returns false
    /// </summary>
    /// <param name="date"></param>
    /// <returns></returns>
    public static bool DateBeforeToday(string date)
    {
        try
        {
            DateTime dt = DateTime.Parse(date);

            if (dt.CompareTo(DateTime.Now) < 0)
                return true;
        }
        catch
        {
            return false;
        }

        return false;
    }

    /// <summary>
    /// Appends the input parameter and value to the input template
    /// </summary>
    /// <param name="templateCall">The input template call</param>
    /// <param name="parameter">The input parameter name</param>
    /// <param name="newValue">The input parameter value</param>
    /// <returns>The updated template call</returns>
    public static string AppendParameterToTemplate(string templateCall, string parameter, string newValue)
    {
        return AppendParameterToTemplate(templateCall, parameter, newValue, false);
    }

    /// <summary>
    /// Matches pipe characters.
    /// </summary>
    private static readonly Regex Bars =
        new(
            @"\|",
            RegexOptions.Compiled);

    /// <summary>
    /// Matches a pipe character followed by a space.
    /// </summary>
    private static readonly Regex AfterSpacedBars =
        new(
            @"\| ",
            RegexOptions.Compiled);

    /// <summary>
    /// Matches one or more spaces immediately preceding a pipe character.
    /// </summary>
    private static readonly Regex BeforeSpacedBars =
        new(
            @" +\|",
            RegexOptions.Compiled);

    /// <summary>
    /// Matches Windows-style CRLF line breaks.
    /// </summary>
    private static readonly Regex Newlines =
        new(
            "\r\n",
            RegexOptions.Compiled);

    /// <summary>
    /// Appends the input parameter and value to the input template
    /// Determines whether to put parameter on newline, and whether to put space after pipe based on existing template parameters' formatting
    /// </summary>
    /// <param name="templateCall">The input template call</param>
    /// <param name="parameter">The input parameter name</param>
    /// <param name="newValue">The input parameter value</param>
    /// <param name="unspaced">Whether to add the parameter value without any excess whitespace</param>
    /// <returns>The updated template call</returns>
    public static string AppendParameterToTemplate(string templateCall, string parameter, string newValue, bool unspaced)
    {
        if (!templateCall.StartsWith(@"{{"))
            return templateCall;

        string separatorBefore = "", separatorAfter = "", equalsFormat = "=";

        if (!unspaced)
        {
            string templatecopy = @"{{" + ReplaceWithSpaces(templateCall.Substring(2), WikiRegexes.NestedTemplates);
            templatecopy = ReplaceWithSpaces(templatecopy, WikiRegexes.SimpleWikiLink);
            templatecopy = ReplaceWithSpaces(templatecopy, WikiRegexes.UnformattedText);

            int bars = Bars.Matches(templatecopy).Count, newlines = Newlines.Matches(templatecopy).Count;

            // determine whether to use newline: use if > 2 newlines and a newline per bar, allowing up to two without
            if (newlines > 2 && newlines >= (bars - 2))
            {
                separatorBefore = "\r\n";

                // copy number of spaces used prior to bar
                int spacesBeforeBar = BeforeSpacedBars.Match(templatecopy).Value.Length - 1;

                if (spacesBeforeBar >= 1)
                    separatorBefore += BeforeSpacedBars.Match(templatecopy).Value.TrimEnd('|');
            }
            else
            {
                // are spaces before bar used?
                int beforeSpacedBars = BeforeSpacedBars.Matches(templatecopy).Count;

                if (bars > 3 && beforeSpacedBars <= 2)
                    separatorBefore = string.Empty;
                else
                    separatorBefore = " ";
            }

            // are spaces after bar used?
            int afterSpacedBars = AfterSpacedBars.Matches(templatecopy).Count;

            if (bars > 3 && afterSpacedBars <= 2)
                separatorAfter = string.Empty;
            else
                separatorAfter = " ";

            // spacing around equals?
            if (Regex.Matches(templatecopy, " = ").Count >= 3 && Regex.Matches(templatecopy, " = ").Count > Regex.Matches(templatecopy, @"\S=\S").Count)
                equalsFormat = " = ";
            else if (Regex.Matches(templatecopy, "= ").Count >= 3 && Regex.Matches(templatecopy, "= ").Count > Regex.Matches(templatecopy, @"\S=\S").Count)
                equalsFormat = "= ";
        }

        return WikiRegexes.TemplateEnd.Replace(templateCall, separatorBefore + @"|" + separatorAfter + parameter + equalsFormat + newValue + @"$1}}");
    }

    /// <summary>
    /// Returns the value of the input parameter in the input template
    /// </summary>
    /// <param name="templateCall">the input template call</param>
    /// <param name="parameter">the input parameter to find</param>
    /// <param name="caseInsensitiveParameterName">Whether to match case insensitively on parameter name</param>
    /// <returns>The trimmed parameter value, or an empty string ("") if the parameter is not found</returns>
    public static string GetTemplateParameterValue(string templateCall, string parameter, bool caseInsensitiveParameterName)
    {
        RegexOptions ro = RegexOptions.Singleline;

        if (caseInsensitiveParameterName)
            ro |= RegexOptions.IgnoreCase;

        Regex paramRegex = new Regex(@"\|\s*" + Regex.Escape(parameter) + @"\s*=([^|]*?)(?=\||}}$)", ro);

        Match m = paramRegex.Match(PipeCleanedTemplate(templateCall));

        if (m.Success)
        {
            Group paramValue = m.Groups[1];

            return templateCall.Substring(paramValue.Index, paramValue.Length).Trim();
        }

        return string.Empty;
    }

    /// <summary>
    /// Matches a named template parameter and its value.
    /// </summary>
    /// <remarks>
    /// Capture group 1 contains the parameter name, and capture group 2 contains
    /// the parameter value.
    /// </remarks>
    private static readonly Regex NamedTemplateParameter =
        new(@"\|\s*([\w0-9_ -/]+?)\s*=([^|}]*)");

    // TODO (parsing): Confirm that PipeCleanedTemplate preserves the length and
    // character positions of the original template call. Match indexes obtained
    // from the cleaned text are subsequently used to extract values from the
    // original templateCall string.
    /// <summary>
    /// Gets the named parameters and corresponding values used in a template call.
    /// </summary>
    /// <param name="templateCall">
    /// The complete template call to inspect.
    /// </param>
    /// <returns>
    /// A dictionary containing each named parameter and its trimmed value.
    /// Parameters without a value are represented by <see cref="string.Empty"/>.
    /// When a parameter occurs more than once, the value from its first occurrence
    /// is retained.
    /// </returns>
    public static Dictionary<string, string> GetTemplateParameterValues(
        string templateCall)
    {
        Dictionary<string, string> parametersFound =
            new(StringComparer.Ordinal);

        foreach (Match match in NamedTemplateParameter.Matches(
                     PipeCleanedTemplate(templateCall)))
        {
            string parameterName = match.Groups[1].Value;
            string parameterValue = templateCall
                .Substring(
                    match.Groups[2].Index,
                    match.Groups[2].Length)
                .Trim();

            parametersFound.TryAdd(
                parameterName,
                parameterValue);
        }

        return parametersFound;
    }

    /// <summary>
    /// Returns the value of the input parameter in the input template
    /// </summary>
    /// <param name="templateCall">the input template call</param>
    /// <param name="parameter">the input parameter to find</param>
    /// <returns>The trimmed parameter value, or an empty string ("") if the parameter is not found</returns>
    public static string GetTemplateParameterValue(string templateCall, string parameter)
    {
        return GetTemplateParameterValue(templateCall, parameter, false);
    }

    /// <summary>
    /// Returns the values of given parameters for a template call
    /// </summary>
    /// <param name="templateCall">The template call</param>
    /// <param name="parameters">List of parameters requested</param>
    /// <param name="caseInsensitiveParameterNames">Whether to match case insensitively on parameter name</param>
    /// <returns>List of parameter values</returns>
    public static List<string> GetTemplateParametersValues(string templateCall, List<string> parameters, bool caseInsensitiveParameterNames)
    {
        List<string> returnedvalues = new();

        foreach (string p in parameters)
        {
            returnedvalues.Add(GetTemplateParameterValue(templateCall, p, caseInsensitiveParameterNames));
        }

        return returnedvalues;
    }

    /// <summary>
    /// Returns the values of given parameters for a template call
    /// </summary>
    /// <param name="templateCall">The template call</param>
    /// <param name="parameters">List of parameters requested</param>
    /// <returns>List of parameter values</returns>
    public static List<string> GetTemplateParametersValues(string templateCall, List<string> parameters)
    {
        return GetTemplateParametersValues(templateCall, parameters, false);
    }

    /// <summary>
    /// Matches a template argument value between pipe separators or before the
    /// template's closing braces.
    /// </summary>
    /// <remarks>
    /// Capture group 1 contains the argument text with surrounding whitespace
    /// excluded.
    /// </remarks>
    private static readonly Regex MultilineTemplateArgument =
        new(
            @"\|\s*(.*?)\s*(?=\||}}$)",
            RegexOptions.Singleline);

    /// <summary>
    /// Returns the requested argument from the input template call
    /// </summary>
    /// <param name="templateCall">The template call</param>
    /// <param name="argument">The argument to return</param>
    /// <returns>The argument value (trimmed)</returns>
    public static string GetTemplateArgument(string templateCall, int argument)
    {
        int count = 1;

        foreach (Match m in MultilineTemplateArgument.Matches(PipeCleanedTemplate(templateCall)))
        {
            if (count.Equals(argument))
                return templateCall.Substring(m.Groups[1].Index, m.Groups[1].Length);

            count++;
        }

        return string.Empty;
    }

    /// <summary>
    /// Returns the index of the given argument from the input template call
    /// </summary>
    /// <param name="templateCall">The template call</param>
    /// <param name="argument">The argument to find</param>
    /// <returns>The index of the argument</returns>
    public static int GetTemplateArgumentIndex(string templateCall, int argument)
    {
        int count = 1;

        foreach (Match m in MultilineTemplateArgument.Matches(PipeCleanedTemplate(templateCall)))
        {
            if (count.Equals(argument))
                return m.Index + 1;

            count++;
        }

        return -1;
    }

    /// <summary>
    /// Returns the number of template arguments that meet the requested counting
    /// criteria.
    /// </summary>
    /// <param name="template">
    /// The template call whose arguments should be counted.
    /// </param>
    /// <param name="populatedParametersOnly">
    /// <see langword="true"/> to count only populated named parameters;
    /// otherwise, <see langword="false"/> to count all matched arguments.
    /// </param>
    /// <returns>
    /// The number of matching template arguments.
    /// </returns>
    public static int GetTemplateArgumentCount(
        string template,
        bool populatedParametersOnly)
    {
        int count = 0;

        foreach (Match match in
                 MultilineTemplateArgument.Matches(
                     PipeCleanedTemplate(template)))
        {
            if (!populatedParametersOnly)
            {
                count++;
            }
            else if (match.Groups[1].Value.Contains("=") &&
                     !match.Groups[1].Value.EndsWith("="))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Returns the number of arguments to the input template call, positional and named parameters
    /// </summary>
    /// <param name="template">The template call</param>
    /// <returns>The argument count</returns>
    public static int GetTemplateArgumentCount(string template)
    {
        return GetTemplateArgumentCount(template, false);
    }

    /// <summary>
    /// Renames the given template named parameter in the input template call
    /// </summary>
    /// <param name="templateCall">The template call to update</param>
    /// <param name="oldparameter">Existing parameter name</param>
    /// <param name="newparameter">New parameter name</param>
    /// <returns>The updated template call</returns>
    public static string RenameTemplateParameter(string templateCall, string oldparameter, string newparameter)
    {
        Regex paramRegex = new Regex(@"(\|\s*(?:<!--.*?-->)?)" + Regex.Escape(oldparameter) + @"(\s*(?:<!--.*?-->\s*)?=)");

        return (paramRegex.Replace(templateCall, m => RenameTemplateParameterME(m, templateCall, newparameter)));
    }

    /// <summary>
    /// Renames the given template named parameters in the input template
    /// </summary>
    /// <param name="templateCall">The template to update</param>
    /// <param name="oldparameters">List of existing template names</param>
    /// <param name="newparameter">New parameter name</param>
    /// <returns>The updated template call</returns>
    public static string RenameTemplateParameter(string templateCall, List<string> oldparameters, string newparameter)
    {
        string oldparam = "(?:";
        foreach (string oldparameter in oldparameters)
            oldparam += Regex.Escape(oldparameter) + @"|";

        oldparam = oldparam.TrimEnd('|') + @")";
        Regex paramRegex = new Regex(@"(\|\s*(?:<!--.*?-->)?)" + oldparam + @"(\s*(?:<!--.*?-->\s*)?=)");

        return (paramRegex.Replace(templateCall, m => RenameTemplateParameterME(m, templateCall, newparameter)));
    }

    /// <summary>
    /// Renames multiple named parameters in a template call.
    /// </summary>
    /// <param name="templateCall">
    /// The template call whose named parameters are to be renamed.
    /// </param>
    /// <param name="templateparams">
    /// A dictionary in which each key is an existing parameter name and its value
    /// is the replacement parameter name.
    /// </param>
    /// <returns>
    /// The template call after all specified parameter renames have been applied.
    /// </returns>
    /// <remarks>
    /// Renames are applied sequentially in the dictionary's enumeration order.
    /// Consequently, the result of an earlier rename is used as the input for
    /// each subsequent rename.
    /// </remarks>
    public static string RenameTemplateParameter(
        string templateCall,
        Dictionary<string, string> templateparams)
    {
        foreach (KeyValuePair<string, string> parameter in templateparams)
        {
            templateCall = RenameTemplateParameter(
                templateCall,
                parameter.Key,
                parameter.Value);
        }

        return templateCall;
    }

    /// <summary>
    /// Replaces a matched template parameter name unless the match occurs inside
    /// a nested template.
    /// </summary>
    /// <param name="m">
    /// The match containing the parameter name to replace.
    /// </param>
    /// <param name="templateCall">
    /// The complete template call containing the match.
    /// </param>
    /// <param name="newparameter">
    /// The replacement parameter name.
    /// </param>
    /// <returns>
    /// The original matched text when the parameter belongs to a nested template;
    /// otherwise, the matched parameter syntax containing the replacement name.
    /// </returns>
    private static string RenameTemplateParameterME(
        Match m,
        string templateCall,
        string newparameter)
    {
        // TODO (API modernization): Review callers before changing templateparams to
        // IReadOnlyDictionary<string, string> and renaming it to templateParameters.
        // Changing the public signature may affect binary compatibility, while
        // renaming the parameter may break callers that use named arguments.
        //
        // Avoid renaming parameters that belong to templates nested inside the
        // main template call.
        foreach (Match nestedTemplate in
                 WikiRegexes.NestedTemplates.Matches(
                     "  " + templateCall.Substring(2)))
        {
            // TODO (parsing): Document and test the index-preservation behavior of
            // "  " + templateCall.Substring(2). The two leading spaces appear to replace
            // the template's opening braces so nested-template match indexes remain
            // aligned with the original template call. Do not simplify this expression
            // until nested-template and short-input cases are covered by tests.
            if (nestedTemplate.Index > 0 &&
                m.Index >= nestedTemplate.Index &&
                m.Index <= nestedTemplate.Index + nestedTemplate.Length)
            {
                return m.Value;
            }
        }

        return m.Groups[1].Value +
               newparameter +
               m.Groups[2].Value;
    }

    /// <summary>
    /// Removes the input parameter from all instances of the input template in the article text
    /// </summary>
    /// <param name="articletext"></param>
    /// <param name="templatename"></param>
    /// <param name="parameter"></param>
    /// <returns>The updated article text</returns>
    public static string RemoveTemplateParameter(string articletext, string templatename, string parameter)
    {
        return NestedTemplateRegex(templatename).Replace(articletext, m => RemoveTemplateParameter(m.Value, parameter));
    }

    /// <summary>
    /// Removes the input parameter from the input template
    /// </summary>
    /// <param name="templateCall">The template call to update</param>
    /// <param name="parameter">The parameter to remove</param>
    /// <returns>The updated template call</returns>
    public static string RemoveTemplateParameter(string templateCall, string parameter)
    {
        return RemoveTemplateParameter(templateCall, parameter, false);
    }

    /// <summary>
    /// Removes the input parameters from the input template
    /// </summary>
    /// <param name="templateCall">The template call to update</param>
    /// <param name="parameters">The parameters to remove</param>
    /// <returns>The updated template call</returns>
    public static string RemoveTemplateParameters(string templateCall, List<string> parameters)
    {
        foreach (string parameter in parameters)
            templateCall = RemoveTemplateParameter(templateCall, parameter, false);

        return templateCall;
    }

    /// <summary>
    /// Removes the input parameter from the input template
    /// </summary>
    /// <param name="templateCall"></param>
    /// <param name="parameter"></param>
    /// <param name="removeLastMatch">Whether to remove the last match, rather than the first</param>
    /// <returns>The updated template</returns>
    public static string RemoveTemplateParameter(string templateCall, string parameter, bool removeLastMatch)
    {
        Regex paramRegex = new Regex(@"\|\s*" + Regex.Escape(parameter) + @"\s*=(.*?)(?=\||}}$)", RegexOptions.Singleline);

        string pipecleanedtemplate = PipeCleanedTemplate(templateCall);

        Match m = paramRegex.Match(pipecleanedtemplate);

        if (m.Success)
        {
            if (removeLastMatch)
            {
                foreach (Match y in paramRegex.Matches(pipecleanedtemplate))
                    m = y;
            }

            int start = m.Index;
            return (templateCall.Substring(0, start) + templateCall.Substring(start + m.Length));
        }

        return templateCall;
    }

    /// <summary>
    /// Matches the value of a URL parameter in a citation template.
    /// </summary>
    /// <remarks>
    /// Capture group 1 contains the URL value, excluding whitespace and characters
    /// that are not permitted by this pattern.
    /// </remarks>
    private static readonly Regex CiteUrl =
        new(
            @"\|\s*url\s*=\s*([^\[\]<>""\s]+)",
            RegexOptions.Compiled);

    /// <summary>
    /// Removes duplicate named parameters from a template call.
    /// </summary>
    /// <param name="templatecall">
    /// The template call to process.
    /// </param>
    /// <returns>
    /// The template call after duplicate named parameters have been removed.
    /// When multiple parameters share the same name, only the retained
    /// occurrence determined by the overload's processing rules remains.
    /// </returns>
    public static string RemoveDuplicateTemplateParameters(string templatecall)
    {
        Dictionary<string, string> Params = new();
        return RemoveDuplicateTemplateParameters(templatecall, Params);
    }

    /// <summary>
    /// Removes duplicate named parameters with the same value or a blank value
    /// from a template call.
    /// </summary>
    /// <param name="templateCall">
    /// The template call to clean up.
    /// </param>
    /// <param name="templateParams">
    /// Dictionary containing parameter names and values found in the template call.
    /// </param>
    /// <returns>
    /// The updated template call.
    /// </returns>
    public static string RemoveDuplicateTemplateParameters(
        string templateCall,
        Dictionary<string, string> templateParams)
    {
        string originalTemplateCall = templateCall;
        string updatedTemplateCall = string.Empty;

        while (!updatedTemplateCall.Equals(templateCall))
        {
            templateParams.Clear();

            string pipeCleanedTemplate =
                PipeCleanedTemplate(templateCall);

            updatedTemplateCall = templateCall;

            foreach (Match m in AnyParam.Matches(pipeCleanedTemplate))
            {
                string paramValue =
                    templateCall
                        .Substring(
                            m.Groups[2].Index,
                            m.Groups[2].Length)
                        .Trim();

                string paramName =
                    m.Groups[1].Value.Trim();

                if (!templateParams.ContainsKey(paramName))
                {
                    templateParams.Add(
                        paramName,
                        paramValue);
                }
                else
                {
                    // Do not remove parameter if it ends with a digit
                    // (e.g. last2); it is more likely to need renaming
                    // (e.g. last3) than removal.
                    if (Regex.IsMatch(paramName, @".[0-9]$"))
                    {
                        continue;
                    }

                    templateParams.TryGetValue(
                        paramName,
                        out string earlierParamValue);

                    // Remove this parameter if its value matches the earlier one,
                    // or if either value is blank.
                    if (paramValue.Equals(earlierParamValue) ||
                        paramValue.Length == 0 ||
                        earlierParamValue.Length == 0)
                    {
                        bool removeLastMatch =
                            paramValue.Length == 0;

                        templateCall = RemoveTemplateParameter(
                            templateCall,
                            paramName,
                            removeLastMatch);

                        break;
                    }
                }
            }
        }

        // Check for URL breakage caused by unescaped pipes in the URL.
        if (!templateCall.Equals(originalTemplateCall))
        {
            string originalUrl =
                CiteUrl
                    .Match(originalTemplateCall)
                    .Groups[1]
                    .Value
                    .TrimEnd('|');

            if (originalUrl.Length > 0 &&
                !CiteUrl
                    .Match(templateCall)
                    .Groups[1]
                    .Value
                    .Equals(originalUrl))
            {
                return originalTemplateCall;
            }
        }

        return templateCall;
    }

    /// <summary>
    /// Matches a named template parameter and its value.
    /// </summary>
    /// <remarks>
    /// Capture group 1 contains the parameter name, and capture group 2 contains
    /// the parameter value.
    /// </remarks>
    private static readonly Regex AnyParam =
        new(
            @"\|\s*([^{}\|<>\r\n=]+)\s*=\s*([^}|]*)(?=\||}}$)");

    /// <summary>
    /// Finds duplicate named parameters in a template invocation.
    /// </summary>
    /// <param name="templateCall">
    /// The template invocation to inspect.
    /// </param>
    /// <returns>
    /// A dictionary mapping each duplicate parameter's starting position to its
    /// length within the template invocation.
    /// </returns>
    public static Dictionary<int, int> DuplicateTemplateParameters(
        string templateCall)
    {
        Dictionary<int, int> duplicates = new();
        HashSet<string> parameterNames = new();

        foreach (Match match in AnyParam.Matches(
                     PipeCleanedTemplate(templateCall)))
        {
            string parameterName = match.Groups[1].Value.Trim();

            if (!parameterNames.Add(parameterName))
            {
                duplicates.Add(
                    match.Index,
                    match.Length);
            }
        }

        return duplicates;
    }

    /// <summary>
    /// Matches an empty template argument or a pipe immediately before the
    /// template's closing braces.
    /// </summary>
    /// <remarks>
    /// Capture group 1 contains the preceding pipe and any whitespace that
    /// follows it.
    /// </remarks>
    private static readonly Regex SpacedPipes =
        new(@"(\|\s*)(?:\||}})");

    /// <summary>
    /// Removes excess pipes from template calls, any where two pipes with no value/only whitespace between
    /// </summary>
    /// <param name="templatecall">The template call to clean up</param>
    /// <returns>The updated template call</returns>
    public static string RemoveExcessTemplatePipes(string templatecall)
    {
        if (SpacedPipes.IsMatch(templatecall))
        {
            string originalURL = CiteUrl.Match(templatecall).Groups[1].Value.TrimEnd("|".ToCharArray()), originalTemplateCall = templatecall;
            string pipecleanedtemplate = PipeCleanedTemplate(templatecall);

            while (SpacedPipes.IsMatch(pipecleanedtemplate))
            {
                Match m = SpacedPipes.Match(pipecleanedtemplate);

                // imatch is like "|   |" or "| }}" so remove first | and whitespace
                templatecall = templatecall.Remove(m.Index, m.Groups[1].Length);

                pipecleanedtemplate = PipeCleanedTemplate(templatecall);
            }

            // check for URL breakage due to unescaped pipes in URL
            if (originalURL.Length > 0 && !CiteUrl.Match(templatecall).Groups[1].Value.Equals(originalURL))
                return originalTemplateCall;
        }

        return templatecall;
    }

    /// <summary>
    /// Checks a template call that uses named parameters for unknown parameters.
    /// </summary>
    /// <param name="templateCall">
    /// The template call to inspect.
    /// </param>
    /// <param name="knownParameters">
    /// The collection of known template parameter names. Entries should be lowercase.
    /// </param>
    /// <returns>
    /// A list containing any unknown parameter names found in the template call.
    /// </returns>
    public static List<string> UnknownTemplateParameters(
        string templateCall,
        List<string> knownParameters)
    {
        List<string> unknowns = new();

        string pipeCleanedTemplate =
            PipeCleanedTemplate(templateCall);

        foreach (Match match in AnyParam.Matches(pipeCleanedTemplate))
        {
            string paramName =
                match.Groups[1].Value.Trim();

            if (!knownParameters.Contains(paramName.ToLower()))
            {
                unknowns.Add(paramName);
            }
        }

        return unknowns;
    }

    /// <summary>
    /// Returns the locations of unknown named parameters within a template call.
    /// </summary>
    /// <param name="templateCall">
    /// The complete template invocation to inspect.
    /// </param>
    /// <param name="knownParameters">
    /// The collection of recognized parameter names.
    /// </param>
    /// <returns>
    /// A dictionary mapping each unknown parameter's starting offset
    /// to its length, relative to the beginning of the template call.
    /// </returns>
    public static Dictionary<int, int> UnknownTemplateParameterLocations(
        string templateCall,
        List<string> knownParameters)
    {
        Dictionary<int, int> locations = new();

        string pipeCleanedTemplate =
            PipeCleanedTemplate(templateCall);

        foreach (Match match in AnyParam.Matches(pipeCleanedTemplate))
        {
            string parameterName =
                match.Groups[1].Value.Trim();

            if (!knownParameters.Contains(
                parameterName,
                StringComparer.OrdinalIgnoreCase))
            {
                Group parameterGroup = match.Groups[1];

                locations.Add(
                    parameterGroup.Index,
                    parameterGroup.Length);
            }
        }

        return locations;
    }

    /// <summary>
    /// Matches one or more whitespace characters at the beginning of a string.
    /// </summary>
    private static readonly Regex StartWhitespace =
        new(@"^\s+");

    /// <summary>
    /// Sets the template parameter value to the new value input, only if the template already has the parameter (with or without a value)
    /// </summary>
    /// <param name="templateCall">The template call to update</param>
    /// <param name="parameter">The template parameter</param>
    /// <param name="newvalue">The new value for the parameter</param>
    /// <returns>The updated template call</returns>
    public static string UpdateTemplateParameterValue(string templateCall, string parameter, string newvalue)
    {
        // HACK we are allowing matching on tilde character around parameter name to represent cleaned HTML comment, so may falsely match
        // on stray templates with stray tildes. Will that ever happen?
        Regex paramRegex = new Regex(@"\|[\s~]*" + Regex.Escape(parameter) + @"[\s~]*= *\s*?(.*?)\s*(?=(?:\||}}$))", RegexOptions.Singleline);

        string pipecleanedtemplate = PipeCleanedTemplate(templateCall, true);

        Match m = paramRegex.Match(pipecleanedtemplate);

        if (m.Success)
        {
            int start = m.Groups[1].Index, valuelength = m.Groups[1].Length;

            // retain any newlines at start of parameter value if existing parameter has value
            string startNewline = StartWhitespace.Match(m.Groups[1].Value).Value;
            if (startNewline.Length > 0 && m.Groups[1].Value.Trim().Length > 0)
                newvalue = startNewline + newvalue;

            return (templateCall.Substring(0, start) + newvalue + templateCall.Substring(start + valuelength));
        }

        return templateCall;
    }

    /// <summary>
    /// Merges the values of given parameters to a new one for a template call
    /// </summary>
    /// <param name="templateCall">The template call</param>
    /// <param name="parameters">List of parameters requested</param>
    /// <param name="newparameter">The new value for the parameter</param>
    /// <param name="caseInsensitiveParameterNames">Whether to match case insensitively on parameter name</param>
    /// <returns>List of parameter values</returns>
    public static string MergeTemplateParametersValues(string templateCall, List<string> parameters, string newparameter, bool caseInsensitiveParameterNames)
    {
        string combined = string.Empty;

        foreach (string p in parameters)
        {
            combined += GetTemplateParameterValue(templateCall, p) + " ";
            templateCall = RemoveTemplateParameter(templateCall, p, false);
        }

        templateCall = AppendParameterToTemplate(templateCall, newparameter, combined, false);
        return templateCall;
    }

    /// <summary>
    /// Replacement character used when temporarily masking matched text.
    /// </summary>
    private const char RepWith = '#';

    /// <summary>
    /// Matches text enclosed in a single pair of square brackets while allowing
    /// nested square brackets within the matched content.
    /// </summary>
    /// <remarks>
    /// Uses a balancing group named <c>DEPTH</c> to ensure nested brackets are
    /// balanced before the closing bracket is accepted.
    /// </remarks>
    private static readonly Regex SingleSquareBrackets =
        new(
            @"\[((?>[^\[\]]+|\[(?<DEPTH>)|\](?<-DEPTH>))*(?(DEPTH)(?!))\])",
            RegexOptions.Compiled | RegexOptions.ExplicitCapture);

    /// <summary>
    /// Removes pipes that are not the pipe indicating the end of the parameter's value
    /// </summary>
    /// <param name="templateCall">The template call to clean</param>
    /// <param name="commentsastilde"></param>
    /// <returns>The pipe cleaned template call</returns>
    public static string PipeCleanedTemplate(string templateCall, bool commentsastilde)
    {
        if (templateCall.Length < 5)
            return templateCall;

        string restoftemplate = templateCall.Substring(3);
        // clear out what may contain pipes that are not the pipe indicating the end of the parameter's value
        // Contains checks for performance gain
        if (restoftemplate.Contains(@"{{"))
            restoftemplate = ReplaceWith(restoftemplate, WikiRegexes.NestedTemplates, RepWith);
        if (restoftemplate.Contains(@"[["))
            restoftemplate = ReplaceWith(restoftemplate, WikiRegexes.SimpleWikiLink, RepWith);
        if (restoftemplate.Contains(@"["))
            restoftemplate = ReplaceWith(restoftemplate, SingleSquareBrackets, RepWith);
        if (restoftemplate.Contains(@"<"))
        {
            restoftemplate = commentsastilde
                ? ReplaceWith(restoftemplate, WikiRegexes.Comments, '~')
                : ReplaceWithSpaces(restoftemplate, WikiRegexes.Comments);

            restoftemplate = ReplaceWith(restoftemplate, WikiRegexes.AllTags, RepWith);
            restoftemplate = ReplaceWith(restoftemplate, WikiRegexes.Refs, RepWith);
        }
        return (templateCall.Substring(0, 3) + restoftemplate);
    }

    /// <summary>
    /// Removes pipes that are not the pipe indicating the end of the parameter's value
    /// </summary>
    /// <param name="templateCall">The template call to clean</param>
    /// <returns>The pipe cleaned template call</returns>
    private static string PipeCleanedTemplate(string templateCall)
    {
        return PipeCleanedTemplate(templateCall, false);
    }

    /// <summary>
    /// Adds a parameter of value to templateCall if one doesn't already exist
    /// </summary>
    /// <param name="templateCall">The template call to update</param>
    /// <param name="parameter">The template parameter</param>
    /// <param name="value">The value for the parameter if one doesn't already exist</param>
    /// <param name="prependSpace">Whether to include a space before the new value</param>
    /// <returns>The updated template call</returns>
    public static string AddTemplateParameterValue(string templateCall, string parameter, string value, bool prependSpace)
    {
        var existingValues = GetTemplateParameterValues(templateCall);
        // If there's an existing value, don't override it.
        if (existingValues.ContainsKey(parameter))
            return templateCall;

        return SetTemplateParameterValue(templateCall, parameter, value, prependSpace);
    }

    /// <summary>
    /// Sets the template parameter value to the new value input: if the template already has the parameter then its value is updated, otherwise the new value is appended
    /// </summary>
    /// <param name="templateCall">The template call to update</param>
    /// <param name="parameter">The template parameter</param>
    /// <param name="newValue">The new value for the parameter</param>
    /// <param name="prependSpace">Whether to include a space before the new value</param>
    /// <returns>The updated template call</returns>
    public static string SetTemplateParameterValue(string templateCall, string parameter, string newValue, bool prependSpace)
    {
        if (GetTemplateParameterValue(templateCall, parameter).Equals(newValue))
            return templateCall;

        if (prependSpace)
            newValue = " " + newValue;

        // first try to update existing field's value
        string updatedTemplate = UpdateTemplateParameterValue(templateCall, parameter, newValue);

        // if no update then append value in new field
        if (updatedTemplate.Equals(templateCall))
            updatedTemplate = AppendParameterToTemplate(templateCall, parameter, newValue);

        return updatedTemplate;
    }

    /// <summary>
    /// Sets the template parameter value to the new value input: if the template already has the parameter then its value is updated, otherwise the new value is appended
    /// </summary>
    /// <param name="templateCall">The template call to update</param>
    /// <param name="parameter">The template parameter</param>
    /// <param name="newValue">The new value for the parameter</param>
    /// <returns>The updated template call</returns>
    public static string SetTemplateParameterValue(string templateCall, string parameter, string newValue)
    {
        return SetTemplateParameterValue(templateCall, parameter, newValue, false);
    }

    /// <summary>
    /// Returns the name of the input template, excess whitespace removed, underscores replaced with spaces
    /// </summary>
    /// <param name="templateCall">the template call</param>
    /// <returns>the template name</returns>
    public static string GetTemplateName(string templateCall)
    {
        string name = WikiRegexes.TemplateNameRegex.Match(templateCall).Groups[1].Value;
        return Regex.Replace(name, @"[\s_]+", " ").Trim();
    }

    /// <summary>
    /// Creates a regular expression that matches template names, including an
    /// optional localized Template namespace prefix.
    /// </summary>
    /// <returns>
    /// A regular expression that captures the template name in capture group 1.
    /// </returns>
    /// <remarks>
    /// The localized Template namespace is used when available. Whitespace and
    /// underscores are permitted before the namespace colon, and the pattern also
    /// permits comments or protected placeholder markers between the template name
    /// and its first separator.
    /// </remarks>
    public static Regex TemplateNameRegex()
    {
        string templateNamespace =
            Variables.NamespacesCaseInsensitive.ContainsKey(Namespace.Template)
                ? Variables.NamespacesCaseInsensitive[Namespace.Template]
                : "[Tt]emplate:";

        // Allow whitespace or underscores before the namespace colon.
        templateNamespace = Regex.Replace(
            templateNamespace,
            @":$",
            @"[\s_]*:");

        return new Regex(
            @"{{\s*(?::?[\s_]*" +
            templateNamespace +
            @"[\s_]*)?([^\|{}]+?)(?:\s*(?:<!--.*?-->|⌊⌊⌊⌊M?\d+⌋⌋⌋⌋)\s*)?\s*(?:\||:|}})");
    }

    /// <summary>
    /// Renames all matches of the given template name in the input text to the new name given
    /// </summary>
    /// <param name="articleText">the page text</param>
    /// <param name="templateName">the old template name</param>
    /// <param name="newTemplateName">the new template name</param>
    /// <returns>The updated article text</returns>
    public static string RenameTemplate(string articleText, string templateName, string newTemplateName)
    {
        return RenameTemplate(articleText, templateName, newTemplateName, true);
    }

    /// <summary>
    /// Renames all matches of the given template name in the input text to the new name given
    /// </summary>
    /// <param name="articleText">the page text</param>
    /// <param name="templateName">the old template name</param>
    /// <param name="newTemplateName">the new template name</param>
    /// <param name="keepFirstLetterCase">Whether to keep the first letter casing of the existing template</param>
    /// <returns>The updated article text</returns>
    public static string RenameTemplate(string articleText, string templateName, string newTemplateName, bool keepFirstLetterCase)
    {
        return NestedTemplateRegex(templateName).Replace(articleText, m => RenameTemplateME(m, newTemplateName, keepFirstLetterCase));
    }

    /// <summary>
    /// Renames the input template to the new name given
    /// </summary>
    /// <param name="templateCall">the template call</param>
    /// <param name="newtemplatename">the new template name</param>
    /// <returns></returns>
    public static string RenameTemplate(string templateCall, string newtemplatename)
    {
        return RenameTemplate(templateCall, newtemplatename, true);
    }

    /// <summary>
    /// Renames the input template to the new name given
    /// </summary>
    /// <param name="templateCall">the template call</param>
    /// <param name="newtemplatename">the new template name</param>
    /// <param name="keepFirstLetterCase">Whether to keep the first letter casing of the existing template. If false, casing of new template name is used.</param>
    /// <returns></returns>
    public static string RenameTemplate(string templateCall, string newtemplatename, bool keepFirstLetterCase)
    {
        return NestedTemplateRegex(GetTemplateName(templateCall)).Replace(templateCall, m => RenameTemplateME(m, newtemplatename, keepFirstLetterCase));
    }

    /// <summary>
    /// Replaces the name of a matched template while optionally preserving the
    /// capitalization of its first letter.
    /// </summary>
    /// <param name="match">
    /// The template match containing the template name and surrounding markup.
    /// </param>
    /// <param name="newTemplateName">
    /// The new name to assign to the template.
    /// </param>
    /// <param name="keepFirstLetterCase">
    /// <see langword="true"/> to preserve the first-letter capitalization of the
    /// original template name; otherwise, <see langword="false"/>.
    /// </param>
    /// <returns>
    /// The template text with the template name replaced.
    /// </returns>
    private static string RenameTemplateME(
        Match match,
        string newTemplateName,
        bool keepFirstLetterCase)
    {
        string originalTemplateName =
            match.Groups[2].Value;

        if (keepFirstLetterCase &&
            !newTemplateName.StartsWith("subst:"))
        {
            newTemplateName =
                TurnFirstToUpper(originalTemplateName).Equals(originalTemplateName)
                    ? TurnFirstToUpper(newTemplateName)
                    : TurnFirstToLower(newTemplateName);
        }

        return match.Groups[1].Value +
            newTemplateName +
            match.Groups[3].Value;
    }

    /// <summary>
    /// Renames the input template to the new name given
    /// </summary>
    /// <param name="articletext">the page text</param>
    /// <param name="templatename">the template call</param>
    /// <param name="newtemplatename">the new template name</param>
    /// <param name="count">The number of templates to rename</param>
    /// <returns></returns>
    public static string RenameTemplate(string articletext, string templatename, string newtemplatename, int count)
    {
        return NestedTemplateRegex(templatename).Replace(articletext, "$1" + newtemplatename + "$3", count);
    }

    /// <summary>
    /// Regex fragment that matches the opening markup and name prefix of a
    /// template when constructing a nested-template pattern.
    /// </summary>
    private const string NestedTemplateRegexStart =
        @"({{[\s_]*)(?:";

    /// <summary>
    /// Regex fragment that matches the remainder of a template when constructing
    /// a nested-template pattern, including optional parameters and nested braces.
    /// </summary>
    /// <remarks>
    /// Uses the balancing group <c>DEPTH</c> to ensure that nested braces within
    /// template parameters are balanced.
    /// </remarks>
    private const string NestedTemplateRegexEnd =
        @"([\s_]*(?:<!--[^>]*?-->\s*|⌊⌊⌊⌊M?\d+⌋⌋⌋⌋\s*)?(\|((?>[^\{\}]+|\{(?<DEPTH>)|\}(?<-DEPTH>))*(?(DEPTH)(?!))))?\}\})";

    /// <summary>
    /// Returns a regex to match the input template
    /// Supports nested templates and comments at end of template name
    /// </summary>
    /// <param name="templateName">The template name</param>
    /// <returns>A Regex matching calls to the template, match group 2 being the template name, group 3 is template arguments from bar to end, group 4 is arguments from bar without final }}</returns>
    public static Regex NestedTemplateRegex(string templateName)
    {
        return NestedTemplateRegex(templateName, false);
    }

    /// <summary>
    /// Returns a regex to match the input template
    /// Supports nested templates and comments at end of template call
    /// </summary>
    /// <param name="templateName">The template name</param>
    /// <param name="compiled">Whether to return a compiled regex</param>
    /// <returns>A Regex matching calls to the template, match group 2 being the template name, group 3 is template arguments from bar to end, group 4 is arguments from bar without final }}</returns>
    public static Regex NestedTemplateRegex(string templateName, bool compiled)
    {
        if (templateName.Length == 0)
            return null;

        return NestedTemplateRegex(new[] { templateName }, compiled);
    }

    /// <summary>
    /// Returns a regex to match the input templates
    /// Supports nested templates and comments at end of template call
    /// </summary>
    /// <param name="templateNames">The list of template names</param>
    /// <returns>A Regex matching calls to the template, match group 2 being the template name, group 3 is template arguments from bar to end, group 4 is arguments from bar without final }}</returns>
    public static Regex NestedTemplateRegex(ICollection<string> templateNames)
    {
        return NestedTemplateRegex(templateNames, false);
    }

    /// <summary>
    /// Returns a regex to match the input templates
    /// Supports nested templates and comments at end of template name
    /// </summary>
    /// <param name="templateNames">The list of template names</param>
    /// <param name="compiled">Whether to return a compiled regex</param>
    /// <returns>A Regex matching calls to the template, match group 2 being the template name, group 3 is template arguments from bar to end, group 4 is arguments from bar without final }}</returns>
    public static Regex NestedTemplateRegex(ICollection<string> templateNames, bool compiled)
    {
        if (!templateNames.Any())
            return null;

        string templateNamespace;

        if (!Variables.NamespacesCaseInsensitive.TryGetValue(Namespace.Template, out templateNamespace))
            templateNamespace = "[Tt]emplate:";

        // support (deprecated) {{msg:Foo}} syntax
        if (string.IsNullOrEmpty(Variables.LangCode) || Variables.LangCode.Equals("en"))
            templateNamespace = Regex.Replace(templateNamespace, @"(.+?):$", @"(?:$1|[Mm]sg):");

        // allow whitespace before semicolon
        templateNamespace = Regex.Replace(templateNamespace, @":$", @"[\s_]*:");

        StringBuilder theRegex = new StringBuilder(NestedTemplateRegexStart + @":?[\s_]*" + templateNamespace + @"[\s_]*\s*)?(");

        foreach (string name in templateNames)
        {
            string name2 = Regex.Escape(name.Trim().Replace('_', ' ')).Replace(@"\ ", @"[_\s]+");
            theRegex.Append(FirstLetterCaseInsensitive(name2));
            theRegex.Append("|");
        }

        theRegex[theRegex.Length - 1] = ')';
        theRegex.Append(NestedTemplateRegexEnd);

        if (compiled)
            return new Regex(theRegex.ToString(), RegexOptions.Compiled);

        return new Regex(theRegex.ToString());
    }

    /// <summary>
    /// Returns whether <paramref name="templateCall"/> is a section template or has reason parameter
    /// </summary>
    /// <param name="templateCall"></param>
    /// <returns></returns>
    public static bool IsSectionOrReasonTemplate(string templateCall)
    {
        return IsSectionOrReasonTemplate(templateCall, "");
    }

    /// <summary>
    /// Returns whether template call is a section template or has reason parameter
    /// Checks <paramref name="articletext"/> for any {{multiple issues}} section templates
    /// </summary>
    /// <param name="templateCall"></param>
    /// <param name="articletext"></param>
    /// <returns></returns>
    public static bool IsSectionOrReasonTemplate(string templateCall, string articletext)
    {
        return ((WikiRegexes.NestedTemplates.IsMatch(templateCall) && GetTemplateArgument(templateCall, 1).Equals("section"))
                || GetTemplateParameterValue(WikiRegexes.MultipleIssues.Match(articletext).Value, "section").Equals("y")
                || GetTemplateParameterValue(templateCall, "reason", true).Length > 0);
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="templateCall">The current template invocation</param>
    /// <param name="order">Order of template parameters to be used. Any others will be put to the end</param>
    /// <returns></returns>
    public static string SortTemplateCallParameters(string templateCall, List<string> order)
    {
        var existingValues = GetTemplateParameterValues(templateCall);
        var sorted = SortDictionaryPairs(existingValues, order);

        // TODO: There's gotta be a better way to reconstruct the template...
        string newTemplate = RemoveTemplateParameters(templateCall, existingValues.Keys.ToList());

        foreach (KeyValuePair<string, string> kvp in sorted)
        {
            newTemplate = AppendParameterToTemplate(newTemplate, kvp.Key, kvp.Value);
        }

        return newTemplate;
    }

    /// <summary>
    /// Sorts a dictionary <paramref name="pairs"/> using <paramref name="order"/> as the sorting order
    /// </summary>
    /// <param name="pairs"></param>
    /// <param name="order"></param>
    /// <returns></returns>
    public static IDictionary<string, string> SortDictionaryPairs(Dictionary<string, string> pairs, List<string> order)
    {
        return new Dictionary<string, string>(pairs.SortBy(order));
    }

    /// <summary>
    /// returns true if testnode is the same or a subnode of refnode
    /// </summary>
    /// <param name="refnode"></param>
    /// <param name="testnode"></param>
    /// <returns></returns>
    public static bool IsSubnodeOf(TreeNode refnode, TreeNode testnode)
    {
        for (TreeNode t = testnode; t != null; t = t.Parent)
        {
            if (ReferenceEquals(refnode, t))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Matches supported magic-word templates whose names are written in lowercase.
    /// </summary>
    private static readonly Regex LowerMagicWordTemplates =
        Tools.NestedTemplateRegex(
            [
                "namespace",
            "numberofarticles",
            "padleft"
            ]);

    /// <summary>
    /// Replaces magic word templates with magic words, ignores templates with no arguments
    /// </summary>
    /// <param name="articleText">The article text</param>
    /// <returns>The updated article text</returns>
    public static string TemplateToMagicWord(string articleText)
    {
        return WikiRegexes.MagicWordTemplates.Replace(articleText, TemplateToMagicWordME);
    }

    /// <summary>
    /// Converts a template invocation into the equivalent MediaWiki magic word
    /// syntax when the template accepts one or more arguments.
    /// </summary>
    /// <param name="m">
    /// The regular expression match representing the template invocation.
    /// </param>
    /// <returns>
    /// The converted magic word invocation, or the original template text when
    /// the template has no arguments.
    /// </returns>
    /// <remarks>
    /// Most MediaWiki magic words are conventionally written in uppercase.
    /// However, a small number (such as <c>namespace</c>,
    /// <c>numberofarticles</c>, and <c>padleft</c>) are defined using lowercase
    /// names and must retain that casing.
    /// </remarks>
    private static string TemplateToMagicWordME(Match m)
    {
        if (GetTemplateArgumentCount(m.Value) == 0)
            return m.Value;

        // namespace, numberofarticles, padleft must be lowercase, others must be UPPERCASE
        // Magic words without arguments remain ordinary template calls.
        string magicWord = LowerMagicWordTemplates.IsMatch(m.Value.ToLower())
            ? m.Groups[2].Value.ToLower()
            : m.Groups[2].Value.ToUpper();

        return @"{{" +
               magicWord +
               @":" +
               m.Groups[3].Value.Trim().TrimStart('|');
    }

    /// <summary>
    /// Joins a list of strings using the comma separator appropriate for the
    /// current wiki language.
    /// </summary>
    /// <param name="items">
    /// The items to concatenate.
    /// </param>
    /// <returns>
    /// A comma-separated string using either the Western comma or the Arabic
    /// comma, depending on the current language.
    /// </returns>
    /// <remarks>
    /// Arabic, Egyptian Arabic, and Persian use the Arabic comma (U+060C)
    /// instead of the Western comma.
    /// </remarks>
    public static string ListToStringCommaSeparator(List<string> items)
    {
        // TODO (localization): Consider centralizing locale-specific punctuation,
        // including the Arabic comma, into a shared localization helper so all edit
        // summaries and user-visible lists use the same separator rules.
        if (Variables.LangCode.Equals("ar") ||
            Variables.LangCode.Equals("arz") ||
            Variables.LangCode.Equals("fa"))
        {
            return string.Join("، ", items);
        }

        return string.Join(", ", items);
    }

    /// <summary>
    /// Creates a string from a list with the following additions:
    /// Specify a <paramref name="separator"/> to be used between all elements in the list
    /// Specify a <paramref name="suffix"/> to be added to each element in the list
    /// Specify a <paramref name="lastSeparator"/> that will be used between the last two elements in the list
    /// </summary>
    public static string ListToStringWithSeparatorAndWordSuffix(List<string> items, string separator, string suffix, string lastSeparator)
    {
        string ret = string.Empty;
        for (int i = 0; i < items.Count; i++)
        {
            if (i + 1 == items.Count)
                ret += items[i] + suffix + lastSeparator;
            else if (i == items.Count)
                ret += items[i] + suffix;
            else
                ret += items[i] + suffix + separator;
        }
        return ret;
    }

    /// <summary>
    /// Replaces escaped characters in XML with the single character: apostrophe, quote, greater than, less than, ampersand
    /// </summary>
    /// <param name="s"></param>
    /// <returns></returns>
    public static string UnescapeXML(string s)
    {
        if (string.IsNullOrEmpty(s))
        {
            return s;
        }

        return s.Replace("&apos;", "'")
            .Replace("&quot;", "\"")
            .Replace("&gt;", ">")
            .Replace("&lt;", "<")
            .Replace("&amp;", "&");
    }

    /// <summary>
    /// Restores diacritics to words in text by matching them against words from
    /// an equivalent version of the text that contains diacritics.
    /// </summary>
    /// <param name="withDiacritics">
    /// The text containing the original words with diacritics.
    /// </param>
    /// <param name="withoutDiacritics">
    /// The text in which matching words should have their diacritics restored.
    /// </param>
    /// <returns>
    /// The text with diacritics restored where a unique matching word can be
    /// identified.
    /// </returns>
    public static string ReAddDiacritics(
        string withDiacritics,
        string withoutDiacritics)
    {
        foreach (Match match in WikiRegexes.RegexWordApostrophes.Matches(withDiacritics))
        {
            string withoutWord =
                RemoveDiacritics(match.Value);

            // Don't replace if there are multiple matches, as it cannot be
            // determined which word corresponds to the original.
            if (Regex.Matches(
                    withoutDiacritics,
                    @"\b" + Regex.Escape(withoutWord) + @"\b").Count == 1)
            {
                withoutDiacritics = Regex.Replace(
                    withoutDiacritics,
                    @"\b" + Regex.Escape(withoutWord) + @"\b",
                    match.Value);
            }
        }

        return withoutDiacritics;
    }

    /// <summary>
    /// Handles temporary HTTP/API failures that may succeed if retried.
    /// </summary>
    /// <param name="exception">
    /// The HTTP request exception thrown by the request.
    /// </param>
    /// <returns>
    /// true if the exception was handled and the caller should retry;
    /// false if the exception should be re-thrown.
    /// </returns>
    public static bool HandleHttpException(HttpRequestException exception)
    {
        if (exception?.StatusCode is not HttpStatusCode statusCode)
            return false;

        if (statusCode == HttpStatusCode.RequestTimeout ||
            statusCode == HttpStatusCode.BadGateway ||
            statusCode == HttpStatusCode.ServiceUnavailable ||
            statusCode == HttpStatusCode.GatewayTimeout ||
            (int)statusCode == 429)
        {
            Thread.Sleep(5000);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Gets the cookie container associated with the supplied Twain session and URL.
    /// </summary>
    /// <param name="url">
    /// The URL for which cookies are requested.
    /// </param>
    /// <param name="awb">
    /// The Twain instance containing the session and editor information.
    /// </param>
    /// <returns>
    /// The session editor's cookie container when the URL belongs to that editor;
    /// otherwise, a new empty <see cref="CookieContainer"/>.
    /// </returns>
    public static CookieContainer GetCookieContainer(
        string url,
        IAutoWikiBrowser awb)
    {
        if (awb == null ||
            awb.TheSession == null)
        {
            return new CookieContainer();
        }

        Session session = awb.TheSession;

        ApiEdit syncEditor =
            session.Editor != null
                ? session.Editor.SynchronousEditor
                : null;

        if (syncEditor != null &&
            !string.IsNullOrEmpty(syncEditor.URL) &&
            url.StartsWith(syncEditor.URL))
        {
            return syncEditor.Cookies ??
                new CookieContainer();
        }

        return new CookieContainer();
    }

    /// <summary>
    /// Gets the appropriate user-agent string for the supplied Twain session.
    /// </summary>
    /// <param name="awb">
    /// Optional instance containing the current session.
    /// </param>
    /// <returns>
    /// The authenticated user-agent when a logged-in user is available;
    /// otherwise, the standard AWB user-agent.
    /// </returns>
    public static string GetRequestUserAgent(IAutoWikiBrowser awb)
    {
        if (awb == null || awb.TheSession == null)
            return DefaultUserAgentString;

        UserInfo user = awb.TheSession.User;

        if (user == null ||
            !user.IsLoggedIn ||
            string.IsNullOrEmpty(user.Name))
        {
            return DefaultUserAgentString;
        }

        return AuthUserAgentString.Replace(
            "###",
            string.Format(
                "{0}:{1}; User:{2}",
                Variables.Project,
                Variables.LangCode,
                user.Name));
    }

    /// <summary>
    /// Calculates md5sum of a string, see http://msdn.microsoft.com/en-us/library/system.security.cryptography.md5%28v=vs.110%29.aspx
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    public static string GetMd5Sum(string input)
    {
        System.Security.Cryptography.MD5 md5Hasher = System.Security.Cryptography.MD5.Create();

        byte[] data = md5Hasher.ComputeHash(Encoding.Default.GetBytes(input));

        StringBuilder res = new StringBuilder();

        // Format each byte as a hexadecimal string.
        foreach (byte t in data)
        {
            res.Append(t.ToString("x2"));
        }

        return res.ToString();
    }
}