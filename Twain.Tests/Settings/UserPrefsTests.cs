using NUnit.Framework;
using Twain.Core.TwainSettings;
using Twain.Core.Versioning;

namespace Twain.Tests.Settings;

[TestFixture]
public class UserPrefsTests
{
    private string _settingsFile = null!;

    [SetUp]
    public void SetUp()
    {
        _settingsFile = Path.Combine(
            Path.GetTempPath(),
            $"TwainSettings-{Guid.NewGuid():N}.xml");
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_settingsFile))
        {
            File.Delete(_settingsFile);
        }
    }

    [Test]
    public void NewPreferences_UseCurrentReleaseVersion()
    {
        var prefs = new UserPrefs();

        Assert.That(
            prefs.Version,
            Is.EqualTo(ApplicationVersionInfo.ReleaseVersion));
    }

    [Test]
    public void LoadPrefs_PreservesOriginalVersion()
    {
        File.WriteAllText(
            _settingsFile,
            """
            <AutoWikiBrowserPreferences Version="6.3.0.0" />
            """);

        UserPrefs prefs = UserPrefs.LoadPrefs(_settingsFile);

        Assert.That(
            prefs.Version,
            Is.EqualTo("6.3.0.0"));
    }

    [Test]
    public void SavePrefs_UpdatesVersionToCurrentRelease()
    {
        var prefs = new UserPrefs
        {
            Version = "6.3.0.0"
        };

        UserPrefs.SavePrefs(prefs, _settingsFile);

        Assert.That(
            prefs.Version,
            Is.EqualTo(ApplicationVersionInfo.ReleaseVersion));
    }

    [Test]
    public void SaveAndReloadPrefs_PreservesCurrentReleaseVersion()
    {
        File.WriteAllText(
            _settingsFile,
            """
            <AutoWikiBrowserPreferences Version="6.3.0.0" />
            """);

        UserPrefs prefs = UserPrefs.LoadPrefs(_settingsFile);

        UserPrefs.SavePrefs(prefs, _settingsFile);

        UserPrefs reloaded = UserPrefs.LoadPrefs(_settingsFile);

        Assert.That(
            reloaded.Version,
            Is.EqualTo(ApplicationVersionInfo.ReleaseVersion));
    }

    [Test]
    public void NewPreferences_WikilinkHighlightingDisabledByDefault()
    {
        var prefs = new UserPrefs();

        Assert.Multiple(() =>
        {
            Assert.That(
                prefs.General.HighlightNormalWikilinks,
                Is.False);

            Assert.That(
                prefs.General.HighlightRedLinks,
                Is.False);

            Assert.That(
                prefs.General.HighlightRedirects,
                Is.False);
        });
    }

    [TestCase(false, false, false)]
    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    [TestCase(false, false, true)]
    [TestCase(true, true, false)]
    [TestCase(true, false, true)]
    [TestCase(false, true, true)]
    [TestCase(true, true, true)]
    public void SaveAndReloadPrefs_PreservesWikilinkHighlighting(
    bool highlightNormalWikilinks,
    bool highlightRedLinks,
    bool highlightRedirects)
    {
        var prefs = new UserPrefs();

        prefs.General.HighlightNormalWikilinks =
            highlightNormalWikilinks;

        prefs.General.HighlightRedLinks =
            highlightRedLinks;

        prefs.General.HighlightRedirects =
            highlightRedirects;

        UserPrefs.SavePrefs(prefs, _settingsFile);

        UserPrefs reloaded =
            UserPrefs.LoadPrefs(_settingsFile);

        Assert.Multiple(() =>
        {
            Assert.That(
                reloaded.General.HighlightNormalWikilinks,
                Is.EqualTo(highlightNormalWikilinks));

            Assert.That(
                reloaded.General.HighlightRedLinks,
                Is.EqualTo(highlightRedLinks));

            Assert.That(
                reloaded.General.HighlightRedirects,
                Is.EqualTo(highlightRedirects));
        });
    }

    [Test]
    public void LoadPrefs_MissingWikilinkHighlightingUsesDefaults()
    {
        File.WriteAllText(
            _settingsFile,
            """
        <AutoWikiBrowserPreferences Version="6.3.0.0">
          <General>
            <WordWrap>true</WordWrap>
          </General>
        </AutoWikiBrowserPreferences>
        """);

        UserPrefs prefs =
            UserPrefs.LoadPrefs(_settingsFile);

        Assert.Multiple(() =>
        {
            Assert.That(
                prefs.General.HighlightNormalWikilinks,
                Is.False);

            Assert.That(
                prefs.General.HighlightRedLinks,
                Is.False);

            Assert.That(
                prefs.General.HighlightRedirects,
                Is.False);
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public void LoadPrefs_PreservesExistingRedlinkHighlighting(
    bool highlightRedLinks)
    {
        File.WriteAllText(
            _settingsFile,
            $"""
        <AutoWikiBrowserPreferences Version="3.0.6.0">
          <General>
            <HighlightRedLinks>{(highlightRedLinks ? "true" : "false")}</HighlightRedLinks>
          </General>
        </AutoWikiBrowserPreferences>
        """);

        UserPrefs prefs =
            UserPrefs.LoadPrefs(_settingsFile);

        Assert.Multiple(() =>
        {
            Assert.That(
                prefs.General.HighlightNormalWikilinks,
                Is.False);

            Assert.That(
                prefs.General.HighlightRedLinks,
                Is.EqualTo(highlightRedLinks));

            Assert.That(
                prefs.General.HighlightRedirects,
                Is.False);
        });
    }
}