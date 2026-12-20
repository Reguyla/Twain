using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using NUnit.Framework;
using System.Xml;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.API.Captcha;
using Twain.Core.TwainSettings;
using Twain.Tests.Infrastructure;
using Twain.UI.Captcha;
using Twain.UI.ViewModels.Workspaces;

namespace Twain.Tests.UI.Captcha;

[TestFixture]
[Category("Captcha")]
[NonParallelizable]
public sealed class CaptchaViewModelTests
{
    private const string WikiUrl =
        "https://example.invalid/w/";

    #region Helpers

    private static WorkspaceViewModel CreateWorkspace(
        FakeApiEditModernOperations? operations = null)
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        AsyncApiEdit editor = new(
            synchronousEditor,
            operations ?? new FakeApiEditModernOperations());

        Session session = new(
            editor,
            null,
            WikiStatusResult.Registered);

        UserPrefs preferences = new();

        return new WorkspaceViewModel(
            session,
            preferences,
            enableStatisticsTimer: false);
    }

    /// <summary>
    /// Creates simulated authenticated user information
    /// without performing a network request.
    /// </summary>
    private static UserInfo CreateUserInfo()
    {
        XmlDocument document = new();

        document.LoadXml(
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

        return new UserInfo(document);
    }

    private static CaptchaChallenge CreateChallenge(
        string type = "question",
        string id = "challenge-123",
        string question = "What is two plus two?",
        string url = "/captcha/example.png")
    {
        Dictionary<string, string> parameters = new()
        {
            ["type"] = type
        };

        if (!string.IsNullOrEmpty(id))
        {
            parameters["id"] = id;
        }

        if (!string.IsNullOrEmpty(question))
        {
            parameters["question"] = question;
        }

        if (!string.IsNullOrEmpty(url))
        {
            parameters["url"] = url;
        }

        return new CaptchaChallenge(parameters);
    }

    private static CaptchaPendingEdit CreatePendingEdit(
        CaptchaChallenge? challenge = null,
        string pageTitle = "Sandbox")
    {
        CaptchaEditContext context = new(
            "https://example.invalid/w/api.php",
            123,
            "ExampleUser",
            Guid.NewGuid(),
            pageTitle,
            456,
            789,
            "2026-12-10T12:00:00Z",
            "2026-12-10T12:05:00Z");

        return new CaptchaPendingEdit(
            context,
            "Modified article text.",
            "Example edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            challenge ?? CreateChallenge());
    }

    private static CaptchaViewModel CreateViewModel(
        CaptchaChallenge? challenge = null,
        string pageTitle = "Sandbox")
    {
        return new CaptchaViewModel(
            CreateWorkspace(),
            CreatePendingEdit(challenge, pageTitle));
    }

    /// <summary>
    /// Creates a workspace with an active article ready for saving.
    /// </summary>
    private static WorkspaceViewModel CreateActiveWorkspace(
        FakeApiEditModernOperations operations)
    {
        WorkspaceViewModel workspace =
            CreateWorkspace(operations);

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

    #endregion

    #region Construction

    [Test]
    public void Constructor_InitializesPendingEdit()
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit();

        CaptchaViewModel viewModel = new(
            CreateWorkspace(),
            pendingEdit);

        Assert.That(
            viewModel.PendingEdit,
            Is.SameAs(pendingEdit));
    }

    [Test]
    public void Constructor_NullWorkspace_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaViewModel(
                null!,
                CreatePendingEdit()));
    }

    [Test]
    public void Constructor_NullPendingEdit_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaViewModel(
                CreateWorkspace(),
                null!));
    }

    #endregion

    #region Initial state

    [Test]
    public void Constructor_InitializesDefaultProperties()
    {
        CaptchaViewModel viewModel =
            CreateViewModel();

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Answer, Is.Empty);

            Assert.That(viewModel.StatusMessage, Is.Empty);

            Assert.That(viewModel.ChallengeImage, Is.Null);

            Assert.That(viewModel.IsSubmitting, Is.False);

            Assert.That(viewModel.IsImageLoading, Is.False);

            Assert.That(viewModel.IsBusy, Is.False);

            Assert.That(viewModel.CanReloadImage, Is.True);

            Assert.That(
                viewModel.SubmitCommand.CanExecute(null),
                Is.False);

            Assert.That(
                viewModel.CancelCommand.CanExecute(null),
                Is.True);
        });
    }

    #endregion

    #region Challenge identification

    [TestCase("simple", true, false, false, false)]
    [TestCase("question", true, false, false, false)]
    [TestCase("image", false, true, false, false)]
    [TestCase("hcaptcha", false, false, true, false)]
    [TestCase("turnstile", false, false, true, false)]
    [TestCase("recaptcha", false, false, true, false)]
    [TestCase("custom-provider", false, false, false, true)]
    [TestCase("", false, false, false, true)]
    public void ChallengeType_IdentifiesPresentationMode(
        string type,
        bool expectedQuestion,
        bool expectedImage,
        bool expectedBrowser,
        bool expectedUnsupported)
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(type));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.IsQuestionChallenge,
                Is.EqualTo(expectedQuestion));

            Assert.That(
                viewModel.IsImageChallenge,
                Is.EqualTo(expectedImage));

            Assert.That(
                viewModel.IsBrowserChallenge,
                Is.EqualTo(expectedBrowser));

            Assert.That(
                viewModel.IsUnsupportedChallenge,
                Is.EqualTo(expectedUnsupported));

            Assert.That(
                viewModel.IsManualAnswerChallenge,
                Is.EqualTo(
                    expectedQuestion || expectedImage));
        });
    }

    [Test]
    public void ChallengeType_EmptyType_ReturnsUnknown()
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(type: ""));

        Assert.That(
            viewModel.ChallengeType,
            Is.EqualTo("Unknown"));
    }

    [Test]
    public void ChallengeType_PreservesOriginalProviderName()
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(type: "custom-provider"));

        Assert.That(
            viewModel.ChallengeType,
            Is.EqualTo("custom-provider"));
    }

    #endregion

    #region Question challenge presentation

    [TestCase("simple")]
    [TestCase("question")]
    public void QuestionChallenge_WithRequiredParameters_IsSupported(
        string type)
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(type));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.IsQuestionChallenge,
                Is.True);

            Assert.That(
                viewModel.IsManualAnswerChallenge,
                Is.True);

            Assert.That(
                viewModel.IsUnsupportedChallenge,
                Is.False);

            Assert.That(
                viewModel.Question,
                Is.EqualTo("What is two plus two?"));
        });
    }

    [Test]
    public void QuestionChallenge_WithoutQuestion_IsUnsupported()
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(question: ""));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.IsQuestionChallenge,
                Is.False);

            Assert.That(
                viewModel.IsManualAnswerChallenge,
                Is.False);

            Assert.That(
                viewModel.IsUnsupportedChallenge,
                Is.True);
        });
    }

    [Test]
    public void QuestionChallenge_WithoutChallengeId_IsUnsupported()
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(id: ""));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.IsQuestionChallenge,
                Is.False);

            Assert.That(
                viewModel.IsUnsupportedChallenge,
                Is.True);
        });
    }

    #endregion

    #region Image challenge presentation

    [Test]
    public void ImageChallenge_WithRequiredParameters_IsSupported()
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(type: "image"));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.IsImageChallenge,
                Is.True);

            Assert.That(
                viewModel.IsManualAnswerChallenge,
                Is.True);

            Assert.That(
                viewModel.IsQuestionChallenge,
                Is.False);

            Assert.That(
                viewModel.IsUnsupportedChallenge,
                Is.False);
        });
    }

    [Test]
    public void ImageChallenge_WithoutImageUrl_IsUnsupported()
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(
                    type: "image",
                    url: ""));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.IsImageChallenge,
                Is.False);

            Assert.That(
                viewModel.IsManualAnswerChallenge,
                Is.False);

            Assert.That(
                viewModel.IsUnsupportedChallenge,
                Is.True);
        });
    }

    [Test]
    public void ImageChallenge_WithoutChallengeId_IsUnsupported()
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(
                    type: "image",
                    id: ""));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.IsImageChallenge,
                Is.False);

            Assert.That(
                viewModel.IsUnsupportedChallenge,
                Is.True);
        });
    }

    #endregion

    #region Browser challenge presentation

    [TestCase("hcaptcha")]
    [TestCase("turnstile")]
    public void BrowserChallenge_IsRecognized(
        string type)
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(type));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.IsBrowserChallenge,
                Is.True);

            Assert.That(
                viewModel.IsManualAnswerChallenge,
                Is.False);

            Assert.That(
                viewModel.IsUnsupportedChallenge,
                Is.False);
        });
    }

    #endregion

    #region Article information

    [Test]
    public void PageTitle_ReturnsPendingArticleTitle()
    {
        CaptchaViewModel viewModel =
            CreateViewModel(pageTitle: "Template:Example");

        Assert.That(
            viewModel.PageTitle,
            Is.EqualTo("Template:Example"));
    }

    [Test]
    public void Question_ReturnsChallengeQuestion()
    {
        CaptchaViewModel viewModel =
            CreateViewModel(
                CreateChallenge(
                    question: "What is five plus five?"));

        Assert.That(
            viewModel.Question,
            Is.EqualTo("What is five plus five?"));
    }

    #endregion

    private static byte[] CreateTestPng()
    {
        return Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/pWQAAAAASUVORK5CYII=");
    }

    private static async Task<WorkspaceViewModel>
    CreatePendingImageWorkspaceAsync(
        FakeApiEditModernOperations operations)
    {
        CaptchaChallenge challenge = CreateChallenge(
            type: "image");

        operations.SaveExceptionFactory = editor =>
            new CaptchaException(editor, challenge);

        WorkspaceViewModel workspace =
            CreateActiveWorkspace(operations);

        await workspace.SaveProcessingCommand.ExecuteAsync(null);

        Assert.That(workspace.IsCaptchaPending, Is.True);
        Assert.That(workspace.PendingCaptchaEdit, Is.Not.Null);

        return workspace;
    }

    #region Image Loading

    [Test]
    public async Task LoadChallengeImageAsync_InvalidImageData_ReportsFailure()
    {
        FakeApiEditModernOperations operations = new()
        {
            GetCaptchaImageResult = [1, 2, 3, 4, 5]
        };

        WorkspaceViewModel workspace =
            await CreatePendingImageWorkspaceAsync(operations);

        CaptchaViewModel viewModel = new(
            workspace,
            workspace.PendingCaptchaEdit!);

        await viewModel.LoadChallengeImageAsync();

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.ChallengeImage, Is.Null);
            Assert.That(viewModel.IsImageLoading, Is.False);
            Assert.That(viewModel.IsBusy, Is.False);

            Assert.That(
                viewModel.StatusMessage,
                Is.EqualTo("Unable to load the CAPTCHA image."));
        });
    }

    [Test]
    public async Task LoadChallengeImageAsync_ApiFailure_ReportsFailure()
    {
        FakeApiEditModernOperations operations = new()
        {
            GetCaptchaImageExceptionFactory = _ =>
                new InvalidOperationException(
                    "Simulated image retrieval failure.")
        };

        WorkspaceViewModel workspace =
            await CreatePendingImageWorkspaceAsync(operations);

        CaptchaViewModel viewModel = new(
            workspace,
            workspace.PendingCaptchaEdit!);

        await viewModel.LoadChallengeImageAsync();

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.ChallengeImage, Is.Null);
            Assert.That(viewModel.IsImageLoading, Is.False);
            Assert.That(viewModel.IsBusy, Is.False);

            Assert.That(
                viewModel.StatusMessage,
                Is.EqualTo("Unable to load the CAPTCHA image."));

            Assert.That(
                operations.GetCaptchaImageCallCount,
                Is.EqualTo(1));
        });
    }

    [Test]
    public async Task LoadChallengeImageAsync_PreCancelled_ReportsCancellation()
    {
        FakeApiEditModernOperations operations = new()
        {
            GetCaptchaImageResult = CreateTestPng()
        };

        WorkspaceViewModel workspace =
            await CreatePendingImageWorkspaceAsync(operations);

        CaptchaViewModel viewModel = new(
            workspace,
            workspace.PendingCaptchaEdit!);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        await viewModel.LoadChallengeImageAsync(
            cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.ChallengeImage, Is.Null);
            Assert.That(viewModel.IsImageLoading, Is.False);
            Assert.That(viewModel.IsBusy, Is.False);

            Assert.That(
                viewModel.StatusMessage,
                Is.EqualTo("CAPTCHA image loading cancelled."));
        });
    }

    #endregion
}