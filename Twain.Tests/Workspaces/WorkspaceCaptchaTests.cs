using NUnit.Framework;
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
    private static WorkspaceViewModel CreateWorkspace(
        FakeApiEditModernOperations operations)
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        AsyncApiEdit editor = new(
            synchronousEditor,
            null,
            operations);

        Session session = new(editor, null);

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
    private static WorkspaceViewModel CreateActiveWorkspace(
        FakeApiEditModernOperations operations)
    {
        WorkspaceViewModel workspace =
            CreateWorkspace(operations);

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
}
