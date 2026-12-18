using NUnit.Framework;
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
}