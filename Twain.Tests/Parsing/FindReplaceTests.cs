using NUnit.Framework;
using System.Text.RegularExpressions;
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
}