using System;
using NUnit.Framework;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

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