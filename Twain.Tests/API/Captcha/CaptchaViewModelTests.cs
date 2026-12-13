using NUnit.Framework;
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

    private static WorkspaceViewModel CreateWorkspace()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        AsyncApiEdit editor = new(
            synchronousEditor,
            null,
            new FakeApiEditModernOperations());

        Session session = new(editor, null);

        UserPrefs preferences = new();

        return new WorkspaceViewModel(
            session,
            preferences,
            enableStatisticsTimer: false);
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
    [TestCase("recaptcha", false, false, false, true)]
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
}