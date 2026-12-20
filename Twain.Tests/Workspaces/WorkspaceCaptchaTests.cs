using NUnit.Framework;
using System.Xml;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.API.Captcha;
using Twain.Core.TwainSettings;
using Twain.Tests.Infrastructure;
using Twain.UI.ViewModels.Workspaces;

namespace Twain.Tests.Workspaces;

/// <summary>
/// Verifies CAPTCHA handling and pending edit preservation
/// within the editing workspace.
/// </summary>
[TestFixture]
[Category("Captcha")]
[NonParallelizable]
public sealed class WorkspaceCaptchaTests
{
    private const string WikiUrl =
        "https://example.invalid/w/";

    #region Test helpers

    /// <summary>
    /// Creates simulated page information from a MediaWiki API
    /// response without performing a network request.
    /// </summary>
    private static PageInfo CreatePage()
    {
        return new PageInfo(
            """
        <api curtimestamp="2026-12-10T12:00:00Z">
          <query>
            <tokens csrftoken="test-token" />
            <pages>
              <page pageid="123"
                    ns="0"
                    title="Sandbox"
                    lastrevid="456">
                <protection />
                <revisions>
                  <rev revid="456"
                       timestamp="2026-12-10T11:00:00Z">Original article text.</rev>
                </revisions>
              </page>
            </pages>
          </query>
        </api>
        """);
    }

    /// <summary>
    /// Creates an isolated editing workspace using controlled
    /// API operations and fresh application preferences.
    /// </summary>
    /// <param name="operations">
    /// The simulated API operations.
    /// </param>
    /// <param name="initialStatus">
    /// The initial wiki registration status for the session.
    /// </param>
    /// <returns>
    /// The initialized editing workspace.
    /// </returns>
    private static WorkspaceViewModel CreateWorkspace(
        FakeApiEditModernOperations operations,
        WikiStatusResult initialStatus = WikiStatusResult.Registered)
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        AsyncApiEdit editor = new(
            synchronousEditor,
            operations);

        Session session = new(
            editor,
            null,
            initialStatus);

        UserPrefs preferences = new();

        return new WorkspaceViewModel(
            session,
            preferences,
            enableStatisticsTimer: false);
    }

    /// <summary>
    /// Creates a simulated CAPTCHA challenge.
    /// </summary>
    private static CaptchaChallenge CreateChallenge()
    {
        return new CaptchaChallenge(
            new Dictionary<string, string>
            {
                ["type"] = "hcaptcha",
                ["mime"] = "application/javascript",
                ["key"] = "example-site-key",
                ["error"] = "missing-token"
            });
    }

    /// <summary>
    /// Creates a workspace with an active article ready for saving.
    /// </summary>
    /// <param name="operations">
    /// The simulated API operations.
    /// </param>
    /// <param name="initialStatus">
    /// The initial wiki registration status for the session.
    /// </param>
    /// <returns>
    /// The initialized workspace containing an active article.
    /// </returns>
    private static WorkspaceViewModel CreateActiveWorkspace(
        FakeApiEditModernOperations operations,
        WikiStatusResult initialStatus = WikiStatusResult.Registered)
    {
        WorkspaceViewModel workspace =
            CreateWorkspace(operations, initialStatus);

        ApiEdit apiEditor =
            workspace.Session.Editor.SynchronousEditor;

        apiEditor.ApplyRefreshedUserInfo(
            apiEditor.User,
            CreateUserInfo());

        PageInfo page = CreatePage();

        workspace.Session.Editor.SynchronousEditor.Page = page;

        workspace.InitializeOpenedArticle(page);

        workspace.Options.IsProcessing = true;
        workspace.Options.IsProcessingActive = false;

        workspace.BotSettings.SuppressUsingTwain = true;

        workspace.Editor.Document.CurrentText =
            "Modified article text.";

        workspace.Editor.CalculatedEditSummary =
            "Example edit summary";

        return workspace;
    }

    /// <summary>
    /// Creates an active workspace and submits an edit that
    /// is rejected because CAPTCHA verification is required.
    /// </summary>
    private static async Task<WorkspaceViewModel>
        CreatePendingCaptchaWorkspaceAsync(
            FakeApiEditModernOperations operations)
    {
        CaptchaChallenge challenge = CreateChallenge();

        operations.SaveExceptionFactory = editor =>
            new CaptchaException(editor, challenge);

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(operations);

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.That(workspace.IsCaptchaPending, Is.True);
        Assert.That(workspace.PendingCaptchaEdit, Is.Not.Null);
        Assert.That(operations.SaveCallCount, Is.EqualTo(1));

        return workspace;
    }

    /// <summary>
    /// Creates simulated authenticated user information
    /// without performing a network request.
    /// </summary>
    private static UserInfo CreateUserInfo(
        int userId = 123,
        string userName = "ExampleUser")
    {
        XmlDocument document = new();

        document.LoadXml(
            $"""
        <api>
          <query>
            <userinfo id="{userId}" name="{userName}">
              <groups>
                <g>user</g>
              </groups>
              <rights>
                <r>edit</r>
              </rights>
            </userinfo>
          </query>
        </api>
        """);

        return new UserInfo(document);
    }

    private const string RetryCapabilitiesResponse =
    """
    {
        "paraminfo": {
            "modules": [
                {
                    "name": "main",
                    "path": "main",
                    "parameters": [
                        { "name": "assert" },
                        { "name": "assertuser" }
                    ]
                },
                {
                    "name": "edit",
                    "path": "edit",
                    "parameters": [
                        { "name": "baserevid" },
                        { "name": "starttimestamp" },
                        { "name": "createonly" },
                        { "name": "nocreate" },
                        { "name": "captchaid" },
                        { "name": "captchaword" }
                    ]
                }
            ]
        }
    }
    """;

    private static async Task<WorkspaceViewModel>
        CreateRetryWorkspaceAsync(
            FakeApiEditModernOperations operations)
    {
        WorkspaceViewModel workspace =
            CreateWorkspace(operations);

        ApiEdit editor =
            workspace.Session.Editor.SynchronousEditor;

        XmlDocument userDocument = new();

        userDocument.LoadXml(
            """
        <api>
          <query>
            <userinfo id="123" name="ExampleUser">
              <groups>
                <g>user</g>
              </groups>
              <rights>
                <r>edit</r>
              </rights>
            </userinfo>
          </query>
        </api>
        """);

        editor.ApplyRefreshedUserInfo(
            editor.User,
            new UserInfo(userDocument));

        XmlDocument pageDocument = new();

        pageDocument.LoadXml(
            """
        <api curtimestamp="2026-12-10T12:00:00Z">
          <query>
            <tokens csrftoken="test-token" />
            <pages>
              <page pageid="123"
                    ns="0"
                    title="Sandbox"
                    lastrevid="456">
                <protection />
                <revisions>
                  <rev revid="456"
                       timestamp="2026-12-10T11:00:00Z">Original article text.</rev>
                </revisions>
              </page>
            </pages>
          </query>
        </api>
        """);

        editor.InitializeOpenedPage(pageDocument);

        workspace.InitializeOpenedArticle(editor.Page);

        workspace.Options.IsProcessing = true;
        workspace.Options.IsProcessingActive = false;

        workspace.BotSettings.SuppressUsingTwain = true;

        workspace.Editor.Document.CurrentText =
            "Modified article text.";

        workspace.Editor.CalculatedEditSummary =
            "Example edit summary";

        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "challenge-123",
                ["question"] = "What is two plus two?"
            });

        operations.SaveExceptionFactory =
            apiEditor => new CaptchaException(
                apiEditor,
                challenge);

        operations.HttpGetResult =
            RetryCapabilitiesResponse;

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.That(workspace.PendingCaptchaEdit, Is.Not.Null);

        Assert.That(
            CaptchaContextValidator.Validate(
                workspace.PendingCaptchaEdit!.Context,
                editor),
            Is.EqualTo(CaptchaContextValidationResult.Valid));

        return workspace;
    }

    private static CaptchaResponse CreateRetryResponse(
        CaptchaChallenge challenge)
    {
        return new CaptchaResponse(
            challenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = challenge.Id,
                ["captchaword"] = "4"
            });
    }

    /// <summary>
    /// Creates a simulated successful MediaWiki edit response.
    /// </summary>
    private static SaveInfo CreateSuccessfulSaveInfo()
    {
        XmlDocument document = new();

        document.LoadXml(
            """
        <api>
          <edit result="Success"
                pageid="123"
                title="Sandbox"
                oldrevid="456"
                newrevid="457"
                newtimestamp="2026-12-10T12:01:00Z" />
        </api>
        """);

        return new SaveInfo(document);
    }

    #endregion

    #region Initialization

    /// <summary>
    /// Verifies that a newly created workspace has no
    /// pending CAPTCHA challenge.
    /// </summary>
    [Test]
    public void Workspace_InitiallyHasNoPendingCaptcha()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            CreateWorkspace(operations);

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                workspace.IsCaptchaPending,
                Is.False);

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that creating an isolated workspace does not
    /// automatically begin article processing.
    /// </summary>
    [Test]
    public void Workspace_InitiallyIsNotProcessing()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            CreateWorkspace(operations);

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.Options.IsProcessing,
                Is.False);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                workspace.Session.Editor.IsActive,
                Is.False);
        });
    }

    #region Registration enforcement

    /// <summary>
    /// Verifies that an authenticated user without verified
    /// registration cannot submit an article edit.
    /// </summary>
    [TestCase(WikiStatusResult.NotRegistered)]
    [TestCase(WikiStatusResult.PendingUpdate)]
    [TestCase(WikiStatusResult.Error)]
    [TestCase(WikiStatusResult.NotLoggedIn)]
    [TestCase(WikiStatusResult.NoRights)]
    [TestCase(WikiStatusResult.OldVersion)]
    public async Task Save_WhenRegistrationNotVerified_BlocksSubmission(
        WikiStatusResult registrationStatus)
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(
                operations,
                registrationStatus);

        Assert.That(
            workspace.Session.User.IsLoggedIn,
            Is.True);

        Assert.That(
            workspace.Session.Status,
            Is.EqualTo(registrationStatus));

        workspace.Options.IsWikiAuthenticated = true;

        string originalText =
            workspace.Editor.Document.CurrentText;

        string originalSummary =
            workspace.Editor.CalculatedEditSummary;

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(
                workspace.Options.IsWikiAuthenticated,
                Is.False);

            Assert.That(
                workspace.BotSettings.AutoSaveEnabled,
                Is.False);

            Assert.That(
                workspace.BotSettings.CanUseBotMode,
                Is.False);

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(originalText));

            Assert.That(
                workspace.Editor.CalculatedEditSummary,
                Is.EqualTo(originalSummary));

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));

            Assert.That(
                workspace.ProcessingStatusMessage,
                Does.Contain("does not have verified registration"));
        });
    }

    #endregion

    #endregion

    #region CAPTCHA rejection

    /// <summary>
    /// Verifies that a CAPTCHA rejection preserves the submitted
    /// edit and suspends processing without ending the session.
    /// </summary>
    [Test]
    public async Task Save_WhenCaptchaRequired_PreservesPendingEdit()
    {
        CaptchaChallenge challenge = CreateChallenge();

        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = editor =>
                new CaptchaException(editor, challenge)
        };

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(operations);

        workspace.Options.MinorEdit = true;

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.That(
            workspace.PendingCaptchaEdit,
            Is.Not.Null);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.IsCaptchaPending,
                Is.True);

            Assert.That(
                pending.PageTitle,
                Is.EqualTo("Sandbox"));

            Assert.That(
                pending.PageText,
                Is.EqualTo("Modified article text."));

            Assert.That(
                pending.Summary,
                Is.EqualTo(operations.SaveSummary));

            Assert.That(
                pending.Minor,
                Is.True);

            Assert.That(
                pending.Watch,
                Is.EqualTo(WatchOptions.NoChange));

            Assert.That(
                pending.ContentModel,
                Is.EqualTo("wikitext"));

            Assert.That(
                pending.Challenge,
                Is.SameAs(challenge));

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                workspace.Options.IsProcessing,
                Is.True);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                workspace.Session.Editor.IsActive,
                Is.False);

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo("Modified article text."));

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));
        });
    }

    #endregion

    #region CAPTCHA cancellation

    /// <summary>
    /// Verifies that stopping processing clears the pending
    /// CAPTCHA challenge without submitting another edit.
    /// </summary>
    [Test]
    public async Task Stop_WhenCaptchaPending_ClearsChallenge()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreatePendingCaptchaWorkspaceAsync(operations);

        workspace.StopProcessingCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                workspace.IsCaptchaPending,
                Is.False);

            Assert.That(
                workspace.Options.IsProcessing,
                Is.False);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                workspace.Session.Editor.IsActive,
                Is.False);

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                workspace.ProcessingStatusMessage,
                Is.EqualTo(
                    "CAPTCHA verification cancelled. Edit not saved."));
        });
    }

    /// <summary>
    /// Verifies that cancelling CAPTCHA verification does not
    /// discard the editor's unsaved article text or summary.
    /// </summary>
    [Test]
    public async Task Stop_WhenCaptchaPending_PreservesArticleText()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreatePendingCaptchaWorkspaceAsync(operations);

        string articleText =
            workspace.Editor.Document.CurrentText;

        string summary =
            workspace.Editor.CalculatedEditSummary;

        workspace.StopProcessingCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(articleText));

            Assert.That(
                workspace.Editor.CalculatedEditSummary,
                Is.EqualTo(summary));

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.ResetCallCount,
                Is.Zero);
        });
    }

    #endregion

    #region Editing context preservation

    /// <summary>
    /// Verifies that a CAPTCHA rejection preserves the original
    /// wiki, authentication, page, and revision metadata.
    /// </summary>
    [Test]
    public async Task Save_WhenCaptchaRequired_PreservesOriginalEditingContext()
    {
        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = editor =>
                new CaptchaException(editor, CreateChallenge())
        };

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(operations);

        ApiEdit apiEditor =
            workspace.Session.Editor.SynchronousEditor;

        PageInfo originalPage = apiEditor.Page;

        string originalApiUrl = apiEditor.ApiURL;
        int originalUserId = apiEditor.User.Id;
        string originalUserName = apiEditor.User.Name;

        Guid originalAuthenticationSessionId =
            apiEditor.AuthenticationSessionId;

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.That(
            workspace.PendingCaptchaEdit,
            Is.Not.Null);

        CaptchaEditContext context =
            workspace.PendingCaptchaEdit!.Context;

        Assert.Multiple(() =>
        {
            Assert.That(
                context.ApiUrl,
                Is.EqualTo(originalApiUrl));

            Assert.That(
                context.UserId,
                Is.EqualTo(originalUserId));

            Assert.That(
                context.UserName,
                Is.EqualTo(originalUserName));

            Assert.That(
                context.AuthenticationSessionId,
                Is.EqualTo(originalAuthenticationSessionId));

            Assert.That(
                context.PageTitle,
                Is.EqualTo("Sandbox"));

            Assert.That(
                context.PageId,
                Is.EqualTo(123L));

            Assert.That(
                context.RevisionId,
                Is.EqualTo(456L));

            Assert.That(
                context.BaseTimestamp,
                Is.EqualTo(originalPage.Timestamp));

            Assert.That(
                context.StartTimestamp,
                Is.EqualTo(originalPage.TokenTimestamp));

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Verifies that the original page context is captured
    /// before the API save operation begins.
    /// </summary>
    [Test]
    public async Task Save_WhenPageContextChangesDuringRequest_PreservesOriginalContext()
    {
        CaptchaChallenge challenge = CreateChallenge();

        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = editor =>
            {
                // Simulate the API editor losing its original
                // page context while the save is in progress.
                editor.Reset();

                return new CaptchaException(editor, challenge);
            }
        };

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(operations);

        ApiEdit apiEditor =
            workspace.Session.Editor.SynchronousEditor;

        PageInfo originalPage = apiEditor.Page;

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.That(
            workspace.PendingCaptchaEdit,
            Is.Not.Null);

        CaptchaEditContext context =
            workspace.PendingCaptchaEdit!.Context;

        Assert.Multiple(() =>
        {
            Assert.That(
                apiEditor.Page,
                Is.Not.SameAs(originalPage));

            Assert.That(
                context.PageTitle,
                Is.EqualTo("Sandbox"));

            Assert.That(
                context.PageId,
                Is.EqualTo(123L));

            Assert.That(
                context.RevisionId,
                Is.EqualTo(456L));

            Assert.That(
                context.BaseTimestamp,
                Is.EqualTo(originalPage.Timestamp));

            Assert.That(
                context.StartTimestamp,
                Is.EqualTo(originalPage.TokenTimestamp));

            Assert.That(
                workspace.PendingCaptchaEdit.Challenge,
                Is.SameAs(challenge));

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Verifies that an authentication context change during
    /// a save does not overwrite the original captured identity.
    /// </summary>
    [Test]
    public async Task Save_WhenAuthenticationChangesDuringRequest_PreservesOriginalSessionId()
    {
        CaptchaChallenge challenge = CreateChallenge();

        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = editor =>
            {
                // Simulate authentication renewal while the
                // original save request is being processed.
                editor.PrepareForLogin();

                return new CaptchaException(editor, challenge);
            }
        };

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(operations);

        ApiEdit apiEditor =
            workspace.Session.Editor.SynchronousEditor;

        Guid originalAuthenticationSessionId =
            apiEditor.AuthenticationSessionId;

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.That(
            workspace.PendingCaptchaEdit,
            Is.Not.Null);

        CaptchaEditContext context =
            workspace.PendingCaptchaEdit!.Context;

        Assert.Multiple(() =>
        {
            Assert.That(
                apiEditor.AuthenticationSessionId,
                Is.Not.EqualTo(originalAuthenticationSessionId));

            Assert.That(
                context.AuthenticationSessionId,
                Is.EqualTo(originalAuthenticationSessionId));

            Assert.That(
                context.AuthenticationSessionId,
                Is.Not.EqualTo(apiEditor.AuthenticationSessionId));

            Assert.That(
                context.PageTitle,
                Is.EqualTo("Sandbox"));

            Assert.That(
                context.PageId,
                Is.EqualTo(123L));

            Assert.That(
                context.RevisionId,
                Is.EqualTo(456L));

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Verifies that a pending CAPTCHA edit retains the
    /// authenticated user's original account identity.
    /// </summary>
    [Test]
    public async Task Save_WhenCaptchaRequired_PreservesAuthenticatedUserIdentity()
    {
        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = editor =>
                new CaptchaException(editor, CreateChallenge())
        };

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(operations);

        ApiEdit apiEditor =
            workspace.Session.Editor.SynchronousEditor;

        UserInfo authenticatedUser = CreateUserInfo();

        apiEditor.ApplyRefreshedUserInfo(
            apiEditor.User,
            authenticatedUser);

        Guid originalAuthenticationSessionId =
            apiEditor.AuthenticationSessionId;

        Assert.That(apiEditor.User.IsLoggedIn, Is.True);

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.That(
            workspace.PendingCaptchaEdit,
            Is.Not.Null);

        CaptchaEditContext context =
            workspace.PendingCaptchaEdit!.Context;

        Assert.Multiple(() =>
        {
            Assert.That(
                context.UserId,
                Is.EqualTo(123));

            Assert.That(
                context.UserName,
                Is.EqualTo("ExampleUser"));

            Assert.That(
                context.AuthenticationSessionId,
                Is.EqualTo(originalAuthenticationSessionId));

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Verifies that an account change during a save request
    /// does not replace the original pending edit identity.
    /// </summary>
    [Test]
    public async Task Save_WhenAccountChangesDuringRequest_PreservesOriginalUserIdentity()
    {
        CaptchaChallenge challenge = CreateChallenge();

        UserInfo replacementUser =
            CreateUserInfo(456, "DifferentUser");

        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = editor =>
            {
                editor.ApplyRefreshedUserInfo(
                    editor.User,
                    replacementUser);

                return new CaptchaException(editor, challenge);
            }
        };

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(operations);

        ApiEdit apiEditor =
            workspace.Session.Editor.SynchronousEditor;

        UserInfo originalUser =
            CreateUserInfo(123, "ExampleUser");

        apiEditor.ApplyRefreshedUserInfo(
            apiEditor.User,
            originalUser);

        Guid originalAuthenticationSessionId =
            apiEditor.AuthenticationSessionId;

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.That(
            workspace.PendingCaptchaEdit,
            Is.Not.Null);

        CaptchaEditContext context =
            workspace.PendingCaptchaEdit!.Context;

        Assert.Multiple(() =>
        {
            Assert.That(
                apiEditor.User.Id,
                Is.EqualTo(456));

            Assert.That(
                apiEditor.User.Name,
                Is.EqualTo("DifferentUser"));

            Assert.That(
                apiEditor.AuthenticationSessionId,
                Is.Not.EqualTo(originalAuthenticationSessionId));

            Assert.That(
                context.UserId,
                Is.EqualTo(123));

            Assert.That(
                context.UserName,
                Is.EqualTo("ExampleUser"));

            Assert.That(
                context.AuthenticationSessionId,
                Is.EqualTo(originalAuthenticationSessionId));

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));
        });
    }

    #endregion

    #region CAPTCHA processing safeguards

    /// <summary>
    /// Verifies that repeated save requests do not submit
    /// additional edits while CAPTCHA verification is pending.
    /// </summary>
    [Test]
    public async Task Save_WhenCaptchaPending_PreventsDuplicateSave()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreatePendingCaptchaWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        await workspace.SaveProcessingCommand.ExecuteAsync(null);
        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                workspace.IsCaptchaPending,
                Is.True);

            Assert.That(
                workspace.Options.IsProcessing,
                Is.True);
        });
    }

    /// <summary>
    /// Verifies that Skip cannot discard the active article
    /// while CAPTCHA verification is pending.
    /// </summary>
    [Test]
    public async Task Skip_WhenCaptchaPending_PreventsArticleAdvancement()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreatePendingCaptchaWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        int skippedArticles = workspace.SkippedArticles;

        workspace.SkipProcessingCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));

            Assert.That(
                workspace.SkippedArticles,
                Is.EqualTo(skippedArticles));

            Assert.That(
                workspace.Options.IsProcessing,
                Is.True);

            Assert.That(
                operations.ResetCallCount,
                Is.Zero);

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo("Modified article text."));
        });
    }

    /// <summary>
    /// Verifies that Reparse does not modify the current
    /// edit while CAPTCHA verification is pending.
    /// </summary>
    [Test]
    public async Task Reparse_WhenCaptchaPending_DoesNotExecute()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreatePendingCaptchaWorkspaceAsync(operations);

        workspace.Options.EnableTypoCorrection = false;

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        string articleText =
            workspace.Editor.Document.CurrentText;

        string summary =
            workspace.Editor.CalculatedEditSummary;

        await workspace.ReparseProcessingCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(articleText));

            Assert.That(
                workspace.Editor.CalculatedEditSummary,
                Is.EqualTo(summary));

            Assert.That(
                workspace.Options.IsProcessing,
                Is.True);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.ResetCallCount,
                Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that an automated nudge cannot restart
    /// processing while CAPTCHA verification is pending.
    /// </summary>
    [Test]
    public async Task Nudge_WhenCaptchaPending_DoesNotExecute()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreatePendingCaptchaWorkspaceAsync(operations);

        workspace.BotSettings.CanUseBotMode = true;
        workspace.BotSettings.AutoSaveEnabled = true;
        workspace.BotSettings.NudgeEnabled = true;

        Assert.That(
            workspace.BotSettings.AutoSaveEnabled,
            Is.True);

        Assert.That(
            workspace.BotSettings.NudgeEnabled,
            Is.True);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        var nudgeCount =
            workspace.BotSettings.NudgeCount;

        var articleNudgeCount =
            workspace.BotSettings.CurrentArticleNudgeCount;

        workspace.ProcessNudge();

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.BotSettings.NudgeCount,
                Is.EqualTo(nudgeCount));

            Assert.That(
                workspace.BotSettings.CurrentArticleNudgeCount,
                Is.EqualTo(articleNudgeCount));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                workspace.Options.IsProcessing,
                Is.True);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.ResetCallCount,
                Is.Zero);
        });

        workspace.StopProcessingCommand.Execute(null);
    }

    /// <summary>
    /// Verifies that attempting to restart processing does
    /// not interrupt an outstanding CAPTCHA challenge.
    /// </summary>
    [Test]
    public async Task Start_WhenCaptchaPending_DoesNotRestartProcessing()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreatePendingCaptchaWorkspaceAsync(operations);

        workspace.Options.EnableTypoCorrection = false;

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        workspace.StartProcessing();

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                workspace.IsCaptchaPending,
                Is.True);

            Assert.That(
                workspace.Options.IsProcessing,
                Is.True);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo("Modified article text."));

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.ResetCallCount,
                Is.Zero);
        });
    }
    #endregion

    #region CAPTCHA retry workflow

    [Test]
    public async Task Retry_WhenNoPendingEdit_ReturnsNoPendingEdit()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            CreateWorkspace(operations);

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(CreateChallenge()));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.NoPendingEdit));

            Assert.That(
                operations.HttpGetCallCount,
                Is.Zero);

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);
        });
    }

    [Test]
    public async Task Retry_WhenChallengeDoesNotMatch_RejectsResponse()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(CreateChallenge()));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.ChallengeMismatch));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                operations.HttpGetCallCount,
                Is.Zero);

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);
        });
    }

    [Test]
    public async Task Retry_WhenAuthenticationChanges_RejectsResponse()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        workspace.Session.Editor.SynchronousEditor
            .PrepareForLogin();

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.InvalidContext));

            Assert.That(
                result.ValidationResult,
                Is.EqualTo(
                    CaptchaContextValidationResult
                        .AuthenticationSessionChanged));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that invalidating wiki registration prevents
    /// CAPTCHA submission without discarding the pending edit.
    /// </summary>
    [Test]
    public async Task Retry_WhenRegistrationInvalidated_BlocksSubmission()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        workspace.Session.RequireUpdate();

        Assert.That(
            workspace.Session.Status,
            Is.EqualTo(WikiStatusResult.PendingUpdate));

        Assert.That(
            workspace.Session.User.IsLoggedIn,
            Is.True);

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.Failed));

            Assert.That(
                operations.HttpGetCallCount,
                Is.Zero);

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                workspace.Options.IsWikiAuthenticated,
                Is.False);

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(pending.PageText));

            Assert.That(
                workspace.ProcessingStatusMessage,
                Does.Contain("does not have verified registration"));
        });
    }

    /// <summary>
    /// Verifies that registration is revalidated after API
    /// capability discovery and before CAPTCHA submission.
    /// </summary>
    [Test]
    public async Task Retry_WhenRegistrationInvalidatedDuringDiscovery_BlocksSubmission()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        operations.HttpGetHandler = (_, _, _) =>
        {
            workspace.Session.RequireUpdate();

            return RetryCapabilitiesResponse;
        };

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge));

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.Session.Status,
                Is.EqualTo(WikiStatusResult.PendingUpdate));

            Assert.That(
                workspace.Session.User.IsLoggedIn,
                Is.True);

            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.Failed));

            Assert.That(
                operations.HttpGetCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                workspace.Options.IsWikiAuthenticated,
                Is.False);

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(pending.PageText));

            Assert.That(
                workspace.ProcessingStatusMessage,
                Does.Contain("does not have verified registration"));
        });
    }

    /// <summary>
    /// Verifies that losing authentication prevents article
    /// submission even when the registration status remains valid.
    /// </summary>
    [Test]
    public async Task Save_WhenAuthenticationLost_BlocksSubmission()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(operations);

        workspace.Options.IsWikiAuthenticated = true;

        string originalText =
            workspace.Editor.Document.CurrentText;

        string originalSummary =
            workspace.Editor.CalculatedEditSummary;

        ApiEdit apiEditor =
            workspace.Session.Editor.SynchronousEditor;

        Assert.That(
            apiEditor.User.IsLoggedIn,
            Is.True);

        apiEditor.PrepareForLogin();

        Assert.That(
            apiEditor.User.IsLoggedIn,
            Is.False);

        Assert.That(
            workspace.Session.Status,
            Is.EqualTo(WikiStatusResult.Registered));

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(
                workspace.Options.IsWikiAuthenticated,
                Is.False);

            Assert.That(
                workspace.BotSettings.AutoSaveEnabled,
                Is.False);

            Assert.That(
                workspace.BotSettings.CanUseBotMode,
                Is.False);

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(originalText));

            Assert.That(
                workspace.Editor.CalculatedEditSummary,
                Is.EqualTo(originalSummary));

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));

            Assert.That(
                workspace.ProcessingStatusMessage,
                Does.Contain("does not have verified registration"));
        });
    }

    /// <summary>
    /// Verifies that a registered user without bot-mode
    /// eligibility cannot submit an edit using automatic saving.
    /// </summary>
    [Test]
    public async Task Save_WhenBotModeNotPermitted_BlocksSubmission()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(operations);

        Assert.Multiple(() =>
        {
            Assert.That(
                workspace.Session.User.IsLoggedIn,
                Is.True);

            Assert.That(
                workspace.Session.Status,
                Is.EqualTo(WikiStatusResult.Registered));

            Assert.That(
                workspace.Session.IsBot,
                Is.False);

            Assert.That(
                workspace.Session.IsSysop,
                Is.False);
        });

        // Simulate stale bot-mode permissions in the UI.
        workspace.Options.IsWikiAuthenticated = true;
        workspace.BotSettings.CanUseBotMode = true;
        workspace.BotSettings.AutoSaveEnabled = true;

        Assert.That(
            workspace.BotSettings.AutoSaveEnabled,
            Is.True);

        string originalText =
            workspace.Editor.Document.CurrentText;

        string originalSummary =
            workspace.Editor.CalculatedEditSummary;

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(
                workspace.BotSettings.AutoSaveEnabled,
                Is.False);

            Assert.That(
                workspace.BotSettings.CanUseBotMode,
                Is.False);

            Assert.That(
                workspace.Options.IsWikiAuthenticated,
                Is.True);

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(originalText));

            Assert.That(
                workspace.Editor.CalculatedEditSummary,
                Is.EqualTo(originalSummary));

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));

            Assert.That(
                workspace.ProcessingStatusMessage,
                Does.Contain("bot-mode eligibility"));
        });
    }

    [Test]
    public async Task Retry_WhenPageContextChanges_RejectsResponse()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        workspace.Session.Editor.SynchronousEditor.Reset();

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.InvalidContext));

            Assert.That(
                result.ValidationResult,
                Is.EqualTo(
                    CaptchaContextValidationResult
                        .PageNotOpenForEditing));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));
        });
    }

    [Test]
    public async Task Retry_WhenCapabilitiesUnavailable_PreventsSubmission()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        operations.HttpGetResult =
            """
        {
            "paraminfo": {
                "modules": []
            }
        }
        """;

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.Failed));

            Assert.That(
                operations.HttpGetCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);
        });
    }

    [Test]
    public async Task Retry_WhenRejected_PreservesEditAndReplacesChallenge()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit original =
            workspace.PendingCaptchaEdit!;

        CaptchaChallenge replacement = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "replacement-456",
                ["question"] = "What is three plus three?"
            });

        operations.RetryCaptchaSaveExceptionFactory =
            editor => new CaptchaException(
                editor,
                replacement);

        CaptchaResponse response =
            CreateRetryResponse(original.Challenge);

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(response);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    CaptchaRetryStatus.VerificationRequired));

            Assert.That(
                result.ReplacementChallenge,
                Is.SameAs(replacement));

            Assert.That(
                pending.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                pending.Context,
                Is.SameAs(original.Context));

            Assert.That(
                pending.PageText,
                Is.EqualTo(original.PageText));

            Assert.That(
                pending.Summary,
                Is.EqualTo(original.Summary));

            Assert.That(
                pending.Minor,
                Is.EqualTo(original.Minor));

            Assert.That(
                pending.Watch,
                Is.EqualTo(original.Watch));

            Assert.That(
                pending.ContentModel,
                Is.EqualTo(original.ContentModel));

            Assert.That(
                operations.RetryCaptchaSavePendingEdit,
                Is.SameAs(original));

            Assert.That(
                operations.RetryCaptchaSaveResponse,
                Is.SameAs(response));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                workspace.Options.IsProcessing,
                Is.True);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);
        });
    }

    [Test]
    public async Task Retry_WhenRejectedWithoutReplacement_StopsProcessing()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        operations.RetryCaptchaSaveExceptionFactory =
            editor => new CaptchaException(editor);

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    CaptchaRetryStatus.VerificationRequired));

            Assert.That(
                result.ReplacementChallenge,
                Is.Null);

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                workspace.Options.IsProcessing,
                Is.False);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(pending.PageText));

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Retry_PreCancelled_PreservesPendingEdit()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge),
                cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.Cancelled));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                workspace.Options.IsProcessing,
                Is.True);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                operations.HttpGetCallCount,
                Is.Zero);

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);
        });
    }

    [Test]
    public async Task Retry_WhenCapabilityDiscoveryFails_PreservesPendingEdit()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        operations.HttpGetHandler =
            (_, _, _) => throw new InvalidOperationException(
                "Simulated capability discovery failure.");

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.Failed));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.SameAs(pending));

            Assert.That(
                workspace.Options.IsProcessing,
                Is.True);

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);
        });
    }

    [Test]
    public async Task Retry_WhenSubmissionFails_StopsAndPreservesArticle()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        operations.RetryCaptchaSaveExceptionFactory =
            _ => new InvalidOperationException(
                "Simulated submission failure.");

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.Failed));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                workspace.Options.IsProcessing,
                Is.False);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(pending.PageText));

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                workspace.ProcessingStatusMessage,
                Does.Contain("could not be confirmed"));
        });
    }

    /// <summary>
    /// Verifies that another CAPTCHA response cannot be submitted
    /// while an existing verification operation is running.
    /// </summary>
    [Test]
    public async Task Retry_WhenAlreadyInProgress_PreventsDuplicateSubmission()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        CaptchaResponse response =
            CreateRetryResponse(pending.Challenge);

        TaskCompletionSource<bool> entered = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        using ManualResetEventSlim release = new(false);

        CaptchaChallenge replacement = CreateChallenge();

        operations.RetryCaptchaSaveExceptionFactory = editor =>
        {
            entered.TrySetResult(true);

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                return new TimeoutException(
                    "The test did not release the CAPTCHA submission.");
            }

            return new CaptchaException(editor, replacement);
        };

        Task<CaptchaRetryResult> firstRetry =
            workspace.RetryCaptchaAsync(response);

        try
        {
            await entered.Task.WaitAsync(
                TimeSpan.FromSeconds(10));

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.True);

            CaptchaRetryResult duplicateResult =
                await workspace.RetryCaptchaAsync(response);

            Assert.Multiple(() =>
            {
                Assert.That(
                    duplicateResult.Status,
                    Is.EqualTo(
                        CaptchaRetryStatus.AlreadyInProgress));

                Assert.That(
                    operations.RetryCaptchaSaveCallCount,
                    Is.EqualTo(1));

                Assert.That(
                    operations.HttpGetCallCount,
                    Is.EqualTo(1));

                Assert.That(
                    workspace.PendingCaptchaEdit,
                    Is.SameAs(pending));
            });
        }
        finally
        {
            release.Set();

            await firstRetry.WaitAsync(
                TimeSpan.FromSeconds(10));
        }

        CaptchaRetryResult firstResult = await firstRetry;

        Assert.Multiple(() =>
        {
            Assert.That(
                firstResult.Status,
                Is.EqualTo(
                    CaptchaRetryStatus.VerificationRequired));

            Assert.That(
                workspace.PendingCaptchaEdit!.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Verifies that cancelling an active CAPTCHA submission
    /// stops processing without discarding the article or
    /// incorrectly reporting that the edit was not saved.
    /// </summary>
    [Test]
    public async Task Retry_WhenCancelledDuringSubmission_PreservesArticle()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        string originalSummary =
            workspace.Editor.CalculatedEditSummary;

        var originalEditCount = workspace.TotalEdits;

        using CancellationTokenSource cancellation = new();

        TaskCompletionSource<bool> entered = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        operations.RetryCaptchaSaveExceptionFactory = _ =>
        {
            entered.TrySetResult(true);

            CancellationToken token =
                operations.RetryCaptchaSaveCancellationToken;

            if (!token.WaitHandle.WaitOne(
                    TimeSpan.FromSeconds(10)))
            {
                return new TimeoutException(
                    "The test did not cancel the CAPTCHA submission.");
            }

            return new OperationCanceledException(token);
        };

        Task<CaptchaRetryResult> retry =
            workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge),
                cancellation.Token);

        try
        {
            await entered.Task.WaitAsync(
                TimeSpan.FromSeconds(10));

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.True);
        }
        finally
        {
            cancellation.Cancel();

            await retry.WaitAsync(
                TimeSpan.FromSeconds(10));
        }

        CaptchaRetryResult result = await retry;

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.Cancelled));

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                workspace.Options.IsProcessing,
                Is.False);

            Assert.That(
                workspace.Options.IsProcessingActive,
                Is.False);

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(pending.PageText));

            Assert.That(
                workspace.Editor.CalculatedEditSummary,
                Is.EqualTo(originalSummary));

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));

            Assert.That(
                workspace.TotalEdits,
                Is.EqualTo(originalEditCount));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                workspace.ProcessingStatusMessage,
                Does.Contain("could not be confirmed"));
        });
    }

    /// <summary>
    /// Verifies that stopping article processing cancels an
    /// active CAPTCHA submission and preserves the article.
    /// </summary>
    [Test]
    public async Task Stop_WhenCaptchaRetryInProgress_CancelsSubmission()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        TaskCompletionSource<bool> entered = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        operations.RetryCaptchaSaveExceptionFactory = _ =>
        {
            entered.TrySetResult(true);

            CancellationToken token =
                operations.RetryCaptchaSaveCancellationToken;

            if (!token.WaitHandle.WaitOne(
                    TimeSpan.FromSeconds(10)))
            {
                return new TimeoutException(
                    "Stop did not cancel the CAPTCHA submission.");
            }

            return new OperationCanceledException(token);
        };

        Task<CaptchaRetryResult> retry =
            workspace.RetryCaptchaAsync(
                CreateRetryResponse(pending.Challenge));

        try
        {
            await entered.Task.WaitAsync(
                TimeSpan.FromSeconds(10));

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.True);
        }
        finally
        {
            workspace.StopProcessingCommand.Execute(null);

            await retry.WaitAsync(
                TimeSpan.FromSeconds(10));
        }

        CaptchaRetryResult result = await retry;

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.Cancelled));

            Assert.That(
                operations.RetryCaptchaSaveCancellationToken
                    .IsCancellationRequested,
                Is.True);

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                workspace.Options.IsProcessing,
                Is.False);

            Assert.That(
                workspace.Editor.Document.CurrentText,
                Is.EqualTo(pending.PageText));

            Assert.That(
                workspace.CurrentArticleName,
                Is.EqualTo("Sandbox"));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Verifies that successful CAPTCHA verification submits
    /// the original pending edit and clears the challenge.
    /// </summary>
    [Test]
    public async Task Retry_WhenSuccessful_CompletesPendingEdit()
    {
        FakeApiEditModernOperations operations = new();

        WorkspaceViewModel workspace =
            await CreateRetryWorkspaceAsync(operations);

        CaptchaPendingEdit pending =
            workspace.PendingCaptchaEdit!;

        CaptchaResponse response =
            CreateRetryResponse(pending.Challenge);

        SaveInfo saveInfo =
            CreateSuccessfulSaveInfo();

        operations.RetryCaptchaSaveResult = saveInfo;

        CaptchaRetryResult result =
            await workspace.RetryCaptchaAsync(response);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.Saved));

            Assert.That(
                result.IsSaved,
                Is.True);

            Assert.That(
                workspace.PendingCaptchaEdit,
                Is.Null);

            Assert.That(
                workspace.IsCaptchaPending,
                Is.False);

            Assert.That(
                workspace.IsCaptchaRetryInProgress,
                Is.False);

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.RetryCaptchaSavePendingEdit,
                Is.SameAs(pending));

            Assert.That(
                operations.RetryCaptchaSaveResponse,
                Is.SameAs(response));

            Assert.That(
                operations.HttpGetCallCount,
                Is.EqualTo(1));

            Assert.That(
                workspace.Session.Editor.IsActive,
                Is.False);
        });
    }
    #endregion
}
