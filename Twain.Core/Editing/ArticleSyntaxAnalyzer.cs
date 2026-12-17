/*
Copyright (C) 2009

This program is free software; you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation; either version 2 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program; if not, write to the Free Software
Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
*/

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Twain.Core.Editing;

/// <summary>
/// Identifies the wiki syntax associated with a range of article text.
/// </summary>
public enum ArticleSyntaxKind
{
    /// <summary>The text of a section heading.</summary>
    Heading,

    /// <summary>An entire template invocation.</summary>
    Template,

    /// <summary>The name of a template.</summary>
    TemplateName,

    /// <summary>A bulleted list row.</summary>
    ListItem,

    /// <summary>The portion of a list row emphasized by the legacy matcher.</summary>
    ListItemEmphasis,

    /// <summary>A reference.</summary>
    Reference,

    /// <summary>An external link.</summary>
    ExternalLink,

    /// <summary>A file or image link.</summary>
    FileLink,

    /// <summary>Italic text.</summary>
    Italic,

    /// <summary>Bold text.</summary>
    Bold,

    /// <summary>Text that is both bold and italic.</summary>
    BoldItalic,

    /// <summary>The target of a piped wiki link.</summary>
    WikiLinkTarget,

    /// <summary>The display text of a piped wiki link.</summary>
    WikiLinkDisplayText,

    /// <summary>Wiki-link text recognized by the unpiped or pipe-trick matcher.</summary>
    WikiLinkText,

    /// <summary>A category link.</summary>
    Category,

    /// <summary>The name portion of a category link.</summary>
    CategoryName,

    /// <summary>A possible interwiki link.</summary>
    InterwikiLink,

    /// <summary>The prefix portion of a possible interwiki link.</summary>
    InterwikiPrefix,

    /// <summary>The target portion of a possible interwiki link.</summary>
    InterwikiTarget,

    /// <summary>A wiki-text comment.</summary>
    Comment
}

/// <summary>
/// Describes a classified range of the original article text.
/// </summary>
/// <param name="Start">
/// The zero-based UTF-16 character offset in the supplied text.
/// </param>
/// <param name="Length">
/// The length of the range in UTF-16 code units.
/// </param>
/// <param name="Kind">
/// The wiki syntax recognized within the range.
/// </param>
public readonly record struct ArticleSyntaxRange(
    int Start,
    int Length,
    ArticleSyntaxKind Kind);

/// <summary>
/// Identifies wiki-syntax ranges using the existing Twain regular
/// expressions without depending on a particular editor or UI framework.
/// </summary>
/// <remarks>
/// The recognition patterns and capture groups are taken from the legacy
/// article editor. The supplied article text is never modified or normalized.
/// Ranges are returned in recognition order and may overlap, for example
/// when a template name lies within a template. The consumer is responsible
/// for presentation, overlap precedence, and editor-specific coordinates.
/// This is lexical recognition, not a complete MediaWiki parser.
/// </remarks>
public static class ArticleSyntaxAnalyzer
{
    /// <summary>
    /// Returns the recognized wiki-syntax ranges in an article.
    /// </summary>
    /// <param name="articleText">
    /// The original wiki text to analyze.
    /// </param>
    /// <returns>
    /// A read-only collection of non-empty syntax ranges; an empty collection
    /// when the supplied text is empty or contains no recognized syntax.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="articleText"/> is null.
    /// </exception>
    public static IReadOnlyList<ArticleSyntaxRange> Analyze(
        string articleText)
    {
        ArgumentNullException.ThrowIfNull(articleText);

        if (articleText.Length == 0)
        {
            return Array.Empty<ArticleSyntaxRange>();
        }

        List<ArticleSyntaxRange> ranges = new();

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.Headings,
            (1, ArticleSyntaxKind.Heading));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.NestedTemplates,
            (0, ArticleSyntaxKind.Template));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.StarRows,
            (0, ArticleSyntaxKind.ListItem),
            (1, ArticleSyntaxKind.ListItemEmphasis));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.TemplateName,
            (1, ArticleSyntaxKind.TemplateName));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.Refs,
            (0, ArticleSyntaxKind.Reference));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.ExternalLinks,
            (0, ArticleSyntaxKind.ExternalLink));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.FileNamespaceLink,
            (0, ArticleSyntaxKind.FileLink));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.Italics,
            (1, ArticleSyntaxKind.Italic));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.Bold,
            (1, ArticleSyntaxKind.Bold));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.BoldItalics,
            (1, ArticleSyntaxKind.BoldItalic));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.PipedWikiLink,
            (2, ArticleSyntaxKind.WikiLinkDisplayText),
            (1, ArticleSyntaxKind.WikiLinkTarget));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.UnPipedWikiLink,
            (1, ArticleSyntaxKind.WikiLinkText));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.WikiLinksOnlyPlusWord,
            (1, ArticleSyntaxKind.WikiLinkText));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.Category,
            (0, ArticleSyntaxKind.Category),
            (1, ArticleSyntaxKind.CategoryName));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.PossibleInterwikis,
            (0, ArticleSyntaxKind.InterwikiLink),
            (2, ArticleSyntaxKind.InterwikiTarget),
            (1, ArticleSyntaxKind.InterwikiPrefix));

        AddMatches(
            ranges,
            articleText,
            WikiRegexes.Comments,
            (0, ArticleSyntaxKind.Comment));

        return ranges.AsReadOnly();
    }

    /// <summary>
    /// Adds the specified capture groups from each regex match as syntax
    /// ranges, skipping unsuccessful or empty captures.
    /// </summary>
    /// <param name="ranges">The collection receiving recognized ranges.</param>
    /// <param name="articleText">The original article text.</param>
    /// <param name="pattern">The existing wiki-syntax regular expression.</param>
    /// <param name="captures">
    /// The capture-group indexes and their associated syntax classifications.
    /// Group zero represents the entire match.
    /// </param>
    private static void AddMatches(
        List<ArticleSyntaxRange> ranges,
        string articleText,
        Regex pattern,
        params (int GroupIndex, ArticleSyntaxKind Kind)[] captures)
    {
        foreach (Match match in pattern.Matches(articleText))
        {
            foreach (var capture in captures)
            {
                Group group = match.Groups[capture.GroupIndex];

                if (!group.Success || group.Length == 0)
                {
                    continue;
                }

                ranges.Add(
                    new ArticleSyntaxRange(
                        group.Index,
                        group.Length,
                        capture.Kind));
            }
        }
    }
}
