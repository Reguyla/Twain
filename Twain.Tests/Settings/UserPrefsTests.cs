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
}