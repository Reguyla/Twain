using NUnit.Framework;
using System.Text.RegularExpressions;
using Twain.Core.Parse;
using Twain.Core.TwainSettings;
using Twain.UI.Options;

namespace Twain.Tests.Options;

/// <summary>
/// Verifies the mapping of persisted user preferences
/// to and from the editing options view model.
/// </summary>
[TestFixture]
public class OptionsPreferencesMapperTests
{
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void Load_RestoresFindReplaceIgnoreOptions(
        bool ignoreLinks,
        bool ignoreMore)
    {
        UserPrefs preferences = new();

        preferences.FindAndReplace.IgnoreSomeText = ignoreLinks;
        preferences.FindAndReplace.IgnoreMoreText = ignoreMore;

        OptionsViewModel options = new();

        // Establish an existing configuration before loading.
        options.FindReplace.IgnoreMore = true;

        OptionsPreferencesMapper.Load(preferences, options);

        Assert.Multiple(() =>
        {
            Assert.That(
                options.FindReplace.IgnoreLinks,
                Is.EqualTo(ignoreLinks));

            Assert.That(
                options.FindReplace.IgnoreMore,
                Is.EqualTo(ignoreMore));
        });
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void Load_RestoresFindReplaceGeneralOptions(
        bool enabled,
        bool appendSummary)
    {
        UserPrefs preferences = new();

        preferences.FindAndReplace.Enabled = enabled;
        preferences.FindAndReplace.AppendSummary = appendSummary;

        OptionsViewModel options = new();

        OptionsPreferencesMapper.Load(preferences, options);

        Assert.Multiple(() =>
        {
            Assert.That(
                options.FindAndReplaceEnabled,
                Is.EqualTo(enabled));

            Assert.That(
                options.FindReplace.AppendToSummary,
                Is.EqualTo(appendSummary));
        });
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void Save_PreservesFindReplaceIgnoreOptions(
        bool ignoreLinks,
        bool ignoreMore)
    {
        OptionsViewModel options = new();

        options.FindReplace.IgnoreMore = ignoreMore;
        options.FindReplace.IgnoreLinks = ignoreLinks;

        UserPrefs preferences = new();

        OptionsPreferencesMapper.Save(options, preferences);

        Assert.Multiple(() =>
        {
            Assert.That(
                preferences.FindAndReplace.IgnoreSomeText,
                Is.EqualTo(ignoreLinks));

            Assert.That(
                preferences.FindAndReplace.IgnoreMoreText,
                Is.EqualTo(ignoreMore));
        });
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void Save_PreservesFindReplaceGeneralOptions(
        bool enabled,
        bool appendSummary)
    {
        OptionsViewModel options = new();

        options.FindAndReplaceEnabled = enabled;
        options.FindReplace.AppendToSummary = appendSummary;

        UserPrefs preferences = new();

        OptionsPreferencesMapper.Save(options, preferences);

        Assert.Multiple(() =>
        {
            Assert.That(
                preferences.FindAndReplace.Enabled,
                Is.EqualTo(enabled));

            Assert.That(
                preferences.FindAndReplace.AppendSummary,
                Is.EqualTo(appendSummary));
        });
    }

    /// <summary>
    /// Verifies that normalizing a redundantly escaped literal find
    /// expression does not change its matching behavior.
    /// </summary>
    [Test]
    public void RoundTrip_RedundantlyEscapedLiteral_PreservesMatchingBehavior()
    {
        UserPrefs preferences = new();

        Replacement original = new(
            @"\[\[Example\]\]",
            "Replacement",
            false,
            true,
            false,
            false,
            RegexOptions.None,
            string.Empty);

        preferences.FindAndReplace.Replacements.Add(original);

        OptionsViewModel options = new();

        OptionsPreferencesMapper.Load(
            preferences,
            options);

        UserPrefs savedPreferences = new();

        OptionsPreferencesMapper.Save(
            options,
            savedPreferences);

        var replacements =
            savedPreferences.FindAndReplace.Replacements;

        Assert.That(
            replacements,
            Has.Count.EqualTo(1));

        Replacement restored = replacements[0];

        const string articleText =
            "Before [[Example]] and [[Other]] after.";

        string originalResult = Regex.Replace(
            articleText,
            original.Find,
            original.Replace,
            original.RegularExpressionOptions);

        string restoredResult = Regex.Replace(
            articleText,
            restored.Find,
            restored.Replace,
            restored.RegularExpressionOptions);

        Assert.Multiple(() =>
        {
            Assert.That(
                restored.Find,
                Is.EqualTo(@"\[\[Example]]"));

            Assert.That(
                restoredResult,
                Is.EqualTo(originalResult));

            Assert.That(
                restoredResult,
                Is.EqualTo(
                    "Before Replacement and [[Other]] after."));

            Assert.That(
                restored.IsRegex,
                Is.False);
        });
    }

    [TestCase("old", "new", false)]
    [TestCase(@"a\.b", "replacement", false)]
    [TestCase(@"\[\[Example]]", "Example", false)]
    [TestCase(@"(foo|bar)", "$1", true)]
    [TestCase(@"^\s+|\s+$", "", true)]
    [TestCase(@"foo\nbar", "replacement", true)]
    [TestCase("foo", @"first\nsecond", false)]
    [TestCase("foo", "first\r\nsecond", false)]
    [TestCase("foo", "first\nsecond", false)]
    [TestCase("foo", @"first\tsecond", false)]
    [TestCase(@"\ ", "", false)]
    public void RoundTrip_PreservesReplacementExpressions(
    string find,
    string replace,
    bool isRegex)
    {
        UserPrefs preferences = new();

        preferences.FindAndReplace.Replacements.Add(
            new Replacement(
                find,
                replace,
                isRegex,
                true,
                false,
                false,
                RegexOptions.None,
                string.Empty));

        OptionsViewModel options = new();

        OptionsPreferencesMapper.Load(
            preferences,
            options);

        UserPrefs savedPreferences = new();

        OptionsPreferencesMapper.Save(
            options,
            savedPreferences);

        var replacements =
            savedPreferences.FindAndReplace.Replacements;

        Assert.That(
            replacements,
            Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                replacements[0].Find,
                Is.EqualTo(find));

            Assert.That(
                replacements[0].Replace,
                Is.EqualTo(replace));

            Assert.That(
                replacements[0].IsRegex,
                Is.EqualTo(isRegex));
        });
    }

    [Test]
    public void RoundTrip_PreservesReplacementPropertiesAndOrder()
    {
        UserPrefs preferences = new();

        preferences.FindAndReplace.Replacements =
        [
            new Replacement(
            "first",
            "one",
            false,
            true,
            false,
            false,
            RegexOptions.None,
            "First rule"),

        new Replacement(
            @"second\s+",
            "two",
            true,
            false,
            true,
            true,
            RegexOptions.IgnoreCase |
            RegexOptions.Multiline |
            RegexOptions.Singleline,
            "Second rule"),

        new Replacement(
            "third",
            string.Empty,
            false,
            true,
            true,
            false,
            RegexOptions.IgnoreCase,
            "Third rule")
        ];

        OptionsViewModel options = new();

        OptionsPreferencesMapper.Load(
            preferences,
            options);

        UserPrefs savedPreferences = new();

        OptionsPreferencesMapper.Save(
            options,
            savedPreferences);

        var original =
            preferences.FindAndReplace.Replacements;

        var restored =
            savedPreferences.FindAndReplace.Replacements;

        Assert.That(
            restored,
            Has.Count.EqualTo(original.Count));

        for (int index = 0; index < original.Count; index++)
        {
            Replacement expected = original[index];
            Replacement actual = restored[index];

            Assert.Multiple(() =>
            {
                Assert.That(
                    actual.Find,
                    Is.EqualTo(expected.Find));

                Assert.That(
                    actual.Replace,
                    Is.EqualTo(expected.Replace));

                Assert.That(
                    actual.IsRegex,
                    Is.EqualTo(expected.IsRegex));

                Assert.That(
                    actual.Enabled,
                    Is.EqualTo(expected.Enabled));

                Assert.That(
                    actual.Minor,
                    Is.EqualTo(expected.Minor));

                Assert.That(
                    actual.BeforeOrAfter,
                    Is.EqualTo(expected.BeforeOrAfter));

                Assert.That(
                    actual.RegularExpressionOptions,
                    Is.EqualTo(expected.RegularExpressionOptions));

                Assert.That(
                    actual.Comment,
                    Is.EqualTo(expected.Comment));
            });
        }
    }

    [Test]
    public void RoundTrip_ExcludesEmptyFindExpressions()
    {
        UserPrefs preferences = new();

        preferences.FindAndReplace.Replacements =
        [
            new Replacement(
            string.Empty,
            "ignored",
            false,
            true,
            false,
            false,
            RegexOptions.None,
            string.Empty),

        new Replacement(
            "valid",
            "replacement",
            false,
            true,
            false,
            false,
            RegexOptions.None,
            string.Empty)
        ];

        OptionsViewModel options = new();

        OptionsPreferencesMapper.Load(
            preferences,
            options);

        UserPrefs savedPreferences = new();

        OptionsPreferencesMapper.Save(
            options,
            savedPreferences);

        var replacements =
            savedPreferences.FindAndReplace.Replacements;

        Assert.That(
            replacements,
            Has.Count.EqualTo(1));

        Assert.That(
            replacements[0].Find,
            Is.EqualTo("valid"));
    }
}