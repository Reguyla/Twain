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

using Twain.Core.Parse.References;
using Twain.Core.Parse.Shared;

namespace Twain.Core.Parse;

/// <summary>
/// Provides functions for editing wiki text, such as formatting and re-categorization.
/// </summary>
public partial class Parsers
{
    private const string InlineCitationCleanupTemplatesRp = @"(?:Author incomplete|Author missing|Citation broken|Citation not found|Clarify|Date missing|Episode|ISBN missing|Page needed|Publisher missing|Season needed|Time needed|Title incomplete|Title missing|Volume needed|Year missing|rp)";
    private const string OutofOrderRefs = @"(<ref\s+name\s*=\s*(?:""|')?([^<>""=]+?)(?:""|')?\s*(?:\/\s*|>[^<>]+</ref)>)(\s*{{\s*" + InlineCitationCleanupTemplatesRp + @"(?:(?>[^\{\}]+|\{(?<DEPTH>)|\}(?<-DEPTH>))*(?(DEPTH)(?!))}}))?(\s*)(<ref\s+name\s*=\s*(?:""|')?([^<>""=]+?)(?:""|')?\s*(?:\/\s*|>[^<>]+</ref)>)(\s*{{\s*" + InlineCitationCleanupTemplatesRp + @"(?:(?>[^\{\}]+|\{(?<DEPTH>)|\}(?<-DEPTH>))*(?(DEPTH)(?!))}}))?";
    private static readonly Regex OutofOrderRefs1 = new Regex(@"(<ref>[^<>]+</ref>)(\s*)(<ref\s+name\s*=\s*(?:""|')?([^<>""=]+?)(?:""|')?\s*(?:\/\s*|>[^<>]+</ref)>)(\s*{{\s*" + InlineCitationCleanupTemplatesRp + @"(?:(?>[^\{\}]+|\{(?<DEPTH>)|\}(?<-DEPTH>))*(?(DEPTH)(?!))}}))?", RegexOptions.IgnoreCase | RegexOptions.Singleline);
    private static readonly Regex OutofOrderRefs2 = new Regex(OutofOrderRefs, RegexOptions.IgnoreCase | RegexOptions.Singleline);

    // regex below ensures a forced match on second and third of consecutive references
    private static readonly Regex OutofOrderRefs3 = new Regex(@"(?<=\s*(?:\/\s*|>[^<>]+</ref)>\s*(?:{{\s*" + InlineCitationCleanupTemplatesRp + @"\s*\|[^{}]+}})?)" + OutofOrderRefs, RegexOptions.IgnoreCase | RegexOptions.Singleline);

    private static readonly Regex RefsTag = new Regex(@"<\s*references");

    /// <summary>
    /// Reorders references so that they appear in numerical order, allows for use of {{rp}}, doesn't modify grouped references [[WP:REFGROUP]]
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public static string ReorderReferences(string articleText)
    {
        // Do not reorder references when additional attributes
        // prevent reliable determination of reference ordering.
        if (!ReferenceTagSafety.ContainsOnlySimpleReferences(articleText))
            return articleText;

        // do not reorder stuff in the {{refs}} or <references>...</references> section
        int referencestags = RefsTemplateIndex(articleText);

        // build dictionary of all named references and index of first occurrence
        // No need to go collect refs in named refs section: must be used in article
        Dictionary<string, int> NamedRefsIndexes = new();

        foreach (Match n in GetNamedRefs(articleText).Where(m => m.Index <= referencestags))
        {
            if (!NamedRefsIndexes.ContainsKey(n.Groups[2].Value))
                NamedRefsIndexes.Add(n.Groups[2].Value, n.Index);
        }

        for (int i = 0; i < 9; i++) // allows for up to 9 consecutive references
        {
            string articleTextBefore = articleText;

            foreach (Match m in OutofOrderRefs1.Matches(articleText))
            {
                string ref1 = m.Groups[1].Value;
                int ref1Index;
                NamedRefsIndexes.TryGetValue(m.Groups[4].Value, out ref1Index);
                int ref2Index = m.Index;

                if (ref1Index < ref2Index &&
                    ref1Index > 0 &&
                    m.Index + m.Length <= referencestags)
                {
                    string whitespace = m.Groups[2].Value;
                    string rptemplate = m.Groups[5].Value;
                    string ref2 = m.Groups[3].Value;
                    string replacement = ref2 + rptemplate + whitespace + ref1;

                    articleText = articleText
                        .Remove(m.Index, m.Length)
                        .Insert(m.Index, replacement);
                }
            }

            articleText = ReorderRefs(articleText, OutofOrderRefs2, referencestags, NamedRefsIndexes);
            articleText = ReorderRefs(articleText, OutofOrderRefs3, referencestags, NamedRefsIndexes);

            if (articleTextBefore.Equals(articleText))
                break;
        }

        return articleText;
    }

    /// <summary>
    /// Returns the index of the {{reflist}} or {{refs}} or &lt;references&gt; tags, or the articleText length if no tags found
    /// </summary>
    /// <param name="articleText"></param>
    /// <returns></returns>
    private static int RefsTemplateIndex(string articleText)
    {
        Match r1 = WikiRegexes.ReferenceList.Match(articleText);
        if (r1.Success)
            return r1.Index;

        Match r2 = RefsTag.Match(articleText);

        if (r2.Success)
            return r2.Index;

        return articleText.Length;
    }

    private const string RefsPunctuation = @"([,\.;:\?\!])";
    private const string NoPunctuation = @"([^,\.:;\?\!])";
    private static readonly Regex RefsBeforePunctuationR = new Regex(@" *" + WikiRegexes.Refs + @" *" + RefsPunctuation + @"([^,\.:;\?\!]|$)", RegexOptions.IgnoreCase | RegexOptions.Singleline);
    private static readonly Regex RefsBeforePunctuationQuick = new Regex(@"(?<=(?:/|ref) *)> *" + RefsPunctuation);
    private static readonly Regex RefsAfterDupePunctuation = new Regex(NoPunctuation + RefsPunctuation.Replace(@"\!", "") + @"\2 *" + WikiRegexes.Refs, RegexOptions.IgnoreCase | RegexOptions.Singleline);

    private static readonly List<string> FootnoteTemplatesList = new List<string>(new[] { "Efn", "Efn-ua", "Efn-lr", "Sfn", "Shortened footnote", "Shortened footnote template", "Sfnb", "Sfnp", "Sfnm", "SfnRef" });

    // these templates should not have punctuation between the end of a ref and the start of the template, in addition to all the footnote ones
    private static readonly List<string> PunctuationBeforeTheseTemplatesList = new List<string>(new[] { "Rp", "Better source" });
    private static readonly Regex Footnote = Tools.NestedTemplateRegex(FootnoteTemplatesList);
    private static readonly Regex PunctuationBeforeTheseTemplates = Tools.NestedTemplateRegex(FootnoteTemplatesList.Union(PunctuationBeforeTheseTemplatesList).ToList());
    private static readonly Regex PunctuationAfterTemplate = new Regex(@"(?<template>" + PunctuationBeforeTheseTemplates + @")(?<punc>[,\.;:\?])");
    private static readonly Regex TemplateAfterDupePunctuation = new Regex(NoPunctuation + RefsPunctuation + @"\2 *(?<template>" + PunctuationBeforeTheseTemplates + @")");

    private static readonly List<string> RefsAfterPunctuationAllowedLangs = new List<string>(new[] { "en", "simple", "ar", "ary", "arz" });

    /// <summary>
    /// Puts &lt;ref&gt; and {{sfn}} references after punctuation (comma, full stop) per WP:REFPUNC
    /// Applies to en wiki and specific languages only
    /// </summary>
    /// <param name="articleText">The article text</param>
    /// <returns>The updated article text</returns>
    public static string RefsAfterPunctuation(string articleText)
    {
        if (!RefsAfterPunctuationAllowedLangs.Contains(Variables.LangCode))
            return articleText;

        // Preserve complex references until punctuation
        // processing supports structured reference analysis.
        if (!ReferenceTagSafety.ContainsOnlySimpleReferences(articleText))
            return articleText;

        string articleTextOriginal = articleText;
        bool hasPunctuationBeforeTheseTemplates = TemplateExists(GetAllTemplates(articleText), PunctuationBeforeTheseTemplates);

        articleText = RefsBeforePunctuation(articleText);

        if (hasPunctuationBeforeTheseTemplates)
        {
            List<string> allRefs = (from Match m in GetUnnamedRefs(articleText) select m.Value).ToList();
            allRefs.AddRange((from Match m in GetNamedRefs(articleText)
                              select m.Value));

            // do not move punctuation after templates if have any matches on these templates and punctuation within <ref> tags
            // where the punctuation is valid as-is
            if (!allRefs.Any(PunctuationAfterTemplate.IsMatch))
            {
                while (PunctuationAfterTemplate.IsMatch(articleText))
                {
                    articleText = PunctuationAfterTemplate.Replace(articleText, "${punc}${template}");
                    articleText = RefsBeforePunctuation(articleText);
                }
            }
        }

        // Performance: avoid running slow "after punctuation" regexes where possible so split article text
        // on start of template or tag, then look at last two characters of strings, run regexes if last two characters are duplicate punctuation
        // Use DeduplicateList to further improve performance
        List<string> tex = articleText.Split("{<".ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
        tex = Tools.DeduplicateList(tex).Where(t => t.Length > 1).Select(s => s.Substring(s.Length - 2)).ToList();

        bool dupePunctuationFound = Tools.DeduplicateList(tex).Any(s => Regex.IsMatch(s, @"([,\.;:\?])\1"));

        // clean duplicate punctuation before ref, not for !!, could be part of wiki table
        if (dupePunctuationFound)
            articleText = RefsAfterDupePunctuation.Replace(articleText, "$1$2$3");

        if (hasPunctuationBeforeTheseTemplates && dupePunctuationFound)
            articleText = TemplateAfterDupePunctuation.Replace(articleText, "$1$2${template}");

        // if there have been changes need to call FixReferenceTags in case punctuation moved didn't have whitespace after it
        if (!articleTextOriginal.Equals(articleText))
            articleText = FixReferenceTags(articleText);

        return articleText;
    }

    private static readonly Regex LineStartsSemiColon = new Regex(@"^;.*", RegexOptions.Multiline);

    /// <summary>
    /// Moves punctuation after &lt;ref&gt; tags to before the tags; cleans dupe punctuation before &lt;ref&gt; tags
    /// </summary>
    /// <returns>The updated article text</returns>
    /// <param name="articleText">Article text.</param>
    private static string RefsBeforePunctuation(string articleText)
    {
        bool skip = false;
        // 'quick' regexes are used for runtime performance saving
        if (RefsBeforePunctuationQuick.IsMatch(articleText))
        {
            while (!skip && RefsBeforePunctuationR.IsMatch(articleText))
            {
                articleText = RefsBeforePunctuationR.Replace(articleText, m =>
                {
                    // do not move punctuation if colon after ref on a line starting with semi colon
                    if (m.Groups[2].Value.Equals(":") && LineStartsSemiColon.Matches(articleText).Cast<Match>().Any(l => l.Value.Contains(m.Value)))
                    {
                        skip = true;
                        return m.Value;
                    }

                    return m.Groups[2].Value + m.Groups[1].Value + m.Groups[3].Value;
                });
                articleText = RefsAfterDupePunctuation.Replace(articleText, "$1$2$3");
            }
        }
        return articleText;
    }

    /// <summary>
    /// reorders references within the article text based on the input regular expression providing matches for references that are out of numerical order
    /// </summary>
    /// <param name="articleText">the wiki text of the article</param>
    /// <param name="outofOrderRegex">a regular expression representing two references that are out of numerical order</param>
    /// <param name="referencestagindex"></param>
    /// <param name="NamedRefsIndexes"></param>
    /// <returns>the modified article text</returns>
    private static string ReorderRefs(string articleText, Regex outofOrderRegex, int referencestagindex, Dictionary<string, int> NamedRefsIndexes)
    {
        foreach (Match m in outofOrderRegex.Matches(articleText))
        {
            if (m.Index + m.Length <= referencestagindex)
            {
                int ref1Index, ref2Index;
                NamedRefsIndexes.TryGetValue(m.Groups[2].Value, out ref1Index);
                NamedRefsIndexes.TryGetValue(m.Groups[6].Value, out ref2Index);

                if (ref1Index > ref2Index && ref1Index > 0)
                {
                    string ref1 = m.Groups[1].Value;
                    string ref2 = m.Groups[5].Value;
                    string whitespace = m.Groups[4].Value;
                    string rptemplate1 = m.Groups[3].Value;
                    string rptemplate2 = m.Groups[7].Value;

                    string replacement =
                        ref2 + rptemplate2 + whitespace + ref1 + rptemplate1;

                    articleText = articleText
                        .Remove(m.Index, m.Length)
                        .Insert(m.Index, replacement);
                }
            }
            else break; // all further matches beyond refs template
        }

        return articleText;
    }

    private static readonly Regex LongNamedReferences = new Regex(@"(<\s*ref\s+name\s*=\s*(?:""|')?([^<>=\r\n]+?)(?:""|')?\s*>\s*([^<>]{30,}?)\s*<\s*/\s*ref>)", RegexOptions.Compiled);
    private static readonly Regex RefNameStart = new Regex(@"<\s*ref\s+name\s*=\s*(""|')?([^<>=\r\n]+?)(?:""|')?\s*>", RegexOptions.IgnoreCase);

    // Covered by: DuplicateNamedReferencesTests()
    /// <summary>
    /// Where an unnamed reference is a duplicate of another named reference, set the unnamed one to use the named ref
    /// Condenses repeated named reference, provided ref not declared within a template call
    /// Checks for instances of named references with same ref name having different values, does not modify article text in this case
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public static string DuplicateNamedReferences(string articleText)
    {
        // Prevent unsafe consolidation when reference attributes
        // cannot be reliably interpreted by the legacy processor.
        if (!ReferenceTagSafety.ContainsOnlySimpleReferences(articleText))
            return articleText;

        string articleTextOriginal = articleText;
        Dictionary<string, string> NamedRefs = new();

        // disable if known-incompatible templates present
        if (GetAllTemplateDetail(articleText).Any(t => WikiRegexes.NoRefCondensingTemplates.IsMatch(t)))
            return articleText;

        for (; ; )
        {
            bool reparse = false;
            NamedRefs.Clear();
            int reflistIndex = RefsTemplateIndex(articleText);

            // Get list of all refs declared in template calls, don't want to condense any of these
            List<string> templates = GetAllTemplateDetail(articleText).FindAll(t => WikiRegexes.NamedReferences.IsMatch(t));
            List<string> refNamesIntemplates = GetNamedRefs(string.Join(" ", templates.ToArray())).Select(r => r.Groups[2].Value).ToList();

            foreach (Match m in GetNamedRefs(articleText).Where(m => m.Groups[3].Value.Length > 0))
            {
                string refName = m.Groups[2].Value, namedRefValue = m.Groups[3].Value;

                if (!NamedRefs.ContainsKey(namedRefValue))
                {
                    // check for instances of named references with same ref name having different values: requires manual correction of article
                    if (NamedRefs.ContainsValue(refName))
                    {
                        Tools.WriteDebug("DuplicateNamedReferences", "Ref named " + refName + " has conflicting ref values");
                        return articleTextOriginal;
                    }

                    NamedRefs.Add(namedRefValue, refName);
                }
                else
                {
                    // we've already seen this reference, can condense later ones
                    string name2;
                    NamedRefs.TryGetValue(namedRefValue, out name2);

                    if (!string.IsNullOrEmpty(name2) && name2.Equals(refName) && namedRefValue.Length >= 25)
                    {
                        // don't condense refs in {{reflist...}}
                        if (reflistIndex > 0 && m.Index > reflistIndex)
                            continue;

                        // Don't condense if declared in template
                        if (refNamesIntemplates.Contains(refName))
                        {
                            Tools.WriteDebug("DuplicateNamedReferences", "Not condensing ref with name " + refName + " as ref declared in template");
                            continue;
                        }

                        if (m.Index > articleText.Length)
                        {
                            reparse = true;
                            break;
                        }

                        // duplicate citation fixer (both named): <ref name="Fred">(...)</ref>....<ref name="Fred">\2</ref> --> ..<ref name="Fred"/>, minimum 25 characters to avoid short refs
                        string texttomatch = articleText.Substring(0, m.Index);
                        string textaftermatch = articleText.Substring(m.Index);

                        if (textaftermatch.Contains(m.Value))
                        {
                            // retain quote format, if any, of existing named ref
                            string quotesUsed = RefNameStart.Match(m.Value).Groups[1].Value;
                            Tools.ReplaceOnce(ref textaftermatch, m.Value, @"<ref name=" + quotesUsed + refName + quotesUsed + @"/>");
                            articleText = texttomatch + textaftermatch;
                        }
                        else
                        {
                            reparse = true;
                            break;
                        }
                    }
                }
            }

            // duplicate citation fixer (first named): <ref name="Fred">(...)</ref>....<ref>\2</ref> --> ..<ref name="Fred"/>
            // duplicate citation fixer (second named): <ref>(...)</ref>....<ref name="Fred">\2</ref> --> ..<ref name="Fred"/>
            List<Match> unr = (from Match m in GetUnnamedRefs(articleText) select m).ToList();

            unr = unr.FindAll(m => NamedRefs.ContainsKey(m.Groups[1].Value.Trim()));

            foreach (Match m in unr)
            {
                string newname;
                if (NamedRefs.TryGetValue(m.Groups[1].Value.Trim(), out newname))
                    articleText = articleText.Replace(m.Value, @"<ref name=""" + newname + @"""/>");
            }

            if (!reparse)
                break;
        }

        return articleText;
    }

    /// <summary>
    /// Checks for named references in short format &lt;ref name=foo /&gt;
    /// </summary>
    /// <param name="articleText">The article text</param>
    /// <returns>Whether the text contains named references</returns>
    public static bool HasNamedReferences(string articleText)
    {
        articleText = WikiRegexes.Comments.Replace(articleText, string.Empty);
        foreach (Match m in WikiRegexes.NamedReferencesIncludingCondensed.Matches(articleText))
        {
            if (!Regex.IsMatch(m.Value, @"<\s*/\s*ref"))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Derives and sets a reference name per [[WP:REFNAME]] for duplicate
    /// &lt;ref&gt;s, then condenses repeated uses of the named reference.
    /// </summary>
    /// <param name="articleText">The text of the article.</param>
    /// <returns>The modified article text.</returns>
    public static string DuplicateUnnamedReferences(string articleText)
    {
        // Prevent reference name conflicts when additional
        // attributes cannot be safely interpreted.
        if (!ReferenceTagSafety.ContainsOnlySimpleReferences(articleText))
            return articleText;

        // Preserve established citation style on en-wiki.
        // Do not introduce named references into articles without
        // existing named-reference reuse, per [[WP:CITE]].
        if (Variables.LangCode.Equals("en") && !HasNamedReferences(articleText))
            return articleText;

        // Disable if known-incompatible templates are present.
        if (GetAllTemplateDetail(articleText).Any(t => WikiRegexes.NoRefCondensingTemplates.IsMatch(t)))
            return articleText;

        // Get all unnamed references, then filter to those
        // with duplicate reference content.
        List<Match> allRefs = (from Match m in GetUnnamedRefs(articleText)
                               select m).ToList();

        allRefs = allRefs
            .GroupBy(m => m.Groups[1].Value.Trim())
            .Where(g => g.Count() > 1)
            .SelectMany(m => m)
            .ToList();

        // Do not apply to references with ibid/loc cit etc.
        allRefs = allRefs.FindAll(
            m => !WikiRegexes.IbidLocCitation.IsMatch(m.Value));

        // Process duplicate references, adding a reference name
        // to the first occurrence and condensing later occurrences.
        Dictionary<string, string> refNameContent = new();

        if (!allRefs.Any())
            return articleText;

        // Do not condense unnamed references declared in template calls.
        List<string> templates = GetAllTemplateDetail(articleText)
            .FindAll(t => t.Contains("<ref>"));

        List<string> refValuesInTemplates =
            GetUnnamedRefs(string.Join(" ", templates.ToArray()))
                .Select(r => r.Groups[1].Value)
                .ToList();

        foreach (Match m in allRefs)
        {
            string innerText = m.Groups[1].Value.Trim(), friendlyName;

            if (!refNameContent.TryGetValue(innerText, out friendlyName))
            {
                friendlyName = DeriveReferenceName(articleText, innerText);

                // Check that a reference name was derived.
                if (friendlyName.Length <= 3)
                    continue;

                Tools.ReplaceOnce(
                    ref articleText,
                    m.Value,
                    @"<ref name=""" + friendlyName + @""">" +
                    innerText + "</ref>");

                refNameContent.Add(innerText, friendlyName);
            }
            else
            {
                // Do not condense references declared in templates.
                if (refValuesInTemplates.Contains(innerText))
                    articleText = articleText.Replace(
                        m.Value,
                        @"<ref name=""" + friendlyName + @""">" +
                        innerText + "</ref>");
                else
                    articleText = articleText.Replace(
                        m.Value,
                        @"<ref name=""" + friendlyName + @"""/>");
            }
        }

        return articleText;
    }

    private static readonly Regex PageRef = new Regex(@"\s*(?:(?:[Pp]ages?|[Pp][pg]?[:\.]?)|^)\s*[XVI\d]", RegexOptions.Compiled);
    private static readonly Regex RefNameFromGroup = new Regex(@"<\s*ref\s+name\s*=\s*(?<nm>[^<>]*?)\s*group|group\s*=\s*[^<>]*?\s*name\s*=\s*(?<nm>[^<>]*?)\s*/?\s*>");

    /// <summary>
    /// Corrects named references where the reference text is the same but the reference name is different
    /// </summary>
    /// <param name="articleText">the wiki text of the page</param>
    /// <returns>the updated wiki text</returns>
    public static string SameRefDifferentName(string articleText)
    {
        // Do not consolidate reference names when the article
        // contains reference attributes that the legacy
        // consolidation logic cannot safely process.
        if (!ReferenceTagSafety.ContainsOnlySimpleReferences(articleText))
            return articleText;

        string articleTextOriginal = articleText;

        // refs with same name, but one is very short,
        // so just change to <ref name=foo/> notation
        articleText = SameNamedRefShortText(articleText);

        // loop as could be a set of identical references
        // with multiple different names in use
        string currentArticleText = string.Empty;

        while (!currentArticleText.Equals(articleText))
        {
            currentArticleText = articleText;

            // get named refs, convert to keyvaluepair list of ref name and ref content
            List<KeyValuePair<string, string>> namedRefsList = GetNamedRefs(articleText).Where(m => m.Groups[3].Value.Length > 0).Select(m => new KeyValuePair<string, string>(m.Groups[2].Value, m.Groups[3].Value)).ToList();

            // filter list to those where ref content occurs more than once
            namedRefsList = namedRefsList.GroupBy(a => a.Value).Where(g => g.Count() > 1).SelectMany(a => a).ToList();

            if (!namedRefsList.Any())
                return articleText;

            // get list of all ref names used in group refs, cannot change these
            List<string> RefsInGroupRef = (from Match m in WikiRegexes.RefsGrouped.Matches(articleText)
                                           select RefNameFromGroup.Match(m.Value).Groups["nm"].Value.Trim(@"'""".ToCharArray())).ToList();

            Dictionary<string, string> NamedRefs = new();

            foreach (KeyValuePair<string, string> kvp in namedRefsList)
            {
                string refname = kvp.Key, refvalue = kvp.Value, existingname;

                if (!NamedRefs.ContainsKey(refvalue))
                {
                    NamedRefs.Add(refvalue, refname);
                    continue;
                }

                NamedRefs.TryGetValue(refvalue, out existingname);

                // don't apply to ibid short ref, don't change if ref name used in a group ref
                if (existingname.Length > 0 && !existingname.Equals(refname) && !WikiRegexes.IbidLocCitation.IsMatch(refvalue) && !RefsInGroupRef.Contains(existingname))
                {
                    string newRefName = refname, oldRefName = existingname;

                    // use longest ref name as the one to keep
                    if ((existingname.Length > refname.Length && !existingname.Contains("autogenerated")
                         && !existingname.Contains("ReferenceA")) || (refname.Contains("autogenerated")
                                                                     || refname.Contains("ReferenceA")))
                    {
                        newRefName = existingname;
                        oldRefName = refname;
                    }

                    // rename the named ref and any short named refs of same name (format <ref name="Foo" />)
                    Regex a = new Regex(@"<\s*ref\s+name\s*=\s*(?:""|')?" + Regex.Escape(oldRefName) + @"(?:""|')?\s*(?=/\s*>|>\s*" + Regex.Escape(refvalue) + @"\s*</ref>)");

                    articleText = a.Replace(articleText, @"<ref name=""" + newRefName + @"""");
                }
            }
        }

        // performance: only call if changes made
        if (!articleTextOriginal.Equals(articleText))
            articleText = DuplicateNamedReferences(articleText);

        return articleText;
    }

    private static readonly Regex ShortNameReference = new Regex(@"(<\s*ref\s+name\s*=\s*(?:""|')?([^<>=\r\n/]+?)(?:""|')?\s*>\s*([^<>]{1,9}?|\[?[Ss]ee above\]?|{{\s*[Cc]ite *\w+\s*}})\s*<\s*/\s*ref>)");

    /// <summary>
    /// refs with same name, but one is very short, so just change to &lt;ref name=foo/&gt; notation
    /// </summary>
    /// <param name="articleText">the wiki text of the page</param>
    /// <returns>the update wiki text</returns>
    private static string SameNamedRefShortText(string articleText)
    {
        // Performance: get a list of all the short named refs that could be condensed
        // then only attempt replacement if some found and matching long named refs found
        string justNamedRefs = string.Join("", GetNamedRefs(articleText).Select(m => m.Value).ToArray());
        List<string> ShortNamed = (from Match m in ShortNameReference.Matches(justNamedRefs) select m.Groups[2].Value).ToList();

        if (ShortNamed.Any())
        {
            foreach (Match m in LongNamedReferences.Matches(articleText))
            {
                string refname = m.Groups[2].Value;

                // don't apply if short ref is a page ref
                if (ShortNamed.Contains(refname) && m.Groups[3].Value.Length > 30)
                    articleText = Regex.Replace(articleText, @"(<\s*ref\s+name\s*=\s*(?:""|')?(" + Regex.Escape(refname) + @")(?:""|')?\s*>\s*([^<>]{1,9}?|\[?[Ss]ee above\]?|{{\s*[Cc]ite *\w+\s*}})\s*<\s*/\s*ref>)",
                                                  m2 => PageRef.IsMatch(m2.Groups[3].Value) ? m2.Value : @"<ref name=""" + refname + @"""/>");
            }
        }

        return articleText;
    }

    /// <summary>
    /// Extracts strings from an input string using the input regex to derive a name for a reference
    /// </summary>
    /// <param name="reference">value of the reference needing a name</param>
    /// <param name="referenceNameMask">regular expression to apply</param>
    /// <param name="components">number of groups to extract</param>
    /// <returns>the derived reference name</returns>
    private static string ExtractReferenceNameComponents(string reference, Regex referenceNameMask, int components)
    {
        string referenceName = string.Empty;

        if (referenceNameMask.Matches(reference).Count > 0)
        {
            Match m = referenceNameMask.Match(reference);

            referenceName = m.Groups[1].Value;

            if (components > 1)
                referenceName += " " + m.Groups[2].Value;

            if (components > 2)
                referenceName += " " + m.Groups[3].Value;
        }

        return CleanDerivedReferenceName(referenceName);
    }

    private const string CharsToTrim = @".;: {}[]|`?\/$’‘-_–=+,";
    // U230A is Floor Left; U230B is Floor Right
    private static readonly Regex CommentOrFloorNumber = new Regex(@"(\<\!--.*?--\>|" + "\u230A" + @"{3,}\d+" + "\u230B" + "{3,})", RegexOptions.Compiled);
    private static readonly Regex SequenceOfQuotesInDerivedName = new Regex(@"(''+|[“‘”""\[\]\(\)\<\>" + "\u230A\u230B" + "])", RegexOptions.Compiled);
    private static readonly Regex WhitespaceInDerivedName = new Regex(@"(\s{2,}|&nbsp;|\t|\n)", RegexOptions.Compiled);
    private static readonly Regex DateRetrievedOrAccessed = new Regex(@"(?im)(\s*(date\s+)?(retrieved|accessed)\b|^\d+$)", RegexOptions.Compiled);

    /// <summary>
    /// Removes various unwanted punctuation and comment characters from a derived reference name
    /// </summary>
    /// <param name="derivedName">the input reference name</param>
    /// <returns>the cleaned reference name</returns>
    private static string CleanDerivedReferenceName(string derivedName)
    {
        derivedName = WikiRegexes.PipedWikiLink.Replace(derivedName, "$2"); // piped wikilinks -> text value
        derivedName = WikiRegexes.ExternalLinks.Replace(derivedName, m => m.Value.Substring(m.Value.IndexOf(" ")).TrimEnd(']'));

        // remove templates, but not if whole derivedName is a template
        if (derivedName != WikiRegexes.Template.Match(derivedName).Value)
            derivedName = WikiRegexes.Template.Replace(derivedName, "");

        derivedName = CommentOrFloorNumber.Replace(derivedName, "");
        // rm comments from ref name, might be masked
        derivedName = derivedName.Trim(CharsToTrim.ToCharArray());
        derivedName = SequenceOfQuotesInDerivedName.Replace(derivedName, ""); // remove chars
        derivedName = WhitespaceInDerivedName.Replace(derivedName, " "); // spacing fixes
        derivedName = derivedName.Replace(@"&ndash;", "–");

        Parsers p = new Parsers();
        derivedName = p.FixDatesA(derivedName);
        derivedName = p.FixDatesB(derivedName, false, false);

        return DateRetrievedOrAccessed.IsMatch(derivedName) ? "" : derivedName;
    }

    private const string NameMask = @"(?-i)\s*(?:sir)?\s*((?:[A-Z]+\.?){0,3}\s*[A-Z][\w-']{2,}[,\.]?\s*(?:\s+\w\.?|\b(?:[A-Z]+\.?){0,3})?(?:\s+[A-Z][\w-']{2,}){0,3}(?:\s+\w(?:\.?|\b)){0,2})\s*(?:[,\.'&;:\[\(“`]|et\s+al)(?i)[^{}<>\n]*?";
    private const string YearMask = @"(\([12]\d{3}\)|\b[12]\d{3}[,\.\)])";
    private const string PageMask = @"('*(?:p+g?|pages?)'*\.?'*(?:&nbsp;)?\s*(?:\d{1,3}|(?-i)[XVICM]+(?i))\.?(?:\s*[-/&\.,]\s*(?:\d{1,3}|(?-i)[XVICM]+(?i)))?\b)";

    private static readonly Regex CitationCiteBook = new Regex(@"{{[Cc]it[ae]((?>[^\{\}]+|\{(?<DEPTH>)|\}(?<-DEPTH>))*(?(DEPTH)(?!))}})", RegexOptions.Compiled);
    private static readonly Regex CiteTemplatePagesParameter = new Regex(@"(?<=\s*pages?\s*=\s*)([^{}\|<>]+?)(?=\s*(?:\||}}))", RegexOptions.Compiled);
    private static readonly Regex UrlShortDescription = new Regex(@"\s*[^{}<>\n]*?\s*\[*(?:https?://www\.|https?://|www\.)[^\[\]<>""\s]+?\s+([^{}<>\[\]]{4,35}?)\s*(?:\]|<!--|\u230A\u230A\u230A\u230A)", RegexOptions.Compiled);
    private static readonly Regex UrlDomain = new Regex(@"\s*\w*?[^{}<>]{0,4}?\s*(?:\[?|\{\{\s*cit[^{}<>]*\|\s*url\s*=\s*)\s*(?:https?://www\.|https?://|www\.)([^\[\]<>""\s\/:]+)", RegexOptions.Compiled);
    private static readonly Regex HarvnbTemplate = new Regex(@"\s*{{ *(?:[Hh]arv(?:(?:col)?(?:nb|txt)|ard citation no brackets)?|[Ss]fn)\s*\|\s*([^{}\|]+?)\s*\|(?:[^{}]*?\|)?\s*(\d{4})\s*(?:\|\s*(?:pp?\s*=\s*)?([^{}\|]+?)\s*)?}}\s*", RegexOptions.Compiled);
    private static readonly Regex WholeShortReference = new Regex(@"\s*([^<>{}]{4,35})\s*", RegexOptions.Compiled);
    private static readonly Regex CiteTemplateTitle = new Regex(@"\s*\{\{\s*cit[^{}<>]*\|\s*(?:title|contribution)\s*=\s*([^\/<>{}\|]{4,35})", RegexOptions.Compiled);
    private static readonly Regex NameYearPage = new Regex(NameMask + YearMask + @"[^{}<>\n]*?" + PageMask + @"\s*", RegexOptions.Compiled);
    private static readonly Regex NamePage = new Regex(NameMask + PageMask + @"\s*", RegexOptions.Compiled);
    private static readonly Regex NameYear = new Regex(NameMask + YearMask + @"\s*", RegexOptions.Compiled);
    private static readonly Regex CiteDOIPMID = Tools.NestedTemplateRegex(new[] { "cite doi", "cite pmid" });

    /// <summary>
    /// Derives a name for a reference by searching for author
    /// names and dates, citation titles or website domains.
    /// </summary>
    /// <param name="articleText">
    /// Article text used to identify reserved reference names.
    /// </param>
    /// <param name="reference">
    /// The content of the reference requiring a name.
    /// </param>
    /// <returns>
    /// The derived reference name, or an empty string if
    /// no suitable name can be determined.
    /// </returns>
    public static string DeriveReferenceName(
        string articleText, string reference)
    {
        // Build the local reference name inventory once.
        var analysis = ArticleReferenceAnalyzer.Analyze(articleText);

        // Do not generate a name when the reference inventory
        // cannot be reliably established.
        if (!analysis.TryGetReservedReferenceNames(out var reservedNames))
            return string.Empty;

        string derivedReferenceName = string.Empty;

        // Try parameters from a citation: lastname, year and page.
        string citationTemplate = CitationCiteBook.Match(reference).Value;

        if (citationTemplate.Length > 10)
        {
            string last = Tools.GetTemplateParameterValue(reference, "last");

            if (last.Length < 1)
            {
                last = Tools.GetTemplateParameterValue(reference, "author");
            }

            if (last.Length > 1)
            {
                derivedReferenceName = last;

                string year =
                    Tools.GetTemplateParameterValue(reference, "year");

                string pages =
                    CiteTemplatePagesParameter.Match(reference).Value.Trim();

                if (year.Length > 3)
                {
                    derivedReferenceName += " " + year;
                }
                else
                {
                    string date = YearOnly.Match(
                        Tools.GetTemplateParameterValue(
                            reference, "date")).Value;

                    if (date.Length > 3)
                        derivedReferenceName += " " + date;
                }

                if (pages.Length > 0)
                    derivedReferenceName += " " + pages;

                derivedReferenceName =
                    CleanDerivedReferenceName(derivedReferenceName);
            }
            else
            {
                // Prefer the translated title where available.
                string title = Tools.GetTemplateParameterValue(
                    reference, "trans-title");

                if (title.Length == 0)
                    title = Tools.GetTemplateParameterValue(
                        reference, "title");

                if (title.Length > 3 && title.Length < 35)
                    derivedReferenceName = title;

                derivedReferenceName =
                    CleanDerivedReferenceName(derivedReferenceName);

                // Try publisher.
                if (derivedReferenceName.Length < 4)
                {
                    title = Tools.GetTemplateParameterValue(
                        reference, "publisher");

                    if (title.Length > 3 && title.Length < 35)
                        derivedReferenceName = title;

                    derivedReferenceName =
                        CleanDerivedReferenceName(derivedReferenceName);
                }

                // Try work.
                if (derivedReferenceName.Length < 4)
                {
                    title = Tools.GetTemplateParameterValue(
                        reference, "work");

                    if (title.Length > 3 && title.Length < 35)
                        derivedReferenceName = title;

                    derivedReferenceName =
                        CleanDerivedReferenceName(derivedReferenceName);
                }
            }
        }

        if (ReferenceNameValid(reservedNames, derivedReferenceName))
            return derivedReferenceName;

        // Try the description of a simple external link.
        derivedReferenceName = ExtractReferenceNameComponents(
            reference, UrlShortDescription, 1);

        if (ReferenceNameValid(reservedNames, derivedReferenceName))
            return derivedReferenceName;

        // Try the website domain.
        derivedReferenceName = ExtractReferenceNameComponents(
            reference, UrlDomain, 1);

        if (ReferenceNameValid(reservedNames, derivedReferenceName))
            return derivedReferenceName;

        // Try a shortened footnote template.
        derivedReferenceName = ExtractReferenceNameComponents(
            reference, HarvnbTemplate, 3);

        if (ReferenceNameValid(reservedNames, derivedReferenceName))
            return derivedReferenceName;

        // Try DOI or PMID citation templates.
        derivedReferenceName = Regex.Replace(
            ExtractReferenceNameComponents(reference, CiteDOIPMID, 3),
            @"[Cc]ite (pmid|doi)\s*\|\s*",
            "$1");

        if (ReferenceNameValid(reservedNames, derivedReferenceName))
            return derivedReferenceName;

        // Try the whole reference if it is short.
        if (reference.Length < 35)
        {
            derivedReferenceName = ExtractReferenceNameComponents(
                reference, WholeShortReference, 1);
        }

        if (ReferenceNameValid(reservedNames, derivedReferenceName))
            return derivedReferenceName;

        // Try the citation title.
        derivedReferenceName = ExtractReferenceNameComponents(
            reference, CiteTemplateTitle, 1);

        if (ReferenceNameValid(reservedNames, derivedReferenceName))
            return derivedReferenceName;

        // Try name, year and page.
        if (Regex.IsMatch(reference, YearMask) &&
            NameYear.IsMatch(reference))
        {
            derivedReferenceName = ExtractReferenceNameComponents(
                reference, NameYearPage, 3);
        }

        if (ReferenceNameValid(reservedNames, derivedReferenceName))
            return derivedReferenceName;

        // Try name and page.
        if (Regex.IsMatch(reference, PageMask))
        {
            derivedReferenceName = ExtractReferenceNameComponents(
                reference, NamePage, 2);
        }

        if (ReferenceNameValid(reservedNames, derivedReferenceName))
            return derivedReferenceName;

        // Try name and year.
        if (Regex.IsMatch(reference, YearMask))
        {
            derivedReferenceName = ExtractReferenceNameComponents(
                reference, NameYear, 2);
        }

        if (ReferenceNameValid(reservedNames, derivedReferenceName))
            return derivedReferenceName;

        // Fall back to generic names ReferenceA through ReferenceZ.
        for (char c = 'A'; c <= 'Z'; c++)
        {
            derivedReferenceName = "Reference" + c;

            if (ReferenceNameValid(reservedNames, derivedReferenceName))
                return derivedReferenceName;
        }

        return string.Empty;
    }

    public static readonly List<string> BadRefNames = new List<string>(new[] { "http", "https" });

    /// <summary>
    /// Determines whether a proposed reference name is suitable
    /// and does not conflict with a locally reserved name.
    /// </summary>
    /// <param name="reservedNames">
    /// The reference names reserved within the article.
    /// </param>
    /// <param name="derivedReferenceName">
    /// The proposed reference name.
    /// </param>
    /// <returns>
    /// Whether the proposed name is available and suitable.
    /// </returns>
    private static bool ReferenceNameValid(
        IReadOnlySet<string> reservedNames,
        string derivedReferenceName)
    {
        return derivedReferenceName.Length >= 3 &&
               !BadRefNames.Contains(derivedReferenceName) &&
               !reservedNames.Contains(derivedReferenceName);
    }

    /// <summary>
    /// Main regex for {{Reflist}} converter
    /// </summary>
    private static readonly Regex ReferenceListTags = new Regex(@"(<(span|div)( class=""(references-small|small|references-2column)|)?""(?:\s*style\s*=\s*""[^<>""]+?""\s*)?>[\r\n\s]*){1,2}[\r\n\s]*<references[\s]?/>([\r\n\s]*</(span|div)>){1,2}", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex ReferenceListSmallTags = new Regex(@"(<small>[\r\n\s]*){1,2}[\r\n\s]*<references[\s]?/>([\r\n\s]*</small>){1,2}", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex DivStart = new Regex(@"<div\b.*?>", RegexOptions.Compiled);
    private static readonly Regex DivEnd = new Regex(@"< ?/ ?div\b.*?>", RegexOptions.Compiled);

    // Covered by: FootnotesTests.TestFixReferenceListTags()
    /// <summary>
    /// Replaces various old reference tag formats, with the new {{Reflist}}, or &lt;references/&gt; for sv-wiki
    /// </summary>
    /// <param name="articleText">The wiki text of the article</param>
    /// <returns>The updated article text</returns>
    public static string FixReferenceListTags(string articleText)
    {
        // check for performance
        if (articleText.IndexOf(@"<references", StringComparison.OrdinalIgnoreCase) < 0)
            return articleText;

        articleText = ReferenceListSmallTags.Replace(articleText, ReflistMatchEvaluator);
        return ReferenceListTags.Replace(articleText, ReflistMatchEvaluator);
    }

    // Covered by: FootnotesTests.TestFixReferenceListTags()
    private static string ReflistMatchEvaluator(Match m)
    {
        // Don't change anything if div tags mismatch.
        if (DivStart.Matches(m.Value).Count !=
            DivEnd.Matches(m.Value).Count)
        {
            return m.Value;
        }

        // {{reflist}} template not used on sv-wiki.
        if (Variables.LangCode.Equals("sv"))
            return "<references/>";

        if (m.Value.Contains("references-2column") ||
            m.Value.Contains("column-count:2"))
        {
            return "{{Reflist|2}}";
        }

        return "{{Reflist}}";
    }

    // Covered by: FootnotesTests.TestSimplifyReferenceTags()
    // Covered by: ReferenceTagSimplifierTests
    /// <summary>
    /// Simplifies empty traditional named references into
    /// self-closing reference tags using structured reference
    /// parsing and validated source modifications.
    /// </summary>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The updated article text.</returns>
    public static string SimplifyReferenceTags(string articleText)
    {
        return ReferenceTagSimplifier.Simplify(articleText);
    }

    private static readonly Regex LinksHeading = new Regex(@"(?sim)(==+\s*)Links(\s*==+\s*(?:^(?:\*|\d\.?)?\s*\[?\s*http://))", RegexOptions.Compiled);
    private static readonly Regex ReferencesHeadingLevel2 = new Regex(@"(?i)==\s*'*\s*References?\s*'*\s*==", RegexOptions.Compiled);
    private static readonly Regex ReferencesHeadingLevelLower = new Regex(@"(?i)(==+\s*'*\s*References?\s*'*\s*==+)", RegexOptions.Compiled);
    private static readonly Regex ExternalLinksHeading = new Regex(@"(?im)(^\s*=+\s*(?:External\s+link|Source|Web\s*link)s?\s*=)", RegexOptions.Compiled);
    private static readonly Regex ExternalLinksToReferences = new Regex(@"(?sim)(^\s*=+\s*(?:External\s+link|Source|Web\s*link)s?\s*=+.*?)(\r\n==+References==+\r\n{{Reflist}})", RegexOptions.Compiled);
    private static readonly Regex Category = new Regex(@"(?im)(^\s*\[\[\s*Category\s*:)", RegexOptions.Compiled);
    private static readonly Regex CategoryToReferences = new Regex(@"(?sim)((?:^\{\{(?!(?:[Tt]racklist|[Ss]\-end)\b)[^{}]+?\}\}\s*)*)(^\s*\[\[\s*Category\s*:.*?)(\r\n==+References==+\r\n{{Reflist}})", RegexOptions.Compiled);

    private static readonly Regex ReferencesMissingSlash = new Regex(@"<\s*[Rr]eferences\s*>", RegexOptions.Compiled);

    /// <summary>
    /// First checks for a &lt;references&lt; missing '/' to correct, otherwise:
    /// if the article uses cite references but has no recognized template to display the references, add {{Reflist}} in the appropriate place
    /// </summary>
    /// <param name="articleText">The wiki text of the article</param>
    /// <returns>The updated article text</returns>
    public static string AddMissingReflist(string articleText)
    {
        if (!IsMissingReferencesDisplay(articleText) || !Variables.LangCode.Equals("en"))
            return articleText;

        if (ReferencesMissingSlash.IsMatch(articleText))
            return ReferencesMissingSlash.Replace(articleText, @"<references/>");

        // Rename ==Links== to ==External links==
        articleText = LinksHeading.Replace(articleText, "$1External links$2");

        // add to any existing references section if present
        if (ReferencesHeadingLevel2.IsMatch(articleText))
            articleText = ReferencesHeadingLevelLower.Replace(articleText, "$1\r\n{{Reflist}}");
        else
        {
            articleText += "\r\n==References==\r\n{{Reflist}}";

            // now sort metadata in case Category at top of article
            Parsers p = new Parsers();
            articleText = p.SortMetaData(articleText, "A", false);

            // try to move just above external links
            if (ExternalLinksHeading.IsMatch(articleText))
                articleText = ExternalLinksToReferences.Replace(articleText, "$2\r\n$1");
            else if (Category.IsMatch(articleText))
                // try to move just above categories
                articleText = CategoryToReferences.Replace(articleText, "$3\r\n$1$2");
            else // not moved, so extra blank line required before heading
                articleText = articleText.Replace("\r\n==References==", "\r\n\r\n==References==");
        }

        return articleText;
    }

    private static readonly RegexReplacement[] RefSimple = {
        new RegexReplacement(new Regex(@"<\s*(?:\s+ref\s*|\s*ref\s+)>",  RegexOptions.Singleline), "<ref>"),

        // <ref name-"Fred"> or <ref name=="Fred"> or <ref name"=Fred"> --> <ref name="Fred">
        new RegexReplacement(new Regex(@"(<\s*ref\s+name\s*)(?:[-\+\:]|= ?=+|("") *=)"), "$1=$2"),

        // <ref name="Fred" /ref> --> <ref name="Fred"/>, <ref name="Fred" //> --> <ref name="Fred"/> or <ref name=Fred //> --> <ref name="Fred"/> but leave <ref name=a/ref>
        new RegexReplacement(new Regex(@"(?:(<\s*ref\s+name\s*=\s*""?[^<>=""\/]+?""?)\s*/\s*/|(<\s*ref\s+name\s*=\s*""[^<>=""\/]+?"")\s*/\s*ref)\s*>", RegexOptions.IgnoreCase), "$1$2/>"),

        // <ref name="Fred""> or <ref name="Fred".> or <ref name="Fred".> or <ref name="Fred"=> or <ref name=Fred=> --> <ref name="Fred">
        new RegexReplacement(new Regex(@"(<\s*ref\s+name\s*=\s*""?[^<>=""\/]+?)(?:("")[""\.']|("")?=)(\s*/?)>", RegexOptions.IgnoreCase), "$1$2$3$4>"),

        // <ref name=""Fred"> --> <ref name="Fred">
        new RegexReplacement(new Regex(@"(<\s*ref\s+name\s*=\s*)[“‘”’""]""([^<>=""\/]+?)""*(\s*/?)>", RegexOptions.IgnoreCase), @"$1""$2""$3>"),

        // <ref name = ”Fred”> --> <ref name="Fred">
        new RegexReplacement(new Regex(@"(<\s*ref\s+name\s*=\s*)(?:[“‘”’]+(?<val>[^<>=""\/]+?)[“‘”’]*|[“‘”’]*(?<val>[^<>=""\/]+?)[“‘”’]+)(\s*/?>)", RegexOptions.IgnoreCase), @"$1""${val}""$2"),

        // <ref name = ''Fred'> --> <ref name="Fred"> (two apostrophes) or <ref name = 'Fred''> --> <ref name="Fred"> (two apostrophes)
        new RegexReplacement(new Regex(@"(<\s*ref\s+name\s*=\s*)(?:''+(?<val>[^<>=""\/]+?)'+|'+(?<val>[^<>=""\/]+?)''+)(\s*/?>)", RegexOptions.IgnoreCase), @"$1""${val}""$2"),

        // <ref name=foo bar> --> <ref name="foo bar">, match when spaces or /
        new RegexReplacement(new Regex(@"(<\s*ref\s+name\s*=\s*)([^<>=""']+?[ /][^<>=""'/ ]+?)(\s*/?>)", RegexOptions.IgnoreCase), @"$1""$2""$3"),

        // <ref name=foo bar> --> <ref name="foo bar">, match when non-ASCII characters ([\x00-\xff]*)
        new RegexReplacement(new Regex(@"(<\s*ref\s+name\s*=\s*)([^<>=""'\/]*?[^\x00-\xff]+?[^<>=""'\/]*?)(\s*/?>)", RegexOptions.IgnoreCase), @"$1""$2""$3"),

        // <ref name=foo bar"> --> <ref name="foo bar"> or <ref name="foo bar> --> <ref name="foo bar">
        new RegexReplacement(new Regex(@"(<\s*ref\s+name\s*=?\s*)(?:['`”]*(?<val>[^<>=""\/]+?)""|""(?<val>[^<>=""\/]+?)['`”]*)(\s*/?>)", RegexOptions.IgnoreCase), @"$1""${val}""$2"),

        // <ref name "foo bar"> or <ref name "foo bar"=> --> <ref name="foo bar">
        new RegexReplacement(new Regex(@"(<\s*ref\s+name\s*)[\+\-""]?(\s*""[^<>=""\/]+?""\s*/?)=?>", RegexOptions.IgnoreCase), @"$1=$2>"),

        // <ref "foo bar"> --> <ref name="foo bar">
        new RegexReplacement(new Regex(@"(<\s*ref\s+)=?\s*(""[^<>=""\/]+?""\s*/?>)", RegexOptions.IgnoreCase), "$1name=$2"),

        // ref name typos
        new RegexReplacement(new Regex(@"(<\s*ref\s+n)(me\s*=)",  RegexOptions.IgnoreCase), "$1a$2"),

        // <ref name="Fred" Smith> --> <ref name="Fred Smith">
        new RegexReplacement(new Regex(@"(<\s*ref\s+name\s*=\s*""[^<>=""\/]+?)""([^<>=""\/]{2,}?)(?<!\s+)(?=\s*/?>)",  RegexOptions.IgnoreCase), @"$1$2"""),

        // <ref NAME= --> <ref name=
        // <refname= --> <ref name=
        // <ref name="ref name= --> <ref name=
        new RegexReplacement(new Regex(@"<(?:\s*ref(?:\s+NAME|name|\s+name\s*=\s*name|\s+name\s*=\s*""\s*ref\s+name)| +ref name)(\s*=)"), "<ref name$1")
    };

    // Matches possibly bad ref tags, but not the most common valid formats
    private static readonly Regex PossiblyBadRefTags = new Regex(@"<\s*[Rr][Ee][Ff][^<>]*>(?<!(?:<ref name *= *[\w0-9\-.]+( ?/)?>|<ref>|<ref name *= *""[^{}""<>]+""( ?/)?>))");
    // <ref>...<ref/> or <ref>...</red> --> <ref>...</ref>
    private static readonly Regex RedRef = new Regex(@"(<\s*ref(?:\s+name\s*=[^<>]*?)?\s*>[^<>""]+?)<\s*(?:/\s*red|ref\s*/)\s*>", RegexOptions.IgnoreCase);
    private static readonly Regex AllTagsSpace = new Regex(@"<[^<>]+> *");
    private static readonly Regex EmptyRefTags = new Regex(@"<ref>\s*</ref>");
    private static readonly Regex NamedRefExcessQuotes = new Regex(@"(<ref\s+name\s*=\s*"")([^<>]+?)(""\s*/?\s*>)");

    private static readonly Regex AdditionalReferenceAttribute = new Regex(
    @"""\s+[^\s=<>/""']+\s*=",
    RegexOptions.Compiled);

    // Covered by TestFixReferenceTags
    // Covered by TestFixReferenceTags
    // Covered by FixReferenceTagsProtectionTests
    /// <summary>
    /// Various fixes to the formatting of reference tags,
    /// including case conversion and trimming excess whitespace.
    /// </summary>
    /// <remarks>
    /// Comments and supported protected regions are preserved.
    /// </remarks>
    /// <param name="articleText">The wiki text of the article.</param>
    /// <returns>The modified article text.</returns>
    public static string FixReferenceTags(string articleText)
    {
        // Do not process articles with incomplete protected regions.
        if (!ProtectedSourceRangeScanner.TryScan(
                articleText, out var protectedRanges))
        {
            return articleText;
        }

        // Performance strategy: identify potentially invalid
        // reference tags outside protected regions.
        List<string> AllTagsList = Tools.DeduplicateList(
            (from Match m in AllTagsSpace.Matches(articleText)
             where !protectedRanges.Any(
                       range => range.Overlaps(m.Index, m.Length))
                   && m.Value.IndexOf(
                       "re", StringComparison.OrdinalIgnoreCase) > 0
                   && !m.Value.Equals("<ref>")
                   && !m.Value.Equals("</ref>")
                   && !m.Value.StartsWith(@"<references")
             select m.Value).ToList());

        // Fix incorrect closing </ref>.
        articleText = ProtectedRegexReplacement.Replace(
            articleText,
            "</ref ?\r\n",
            "</ref>\r\n");

        // Convert uppercase reference tags to lowercase.
        if (AllTagsList.Any(s =>
                Regex.IsMatch(s, @"R[Ee][Ff]|r[Ee]F")))
        {
            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                @"(<\s*\/?\s*)(?:R[Ee][Ff]|r[Ee]F)(\s*(?:>|name\s*=))",
                "$1ref$2");
        }

        // Remove spaces between consecutive references.
        if (AllTagsList.Any(s => s.EndsWith(" ")))
        {
            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                @"(</ref>|<ref\s*name\s*=[^{}<>]+?\s*\/\s*>) +(?=<ref(?:\s*name\s*=[^{}<>]+?\s*\/?\s*)?>)",
                "$1");
        }

        // Ensure a space between a reference and following text.
        articleText = ProtectedRegexReplacement.Replace(
            articleText,
            @"(</ref>|<ref\s*name\s*=[^{}<>]+?\s*\/\s*>)(\w)",
            "$1 $2");

        // Remove spaces between punctuation and references.
        if (articleText.Contains(" <ref"))
        {
            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                @"(?<=[,\.:;]) +(<ref(?:\s*name\s*=[^{}<>]+?\s*\/?\s*)?>)",
                "$1");
        }

        // Remove empty unnamed references.
        // Stop when no eligible replacements remain.
        while (EmptyRefTags.IsMatch(articleText))
        {
            string updatedText =
                ProtectedRegexReplacement.Replace(
                    articleText,
                    EmptyRefTags,
                    string.Empty);

            if (string.Equals(
                    articleText,
                    updatedText,
                    StringComparison.Ordinal))
            {
                break;
            }

            articleText = updatedText;
        }

        // Remove spaces at the beginning of reference content.
        if (AllTagsList.Any(s => s.EndsWith(" ")))
        {
            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                @"(<ref[^<>\{\}\/]*>) +",
                "$1");
        }

        // Clean whitespace within closing reference tags.
        if (AllTagsList.Any(s =>
                Regex.IsMatch(
                    s,
                    @"<(?:\s*/(?:\s+ref\s*|\s*ref\s+)|\s+/\s*ref\s*)>")))
        {
            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                @"<(?:\s*/(?:\s+ref\s*|\s*ref\s+)|\s+/\s*ref\s*)>",
                "</ref>");
        }

        // Trim spaces at the end of reference content.
        if (articleText.Contains(@" </ref>"))
        {
            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                @" +</ref>",
                "</ref>");
        }

        // Correct certain malformed closing reference tags.
        if (AllTagsList.Any(s =>
                s.StartsWith("<ref/>") ||
                s.StartsWith("</red>")))
        {
            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                RedRef,
                "$1</ref>");
        }

        // Chinese does not use spaces to separate sentences.
        if (Variables.LangCode.Equals("zh"))
        {
            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                @"(</ref>|<ref\s*name\s*=[^{}<>]+?\s*\/\s*>) +",
                "$1");
        }

        // Apply malformed tag corrections only where potentially
        // invalid reference tags were discovered.
        if (AllTagsList.Any(s =>
                !Regex.IsMatch(
                    s,
                    @"(?:<ref name *= *[\w0-9\-.]+( ?/)?>|<ref name *= *""[^{}""<>]+""( ?/)?>)|</ref>")))
        {
            // Preserve empty named definitions when a matching
            // empty named reuse may exist (T199058).
            if (!AllTagsList.Any(t =>
                    Regex.IsMatch(t, @"name *= *"""" */>")))
            {
                articleText = ProtectedRegexReplacement.Replace(
                    articleText,
                    @"<\s*ref\s+name[\s""]*=?[\s""]*(?:group\s*=\s*)?>",
                    "<ref>");
            }

            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                PossiblyBadRefTags,
                FixReferenceTagsME);

            // Retain the existing second correction pass.
            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                PossiblyBadRefTags,
                FixReferenceTagsME);

            // Remove excess quotation marks while preserving
            // additional reference attributes.
            articleText = ProtectedRegexReplacement.Replace(
                articleText,
                NamedRefExcessQuotes,
                m =>
                {
                    if (AdditionalReferenceAttribute.IsMatch(
                            m.Groups[2].Value))
                    {
                        return m.Value;
                    }

                    if (WikiRegexes.RefsGrouped.IsMatch(
                            m.Groups[3].Value.Contains("/")
                                ? m.Value
                                : m.Value + "a</ref>"))
                    {
                        return m.Value;
                    }

                    return m.Groups[1].Value
                        + m.Groups[2].Value.Replace(@"""", "")
                        + m.Groups[3].Value;
                });
        }

        return articleText;
    }

    private static string FixReferenceTagsME(Match m)
    {
        return RefSimple.Aggregate(m.Value, (current, rr) => rr.Regex.Replace(current, rr.Replacement));
    }

    private static object GetUnnamedRefsQueueLock = new object();
    private static Queue<KeyValuePair<string, List<Match>>> GetUnnamedRefsQueue = new Queue<KeyValuePair<string, List<Match>>>();

    /// <summary>
    /// Extracts a list of all unnamed refs used in the input text
    /// </summary>
    /// <param name="articleText"></param>
    private static List<Match> GetUnnamedRefs(string articleText)
    {
        List<Match> refsList = new();
        lock (GetUnnamedRefsQueueLock)
        {
            // For performance, use cached result if available: articletext plus List matches
            refsList = GetUnnamedRefsQueue.FirstOrDefault(q => q.Key.Equals(articleText)).Value;
            if (refsList != null)
                return refsList;
        }

        refsList = (from Match m in WikiRegexes.UnnamedReferences.Matches(articleText) select m).ToList();

        lock (GetUnnamedRefsQueueLock)
        {
            // cache new results, then dequeue oldest if cache full
            GetUnnamedRefsQueue.Enqueue(new KeyValuePair<string, List<Match>>(articleText, refsList));
            if (GetUnnamedRefsQueue.Count > 10)
                GetUnnamedRefsQueue.Dequeue();
        }

        return refsList;
    }

    private static object GetNamedRefsQueueLock = new object();
    private static Queue<KeyValuePair<string, List<Match>>> GetNamedRefsQueue = new Queue<KeyValuePair<string, List<Match>>>();

    /// <summary>
    /// Extracts a list of all named refs, including condensed used in the input text
    /// </summary>
    /// <param name="articleText"></param>
    private static List<Match> GetNamedRefs(string articleText)
    {
        List<Match> refsList = new();
        lock (GetNamedRefsQueueLock)
        {
            // For performance, use cached result if available: articletext plus List matches
            refsList = GetNamedRefsQueue.FirstOrDefault(q => q.Key.Equals(articleText)).Value;
            if (refsList != null)
                return refsList;
        }

        refsList = (from Match m in WikiRegexes.NamedReferencesIncludingCondensed.Matches(articleText) select m).ToList();

        lock (GetNamedRefsQueueLock)
        {
            // cache new results, then dequeue oldest if cache full
            GetNamedRefsQueue.Enqueue(new KeyValuePair<string, List<Match>>(articleText, refsList));
            if (GetNamedRefsQueue.Count > 10)
                GetNamedRefsQueue.Dequeue();
        }

        return refsList;
    }

    /// <summary>
    /// Returns the number of &lt;ref&gt; references in the input text, excluding grouped refs
    /// </summary>
    /// <param name="arcticleText"></param>
    /// <returns></returns>
    private static int TotalRefsNotGrouped(string arcticleText)
    {
        return WikiRegexes.Refs.Matches(arcticleText).Count - WikiRegexes.RefsGrouped.Matches(arcticleText).Count;
    }
}