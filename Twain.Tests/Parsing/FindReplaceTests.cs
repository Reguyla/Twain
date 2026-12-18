using NUnit.Framework;
using NUnit.Framework.Legacy;
using System.Text.RegularExpressions;
using Twain.Core;
using Twain.Core.Parse;

namespace Twain.Tests.Parsing;

/// <summary>
/// Tests the framework-independent find and replace
/// configuration and processing functions.
/// </summary>
[TestFixture]
public class FindReplaceTests
{
    private static FindReplace.EditorRow CreateEditorRow(
        string find = "old",
        string replace = "new",
        bool enabled = true,
        bool isRegex = false)
    {
        return new FindReplace.EditorRow(
            Find: find,
            Replace: replace,
            CaseSensitive: true,
            IsRegex: isRegex,
            Multiline: false,
            Singleline: false,
            Minor: false,
            BeforeOrAfter: false,
            Enabled: enabled,
            Comment: string.Empty);
    }

    [TestCase("")]
    [TestCase("new")]
    public void CreateReplacements_EmptyFind_ExcludesRule(
        string replace)
    {
        var replacements = FindReplace.CreateReplacements(
        [
            CreateEditorRow(
                find: string.Empty,
                replace: replace)
        ]);

        Assert.That(replacements, Is.Empty);
    }

    [TestCase(" ")]
    [TestCase("  ")]
    [TestCase("\t")]
    public void CreateReplacements_WhitespaceFind_RetainsRule(
        string find)
    {
        var replacements = FindReplace.CreateReplacements(
        [
            CreateEditorRow(find: find)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(replacements, Has.Count.EqualTo(1));

            Assert.That(
                replacements[0].Find,
                Is.EqualTo(Regex.Escape(find)));
        });
    }

    [Test]
    public void CreateReplacements_EmptyReplace_RetainsRule()
    {
        var replacements = FindReplace.CreateReplacements(
        [
            CreateEditorRow(replace: string.Empty)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(replacements, Has.Count.EqualTo(1));
            Assert.That(replacements[0].Find, Is.EqualTo("old"));
            Assert.That(replacements[0].Replace, Is.Empty);
        });
    }

    [Test]
    public void CreateReplacements_DisabledRule_RetainsRule()
    {
        var replacements = FindReplace.CreateReplacements(
        [
            CreateEditorRow(enabled: false)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(replacements, Has.Count.EqualTo(1));
            Assert.That(replacements[0].Enabled, Is.False);
        });
    }

    [Test]
    public void CreateReplacements_MixedRows_PreservesValidRuleOrder()
    {
        var replacements = FindReplace.CreateReplacements(
        [
            CreateEditorRow("first", "one"),
            CreateEditorRow(string.Empty, "ignored"),
            CreateEditorRow("second", "two", enabled: false),
            CreateEditorRow(string.Empty, string.Empty),
            CreateEditorRow("third", "three")
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(replacements, Has.Count.EqualTo(3));

            Assert.That(
                replacements.Select(replacement => replacement.Find),
                Is.EqualTo(new[] { "first", "second", "third" }));

            Assert.That(replacements[1].Enabled, Is.False);
        });
    }

    [Test]
    public void CreateReplacements_ZeroLengthRegexPattern_RetainsRule()
    {
        var replacements = FindReplace.CreateReplacements(
        [
            CreateEditorRow(
                find: "^",
                replace: "prefix",
                isRegex: true)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(replacements, Has.Count.EqualTo(1));
            Assert.That(replacements[0].Find, Is.EqualTo("^"));
            Assert.That(replacements[0].IsRegex, Is.True);
        });
    }

    /// <summary>
    /// Verifies that individual find and replace operations produce
    /// the expected article text, change indicators, and edit summaries.
    /// </summary>
    [Test]
    public void ProcessReplacement_GeneratesExpectedTextAndSummaries()
    {
        Replacement r =
            new(
                "foo",
                "bar",
                true,
                true,
                true,
                true,
                RegexOptions.None,
                string.Empty);

        FindReplace.ProcessReplacementResult result =
            FindReplace.ProcessReplacement(
                r,
                "the was",
                "Test",
                null,
                null,
                "en",
                false);

        Assert.That(
            result.Text,
            Is.EqualTo("the was"));

        Assert.That(
            result.ChangeMade,
            Is.False);

        Assert.That(
            result.ReplacedSummary,
            Is.Null,
            "No match: no edit summary");

        result =
            FindReplace.ProcessReplacement(
                r,
                "the foo was",
                "Test",
                result.ReplacedSummary,
                result.RemovedSummary,
                "en",
                false);

        Assert.That(
            result.Text,
            Is.EqualTo("the bar was"));

        Assert.That(
            result.ChangeMade,
            Is.True);

        Assert.That(
            result.ReplacedSummary,
            Is.EqualTo("foo → bar"),
            "One match: a to b");

        result =
            FindReplace.ProcessReplacement(
                r,
                "the foo was or foo was",
                "Test",
                null,
                null,
                "en",
                false);

        Assert.That(
            result.Text,
            Is.EqualTo("the bar was or bar was"));

        Assert.That(
            result.ReplacedSummary,
            Is.EqualTo("foo → bar (2)"),
            "Match count shown");

        result =
            FindReplace.ProcessReplacement(
                r,
                "the foo was or foo was foo",
                "Test",
                null,
                null,
                "en",
                false);

        Assert.That(
            result.Text,
            Is.EqualTo("the bar was or bar was bar"));

        Assert.That(
            result.ReplacedSummary,
            Is.EqualTo("foo → bar (3)"),
            "Match count shown, 3");

        r =
            new Replacement(
                "foot?",
                "bar",
                true,
                true,
                true,
                true,
                RegexOptions.None,
                string.Empty);

        result =
            FindReplace.ProcessReplacement(
                r,
                "the foot was or foo was",
                "Test",
                null,
                null,
                "en",
                false);

        Assert.That(
            result.Text,
            Is.EqualTo("the bar was or bar was"));

        Assert.That(
            result.ChangeMade,
            Is.True);

        Assert.That(
            result.ReplacedSummary,
            Is.EqualTo("foot → bar (2)"),
            "Different matches, match text of first used");

        r =
            new Replacement(
                "fooo?",
                "foo",
                true,
                true,
                true,
                true,
                RegexOptions.None,
                string.Empty);

        result =
            FindReplace.ProcessReplacement(
                r,
                "the foo was a fooo it",
                "Test",
                null,
                null,
                "en",
                false);

        Assert.That(
            result.Text,
            Is.EqualTo("the foo was a foo it"));

        Assert.That(
            result.ChangeMade,
            Is.True);

        Assert.That(
            result.ReplacedSummary,
            Is.EqualTo("fooo → foo"),
            "No-change match ignored");

        result =
            FindReplace.ProcessReplacement(
                r,
                "the foo was",
                "Test",
                null,
                null,
                "en",
                false);

        Assert.That(
            result.Text,
            Is.EqualTo("the foo was"));

        Assert.That(
            result.ChangeMade,
            Is.False,
            "Only match is no-change on replace, so no change made");

        Assert.That(
            result.ReplacedSummary,
            Is.Null,
            "Only match is no-change match, no edit summary");
    }
}