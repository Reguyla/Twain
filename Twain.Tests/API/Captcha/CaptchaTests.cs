
using NUnit.Framework;
using System.Xml;
using Twain.Core.API;
using Twain.Core.API.Capabilities;
using Twain.Core.API.Captcha;
using Twain.Tests.Infrastructure;

namespace Twain.Tests.API.Captcha;

#region Challenge Models

[TestFixture]
[Category("Captcha")]
public class CaptchaChallengeTests
{
    [Test]
    public void Constructor_PreservesChallengeParameters()
    {
        Dictionary<string, string> parameters = new()
        {
            ["type"] = "hcaptcha",
            ["mime"] = "application/javascript",
            ["key"] = "example-site-key",
            ["error"] = "missing-token"
        };

        CaptchaChallenge challenge = new(parameters);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type, Is.EqualTo("hcaptcha"));
            Assert.That(challenge.MimeType,
                Is.EqualTo("application/javascript"));
            Assert.That(challenge.Error,
                Is.EqualTo("missing-token"));
            Assert.That(challenge.GetParameter("key"),
                Is.EqualTo("example-site-key"));
            Assert.That(challenge.Parameters.Count, Is.EqualTo(4));
        });
    }

    [Test]
    public void Constructor_PreservesTraditionalCaptchaParameters()
    {
        Dictionary<string, string> parameters = new()
        {
            ["type"] = "image",
            ["mime"] = "image/png",
            ["id"] = "12345",
            ["url"] = "/captcha/example.png"
        };

        CaptchaChallenge challenge = new(parameters);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type, Is.EqualTo("image"));
            Assert.That(challenge.MimeType, Is.EqualTo("image/png"));
            Assert.That(challenge.Id, Is.EqualTo("12345"));
            Assert.That(challenge.GetParameter("url"),
                Is.EqualTo("/captcha/example.png"));
        });
    }

    [Test]
    public void Constructor_PreservesUnknownCaptchaType()
    {
        Dictionary<string, string> parameters = new()
        {
            ["type"] = "custom-provider",
            ["custom-field"] = "custom-value"
        };

        CaptchaChallenge challenge = new(parameters);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type,
                Is.EqualTo("custom-provider"));
            Assert.That(challenge.GetParameter("custom-field"),
                Is.EqualTo("custom-value"));
        });
    }

    [Test]
    public void Constructor_MissingParameters_ReturnsEmptyStrings()
    {
        CaptchaChallenge challenge =
            new(new Dictionary<string, string>());

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type, Is.Empty);
            Assert.That(challenge.MimeType, Is.Empty);
            Assert.That(challenge.Id, Is.Empty);
            Assert.That(challenge.Error, Is.Empty);
            Assert.That(challenge.GetParameter("unknown"), Is.Empty);
        });
    }

    [Test]
    public void Constructor_CopiesOriginalParameters()
    {
        Dictionary<string, string> parameters = new()
        {
            ["type"] = "hcaptcha"
        };

        CaptchaChallenge challenge = new(parameters);

        parameters["type"] = "modified";
        parameters["new-field"] = "new-value";

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type, Is.EqualTo("hcaptcha"));
            Assert.That(challenge.GetParameter("type"),
                Is.EqualTo("hcaptcha"));
            Assert.That(challenge.GetParameter("new-field"), Is.Empty);
            Assert.That(challenge.Parameters.Count, Is.EqualTo(1));
        });
    }

    [Test]
    public void Constructor_NullParameters_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaChallenge(null!));
    }
}

#endregion

#region Context Validation

[TestFixture]
[Category("Captcha")]
public sealed class CaptchaContextValidatorTests
{
    private const string WikiUrl =
        "https://example.invalid/w/";

    private const string BaseTimestamp =
        "2026-12-10T11:00:00Z";

    private const string StartTimestamp =
        "2026-12-10T12:00:00Z";

    #region Helpers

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

    private static XmlDocument CreatePageDocument(
        string pageTitle = "Sandbox",
        long pageId = 456,
        long revisionId = 789,
        string baseTimestamp = BaseTimestamp,
        string startTimestamp = StartTimestamp,
        string editToken = "test-token",
        bool exists = true)
    {
        string existenceAttribute =
            exists ? string.Empty : "missing=\"\"";

        string revisions = exists
            ? $"""
               <revisions>
                 <rev revid="{revisionId}"
                      timestamp="{baseTimestamp}">Original article text.</rev>
               </revisions>
               """
            : string.Empty;

        XmlDocument document = new();

        document.LoadXml(
            $"""
            <api curtimestamp="{startTimestamp}">
              <query>
                <tokens csrftoken="{editToken}" />
                <pages>
                  <page title="{pageTitle}"
                        pageid="{pageId}"
                        lastrevid="{revisionId}"
                        ns="0"
                        {existenceAttribute}>
                    <protection />
                    {revisions}
                  </page>
                </pages>
              </query>
            </api>
            """);

        return document;
    }

    private static ApiEdit CreateEditor(
        string wikiUrl = WikiUrl,
        bool authenticated = true,
        bool openPage = true,
        bool pageExists = true)
    {
        ApiEdit editor = new(wikiUrl);

        if (authenticated)
        {
            editor.ApplyRefreshedUserInfo(
                editor.User,
                CreateUserInfo());
        }

        if (openPage)
        {
            editor.InitializeOpenedPage(
                CreatePageDocument(
                    pageId: pageExists ? 456 : -1,
                    revisionId: pageExists ? 789 : -1,
                    exists: pageExists));
        }

        return editor;
    }

    private static CaptchaEditContext CreateContext(
        ApiEdit editor,
        string? apiUrl = null,
        int? userId = null,
        string? userName = null,
        Guid? authenticationSessionId = null,
        string? pageTitle = null,
        long? pageId = null,
        long? revisionId = null,
        string? baseTimestamp = null,
        string? startTimestamp = null)
    {
        return new CaptchaEditContext(
            apiUrl ?? editor.ApiURL,
            userId ?? editor.User.Id,
            userName ?? editor.User.Name,
            authenticationSessionId ??
                editor.AuthenticationSessionId,
            pageTitle ?? editor.Page.Title,
            pageId ?? editor.Page.PageID,
            revisionId ?? editor.Page.RevisionID,
            baseTimestamp ?? editor.Page.Timestamp,
            startTimestamp ?? editor.Page.TokenTimestamp);
    }

    #endregion

    #region Argument validation

    [Test]
    public void Validate_NullContext_ThrowsArgumentNullException()
    {
        ApiEdit editor = CreateEditor();

        Assert.Throws<ArgumentNullException>(() =>
            CaptchaContextValidator.Validate(
                null!,
                editor));
    }

    [Test]
    public void Validate_NullEditor_ThrowsArgumentNullException()
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        Assert.Throws<ArgumentNullException>(() =>
            CaptchaContextValidator.Validate(
                context,
                null!));
    }

    #endregion

    #region Context validation

    [Test]
    public void Validate_UnchangedExistingPage_ReturnsValid()
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(CaptchaContextValidationResult.Valid));
    }

    [Test]
    public void Validate_UnchangedNewPage_ReturnsValid()
    {
        ApiEdit editor =
            CreateEditor(pageExists: false);

        CaptchaEditContext context =
            CreateContext(editor);

        Assert.Multiple(() =>
        {
            Assert.That(editor.Page.Exists, Is.False);

            Assert.That(editor.Page.PageID, Is.EqualTo(-1L));

            Assert.That(
                editor.Page.RevisionID,
                Is.EqualTo(-1L));

            Assert.That(editor.Page.Timestamp, Is.Empty);

            Assert.That(
                CaptchaContextValidator.Validate(
                    context,
                    editor),
                Is.EqualTo(
                    CaptchaContextValidationResult.Valid));
        });
    }

    #endregion

    #region Wiki identity

    [TestCase("https://different.invalid/w/api.php")]
    [TestCase("http://example.invalid/w/api.php")]
    [TestCase("https://example.invalid/other/api.php")]
    [TestCase("https://example.invalid:8443/w/api.php")]
    [TestCase("https://example.invalid/w/api.php5")]
    public void Validate_DifferentApiEndpoint_ReturnsWikiChanged(
        string apiUrl)
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor, apiUrl: apiUrl);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult.WikiChanged));
    }

    #endregion

    #region Authentication and account identity

    [Test]
    public void Validate_DifferentSessionId_ReturnsAuthenticationSessionChanged()
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(
                editor,
                authenticationSessionId: Guid.NewGuid());

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .AuthenticationSessionChanged));
    }

    [Test]
    public void Validate_AfterAuthenticationRenewal_ReturnsAuthenticationSessionChanged()
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        editor.PrepareForLogin();

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .AuthenticationSessionChanged));
    }

    [Test]
    public void Validate_UnauthenticatedEditor_ReturnsUserNotAuthenticated()
    {
        ApiEdit editor =
            CreateEditor(authenticated: false);

        CaptchaEditContext context =
            CreateContext(editor);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .UserNotAuthenticated));
    }

    [Test]
    public void Validate_OriginalUserIdIsZero_ReturnsUserNotAuthenticated()
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor, userId: 0);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .UserNotAuthenticated));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Validate_OriginalUserNameIsEmpty_ReturnsUserNotAuthenticated(
        string userName)
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor, userName: userName);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .UserNotAuthenticated));
    }

    [Test]
    public void Validate_DifferentUserId_ReturnsUserIdChanged()
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor, userId: 999);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult.UserIdChanged));
    }

    [TestCase("DifferentUser")]
    [TestCase("exampleuser")]
    public void Validate_DifferentUserName_ReturnsUserNameChanged(
        string userName)
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor, userName: userName);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult.UserNameChanged));
    }

    [Test]
    public void Validate_AfterAccountChange_ReturnsAuthenticationSessionChanged()
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        editor.ApplyRefreshedUserInfo(
            editor.User,
            CreateUserInfo(999, "DifferentUser"));

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .AuthenticationSessionChanged));
    }

    #endregion

    #region Editing state

    [Test]
    public void Validate_PageNotOpened_ReturnsPageNotOpenForEditing()
    {
        ApiEdit editor =
            CreateEditor(openPage: false);

        CaptchaEditContext context =
            CreateContext(
                editor,
                pageTitle: "Sandbox",
                pageId: 456,
                revisionId: 789,
                baseTimestamp: BaseTimestamp,
                startTimestamp: StartTimestamp);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .PageNotOpenForEditing));
    }

    [Test]
    public void Validate_AfterEditorReset_ReturnsPageNotOpenForEditing()
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        editor.Reset();

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .PageNotOpenForEditing));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Validate_MissingEditToken_ReturnsPageNotOpenForEditing(
        string? editToken)
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        editor.Page.EditToken = editToken!;

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .PageNotOpenForEditing));
    }

    [Test]
    public void Validate_NullPage_ReturnsPageNotOpenForEditing()
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        editor.Page = null!;

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .PageNotOpenForEditing));
    }

    #endregion

    #region Page identity

    [TestCase("Different article")]
    [TestCase("sandbox")]
    [TestCase("Template:Sandbox")]
    public void Validate_DifferentPageTitle_ReturnsPageTitleChanged(
        string pageTitle)
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        editor.InitializeOpenedPage(
            CreatePageDocument(pageTitle: pageTitle));

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult.PageTitleChanged));
    }

    [TestCase(999L)]
    [TestCase(-1L)]
    public void Validate_DifferentPageId_ReturnsPageIdChanged(
        long pageId)
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        editor.InitializeOpenedPage(
            CreatePageDocument(pageId: pageId));

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult.PageIdChanged));
    }

    [Test]
    public void Validate_NewPageNowExists_ReturnsPageIdChanged()
    {
        ApiEdit editor =
            CreateEditor(pageExists: false);

        CaptchaEditContext context =
            CreateContext(editor);

        editor.InitializeOpenedPage(
            CreatePageDocument());

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult.PageIdChanged));
    }

    #endregion

    #region Revision identity

    [TestCase(999L)]
    [TestCase(-1L)]
    [TestCase(0L)]
    public void Validate_DifferentRevisionId_ReturnsRevisionIdChanged(
        long revisionId)
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        editor.InitializeOpenedPage(
            CreatePageDocument(revisionId: revisionId));

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult.RevisionIdChanged));
    }

    #endregion

    #region Timestamp validation

    [TestCase("2026-12-10T11:30:00Z")]
    [TestCase("")]
    public void Validate_DifferentBaseTimestamp_ReturnsBaseTimestampChanged(
        string timestamp)
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        editor.InitializeOpenedPage(
            CreatePageDocument(baseTimestamp: timestamp));

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .BaseTimestampChanged));
    }

    [TestCase("2026-12-10T12:30:00Z")]
    [TestCase("")]
    public void Validate_DifferentStartTimestamp_ReturnsStartTimestampChanged(
        string timestamp)
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(editor);

        editor.InitializeOpenedPage(
            CreatePageDocument(startTimestamp: timestamp));

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .StartTimestampChanged));
    }

    #endregion

    #region Metadata completeness

    [TestCase(-1L)]
    [TestCase(0L)]
    public void Validate_ExistingPageWithoutPageId_ReturnsInsufficientPageMetadata(
        long pageId)
    {
        ApiEdit editor = CreateEditor();

        editor.InitializeOpenedPage(
            CreatePageDocument(pageId: pageId));

        CaptchaEditContext context =
            CreateContext(editor);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .InsufficientPageMetadata));
    }

    [TestCase(-1L)]
    [TestCase(0L)]
    public void Validate_ExistingPageWithoutRevisionId_ReturnsInsufficientPageMetadata(
        long revisionId)
    {
        ApiEdit editor = CreateEditor();

        editor.InitializeOpenedPage(
            CreatePageDocument(revisionId: revisionId));

        CaptchaEditContext context =
            CreateContext(editor);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .InsufficientPageMetadata));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Validate_ExistingPageWithoutBaseTimestamp_ReturnsInsufficientPageMetadata(
        string timestamp)
    {
        ApiEdit editor = CreateEditor();

        editor.InitializeOpenedPage(
            CreatePageDocument(baseTimestamp: timestamp));

        CaptchaEditContext context =
            CreateContext(editor);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .InsufficientPageMetadata));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Validate_PageWithoutStartTimestamp_ReturnsInsufficientPageMetadata(
        string timestamp)
    {
        ApiEdit editor = CreateEditor();

        editor.InitializeOpenedPage(
            CreatePageDocument(startTimestamp: timestamp));

        CaptchaEditContext context =
            CreateContext(editor);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .InsufficientPageMetadata));
    }

    [Test]
    public void Validate_NewPageWithExistingPageId_ReturnsInsufficientPageMetadata()
    {
        ApiEdit editor = CreateEditor();

        editor.InitializeOpenedPage(
            CreatePageDocument(
                pageId: 456,
                revisionId: -1,
                exists: false));

        CaptchaEditContext context =
            CreateContext(editor);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .InsufficientPageMetadata));
    }

    [Test]
    public void Validate_NewPageWithExistingRevisionId_ReturnsInsufficientPageMetadata()
    {
        ApiEdit editor = CreateEditor();

        editor.InitializeOpenedPage(
            CreatePageDocument(
                pageId: -1,
                revisionId: 789,
                exists: false));

        CaptchaEditContext context =
            CreateContext(editor);

        Assert.That(
            CaptchaContextValidator.Validate(context, editor),
            Is.EqualTo(
                CaptchaContextValidationResult
                    .InsufficientPageMetadata));
    }

    #endregion

    #region State preservation

    [TestCase(true)]
    [TestCase(false)]
    public void Validate_DoesNotModifyEditorState(
        bool validContext)
    {
        ApiEdit editor = CreateEditor();

        CaptchaEditContext context =
            CreateContext(
                editor,
                pageTitle: validContext
                    ? editor.Page.Title
                    : "Different article");

        PageInfo originalPage = editor.Page;
        UserInfo originalUser = editor.User;

        var originalCookies = editor.Cookies;

        Guid originalSessionId =
            editor.AuthenticationSessionId;

        string originalAction = editor.Action;
        string originalEditToken = editor.Page.EditToken;

        CaptchaContextValidationResult result =
            CaptchaContextValidator.Validate(context, editor);

        Assert.Multiple(() =>
        {
            Assert.That(
                result,
                Is.EqualTo(
                    validContext
                        ? CaptchaContextValidationResult.Valid
                        : CaptchaContextValidationResult
                            .PageTitleChanged));

            Assert.That(
                editor.Page,
                Is.SameAs(originalPage));

            Assert.That(
                editor.User,
                Is.SameAs(originalUser));

            Assert.That(
                editor.Cookies,
                Is.SameAs(originalCookies));

            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalSessionId));

            Assert.That(
                editor.Action,
                Is.EqualTo(originalAction));

            Assert.That(
                editor.Page.EditToken,
                Is.EqualTo(originalEditToken));
        });
    }

    #endregion
}

#region Exceptions and Diagnostics

[TestFixture]
public class CaptchaExceptionTests
{
    [Test]
    public void Constructor_WithoutChallenge_PreservesLegacyBehavior()
    {
        ApiEdit editor = new("https://example.org/w/");

        CaptchaException exception = new(editor);

        Assert.Multiple(() =>
        {
            Assert.That(exception.Editor, Is.SameAs(editor));
            Assert.That(exception.Message, Is.EqualTo("Captcha required"));
            Assert.That(exception.HasChallenge, Is.False);
            Assert.That(exception.Challenge, Is.Null);
        });
    }

    [Test]
    public void Constructor_WithChallenge_PreservesChallenge()
    {
        ApiEdit editor = new("https://example.org/w/");

        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "hcaptcha",
                ["key"] = "example-site-key",
                ["error"] = "missing-token"
            });

        CaptchaException exception = new(editor, challenge);

        Assert.Multiple(() =>
        {
            Assert.That(exception.Editor, Is.SameAs(editor));
            Assert.That(exception.HasChallenge, Is.True);
            Assert.That(exception.Challenge, Is.SameAs(challenge));
            Assert.That(exception.Challenge.Type, Is.EqualTo("hcaptcha"));
            Assert.That(exception.Challenge.GetParameter("key"),
                Is.EqualTo("example-site-key"));
        });
    }

    [Test]
    public void Constructor_NullChallenge_ThrowsArgumentNullException()
    {
        ApiEdit editor = new("https://example.org/w/");

        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaException(editor, null!));
    }

    [Test]
    public void DiagnosticInformation_DoesNotExposeChallengeParameters()
    {
        ApiEdit editor = new("https://example.org/w/");

        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "hcaptcha",
                ["key"] = "example-site-key",
                ["id"] = "example-challenge-id"
            });

        CaptchaException exception = new(editor, challenge);

        Assert.Multiple(() =>
        {
            Assert.That(exception.Message,
                Is.EqualTo("Captcha required"));

            Assert.That(exception.ToString(),
                Does.Not.Contain("example-site-key"));

            Assert.That(exception.ToString(),
                Does.Not.Contain("example-challenge-id"));

            Assert.That(exception.GetExtraSpecificInformation(),
                Is.Empty);
        });
    }
}

#endregion

#endregion

#region Independent CAPTCHA test fixtures

[TestFixture]
[Category("Captcha")]
public sealed class CaptchaEditContextTests
{
    #region Helpers

    private const string ApiUrl =
        "https://example.invalid/w/api.php";

    private static readonly Guid SessionId =
        Guid.NewGuid();

    private static CaptchaEditContext CreateContext(
        string apiUrl = ApiUrl,
        int userId = 123,
        string userName = "ExampleUser",
        Guid? authenticationSessionId = null,
        string pageTitle = "Sandbox",
        long pageId = 456,
        long revisionId = 789,
        string baseTimestamp = "2026-12-10T12:00:00Z",
        string startTimestamp = "2026-12-10T12:05:00Z")
    {
        return new CaptchaEditContext(
            apiUrl,
            userId,
            userName,
            authenticationSessionId ?? SessionId,
            pageTitle,
            pageId,
            revisionId,
            baseTimestamp,
            startTimestamp);
    }

    #endregion

    #region Context construction

    [Test]
    public void Constructor_PreservesAllContextProperties()
    {
        CaptchaEditContext context = CreateContext();

        Assert.Multiple(() =>
        {
            Assert.That(
                context.ApiUrl,
                Is.EqualTo(ApiUrl));

            Assert.That(
                context.UserId,
                Is.EqualTo(123));

            Assert.That(
                context.UserName,
                Is.EqualTo("ExampleUser"));

            Assert.That(
                context.AuthenticationSessionId,
                Is.EqualTo(SessionId));

            Assert.That(
                context.PageTitle,
                Is.EqualTo("Sandbox"));

            Assert.That(
                context.PageId,
                Is.EqualTo(456L));

            Assert.That(
                context.RevisionId,
                Is.EqualTo(789L));

            Assert.That(
                context.BaseTimestamp,
                Is.EqualTo("2026-12-10T12:00:00Z"));

            Assert.That(
                context.StartTimestamp,
                Is.EqualTo("2026-12-10T12:05:00Z"));
        });
    }

    [TestCase("https://example.invalid/w/api.php")]
    [TestCase("http://example.invalid/w/api.php")]
    [TestCase("https://example.invalid/api.php")]
    [TestCase("https://example.invalid:8443/w/api.php")]
    public void Constructor_ValidApiEndpoint_PreservesOriginalValue(
        string apiUrl)
    {
        CaptchaEditContext context = CreateContext(
            apiUrl: apiUrl);

        Assert.That(
            context.ApiUrl,
            Is.EqualTo(apiUrl));
    }

    [Test]
    public void Constructor_PreservesAuthenticationSessionId()
    {
        Guid sessionId = Guid.NewGuid();

        CaptchaEditContext context = CreateContext(
            authenticationSessionId: sessionId);

        Assert.That(
            context.AuthenticationSessionId,
            Is.EqualTo(sessionId));
    }

    [Test]
    public void Constructor_PreservesExactPageTitle()
    {
        const string title =
            "User:ExampleUser/Sandbox";

        CaptchaEditContext context = CreateContext(
            pageTitle: title);

        Assert.That(
            context.PageTitle,
            Is.EqualTo(title));
    }

    [Test]
    public void Constructor_PreservesLargePageAndRevisionIdentifiers()
    {
        CaptchaEditContext context = CreateContext(
            pageId: 3000000000L,
            revisionId: 4000000000L);

        Assert.Multiple(() =>
        {
            Assert.That(
                context.PageId,
                Is.EqualTo(3000000000L));

            Assert.That(
                context.RevisionId,
                Is.EqualTo(4000000000L));
        });
    }

    #endregion

    #region Unavailable context metadata

    [Test]
    public void Constructor_AnonymousUser_PreservesIdentity()
    {
        CaptchaEditContext context = CreateContext(
            userId: 0,
            userName: "192.0.2.1");

        Assert.Multiple(() =>
        {
            Assert.That(context.UserId, Is.Zero);

            Assert.That(
                context.UserName,
                Is.EqualTo("192.0.2.1"));
        });
    }

    [Test]
    public void Constructor_EmptyUserName_IsAccepted()
    {
        CaptchaEditContext context = CreateContext(
            userName: string.Empty);

        Assert.That(
            context.UserName,
            Is.Empty);
    }

    [Test]
    public void Constructor_UnavailablePageId_IsAccepted()
    {
        CaptchaEditContext context = CreateContext(
            pageId: -1);

        Assert.That(
            context.PageId,
            Is.EqualTo(-1L));
    }

    [Test]
    public void Constructor_UnavailableRevisionId_IsAccepted()
    {
        CaptchaEditContext context = CreateContext(
            revisionId: -1);

        Assert.That(
            context.RevisionId,
            Is.EqualTo(-1L));
    }

    [Test]
    public void Constructor_NewPageContext_PreservesUnavailableMetadata()
    {
        CaptchaEditContext context = CreateContext(
            pageId: -1,
            revisionId: -1,
            baseTimestamp: string.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(
                context.PageId,
                Is.EqualTo(-1L));

            Assert.That(
                context.RevisionId,
                Is.EqualTo(-1L));

            Assert.That(
                context.BaseTimestamp,
                Is.Empty);
        });
    }

    [Test]
    public void Constructor_EmptyStartTimestamp_IsAccepted()
    {
        CaptchaEditContext context = CreateContext(
            startTimestamp: string.Empty);

        Assert.That(
            context.StartTimestamp,
            Is.Empty);
    }

    #endregion

    #region Timestamp preservation

    [TestCase("2026-12-10T12:00:00Z")]
    [TestCase("2026-12-10T12:00:00.123Z")]
    [TestCase("2026-12-10T12:00:00+00:00")]
    public void Constructor_PreservesExactTimestampValues(
        string timestamp)
    {
        CaptchaEditContext context = CreateContext(
            baseTimestamp: timestamp,
            startTimestamp: timestamp);

        Assert.Multiple(() =>
        {
            Assert.That(
                context.BaseTimestamp,
                Is.EqualTo(timestamp));

            Assert.That(
                context.StartTimestamp,
                Is.EqualTo(timestamp));
        });
    }

    #endregion

    #region Argument validation

    [Test]
    public void Constructor_NullApiUrl_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CreateContext(apiUrl: null));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    [TestCase("not-a-url")]
    [TestCase("/w/api.php")]
    [TestCase("ftp://example.invalid/api.php")]
    [TestCase("file:///api.php")]
    public void Constructor_InvalidApiUrl_ThrowsArgumentException(
        string apiUrl)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateContext(apiUrl: apiUrl));
    }

    [TestCase(-1)]
    [TestCase(-123)]
    [TestCase(int.MinValue)]
    public void Constructor_NegativeUserId_ThrowsArgumentOutOfRangeException(
        int userId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateContext(userId: userId));
    }

    [Test]
    public void Constructor_NullUserName_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CreateContext(userName: null));
    }

    [Test]
    public void Constructor_EmptyAuthenticationSessionId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateContext(
                authenticationSessionId: Guid.Empty));
    }

    [Test]
    public void Constructor_NullPageTitle_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CreateContext(pageTitle: null));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void Constructor_EmptyPageTitle_ThrowsArgumentException(
        string pageTitle)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateContext(pageTitle: pageTitle));
    }

    [TestCase(-2L)]
    [TestCase(-123L)]
    [TestCase(long.MinValue)]
    public void Constructor_InvalidPageId_ThrowsArgumentOutOfRangeException(
        long pageId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateContext(pageId: pageId));
    }

    [TestCase(-2L)]
    [TestCase(-123L)]
    [TestCase(long.MinValue)]
    public void Constructor_InvalidRevisionId_ThrowsArgumentOutOfRangeException(
        long revisionId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateContext(revisionId: revisionId));
    }

    [Test]
    public void Constructor_NullBaseTimestamp_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CreateContext(baseTimestamp: null));
    }

    [Test]
    public void Constructor_NullStartTimestamp_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CreateContext(startTimestamp: null));
    }

    #endregion
}

[TestFixture]
[Category("Captcha")]
public class CaptchaPendingEditTests
{
    #region Helpers

    private static CaptchaEditContext CreateContext(
        string pageTitle = "Example article")
    {
        return new CaptchaEditContext(
            "https://example.invalid/w/api.php",
            123,
            "ExampleUser",
            Guid.NewGuid(),
            pageTitle,
            456,
            789,
            "2026-12-10T12:00:00Z",
            "2026-12-10T12:05:00Z");
    }

    private static CaptchaChallenge CreateChallenge()
    {
        return new CaptchaChallenge(
            new Dictionary<string, string>
            {
                ["type"] = "hcaptcha",
                ["key"] = "example-site-key",
                ["error"] = "missing-token"
            });
    }

    #endregion

    #region Submitted edit parameters

    [Test]
    public void Constructor_PreservesSubmittedEditParameters()
    {
        CaptchaEditContext context = CreateContext();
        CaptchaChallenge challenge = CreateChallenge();

        CaptchaPendingEdit pendingEdit = new(
            context,
            "Original submitted article text",
            "Corrected edit summary",
            true,
            WatchOptions.NoChange,
            "wikitext",
            challenge);

        Assert.Multiple(() =>
        {
            Assert.That(pendingEdit.Context,
                Is.SameAs(context));

            Assert.That(pendingEdit.PageTitle,
                Is.EqualTo("Example article"));

            Assert.That(pendingEdit.PageText,
                Is.EqualTo("Original submitted article text"));

            Assert.That(pendingEdit.Summary,
                Is.EqualTo("Corrected edit summary"));

            Assert.That(pendingEdit.Minor,
                Is.True);

            Assert.That(pendingEdit.Watch,
                Is.EqualTo(WatchOptions.NoChange));

            Assert.That(pendingEdit.ContentModel,
                Is.EqualTo("wikitext"));

            Assert.That(pendingEdit.Challenge,
                Is.SameAs(challenge));
        });
    }

    [Test]
    public void Constructor_PreservesExactTextAndSummary()
    {
        const string pageText =
            " First paragraph.\r\n\r\nSecond paragraph.\n ";

        const string summary =
            "/* History */ Corrected links and formatting ";

        CaptchaPendingEdit pendingEdit = new(
            CreateContext(),
            pageText,
            summary,
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(pendingEdit.PageText,
                Is.EqualTo(pageText));

            Assert.That(pendingEdit.Summary,
                Is.EqualTo(summary));

            Assert.That(pendingEdit.Minor,
                Is.False);
        });
    }

    [Test]
    public void Constructor_AllowsEmptyPageText()
    {
        CaptchaPendingEdit pendingEdit = new(
            CreateContext(),
            string.Empty,
            "Edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.That(pendingEdit.PageText, Is.Empty);
    }

    [Test]
    public void Constructor_AllowsEmptySummary()
    {
        CaptchaPendingEdit pendingEdit = new(
            CreateContext(),
            "Article text",
            string.Empty,
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.That(pendingEdit.Summary, Is.Empty);
    }

    [Test]
    public void Constructor_PreservesAlternativeContentModel()
    {
        const string pageText = "{\"example\":true}";

        CaptchaPendingEdit pendingEdit = new(
            CreateContext("Example.json"),
            pageText,
            "Updated JSON data",
            false,
            WatchOptions.NoChange,
            "json",
            CreateChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(pendingEdit.ContentModel,
                Is.EqualTo("json"));

            Assert.That(pendingEdit.PageText,
                Is.EqualTo(pageText));

            Assert.That(pendingEdit.PageTitle,
                Is.EqualTo("Example.json"));
        });
    }

    #endregion

    #region Editing context preservation

    [Test]
    public void Constructor_PreservesOriginalContextInstance()
    {
        CaptchaEditContext context = CreateContext();

        CaptchaPendingEdit pendingEdit = new(
            context,
            "Article text",
            "Edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.That(
            pendingEdit.Context,
            Is.SameAs(context));
    }

    [Test]
    public void Constructor_PreservesOriginalContextMetadata()
    {
        CaptchaEditContext context = CreateContext();

        CaptchaPendingEdit pendingEdit = new(
            context,
            "Article text",
            "Edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(
                pendingEdit.Context.ApiUrl,
                Is.EqualTo(context.ApiUrl));

            Assert.That(
                pendingEdit.Context.UserId,
                Is.EqualTo(context.UserId));

            Assert.That(
                pendingEdit.Context.UserName,
                Is.EqualTo(context.UserName));

            Assert.That(
                pendingEdit.Context.AuthenticationSessionId,
                Is.EqualTo(context.AuthenticationSessionId));

            Assert.That(
                pendingEdit.Context.PageTitle,
                Is.EqualTo(context.PageTitle));

            Assert.That(
                pendingEdit.Context.PageId,
                Is.EqualTo(context.PageId));

            Assert.That(
                pendingEdit.Context.RevisionId,
                Is.EqualTo(context.RevisionId));

            Assert.That(
                pendingEdit.Context.BaseTimestamp,
                Is.EqualTo(context.BaseTimestamp));

            Assert.That(
                pendingEdit.Context.StartTimestamp,
                Is.EqualTo(context.StartTimestamp));
        });
    }

    [TestCase("Example article")]
    [TestCase("User:ExampleUser/Sandbox")]
    [TestCase("Template:Example")]
    [TestCase("Example.json")]
    public void PageTitle_ReturnsOriginalContextPageTitle(
        string pageTitle)
    {
        CaptchaEditContext context =
            CreateContext(pageTitle);

        CaptchaPendingEdit pendingEdit = new(
            context,
            "Article text",
            "Edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(
                pendingEdit.PageTitle,
                Is.EqualTo(pageTitle));

            Assert.That(
                pendingEdit.PageTitle,
                Is.EqualTo(pendingEdit.Context.PageTitle));
        });
    }

    #endregion

    #region CAPTCHA challenge preservation

    [Test]
    public void Constructor_PreservesChallengeParameters()
    {
        CaptchaPendingEdit pendingEdit = new(
            CreateContext(),
            "Article text",
            "Edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(pendingEdit.Challenge.Type,
                Is.EqualTo("hcaptcha"));

            Assert.That(
                pendingEdit.Challenge.GetParameter("key"),
                Is.EqualTo("example-site-key"));

            Assert.That(pendingEdit.Challenge.Error,
                Is.EqualTo("missing-token"));
        });
    }

    #endregion

    #region Argument validation

    [Test]
    public void Constructor_NullContext_ThrowsArgumentNullException()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(() =>
                new CaptchaPendingEdit(
                    null!,
                    "Article text",
                    "Edit summary",
                    false,
                    WatchOptions.NoChange,
                    "wikitext",
                    CreateChallenge()));

        Assert.That(
            exception.ParamName,
            Is.EqualTo("context"));
    }

    [Test]
    public void Constructor_NullPageText_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaPendingEdit(
                CreateContext(),
                null!,
                "Edit summary",
                false,
                WatchOptions.NoChange,
                "wikitext",
                CreateChallenge()));
    }

    [Test]
    public void Constructor_NullSummary_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaPendingEdit(
                CreateContext(),
                "Article text",
                null!,
                false,
                WatchOptions.NoChange,
                "wikitext",
                CreateChallenge()));
    }

    [Test]
    public void Constructor_NullContentModel_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaPendingEdit(
                CreateContext(),
                "Article text",
                "Edit summary",
                false,
                WatchOptions.NoChange,
                null!,
                CreateChallenge()));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Constructor_InvalidContentModel_ThrowsArgumentException(
        string contentModel)
    {
        Assert.Throws<ArgumentException>(() =>
            new CaptchaPendingEdit(
                CreateContext(),
                "Article text",
                "Edit summary",
                false,
                WatchOptions.NoChange,
                contentModel,
                CreateChallenge()));
    }

    [Test]
    public void Constructor_NullChallenge_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaPendingEdit(
                CreateContext(),
                "Article text",
                "Edit summary",
                false,
                WatchOptions.NoChange,
                "wikitext",
                null!));
    }

    #endregion

    #region CAPTCHA challenge replacement

    private static CaptchaPendingEdit CreatePendingEditForReplacement()
    {
        CaptchaEditContext context = new(
            "https://example.invalid/w/api.php",
            123,
            "ExampleUser",
            Guid.NewGuid(),
            "Sandbox",
            456,
            789,
            "2026-12-10T11:00:00Z",
            "2026-12-10T12:00:00Z");

        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "original-challenge",
                ["question"] = "Original question"
            });

        return new CaptchaPendingEdit(
            context,
            "Modified article text.",
            "Example edit summary",
            true,
            WatchOptions.NoChange,
            "wikitext",
            challenge);
    }

    private static CaptchaChallenge CreateReplacementChallenge(
        string id = "replacement-challenge",
        string type = "question")
    {
        return new CaptchaChallenge(
            new Dictionary<string, string>
            {
                ["type"] = type,
                ["id"] = id
            });
    }

    [Test]
    public void WithChallenge_ReturnsNewPendingEdit()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge replacement =
            CreateReplacementChallenge();

        CaptchaPendingEdit updated =
            original.WithChallenge(replacement);

        Assert.That(updated, Is.Not.SameAs(original));
    }

    [Test]
    public void WithChallenge_PreservesReplacementChallenge()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge replacement =
            CreateReplacementChallenge();

        CaptchaPendingEdit updated =
            original.WithChallenge(replacement);

        Assert.That(
            updated.Challenge,
            Is.SameAs(replacement));
    }

    [Test]
    public void WithChallenge_PreservesOriginalEditingContext()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaPendingEdit updated =
            original.WithChallenge(
                CreateReplacementChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(
                updated.Context,
                Is.SameAs(original.Context));

            Assert.That(
                updated.PageTitle,
                Is.EqualTo(original.PageTitle));
        });
    }

    [Test]
    public void WithChallenge_PreservesAllOriginalSaveParameters()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaPendingEdit updated =
            original.WithChallenge(
                CreateReplacementChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(
                updated.PageText,
                Is.EqualTo(original.PageText));

            Assert.That(
                updated.Summary,
                Is.EqualTo(original.Summary));

            Assert.That(
                updated.Minor,
                Is.EqualTo(original.Minor));

            Assert.That(
                updated.Watch,
                Is.EqualTo(original.Watch));

            Assert.That(
                updated.ContentModel,
                Is.EqualTo(original.ContentModel));
        });
    }

    [Test]
    public void WithChallenge_DoesNotModifyOriginalPendingEdit()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge originalChallenge =
            original.Challenge;

        CaptchaChallenge replacement =
            CreateReplacementChallenge();

        CaptchaPendingEdit updated =
            original.WithChallenge(replacement);

        Assert.Multiple(() =>
        {
            Assert.That(
                original.Challenge,
                Is.SameAs(originalChallenge));

            Assert.That(
                original.Challenge.Id,
                Is.EqualTo("original-challenge"));

            Assert.That(
                updated.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                updated.Challenge,
                Is.Not.SameAs(original.Challenge));
        });
    }

    [Test]
    public void WithChallenge_WithNullChallenge_ThrowsArgumentNullException()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        Assert.Throws<ArgumentNullException>(() =>
            original.WithChallenge(null!));
    }

    [Test]
    public void WithChallenge_WithSameChallenge_ReturnsNewPendingEdit()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaPendingEdit updated =
            original.WithChallenge(original.Challenge);

        Assert.Multiple(() =>
        {
            Assert.That(
                updated,
                Is.Not.SameAs(original));

            Assert.That(
                updated.Challenge,
                Is.SameAs(original.Challenge));

            Assert.That(
                updated.Context,
                Is.SameAs(original.Context));
        });
    }

    [Test]
    public void WithChallenge_WithSameChallengeId_PreservesNewChallengeInstance()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge replacement =
            CreateReplacementChallenge(
                id: original.Challenge.Id);

        CaptchaPendingEdit updated =
            original.WithChallenge(replacement);

        Assert.Multiple(() =>
        {
            Assert.That(
                updated.Challenge.Id,
                Is.EqualTo(original.Challenge.Id));

            Assert.That(
                updated.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                updated.Challenge,
                Is.Not.SameAs(original.Challenge));
        });
    }

    [TestCase("simple")]
    [TestCase("question")]
    [TestCase("image")]
    [TestCase("hcaptcha")]
    [TestCase("turnstile")]
    [TestCase("unknown-provider")]
    public void WithChallenge_AllowsDifferentChallengeTypes(
        string challengeType)
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge replacement =
            CreateReplacementChallenge(
                type: challengeType);

        CaptchaPendingEdit updated =
            original.WithChallenge(replacement);

        Assert.Multiple(() =>
        {
            Assert.That(
                updated.Challenge.Type,
                Is.EqualTo(challengeType));

            Assert.That(
                updated.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                updated.Context,
                Is.SameAs(original.Context));
        });
    }

    [Test]
    public void WithChallenge_RepeatedReplacement_PreservesOriginalEdit()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge firstChallenge =
            CreateReplacementChallenge("first-replacement");

        CaptchaChallenge secondChallenge =
            CreateReplacementChallenge("second-replacement");

        CaptchaPendingEdit first =
            original.WithChallenge(firstChallenge);

        CaptchaPendingEdit second =
            first.WithChallenge(secondChallenge);

        Assert.Multiple(() =>
        {
            Assert.That(
                original.Challenge.Id,
                Is.EqualTo("original-challenge"));

            Assert.That(
                first.Challenge,
                Is.SameAs(firstChallenge));

            Assert.That(
                second.Challenge,
                Is.SameAs(secondChallenge));

            Assert.That(
                first.Context,
                Is.SameAs(original.Context));

            Assert.That(
                second.Context,
                Is.SameAs(original.Context));

            Assert.That(
                second.PageText,
                Is.EqualTo(original.PageText));

            Assert.That(
                second.Summary,
                Is.EqualTo(original.Summary));

            Assert.That(
                second.Minor,
                Is.EqualTo(original.Minor));

            Assert.That(
                second.Watch,
                Is.EqualTo(original.Watch));

            Assert.That(
                second.ContentModel,
                Is.EqualTo(original.ContentModel));
        });
    }

    #endregion
}

/// <summary>
/// Verifies the safe incorporation of CAPTCHA verification
/// parameters into existing API edit requests.
/// </summary>
[TestFixture]
[Category("Captcha")]
public sealed class CaptchaRequestTests
{
    #region Test helpers

    private static Dictionary<string, string> CreatePostParameters()
    {
        return new Dictionary<string, string>
        {
            ["md5"] = "example-hash",
            ["summary"] = "Example edit summary",
            ["basetimestamp"] = "2026-12-10T11:00:00Z",
            ["text"] = "Example article text.",
            ["starttimestamp"] = "2026-12-10T12:00:00Z",
            ["token"] = "example-edit-token"
        };
    }

    private static CaptchaResponse CreateResponse()
    {
        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "example-challenge-id"
            });

        return new CaptchaResponse(
            challenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = "example-challenge-id",
                ["captchaword"] = "example-answer"
            });
    }

    #endregion

    #region Request construction

    [Test]
    public void ApplyCaptchaResponse_WhenResponseIsNull_PreservesRequest()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        Dictionary<string, string> original = new(post);

        ApiEdit.ApplyCaptchaResponse(post, null);

        Assert.That(post, Is.EqualTo(original));
    }

    [Test]
    public void ApplyCaptchaResponse_AppendsVerificationParameters()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        int originalCount = post.Count;

        ApiEdit.ApplyCaptchaResponse(
            post,
            CreateResponse());

        Assert.Multiple(() =>
        {
            Assert.That(
                post.Count,
                Is.EqualTo(originalCount + 2));

            Assert.That(
                post["captchaid"],
                Is.EqualTo("example-challenge-id"));

            Assert.That(
                post["captchaword"],
                Is.EqualTo("example-answer"));
        });
    }

    [Test]
    public void ApplyCaptchaResponse_PreservesExistingEditParameters()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        Dictionary<string, string> original = new(post);

        ApiEdit.ApplyCaptchaResponse(
            post,
            CreateResponse());

        Assert.Multiple(() =>
        {
            foreach (KeyValuePair<string, string> parameter
                in original)
            {
                Assert.That(
                    post[parameter.Key],
                    Is.EqualTo(parameter.Value));
            }
        });
    }

    [TestCase("captchaid", "example-id")]
    [TestCase("captchaword", " Example Answer ")]
    [TestCase("wgConfirmEditForceShowCaptcha", "1")]
    public void ApplyCaptchaResponse_PreservesExactParameterValue(
        string parameterName,
        string parameterValue)
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        CaptchaResponse response = new(
            CreateResponse().Challenge,
            new Dictionary<string, string>
            {
                [parameterName] = parameterValue
            });

        ApiEdit.ApplyCaptchaResponse(post, response);

        Assert.That(
            post[parameterName],
            Is.EqualTo(parameterValue));
    }

    [Test]
    public void ApplyCaptchaResponse_DoesNotModifyResponse()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        CaptchaResponse response = CreateResponse();

        ApiEdit.ApplyCaptchaResponse(post, response);

        post["captchaword"] = "modified-answer";

        Assert.That(
            response.Parameters["captchaword"],
            Is.EqualTo("example-answer"));
    }

    #endregion

    #region Conflict protection

    [TestCase("captchaid")]
    [TestCase("captchaword")]
    [TestCase("CAPTCHAID")]
    [TestCase("CAPTCHAWORD")]
    [TestCase("CaptchaId")]
    [TestCase("CaptchaWord")]
    public void ApplyCaptchaResponse_WhenParameterConflicts_Throws(
        string existingParameter)
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        post.Add(
            existingParameter,
            "existing-value");

        Dictionary<string, string> original = new(post);

        Assert.That(
            () => ApiEdit.ApplyCaptchaResponse(
                post,
                CreateResponse()),
            Throws.TypeOf<InvalidOperationException>());

        Assert.That(
            post,
            Is.EqualTo(original));
    }

    [Test]
    public void ApplyCaptchaResponse_WhenAppliedTwice_Throws()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        CaptchaResponse response = CreateResponse();

        ApiEdit.ApplyCaptchaResponse(post, response);

        Dictionary<string, string> original = new(post);

        Assert.That(
            () => ApiEdit.ApplyCaptchaResponse(
                post,
                response),
            Throws.TypeOf<InvalidOperationException>());

        Assert.That(
            post,
            Is.EqualTo(original));
    }

    [Test]
    public void ApplyCaptchaResponse_WhenPostIsNull_Throws()
    {
        Assert.That(
            () => ApiEdit.ApplyCaptchaResponse(
                null,
                CreateResponse()),
            Throws.TypeOf<ArgumentNullException>());
    }

    #endregion

    #region Diagnostic protection

    [Test]
    public void ApplyCaptchaResponse_VerificationParametersAreRedacted()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        ApiEdit.ApplyCaptchaResponse(
            post,
            CreateResponse());

        Dictionary<string, string> diagnostics =
            ApiEdit.CreateSafeDiagnosticCopy(post);

        Assert.Multiple(() =>
        {
            Assert.That(
                diagnostics["captchaid"],
                Is.EqualTo("<redacted>"));

            Assert.That(
                diagnostics["captchaword"],
                Is.EqualTo("<redacted>"));

            Assert.That(
                diagnostics["token"],
                Is.EqualTo("<redacted>"));

            Assert.That(
                diagnostics["text"],
                Is.EqualTo("Example article text."));

            Assert.That(
                diagnostics["summary"],
                Is.EqualTo("Example edit summary"));

            Assert.That(
                post["captchaid"],
                Is.EqualTo("example-challenge-id"));

            Assert.That(
                post["captchaword"],
                Is.EqualTo("example-answer"));
        });
    }

    [Test]
    public void ApplyCaptchaResponse_WhenConflictOccurs_DoesNotExposeValues()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        post.Add(
            "captchaword",
            "existing-sensitive-answer");

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => ApiEdit.ApplyCaptchaResponse(
                    post,
                    CreateResponse()));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception.Message,
                Does.Not.Contain("existing-sensitive-answer"));

            Assert.That(
                exception.Message,
                Does.Not.Contain("example-answer"));
        });
    }

    #endregion
}

[TestFixture]
public class CaptchaResponseParserTests
{
    private static XmlElement CreateActionElement(string xml)
    {
        XmlDocument document = new();
        document.LoadXml(xml);

        return document.DocumentElement!;
    }

    [Test]
    public void ParseXml_HCaptcha_PreservesChallengeParameters()
    {
        XmlElement actionElement = CreateActionElement(
            """
    <edit result="Failure">
        <captcha
            type="hcaptcha"
            mime="application/javascript"
            key="example-site-key"
            error="missing-token" />
    </edit>
    """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type,
                Is.EqualTo("hcaptcha"));

            Assert.That(challenge.MimeType,
                Is.EqualTo("application/javascript"));

            Assert.That(challenge.GetParameter("key"),
                Is.EqualTo("example-site-key"));

            Assert.That(challenge.Error,
                Is.EqualTo("missing-token"));

            Assert.That(challenge.Parameters.Count,
                Is.EqualTo(4));
        });
    }

    [Test]
    public void ParseXml_ImageCaptcha_PreservesChallengeParameters()
    {
        XmlElement actionElement = CreateActionElement(
            """
    <edit result="Failure">
        <captcha
            type="image"
            mime="image/png"
            id="12345"
            url="/captcha/example.png" />
    </edit>
    """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type,
                Is.EqualTo("image"));

            Assert.That(challenge.MimeType,
                Is.EqualTo("image/png"));

            Assert.That(challenge.Id,
                Is.EqualTo("12345"));

            Assert.That(challenge.GetParameter("url"),
                Is.EqualTo("/captcha/example.png"));
        });
    }

    [Test]
    public void ParseXml_QuestionCaptcha_PreservesQuestion()
    {
        XmlElement actionElement = CreateActionElement(
            """
    <edit result="Failure">
        <captcha
            type="question"
            mime="text/plain"
            id="12345"
            question="What is two plus two?" />
    </edit>
    """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type,
                Is.EqualTo("question"));

            Assert.That(challenge.Id,
                Is.EqualTo("12345"));

            Assert.That(challenge.GetParameter("question"),
                Is.EqualTo("What is two plus two?"));
        });
    }

    [Test]
    public void ParseXml_UnknownProvider_PreservesCustomParameters()
    {
        XmlElement actionElement = CreateActionElement(
            """
    <edit result="Failure">
        <captcha
            type="custom-provider"
            custom-field="custom-value" />
    </edit>
    """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type,
                Is.EqualTo("custom-provider"));

            Assert.That(challenge.GetParameter("custom-field"),
                Is.EqualTo("custom-value"));
        });
    }

    [Test]
    public void ParseXml_EmptyCaptcha_ReturnsEmptyChallenge()
    {
        XmlElement actionElement = CreateActionElement(
            """
    <edit result="Failure">
        <captcha />
    </edit>
    """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type, Is.Empty);
            Assert.That(challenge.Id, Is.Empty);
            Assert.That(challenge.Error, Is.Empty);
            Assert.That(challenge.Parameters, Is.Empty);
        });
    }

    [Test]
    public void ParseXml_FailedVerification_PreservesError()
    {
        XmlElement actionElement = CreateActionElement(
            """
    <edit result="Failure">
        <captcha
            type="hcaptcha"
            error="invalid-token" />
    </edit>
    """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.That(challenge.Error,
            Is.EqualTo("invalid-token"));
    }

    [Test]
    public void ParseXml_SuccessfulEdit_ReturnsNull()
    {
        XmlElement actionElement = CreateActionElement(
            """
    <edit
        result="Success"
        pageid="12345"
        title="Example"
        newrevid="67890" />
    """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Null);
    }

    [Test]
    public void ParseXml_FailedEditWithoutCaptcha_ReturnsNull()
    {
        XmlElement actionElement = CreateActionElement(
            """
    <edit result="Failure" />
    """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Null);
    }

    [Test]
    public void ParseXml_NullActionElement_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CaptchaResponseParser.ParseXml(null!));
    }
}

/// <summary>
/// Verifies asynchronous protected CAPTCHA retry
/// forwarding, cancellation and exception propagation.
/// </summary>
[TestFixture]
[Category("Captcha")]
public sealed class CaptchaRetryAsyncTests
{
    private const string WikiUrl =
        "https://example.invalid/w/";

    #region Helpers

    private static CaptchaPendingEdit CreatePendingEdit(
        ApiEdit editor)
    {
        CaptchaEditContext context = new(
            editor.ApiURL,
            123,
            "ExampleUser",
            editor.AuthenticationSessionId,
            "Sandbox",
            456,
            789,
            "2026-12-12T10:00:00Z",
            "2026-12-12T10:05:00Z");

        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "challenge-123",
                ["question"] = "What is two plus two?"
            });

        return new CaptchaPendingEdit(
            context,
            "Updated article text.",
            "Example edit summary",
            true,
            WatchOptions.NoChange,
            "wikitext",
            challenge);
    }

    private static CaptchaResponse CreateResponse(
        CaptchaPendingEdit pending)
    {
        return new CaptchaResponse(
            pending.Challenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = pending.Challenge.Id,
                ["captchaword"] = "4"
            });
    }

    private static ApiCapabilitiesSnapshot CreateCapabilities(
        ApiEdit editor)
    {
        return new ApiCapabilitiesSnapshot(
            editor.ApiURL,
            new[]
            {
        new ApiModuleCapabilities(
            "main",
            new[] { "assert", "assertuser" }),

        new ApiModuleCapabilities(
            "edit",
            new[]
            {
                "baserevid",
                "starttimestamp",
                "createonly",
                "nocreate"
            })
            });
    }

    #endregion

    #region AsyncApiEditModern

    [Test]
    public async Task RetryCaptchaSaveAsync_ForwardsOriginalArguments()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEditModern editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        CaptchaResponse response =
            CreateResponse(pending);

        ApiCapabilitiesSnapshot capabilities =
            CreateCapabilities(synchronousEditor);

        InvalidOperationException expected = new(
            "Simulated retry failure.");

        operations.RetryCaptchaSaveExceptionFactory =
            _ => expected;

        Exception? actual =
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await editor.RetryCaptchaSaveAsync(
                    pending,
                    response,
                    capabilities));

        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.SameAs(expected));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.RetryCaptchaSaveEditor,
                Is.SameAs(synchronousEditor));

            Assert.That(
                operations.RetryCaptchaSavePendingEdit,
                Is.SameAs(pending));

            Assert.That(
                operations.RetryCaptchaSaveResponse,
                Is.SameAs(response));

            Assert.That(
                operations.RetryCaptchaSaveCapabilities,
                Is.SameAs(capabilities));

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(editor.IsActive, Is.False);
        });
    }

    [Test]
    public async Task RetryCaptchaSaveAsync_WhenCaptchaRejected_PreservesReplacementChallenge()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEditModern editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        CaptchaChallenge replacement = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "challenge-456",
                ["question"] = "What is three plus three?"
            });

        CaptchaException expected = new(
            synchronousEditor,
            replacement);

        operations.RetryCaptchaSaveExceptionFactory =
            _ => expected;

        CaptchaException? actual =
            await Assert.ThrowsAsync<CaptchaException>(
                async () => await editor.RetryCaptchaSaveAsync(
                    pending,
                    CreateResponse(pending),
                    CreateCapabilities(synchronousEditor)));

        Assert.That(actual, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.SameAs(expected));

            Assert.That(
                actual!.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(editor.IsActive, Is.False);
        });
    }

    [Test]
    public async Task RetryCaptchaSaveAsync_PreCancelled_DoesNotSubmit()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEditModern editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        await Assert.CatchAsync<OperationCanceledException>(
            async () => await editor.RetryCaptchaSaveAsync(
                pending,
                CreateResponse(pending),
                CreateCapabilities(synchronousEditor),
                cancellation.Token));

        Assert.Multiple(() =>
        {
            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(editor.IsActive, Is.False);
        });
    }

    #endregion

    #region AsyncApiEdit

    [Test]
    public async Task DirectRetryCaptchaSaveAsync_ForwardsOriginalArguments()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        CaptchaResponse response =
            CreateResponse(pending);

        ApiCapabilitiesSnapshot capabilities =
            CreateCapabilities(synchronousEditor);

        InvalidOperationException expected = new(
            "Simulated retry failure.");

        operations.RetryCaptchaSaveExceptionFactory =
            _ => expected;

        Exception? actual =
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await editor.RetryCaptchaSaveAsync(
                    pending,
                    response,
                    capabilities));

        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.SameAs(expected));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.RetryCaptchaSaveEditor,
                Is.SameAs(synchronousEditor));

            Assert.That(
                operations.RetryCaptchaSavePendingEdit,
                Is.SameAs(pending));

            Assert.That(
                operations.RetryCaptchaSaveResponse,
                Is.SameAs(response));

            Assert.That(
                operations.RetryCaptchaSaveCapabilities,
                Is.SameAs(capabilities));

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(synchronousEditor));

            Assert.That(editor.IsActive, Is.False);
        });
    }

    [Test]
    public async Task DirectRetryCaptchaSaveAsync_WhenCaptchaRejected_PreservesException()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        CaptchaChallenge replacement = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "replacement-456"
            });

        CaptchaException expected = new(
            synchronousEditor,
            replacement);

        operations.RetryCaptchaSaveExceptionFactory =
            _ => expected;

        CaptchaException? actual =
            await Assert.ThrowsAsync<CaptchaException>(
                async () => await editor.RetryCaptchaSaveAsync(
                    pending,
                    CreateResponse(pending),
                    CreateCapabilities(synchronousEditor)));

        Assert.That(actual, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.SameAs(expected));

            Assert.That(
                actual!.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(synchronousEditor));

            Assert.That(editor.IsActive, Is.False);
        });
    }

    [Test]
    public async Task DirectRetryCaptchaSaveAsync_PreCancelled_DoesNotSubmit()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        await Assert.CatchAsync<OperationCanceledException>(
            async () => await editor.RetryCaptchaSaveAsync(
                pending,
                CreateResponse(pending),
                CreateCapabilities(synchronousEditor),
                cancellation.Token));

        Assert.Multiple(() =>
        {
            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(editor.IsActive, Is.False);
        });
    }

    #endregion
}

/// <summary>
/// Verifies construction of server-side CAPTCHA
/// retry protection parameters.
/// </summary>
[TestFixture]
[Category("Captcha")]
public sealed class CaptchaRetryProtectionTests
{
    private const string ApiUrl =
        "https://example.invalid/w/api.php";

    private const string UserName = "ExampleUser";

    private const string BaseTimestamp =
        "2026-12-12T10:00:00Z";

    private const string StartTimestamp =
        "2026-12-12T10:05:00Z";

    #region Helpers

    private static CaptchaEditContext CreateContext(
        string apiUrl = ApiUrl,
        int userId = 123,
        string userName = UserName,
        long pageId = 456,
        long revisionId = 789,
        string baseTimestamp = BaseTimestamp,
        string startTimestamp = StartTimestamp)
    {
        return new CaptchaEditContext(
            apiUrl,
            userId,
            userName,
            Guid.NewGuid(),
            "Sandbox",
            pageId,
            revisionId,
            baseTimestamp,
            startTimestamp);
    }

    private static ApiCapabilitiesSnapshot CreateCapabilities(
        string apiUrl = ApiUrl,
        string? excludedMainParameter = null,
        string? excludedEditParameter = null,
        bool includeMain = true,
        bool includeEdit = true)
    {
        List<ApiModuleCapabilities> modules = new();

        if (includeMain)
        {
            List<string> parameters = new()
{
    "assert",
    "assertuser"
};

            if (excludedMainParameter is not null)
            {
                parameters.Remove(excludedMainParameter);
            }

            modules.Add(
                new ApiModuleCapabilities(
                    "main",
                    parameters));
        }

        if (includeEdit)
        {
            List<string> parameters = new()
{
    "baserevid",
    "basetimestamp",
    "starttimestamp",
    "createonly",
    "nocreate"
};

            if (excludedEditParameter is not null)
            {
                parameters.Remove(excludedEditParameter);
            }

            modules.Add(
                new ApiModuleCapabilities(
                    "edit",
                    parameters));
        }

        return new ApiCapabilitiesSnapshot(
            apiUrl,
            modules);
    }

    private static void AssertProtectionRejected(
        CaptchaEditContext context,
        ApiCapabilitiesSnapshot capabilities)
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                context,
                capabilities,
                out var parameters);

        Assert.Multiple(() =>
        {
            Assert.That(created, Is.False);
            Assert.That(parameters, Is.Null);
        });
    }

    #endregion

    #region Existing page protection

    [Test]
    public void TryCreateParameters_ExistingPage_ReturnsProtection()
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(),
                CreateCapabilities(),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(parameters!.Count, Is.EqualTo(5));

            Assert.That(
                parameters["assert"],
                Is.EqualTo("user"));

            Assert.That(
                parameters["assertuser"],
                Is.EqualTo(UserName));

            Assert.That(
                parameters["baserevid"],
                Is.EqualTo("789"));

            Assert.That(
                parameters["nocreate"],
                Is.EqualTo("1"));

            Assert.That(
                parameters["starttimestamp"],
                Is.EqualTo(StartTimestamp));

            Assert.That(
                parameters.ContainsKey("createonly"),
                Is.False);

            Assert.That(
                parameters.ContainsKey("basetimestamp"),
                Is.False);
        });
    }

    [TestCase(1L, "1")]
    [TestCase(123456789L, "123456789")]
    [TestCase(long.MaxValue, "9223372036854775807")]
    public void TryCreateParameters_ExistingPage_PreservesRevisionId(
        long revisionId,
        string expected)
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(revisionId: revisionId),
                CreateCapabilities(),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);

        Assert.That(
            parameters!["baserevid"],
            Is.EqualTo(expected));
    }

    [Test]
    public void TryCreateParameters_ExistingPage_DoesNotRequireCreateOnly()
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(),
                CreateCapabilities(
                    excludedEditParameter: "createonly"),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);
    }

    [Test]
    public void TryCreateParameters_ExistingPage_DoesNotRequireBaseTimestampParameter()
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(),
                CreateCapabilities(
                    excludedEditParameter: "basetimestamp"),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);
    }

    #endregion

    #region New page protection

    [Test]
    public void TryCreateParameters_NewPage_ReturnsProtection()
    {
        CaptchaEditContext context = CreateContext(
            pageId: -1,
            revisionId: -1,
            baseTimestamp: string.Empty);

        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                context,
                CreateCapabilities(),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(parameters!.Count, Is.EqualTo(4));

            Assert.That(
                parameters["assert"],
                Is.EqualTo("user"));

            Assert.That(
                parameters["assertuser"],
                Is.EqualTo(UserName));

            Assert.That(
                parameters["createonly"],
                Is.EqualTo("1"));

            Assert.That(
                parameters["starttimestamp"],
                Is.EqualTo(StartTimestamp));

            Assert.That(
                parameters.ContainsKey("baserevid"),
                Is.False);

            Assert.That(
                parameters.ContainsKey("basetimestamp"),
                Is.False);

            Assert.That(
                parameters.ContainsKey("nocreate"),
                Is.False);
        });
    }

    [TestCase("baserevid")]
    [TestCase("nocreate")]
    [TestCase("basetimestamp")]
    public void TryCreateParameters_NewPage_DoesNotRequireExistingPageParameter(
        string parameterName)
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(
                    pageId: -1,
                    revisionId: -1,
                    baseTimestamp: string.Empty),
                CreateCapabilities(
                    excludedEditParameter: parameterName),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);
    }

    #endregion

    #region Missing API capabilities

    [TestCase("assert")]
    [TestCase("assertuser")]
    public void TryCreateParameters_MissingMainParameter_RejectsProtection(
        string parameterName)
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(
                excludedMainParameter: parameterName));
    }

    [TestCase("baserevid")]
    [TestCase("nocreate")]
    [TestCase("starttimestamp")]
    public void TryCreateParameters_ExistingPage_MissingRequiredParameter_RejectsProtection(
        string parameterName)
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(
                excludedEditParameter: parameterName));
    }

    [TestCase("createonly")]
    [TestCase("starttimestamp")]
    public void TryCreateParameters_NewPage_MissingRequiredParameter_RejectsProtection(
        string parameterName)
    {
        AssertProtectionRejected(
            CreateContext(
                pageId: -1,
                revisionId: -1,
                baseTimestamp: string.Empty),
            CreateCapabilities(
                excludedEditParameter: parameterName));
    }

    [Test]
    public void TryCreateParameters_MissingMainModule_RejectsProtection()
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(includeMain: false));
    }

    [Test]
    public void TryCreateParameters_MissingEditModule_RejectsProtection()
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(includeEdit: false));
    }

    [Test]
    public void TryCreateParameters_EmptySnapshot_RejectsProtection()
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(
                includeMain: false,
                includeEdit: false));
    }

    #endregion

    #region Endpoint protection

    [TestCase("https://other.invalid/w/api.php")]
    [TestCase("http://example.invalid/w/api.php")]
    [TestCase("https://example.invalid/api.php")]
    [TestCase("https://example.invalid/w/api.php5")]
    public void TryCreateParameters_DifferentEndpoint_RejectsProtection(
        string apiUrl)
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(apiUrl: apiUrl));
    }

    #endregion

    #region Authentication protection

    [Test]
    public void TryCreateParameters_AnonymousUser_RejectsProtection()
    {
        AssertProtectionRejected(
            CreateContext(userId: 0),
            CreateCapabilities());
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void TryCreateParameters_MissingUserName_RejectsProtection(
        string userName)
    {
        AssertProtectionRejected(
            CreateContext(userName: userName),
            CreateCapabilities());
    }

    [TestCase("Example User")]
    [TestCase("Example_User")]
    [TestCase("Éditeur")]
    public void TryCreateParameters_PreservesOriginalUserName(
        string userName)
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(userName: userName),
                CreateCapabilities(),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);

        Assert.That(
            parameters!["assertuser"],
            Is.EqualTo(userName));
    }

    #endregion

    #region Page metadata validation

    [TestCase(0L, 0L)]
    [TestCase(0L, 789L)]
    [TestCase(456L, 0L)]
    [TestCase(-1L, 789L)]
    [TestCase(456L, -1L)]
    [TestCase(-1L, 0L)]
    [TestCase(0L, -1L)]
    public void TryCreateParameters_InconsistentPageMetadata_RejectsProtection(
        long pageId,
        long revisionId)
    {
        AssertProtectionRejected(
            CreateContext(
                pageId: pageId,
                revisionId: revisionId),
            CreateCapabilities());
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void TryCreateParameters_ExistingPage_MissingBaseTimestamp_RejectsProtection(
        string timestamp)
    {
        AssertProtectionRejected(
            CreateContext(baseTimestamp: timestamp),
            CreateCapabilities());
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void TryCreateParameters_MissingStartTimestamp_RejectsProtection(
        string timestamp)
    {
        AssertProtectionRejected(
            CreateContext(startTimestamp: timestamp),
            CreateCapabilities());
    }

    [Test]
    public void TryCreateParameters_NewPage_MissingStartTimestamp_RejectsProtection()
    {
        AssertProtectionRejected(
            CreateContext(
                pageId: -1,
                revisionId: -1,
                baseTimestamp: string.Empty,
                startTimestamp: string.Empty),
            CreateCapabilities());
    }

    #endregion

    #region Parameter immutability

    [Test]
    public void TryCreateParameters_ReturnsReadOnlyParameters()
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(),
                CreateCapabilities(),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);

        var dictionary =
            (IDictionary<string, string>)parameters!;

        Assert.Multiple(() =>
        {
            Assert.That(dictionary.IsReadOnly, Is.True);

            Assert.Throws<NotSupportedException>(
                () => dictionary.Add(
                    "unexpected",
                    "value"));

            Assert.Throws<NotSupportedException>(
                () => dictionary["assertuser"] =
                    "DifferentUser");

            Assert.Throws<NotSupportedException>(
                () => dictionary.Remove("baserevid"));

            Assert.Throws<NotSupportedException>(
                () => dictionary.Clear());
        });
    }

    [Test]
    public void TryCreateParameters_RepeatedCalls_ReturnIndependentParameters()
    {
        CaptchaEditContext context = CreateContext();

        ApiCapabilitiesSnapshot capabilities =
            CreateCapabilities();

        bool firstCreated =
            CaptchaRetryProtection.TryCreateParameters(
                context,
                capabilities,
                out var first);

        bool secondCreated =
            CaptchaRetryProtection.TryCreateParameters(
                context,
                capabilities,
                out var second);

        Assert.Multiple(() =>
        {
            Assert.That(firstCreated, Is.True);
            Assert.That(secondCreated, Is.True);

            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.Not.Null);

            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(second, Is.EquivalentTo(first));
        });
    }

    #endregion

    #region Argument validation

    [Test]
    public void TryCreateParameters_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => CaptchaRetryProtection.TryCreateParameters(
                null!,
                CreateCapabilities(),
                out _));
    }

    [Test]
    public void TryCreateParameters_NullCapabilities_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => CaptchaRetryProtection.TryCreateParameters(
                CreateContext(),
                null!,
                out _));
    }

    #endregion
}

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

[TestFixture]
[Category("Captcha")]
public sealed class CaptchaRetryResultTests
{
    #region Test helpers

    private static CaptchaChallenge CreateChallenge()
    {
        return new CaptchaChallenge(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "replacement-challenge-id",
                ["question"] = "Example verification question"
            });
    }

    #endregion

    #region Standard retry outcomes

    [TestCase(CaptchaRetryStatus.Saved)]
    [TestCase(CaptchaRetryStatus.NoPendingEdit)]
    [TestCase(CaptchaRetryStatus.AlreadyInProgress)]
    [TestCase(CaptchaRetryStatus.ChallengeMismatch)]
    [TestCase(CaptchaRetryStatus.Cancelled)]
    [TestCase(CaptchaRetryStatus.Failed)]
    public void StandardOutcome_ReturnsExpectedResult(
        CaptchaRetryStatus status)
    {
        CaptchaRetryResult result = status switch
        {
            CaptchaRetryStatus.Saved =>
                CaptchaRetryResult.Saved(),

            CaptchaRetryStatus.NoPendingEdit =>
                CaptchaRetryResult.NoPendingEdit(),

            CaptchaRetryStatus.AlreadyInProgress =>
                CaptchaRetryResult.AlreadyInProgress(),

            CaptchaRetryStatus.ChallengeMismatch =>
                CaptchaRetryResult.ChallengeMismatch(),

            CaptchaRetryStatus.Cancelled =>
                CaptchaRetryResult.Cancelled(),

            CaptchaRetryStatus.Failed =>
                CaptchaRetryResult.Failed(),

            _ => throw new ArgumentOutOfRangeException(
                nameof(status))
        };

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(status));

            Assert.That(
                result.IsSaved,
                Is.EqualTo(status == CaptchaRetryStatus.Saved));

            Assert.That(
                result.RequiresVerification,
                Is.False);

            Assert.That(
                result.ValidationResult,
                Is.Null);

            Assert.That(
                result.ReplacementChallenge,
                Is.Null);

            Assert.That(
                result.HasReplacementChallenge,
                Is.False);
        });
    }

    #endregion

    #region Invalid editing context

    [TestCase(CaptchaContextValidationResult.WikiChanged)]
    [TestCase(CaptchaContextValidationResult.AuthenticationSessionChanged)]
    [TestCase(CaptchaContextValidationResult.UserNotAuthenticated)]
    [TestCase(CaptchaContextValidationResult.UserIdChanged)]
    [TestCase(CaptchaContextValidationResult.UserNameChanged)]
    [TestCase(CaptchaContextValidationResult.PageTitleChanged)]
    [TestCase(CaptchaContextValidationResult.PageIdChanged)]
    [TestCase(CaptchaContextValidationResult.RevisionIdChanged)]
    [TestCase(CaptchaContextValidationResult.BaseTimestampChanged)]
    [TestCase(CaptchaContextValidationResult.StartTimestampChanged)]
    [TestCase(CaptchaContextValidationResult.PageNotOpenForEditing)]
    [TestCase(CaptchaContextValidationResult.InsufficientPageMetadata)]
    public void InvalidContext_PreservesValidationFailure(
        CaptchaContextValidationResult validationResult)
    {
        CaptchaRetryResult result =
            CaptchaRetryResult.InvalidContext(
                validationResult);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.InvalidContext));

            Assert.That(
                result.ValidationResult,
                Is.EqualTo(validationResult));

            Assert.That(result.IsSaved, Is.False);

            Assert.That(
                result.RequiresVerification,
                Is.False);

            Assert.That(
                result.ReplacementChallenge,
                Is.Null);

            Assert.That(
                result.HasReplacementChallenge,
                Is.False);
        });
    }

    [Test]
    public void InvalidContext_WithValidContext_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CaptchaRetryResult.InvalidContext(
                CaptchaContextValidationResult.Valid));
    }

    [TestCase(-1)]
    [TestCase(999)]
    [TestCase(int.MaxValue)]
    public void InvalidContext_WithUndefinedValidationResult_ThrowsArgumentOutOfRangeException(
        int validationResult)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CaptchaRetryResult.InvalidContext(
                (CaptchaContextValidationResult)validationResult));
    }

    #endregion

    #region Replacement CAPTCHA challenges

    [Test]
    public void VerificationRequired_WithReplacementChallenge_PreservesChallenge()
    {
        CaptchaChallenge challenge =
            CreateChallenge();

        CaptchaRetryResult result =
            CaptchaRetryResult.VerificationRequired(
                challenge);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    CaptchaRetryStatus.VerificationRequired));

            Assert.That(result.IsSaved, Is.False);

            Assert.That(
                result.RequiresVerification,
                Is.True);

            Assert.That(
                result.HasReplacementChallenge,
                Is.True);

            Assert.That(
                result.ReplacementChallenge,
                Is.SameAs(challenge));

            Assert.That(
                result.ValidationResult,
                Is.Null);
        });
    }

    [Test]
    public void VerificationRequired_WithoutReplacementChallenge_ReturnsValidResult()
    {
        CaptchaRetryResult result =
            CaptchaRetryResult.VerificationRequired();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    CaptchaRetryStatus.VerificationRequired));

            Assert.That(result.IsSaved, Is.False);

            Assert.That(
                result.RequiresVerification,
                Is.True);

            Assert.That(
                result.HasReplacementChallenge,
                Is.False);

            Assert.That(
                result.ReplacementChallenge,
                Is.Null);

            Assert.That(
                result.ValidationResult,
                Is.Null);
        });
    }

    [Test]
    public void VerificationRequired_WithExplicitNullChallenge_ReturnsValidResult()
    {
        CaptchaRetryResult result =
            CaptchaRetryResult.VerificationRequired(null!);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    CaptchaRetryStatus.VerificationRequired));

            Assert.That(
                result.RequiresVerification,
                Is.True);

            Assert.That(
                result.HasReplacementChallenge,
                Is.False);

            Assert.That(
                result.ReplacementChallenge,
                Is.Null);
        });
    }

    [Test]
    public void VerificationRequired_PreservesReplacementChallengeParameters()
    {
        CaptchaChallenge challenge =
            CreateChallenge();

        CaptchaRetryResult result =
            CaptchaRetryResult.VerificationRequired(
                challenge);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.ReplacementChallenge.Type,
                Is.EqualTo("question"));

            Assert.That(
                result.ReplacementChallenge.Id,
                Is.EqualTo("replacement-challenge-id"));

            Assert.That(
                result.ReplacementChallenge.Parameters["question"],
                Is.EqualTo("Example verification question"));
        });
    }

    #endregion

    #region Result independence

    [Test]
    public void SeparateResults_DoNotShareOutcomeState()
    {
        CaptchaChallenge challenge =
            CreateChallenge();

        CaptchaRetryResult verificationResult =
            CaptchaRetryResult.VerificationRequired(
                challenge);

        CaptchaRetryResult savedResult =
            CaptchaRetryResult.Saved();

        CaptchaRetryResult invalidResult =
            CaptchaRetryResult.InvalidContext(
                CaptchaContextValidationResult.WikiChanged);

        Assert.Multiple(() =>
        {
            Assert.That(
                verificationResult.RequiresVerification,
                Is.True);

            Assert.That(
                verificationResult.ReplacementChallenge,
                Is.SameAs(challenge));

            Assert.That(
                verificationResult.ValidationResult,
                Is.Null);

            Assert.That(savedResult.IsSaved, Is.True);

            Assert.That(
                savedResult.ReplacementChallenge,
                Is.Null);

            Assert.That(
                savedResult.ValidationResult,
                Is.Null);

            Assert.That(
                invalidResult.ValidationResult,
                Is.EqualTo(
                    CaptchaContextValidationResult.WikiChanged));

            Assert.That(
                invalidResult.ReplacementChallenge,
                Is.Null);

            Assert.That(invalidResult.IsSaved, Is.False);
        });
    }

    #endregion
}

#endregion
