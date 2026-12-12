using NUnit.Framework;
using Twain.Core;
using Twain.Core.Settings;

namespace Twain.Tests.Settings;

[TestFixture]
public class UserSettingsHelperTests
{
    [TestCase(ProjectEnum.wikipedia)]
    [TestCase(ProjectEnum.wiktionary)]
    [TestCase(ProjectEnum.wikidata)]
    [TestCase(ProjectEnum.wikisource)]
    [TestCase(ProjectEnum.wikiquote)]
    [TestCase(ProjectEnum.wikiversity)]
    [TestCase(ProjectEnum.wikivoyage)]
    [TestCase(ProjectEnum.wikibooks)]
    [TestCase(ProjectEnum.wikinews)]
    public void MultilingualProjects_UseLanguageSelection(
        ProjectEnum project)
    {
        var state =
            UserSettingsHelper.GetProjectSettingsState(project);

        Assert.Multiple(() =>
        {
            Assert.That(state.SupportsLanguageSelection, Is.True);
            Assert.That(state.UsesCustomProjectControls, Is.False);
            Assert.That(state.SupportsCustomConnectionSettings, Is.False);
            Assert.That(state.RequiresCustomProject, Is.False);
            Assert.That(state.ProjectPostfix, Is.Empty);
        });
    }

    [TestCase(ProjectEnum.species)]
    [TestCase(ProjectEnum.commons)]
    [TestCase(ProjectEnum.meta)]
    [TestCase(ProjectEnum.mediawiki)]
    [TestCase(ProjectEnum.incubator)]
    public void MonolingualProjects_DoNotUseLanguageSelection(
        ProjectEnum project)
    {
        var state =
            UserSettingsHelper.GetProjectSettingsState(project);

        Assert.Multiple(() =>
        {
            Assert.That(state.SupportsLanguageSelection, Is.False);
            Assert.That(state.UsesCustomProjectControls, Is.False);
            Assert.That(state.SupportsCustomConnectionSettings, Is.False);
            Assert.That(state.RequiresCustomProject, Is.False);
            Assert.That(state.ProjectPostfix, Is.Empty);
        });
    }

    [TestCase(ProjectEnum.wikia, ".wikia.com")]
    [TestCase(ProjectEnum.fandom, ".fandom.com")]
    [TestCase(ProjectEnum.miraheze, ".miraheze.org")]
    public void HostedProjects_UseHostedProjectSettings(
        ProjectEnum project,
        string expectedPostfix)
    {
        var state =
            UserSettingsHelper.GetProjectSettingsState(project);

        Assert.Multiple(() =>
        {
            Assert.That(state.SupportsLanguageSelection, Is.False);
            Assert.That(state.UsesCustomProjectControls, Is.True);
            Assert.That(state.SupportsCustomConnectionSettings, Is.False);
            Assert.That(state.RequiresHttps, Is.True);
            Assert.That(state.RequiresCustomProject, Is.True);
            Assert.That(state.ProjectPostfix, Is.EqualTo(expectedPostfix));
        });
    }

    [Test]
    public void CustomProject_AllowsCustomConnectionSettings()
    {
        var state =
            UserSettingsHelper.GetProjectSettingsState(
                ProjectEnum.custom);

        Assert.Multiple(() =>
        {
            Assert.That(state.SupportsLanguageSelection, Is.False);
            Assert.That(state.UsesCustomProjectControls, Is.True);
            Assert.That(state.SupportsCustomConnectionSettings, Is.True);
            Assert.That(state.RequiresHttps, Is.False);
            Assert.That(state.RequiresCustomProject, Is.True);
            Assert.That(state.ProjectPostfix, Is.Empty);
        });
    }

    [TestCase("test", "test")]
    [TestCase(" test ", "test")]
    [TestCase("test/", "test")]
    [TestCase("test///", "test")]
    [TestCase("", "")]
    [TestCase("   ", "")]
    [TestCase(null, "")]
    public void NormalizeCustomProject_Miraheze_NormalizesIdentifier(
        string? input,
        string expected)
    {
        string result =
            UserSettingsHelper.NormalizeCustomProject(
                input,
                ProjectEnum.miraheze);

        Assert.That(result, Is.EqualTo(expected));
    }

    [TestCase(ProjectEnum.wikia)]
    [TestCase(ProjectEnum.fandom)]
    [TestCase(ProjectEnum.miraheze)]
    public void NormalizeCustomProject_HostedProject_DoesNotAppendSlash(
        ProjectEnum project)
    {
        string result =
            UserSettingsHelper.NormalizeCustomProject(
                "example",
                project);

        Assert.That(result, Is.EqualTo("example"));
    }

    [Test]
    public void NormalizeCustomProject_CustomProject_AppendsSlash()
    {
        string result =
            UserSettingsHelper.NormalizeCustomProject(
                "example.org/w",
                ProjectEnum.custom);

        Assert.That(result, Is.EqualTo("example.org/w/"));
    }

    [Test]
    public void ProjectHelpers_MatchCentralizedProjectSettings()
    {
        foreach (ProjectEnum project in Enum.GetValues<ProjectEnum>())
        {
            var state =
                UserSettingsHelper.GetProjectSettingsState(project);

            Assert.Multiple(() =>
            {
                Assert.That(
                    UserSettingsHelper.SupportsLanguageSelection(project),
                    Is.EqualTo(state.SupportsLanguageSelection),
                    project.ToString());

                Assert.That(
                    UserSettingsHelper.UsesCustomProjectControls(project),
                    Is.EqualTo(state.UsesCustomProjectControls),
                    project.ToString());

                Assert.That(
                    UserSettingsHelper.SupportsCustomConnectionSettings(project),
                    Is.EqualTo(state.SupportsCustomConnectionSettings),
                    project.ToString());

                Assert.That(
                    UserSettingsHelper.RequiresHttps(project),
                    Is.EqualTo(state.RequiresHttps),
                    project.ToString());

                Assert.That(
                    UserSettingsHelper.RequiresCustomProject(project),
                    Is.EqualTo(state.RequiresCustomProject),
                    project.ToString());

                Assert.That(
                    UserSettingsHelper.GetProjectPostfix(project),
                    Is.EqualTo(state.ProjectPostfix),
                    project.ToString());
            });
        }
    }
}