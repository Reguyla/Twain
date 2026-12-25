using NUnit.Framework;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Twain.Core.Editing;

namespace Twain.Tests.Editing;

[TestFixture]
public class ArticleSearchHelperTests
{
    #region FindAll

    [Test]
    public void FindAll_ReturnsAllMatchingOccurrences()
    {
        var matches = ArticleSearchHelper.FindAll(
            "cat dog cat bird cat",
            "cat",
            false,
            true,
            "Example");

        Assert.That(matches, Is.EqualTo(
            new Dictionary<int, int>
            {
                { 0, 3 },
                { 8, 3 },
                { 17, 3 }
            }));
    }

    [Test]
    public void FindAll_CaseSensitive_ReturnsExactCase()
    {
        var matches = ArticleSearchHelper.FindAll(
            "Cat cat CAT",
            "cat",
            false,
            true,
            "Example");

        Assert.That(matches, Is.EqualTo(
            new Dictionary<int, int>
            {
                { 4, 3 }
            }));
    }

    [Test]
    public void FindAll_CaseInsensitive_ReturnsAllCases()
    {
        var matches = ArticleSearchHelper.FindAll(
            "Cat cat CAT",
            "cat",
            false,
            false,
            "Example");

        Assert.That(matches, Is.EqualTo(
            new Dictionary<int, int>
            {
                { 0, 3 },
                { 4, 3 },
                { 8, 3 }
            }));
    }

    [Test]
    public void FindAll_Regex_ReturnsVariableLengthMatches()
    {
        var matches = ArticleSearchHelper.FindAll(
            "A12 B345 C6",
            @"\d+",
            true,
            true,
            "Example");

        Assert.That(matches, Is.EqualTo(
            new Dictionary<int, int>
            {
                { 1, 2 },
                { 5, 3 },
                { 10, 1 }
            }));
    }

    [Test]
    public void FindAll_LiteralSearch_EscapesRegexCharacters()
    {
        var matches = ArticleSearchHelper.FindAll(
            "a.b axb a.b",
            "a.b",
            false,
            true,
            "Example");

        Assert.That(matches, Is.EqualTo(
            new Dictionary<int, int>
            {
                { 0, 3 },
                { 8, 3 }
            }));
    }

    [Test]
    public void FindAll_NoMatches_ReturnsEmpty()
    {
        var matches = ArticleSearchHelper.FindAll(
            "Example article",
            "missing",
            false,
            false,
            "Example");

        Assert.That(matches, Is.Empty);
    }

    [Test]
    public void FindAll_EmptySearch_ReturnsEmpty()
    {
        var matches = ArticleSearchHelper.FindAll(
            "Example article",
            string.Empty,
            false,
            false,
            "Example");

        Assert.That(matches, Is.Empty);
    }

    [Test]
    public void FindAll_EmptyArticle_ReturnsEmpty()
    {
        var matches = ArticleSearchHelper.FindAll(
            string.Empty,
            "cat",
            false,
            false,
            "Example");

        Assert.That(matches, Is.Empty);
    }

    [Test]
    public void FindAll_ZeroLengthMatches_AreExcluded()
    {
        var matches = ArticleSearchHelper.FindAll(
            "cat cat",
            @"(?=cat)",
            true,
            true,
            "Example");

        Assert.That(matches, Is.Empty);
    }

    [Test]
    public void FindAll_LiteralNewline_ReturnsCorrectRange()
    {
        var matches = ArticleSearchHelper.FindAll(
            "First\nSecond",
            @"First\nSecond",
            false,
            true,
            "Example");

        Assert.That(matches, Is.EqualTo(
            new Dictionary<int, int>
            {
                { 0, 12 }
            }));
    }

    [Test]
    public void FindAll_InvalidRegex_ThrowsArgumentException()
    {
        Assert.That(
            () => ArticleSearchHelper.FindAll(
                "Example article",
                "[",
                true,
                true,
                "Example"),
            Throws.InstanceOf<ArgumentException>());
    }

    #endregion

    #region FindNext

    [Test]
    public void FindNext_ReturnsSuccessiveMatches()
    {
        var state = new ArticleSearchHelper.ArticleSearchState();

        Match? first = ArticleSearchHelper.FindNext(
            "cat dog cat",
            "cat",
            false,
            true,
            "Example",
            0,
            state);

        Match? second = ArticleSearchHelper.FindNext(
            "cat dog cat",
            "cat",
            false,
            true,
            "Example",
            0,
            state);

        Assert.That(first?.Index, Is.EqualTo(0));
        Assert.That(second?.Index, Is.EqualTo(8));
    }

    [Test]
    public void FindNext_RespectsStartingIndex()
    {
        var state = new ArticleSearchHelper.ArticleSearchState();

        Match? match = ArticleSearchHelper.FindNext(
            "cat dog cat",
            "cat",
            false,
            true,
            "Example",
            4,
            state);

        Assert.That(match?.Index, Is.EqualTo(8));
    }

    [Test]
    public void FindNext_EndOfSearch_ResetsState()
    {
        var state = new ArticleSearchHelper.ArticleSearchState();

        Match? first = ArticleSearchHelper.FindNext(
            "cat", "cat", false, true, "Example", 0, state);

        Match? end = ArticleSearchHelper.FindNext(
            "cat", "cat", false, true, "Example", 0, state);

        Match? restarted = ArticleSearchHelper.FindNext(
            "cat", "cat", false, true, "Example", 0, state);

        Assert.That(first?.Index, Is.EqualTo(0));
        Assert.That(end, Is.Null);
        Assert.That(restarted?.Index, Is.EqualTo(0));
    }

    [Test]
    public void FindNext_Reset_AllowsNewSearch()
    {
        var state = new ArticleSearchHelper.ArticleSearchState();

        ArticleSearchHelper.FindNext(
            "cat dog", "cat", false, true, "Example", 0, state);

        state.Reset();

        Match? match = ArticleSearchHelper.FindNext(
            "cat dog", "dog", false, true, "Example", 0, state);

        Assert.That(match?.Index, Is.EqualTo(4));
    }

    #endregion
}