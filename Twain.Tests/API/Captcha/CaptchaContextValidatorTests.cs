using System;
using System.Xml;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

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

    #region Test helpers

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

    #region Valid editing contexts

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