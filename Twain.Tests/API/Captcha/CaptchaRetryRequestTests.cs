using System;
using System.Collections.Generic;
using System.Xml;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Capabilities;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

/// <summary>
/// Verifies construction of protected CAPTCHA retry
/// requests without submitting live edits.
/// </summary>
[TestFixture]
[Category("Captcha")]
public sealed class CaptchaRetryRequestTests
{
    private const string WikiUrl =
        "https://example.invalid/w/";

    private const string PageTitle = "Sandbox";

    private const string UserName = "ExampleUser";

    private const string BaseTimestamp =
        "2026-12-12T10:00:00Z";

    private const string StartTimestamp =
        "2026-12-12T10:05:00Z";

    #region Helpers

    private static ApiEdit CreateEditor(
        bool existingPage = true)
    {
        ApiEdit editor = new(WikiUrl);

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

        string pageXml = existingPage
            ? $"""
                <page pageid="456"
                      ns="0"
                      title="{PageTitle}"
                      lastrevid="789">
                  <protection />
                  <revisions>
                    <rev revid="789"
                         timestamp="{BaseTimestamp}">Original text.</rev>
                  </revisions>
                </page>
                """
            : $"""
                <page ns="0"
                      title="{PageTitle}"
                      missing="">
                  <protection />
                </page>
                """;

        XmlDocument pageDocument = new();

        pageDocument.LoadXml(
            $"""
            <api curtimestamp="{StartTimestamp}">
              <query>
                <tokens csrftoken="test-token" />
                <pages>
                  {pageXml}
                </pages>
              </query>
            </api>
            """);

        editor.InitializeOpenedPage(pageDocument);

        return editor;
    }

    private static CaptchaChallenge CreateChallenge()
    {
        return new CaptchaChallenge(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "challenge-123",
                ["question"] = "What is two plus two?"
            });
    }

    private static CaptchaPendingEdit CreatePendingEdit(
        ApiEdit editor,
        CaptchaChallenge? challenge = null,
        string pageText = "Updated article text.",
        string summary = "Example edit summary",
        bool minor = true,
        WatchOptions watch = WatchOptions.NoChange,
        string contentModel = "wikitext")
    {
        CaptchaEditContext context = new(
            editor.ApiURL,
            editor.User.Id,
            editor.User.Name,
            editor.AuthenticationSessionId,
            editor.Page.Title,
            editor.Page.PageID,
            editor.Page.RevisionID,
            editor.Page.Timestamp ?? string.Empty,
            editor.Page.TokenTimestamp ?? string.Empty);

        return new CaptchaPendingEdit(
            context,
            pageText,
            summary,
            minor,
            watch,
            contentModel,
            challenge ?? CreateChallenge());
    }

    private static CaptchaResponse CreateResponse(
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

    private static ApiCapabilitiesSnapshot CreateCapabilities(
        ApiEdit editor,
        string? excludedEditParameter = null,
        string? apiUrl = null)
    {
        List<string> editParameters = new()
        {
            "baserevid",
            "basetimestamp",
            "starttimestamp",
            "createonly",
            "nocreate"
        };

        if (excludedEditParameter is not null)
        {
            editParameters.Remove(excludedEditParameter);
        }

        return new ApiCapabilitiesSnapshot(
            apiUrl ?? editor.ApiURL,
            new[]
            {
                new ApiModuleCapabilities(
                    "main",
                    new[] { "assert", "assertuser" }),

                new ApiModuleCapabilities(
                    "edit",
                    editParameters)
            });
    }

    #endregion

    #region Existing page requests

    [Test]
    public void BuildCaptchaRetryRequest_ExistingPage_PreservesEdit()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        editor.BuildCaptchaRetryRequest(
            pending,
            CreateResponse(pending.Challenge),
            CreateCapabilities(editor),
            out var get,
            out var post);

        Assert.Multiple(() =>
        {
            Assert.That(
                get["action"],
                Is.EqualTo("edit"));

            Assert.That(
                get["title"],
                Is.EqualTo(PageTitle));

            Assert.That(
                get.ContainsKey("minor"),
                Is.True);

            Assert.That(
                get["watchlist"],
                Is.EqualTo("nochange"));

            Assert.That(
                post["text"],
                Is.EqualTo(pending.PageText));

            Assert.That(
                post["summary"],
                Is.EqualTo(pending.Summary));

            Assert.That(
                post["token"],
                Is.EqualTo("test-token"));

            Assert.That(
                post["md5"],
                Is.Not.Empty);
        });
    }

    [Test]
    public void BuildCaptchaRetryRequest_ExistingPage_IncludesProtection()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        editor.BuildCaptchaRetryRequest(
            pending,
            CreateResponse(pending.Challenge),
            CreateCapabilities(editor),
            out var get,
            out var post);

        Assert.Multiple(() =>
        {
            Assert.That(
                post["assert"],
                Is.EqualTo("user"));

            Assert.That(
                post["assertuser"],
                Is.EqualTo(UserName));

            Assert.That(
                post["baserevid"],
                Is.EqualTo("789"));

            Assert.That(
                post["nocreate"],
                Is.EqualTo("1"));

            Assert.That(
                post["starttimestamp"],
                Is.EqualTo(StartTimestamp));

            Assert.That(
                post.ContainsKey("basetimestamp"),
                Is.False);

            Assert.That(
                post.ContainsKey("createonly"),
                Is.False);

            Assert.That(
                get.ContainsKey("baserevid"),
                Is.False);
        });
    }

    [Test]
    public void BuildCaptchaRetryRequest_IncludesVerificationResponse()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        editor.BuildCaptchaRetryRequest(
            pending,
            CreateResponse(pending.Challenge),
            CreateCapabilities(editor),
            out var get,
            out var post);

        Assert.Multiple(() =>
        {
            Assert.That(
                post["captchaid"],
                Is.EqualTo("challenge-123"));

            Assert.That(
                post["captchaword"],
                Is.EqualTo("4"));

            Assert.That(
                get.ContainsKey("captchaid"),
                Is.False);

            Assert.That(
                get.ContainsKey("captchaword"),
                Is.False);
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public void BuildCaptchaRetryRequest_PreservesMinorEditPreference(
        bool minor)
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor, minor: minor);

        editor.BuildCaptchaRetryRequest(
            pending,
            CreateResponse(pending.Challenge),
            CreateCapabilities(editor),
            out var get,
            out _);

        Assert.That(
            get.ContainsKey("minor"),
            Is.EqualTo(minor));
    }

    [TestCase("wikitext", false)]
    [TestCase("json", true)]
    [TestCase("javascript", true)]
    public void BuildCaptchaRetryRequest_PreservesContentModel(
        string contentModel,
        bool expectedParameter)
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(
                editor,
                contentModel: contentModel);

        editor.BuildCaptchaRetryRequest(
            pending,
            CreateResponse(pending.Challenge),
            CreateCapabilities(editor),
            out _,
            out var post);

        Assert.That(
            post.ContainsKey("contentmodel"),
            Is.EqualTo(expectedParameter));

        if (expectedParameter)
        {
            Assert.That(
                post["contentmodel"],
                Is.EqualTo(contentModel));
        }
    }

    #endregion

    #region New page requests

    [Test]
    public void BuildCaptchaRetryRequest_NewPage_IncludesCreationProtection()
    {
        ApiEdit editor =
            CreateEditor(existingPage: false);

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        editor.BuildCaptchaRetryRequest(
            pending,
            CreateResponse(pending.Challenge),
            CreateCapabilities(editor),
            out var get,
            out var post);

        Assert.Multiple(() =>
        {
            Assert.That(
                get["title"],
                Is.EqualTo(PageTitle));

            Assert.That(
                post["createonly"],
                Is.EqualTo("1"));

            Assert.That(
                post["assert"],
                Is.EqualTo("user"));

            Assert.That(
                post["assertuser"],
                Is.EqualTo(UserName));

            Assert.That(
                post["starttimestamp"],
                Is.EqualTo(StartTimestamp));

            Assert.That(
                post.ContainsKey("baserevid"),
                Is.False);

            Assert.That(
                post.ContainsKey("basetimestamp"),
                Is.False);

            Assert.That(
                post.ContainsKey("nocreate"),
                Is.False);
        });
    }

    [Test]
    public void BuildCaptchaRetryRequest_EmptyNewPage_Throws()
    {
        ApiEdit editor =
            CreateEditor(existingPage: false);

        CaptchaPendingEdit pending =
            CreatePendingEdit(
                editor,
                pageText: string.Empty);

        Assert.Throws<ArgumentException>(
            () => editor.BuildCaptchaRetryRequest(
                pending,
                CreateResponse(pending.Challenge),
                CreateCapabilities(editor),
                out _,
                out _));
    }

    [Test]
    public void BuildCaptchaRetryRequest_EmptyExistingPage_IsPermitted()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(
                editor,
                pageText: string.Empty);

        editor.BuildCaptchaRetryRequest(
            pending,
            CreateResponse(pending.Challenge),
            CreateCapabilities(editor),
            out _,
            out var post);

        Assert.That(
            post["text"],
            Is.Empty);
    }

    #endregion

    #region Challenge validation

    [Test]
    public void BuildCaptchaRetryRequest_DifferentChallenge_Throws()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        CaptchaResponse response =
            CreateResponse(CreateChallenge());

        Assert.Throws<InvalidOperationException>(
            () => editor.BuildCaptchaRetryRequest(
                pending,
                response,
                CreateCapabilities(editor),
                out _,
                out _));
    }

    [Test]
    public void BuildCaptchaRetryRequest_ReplacementChallenge_AcceptsNewResponse()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit original =
            CreatePendingEdit(editor);

        CaptchaChallenge replacement =
            CreateChallenge();

        CaptchaPendingEdit pending =
            original.WithChallenge(replacement);

        editor.BuildCaptchaRetryRequest(
            pending,
            CreateResponse(replacement),
            CreateCapabilities(editor),
            out _,
            out var post);

        Assert.Multiple(() =>
        {
            Assert.That(
                post["text"],
                Is.EqualTo(original.PageText));

            Assert.That(
                post["summary"],
                Is.EqualTo(original.Summary));

            Assert.That(
                post["baserevid"],
                Is.EqualTo("789"));
        });
    }

    [Test]
    public void BuildCaptchaRetryRequest_ReplacementChallenge_RejectsOldResponse()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit original =
            CreatePendingEdit(editor);

        CaptchaResponse oldResponse =
            CreateResponse(original.Challenge);

        CaptchaPendingEdit pending =
            original.WithChallenge(CreateChallenge());

        Assert.Throws<InvalidOperationException>(
            () => editor.BuildCaptchaRetryRequest(
                pending,
                oldResponse,
                CreateCapabilities(editor),
                out _,
                out _));
    }

    #endregion

    #region Context validation

    [Test]
    public void BuildCaptchaRetryRequest_ClosedPage_Throws()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        editor.Reset();

        Assert.Throws<InvalidOperationException>(
            () => editor.BuildCaptchaRetryRequest(
                pending,
                CreateResponse(pending.Challenge),
                CreateCapabilities(editor),
                out _,
                out _));
    }

    [Test]
    public void BuildCaptchaRetryRequest_ChangedAuthentication_Throws()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        editor.PrepareForLogin();

        Assert.Throws<InvalidOperationException>(
            () => editor.BuildCaptchaRetryRequest(
                pending,
                CreateResponse(pending.Challenge),
                CreateCapabilities(editor),
                out _,
                out _));
    }

    [Test]
    public void BuildCaptchaRetryRequest_DifferentEditor_Throws()
    {
        ApiEdit originalEditor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(originalEditor);

        ApiEdit differentEditor = CreateEditor();

        Assert.Throws<InvalidOperationException>(
            () => differentEditor.BuildCaptchaRetryRequest(
                pending,
                CreateResponse(pending.Challenge),
                CreateCapabilities(differentEditor),
                out _,
                out _));
    }

    #endregion

    #region Capability validation

    [TestCase("baserevid")]
    [TestCase("nocreate")]
    [TestCase("starttimestamp")]
    public void BuildCaptchaRetryRequest_MissingRequiredCapability_Throws(
        string parameterName)
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        Assert.Throws<InvalidOperationException>(
            () => editor.BuildCaptchaRetryRequest(
                pending,
                CreateResponse(pending.Challenge),
                CreateCapabilities(
                    editor,
                    excludedEditParameter: parameterName),
                out _,
                out _));
    }

    [Test]
    public void BuildCaptchaRetryRequest_NewPageWithoutCreateOnly_Throws()
    {
        ApiEdit editor =
            CreateEditor(existingPage: false);

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        Assert.Throws<InvalidOperationException>(
            () => editor.BuildCaptchaRetryRequest(
                pending,
                CreateResponse(pending.Challenge),
                CreateCapabilities(
                    editor,
                    excludedEditParameter: "createonly"),
                out _,
                out _));
    }

    [Test]
    public void BuildCaptchaRetryRequest_DifferentCapabilityEndpoint_Throws()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        Assert.Throws<InvalidOperationException>(
            () => editor.BuildCaptchaRetryRequest(
                pending,
                CreateResponse(pending.Challenge),
                CreateCapabilities(
                    editor,
                    apiUrl: "https://other.invalid/w/api.php"),
                out _,
                out _));
    }

    #endregion

    #region Editor state preservation

    [Test]
    public void BuildCaptchaRetryRequest_PreservesEditorState()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        var originalPage = editor.Page;
        var originalUser = editor.User;
        var originalAction = editor.Action;

        Guid originalSessionId =
            editor.AuthenticationSessionId;

        editor.BuildCaptchaRetryRequest(
            pending,
            CreateResponse(pending.Challenge),
            CreateCapabilities(editor),
            out _,
            out _);

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.Page,
                Is.SameAs(originalPage));

            Assert.That(
                editor.User,
                Is.SameAs(originalUser));

            Assert.That(
                editor.Action,
                Is.EqualTo(originalAction));

            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalSessionId));

            Assert.That(
                editor.Page.EditToken,
                Is.EqualTo("test-token"));
        });
    }

    [Test]
    public void BuildCaptchaRetryRequest_RepeatedConstruction_ReturnsIndependentRequests()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        CaptchaResponse response =
            CreateResponse(pending.Challenge);

        ApiCapabilitiesSnapshot capabilities =
            CreateCapabilities(editor);

        editor.BuildCaptchaRetryRequest(
            pending,
            response,
            capabilities,
            out var firstGet,
            out var firstPost);

        editor.BuildCaptchaRetryRequest(
            pending,
            response,
            capabilities,
            out var secondGet,
            out var secondPost);

        Assert.Multiple(() =>
        {
            Assert.That(
                secondGet,
                Is.Not.SameAs(firstGet));

            Assert.That(
                secondPost,
                Is.Not.SameAs(firstPost));

            Assert.That(
                secondGet,
                Is.EquivalentTo(firstGet));

            Assert.That(
                secondPost,
                Is.EquivalentTo(firstPost));
        });
    }

    #endregion

    #region Argument validation

    [Test]
    public void BuildCaptchaRetryRequest_NullPendingEdit_Throws()
    {
        ApiEdit editor = CreateEditor();

        Assert.Throws<ArgumentNullException>(
            () => editor.BuildCaptchaRetryRequest(
                null!,
                CreateResponse(CreateChallenge()),
                CreateCapabilities(editor),
                out _,
                out _));
    }

    [Test]
    public void BuildCaptchaRetryRequest_NullResponse_Throws()
    {
        ApiEdit editor = CreateEditor();

        Assert.Throws<ArgumentNullException>(
            () => editor.BuildCaptchaRetryRequest(
                CreatePendingEdit(editor),
                null!,
                CreateCapabilities(editor),
                out _,
                out _));
    }

    [Test]
    public void BuildCaptchaRetryRequest_NullCapabilities_Throws()
    {
        ApiEdit editor = CreateEditor();

        CaptchaPendingEdit pending =
            CreatePendingEdit(editor);

        Assert.Throws<ArgumentNullException>(
            () => editor.BuildCaptchaRetryRequest(
                pending,
                CreateResponse(pending.Challenge),
                null!,
                out _,
                out _));
    }

    #endregion
}