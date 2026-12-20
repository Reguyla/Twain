using NUnit.Framework;
using System.Text.Json.Nodes;
using Twain.Core;
using Session = Twain.Core.Session;

namespace Twain.Tests.API;

/// <summary>
/// Tests wiki registration policy, configuration fallback,
/// individual user authorization and bot-mode eligibility
/// without requiring authentication or live wiki connections.
/// </summary>
[TestFixture]
[Category("Session")]
[Category("Registration")]
public sealed class SessionRegistrationTests
{
    #region Test infrastructure

    private const string Username = "ExampleUser";

    private const string EmptyConfiguration = "{}";

    private const string RestrictedConfiguration = """
        {
            "allusersenabled": false,
            "allusersenabledusermode": false
        }
        """;

    private const string UnrestrictedConfiguration = """
        {
            "allusersenabled": true
        }
        """;

    private const string UserModeConfiguration = """
        {
            "allusersenabled": false,
            "allusersenabledusermode": true
        }
        """;

    private const string EmptyRegistrationList = """
        {
            "enabledusers": [],
            "enabledbots": []
        }
        """;

    private const string RegisteredUser = """
        {
            "enabledusers": ["ExampleUser"],
            "enabledbots": []
        }
        """;

    private const string RegisteredBot = """
        {
            "enabledusers": [],
            "enabledbots": ["ExampleUser"]
        }
        """;

    private const string GlobalRegistration = """
        {
            "globalusers": ["ExampleUser"]
        }
        """;

    /// <summary>
    /// Evaluates registration using controlled configuration
    /// and user information, then verifies both returned results.
    /// </summary>
    private static void AssertRegistration(
        WikiStatusResult expectedStatus,
        bool expectedIsBot,
        string configJson = EmptyConfiguration,
        string? checkPageJson = null,
        bool usingDefaultConfiguration = false,
        string versionJson = EmptyConfiguration,
        string username = Username,
        bool isSysop = false,
        ProjectEnum project = ProjectEnum.wikipedia)
    {
        var result = Session.EvaluateRegistration(
            JsonNode.Parse(versionJson)!.AsObject(),
            JsonNode.Parse(configJson)!.AsObject(),
            checkPageJson,
            usingDefaultConfiguration,
            username,
            isSysop,
            project);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(expectedStatus));

            Assert.That(
                result.IsBot,
                Is.EqualTo(expectedIsBot));
        });
    }

    #endregion

    #region Missing configuration

    [Test]
    public void Registration_WhenBothPagesMissing_AllowsUnrestrictedEditing()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            true,
            usingDefaultConfiguration: true);
    }

    [Test]
    public void Registration_WhenConfigMissing_EnforcesRegistrationList()
    {
        AssertRegistration(
            WikiStatusResult.NotRegistered,
            false,
            checkPageJson: EmptyRegistrationList,
            usingDefaultConfiguration: true);
    }

    [Test]
    public void Registration_WhenConfigMissing_AllowsRegisteredUser()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            false,
            checkPageJson: RegisteredUser,
            usingDefaultConfiguration: true);
    }

    [Test]
    public void Registration_WhenConfigMissing_AllowsRegisteredBot()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            true,
            checkPageJson: RegisteredBot,
            usingDefaultConfiguration: true);
    }

    [Test]
    public void Registration_WhenRestrictedConfigExistsWithoutCheckPage_DeniesUser()
    {
        AssertRegistration(
            WikiStatusResult.NotRegistered,
            false,
            configJson: RestrictedConfiguration);
    }

    [Test]
    public void Registration_WhenConfigHasNoPermissionFlags_DoesNotGrantAccess()
    {
        AssertRegistration(
            WikiStatusResult.NotRegistered,
            false,
            configJson: EmptyConfiguration);
    }

    #endregion

    #region Explicit configuration

    [Test]
    public void Registration_WhenUnrestrictedConfigExists_AllowsBotMode()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            true,
            configJson: UnrestrictedConfiguration);
    }

    [Test]
    public void Registration_WhenUnrestrictedConfigExists_OverridesEmptyRegistrationList()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            true,
            configJson: UnrestrictedConfiguration,
            checkPageJson: EmptyRegistrationList);
    }

    [Test]
    public void Registration_WhenUserModeEnabled_AllowsNormalEditing()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            false,
            configJson: UserModeConfiguration);
    }

    [Test]
    public void Registration_WhenUserModeEnabled_PreservesRegisteredBotEligibility()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            true,
            configJson: UserModeConfiguration,
            checkPageJson: RegisteredBot);
    }

    [Test]
    public void Registration_WhenRestrictedConfigExists_EnforcesRegistrationList()
    {
        AssertRegistration(
            WikiStatusResult.NotRegistered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: EmptyRegistrationList);
    }

    #endregion

    #region Individual registration

    [Test]
    public void Registration_WhenUserRegistered_AllowsNormalEditing()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: RegisteredUser);
    }

    [Test]
    public void Registration_WhenBotRegistered_AllowsBotMode()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            true,
            configJson: RestrictedConfiguration,
            checkPageJson: RegisteredBot);
    }

    [Test]
    public void Registration_WhenDifferentUserRegistered_DeniesEditing()
    {
        AssertRegistration(
            WikiStatusResult.NotRegistered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: RegisteredUser,
            username: "DifferentUser");
    }

    [Test]
    public void Registration_WhenDifferentBotRegistered_DeniesEditing()
    {
        AssertRegistration(
            WikiStatusResult.NotRegistered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: RegisteredBot,
            username: "DifferentUser");
    }

    #endregion

    #region Invalid registration content

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\r\n\t")]
    [TestCase("{")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("123")]
    public void Registration_WhenCheckPageInvalid_ReturnsError(
        string checkPageJson)
    {
        AssertRegistration(
            WikiStatusResult.Error,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: checkPageJson);
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("{")]
    [TestCase("[]")]
    public void Registration_WhenCheckPageInvalid_UnrestrictedConfigDoesNotBypassValidation(
        string checkPageJson)
    {
        AssertRegistration(
            WikiStatusResult.Error,
            false,
            configJson: UnrestrictedConfiguration,
            checkPageJson: checkPageJson);
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("{")]
    public void Registration_WhenCheckPageInvalid_DefaultConfigDoesNotBypassValidation(
        string checkPageJson)
    {
        AssertRegistration(
            WikiStatusResult.Error,
            false,
            checkPageJson: checkPageJson,
            usingDefaultConfiguration: true);
    }

    #endregion

    #region Administrator eligibility

    [Test]
    public void Registration_WhenAdministrator_AllowsEditing()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: EmptyRegistrationList,
            isSysop: true);
    }

    [Test]
    public void Registration_WhenAdministratorAlsoRegisteredBot_PreservesBotEligibility()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            true,
            configJson: RestrictedConfiguration,
            checkPageJson: RegisteredBot,
            isSysop: true);
    }

    [Test]
    public void Registration_WhenFandomAdministratorNotRegistered_DeniesEditing()
    {
        AssertRegistration(
            WikiStatusResult.NotRegistered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: EmptyRegistrationList,
            isSysop: true,
            project: ProjectEnum.wikia);
    }

    [Test]
    public void Registration_WhenFandomAdministratorRegistered_AllowsEditing()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: RegisteredUser,
            isSysop: true,
            project: ProjectEnum.wikia);
    }

    #region Administrator eligibility

    [TestCase(ProjectEnum.wikia)]
    [TestCase(ProjectEnum.fandom)]
    public void Registration_WhenFandomAdministratorNotRegistered_DeniesEditing(
        ProjectEnum project)
    {
        AssertRegistration(
            WikiStatusResult.NotRegistered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: EmptyRegistrationList,
            isSysop: true,
            project: project);
    }

    [TestCase(ProjectEnum.wikia)]
    [TestCase(ProjectEnum.fandom)]
    public void Registration_WhenFandomAdministratorRegistered_AllowsEditing(
        ProjectEnum project)
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: RegisteredUser,
            isSysop: true,
            project: project);
    }

    [TestCase(ProjectEnum.wikia)]
    [TestCase(ProjectEnum.fandom)]
    public void Registration_WhenFandomAdministratorAlsoRegisteredBot_PreservesBotEligibility(
        ProjectEnum project)
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            true,
            configJson: RestrictedConfiguration,
            checkPageJson: RegisteredBot,
            isSysop: true,
            project: project);
    }

    #endregion

    #endregion

    #region Global registration

    [Test]
    public void Registration_WhenGloballyRegistered_AllowsEditing()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: EmptyRegistrationList,
            versionJson: GlobalRegistration);
    }

    [Test]
    public void Registration_WhenGloballyRegisteredOnCustomWiki_DeniesEditing()
    {
        AssertRegistration(
            WikiStatusResult.NotRegistered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: EmptyRegistrationList,
            versionJson: GlobalRegistration,
            project: ProjectEnum.custom);
    }

    [Test]
    public void Registration_WhenGloballyRegisteredOnCustomWiki_RespectsLocalRegistration()
    {
        AssertRegistration(
            WikiStatusResult.Registered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: RegisteredUser,
            versionJson: GlobalRegistration,
            project: ProjectEnum.custom);
    }

    [Test]
    public void Registration_WhenDifferentUserGloballyRegistered_DeniesEditing()
    {
        AssertRegistration(
            WikiStatusResult.NotRegistered,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: EmptyRegistrationList,
            versionJson: GlobalRegistration,
            username: "DifferentUser");
    }

    [Test]
    public void Registration_WhenGloballyRegisteredWithInvalidCheckPage_ReturnsError()
    {
        AssertRegistration(
            WikiStatusResult.Error,
            false,
            configJson: RestrictedConfiguration,
            checkPageJson: "{",
            versionJson: GlobalRegistration);
    }

    #endregion
}