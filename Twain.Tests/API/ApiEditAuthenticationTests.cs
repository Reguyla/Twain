using NUnit.Framework;
using System.Net;
using System.Xml;
using Twain.Core.API;

namespace Twain.Tests.API;

/// <summary>
/// Tests authentication context initialization, preservation,
/// sharing, and invalidation across API editor instances.
/// </summary>
[TestFixture]
[Category("ApiEdit")]
[Category("Authentication")]
public sealed class ApiEditAuthenticationTests
{
    #region Test helpers

    private const string WikiUrl =
        "https://example.invalid/w/";

    private static ApiEdit CreateEditor()
    {
        return new ApiEdit(WikiUrl);
    }

    private static string CreateErrorResponse(
        string errorCode)
    {
        return $"""
            <api>
              <error code="{errorCode}"
                     info="Simulated API error." />
            </api>
            """;
    }

    private static UserInfo CreateUserInfo(
    int id = 123,
    string name = "ExampleUser",
    string groups = "<g>user</g>",
    string rights = "<r>edit</r>",
    bool blocked = false,
    bool hasMessages = false,
    int notifications = 0)
    {
        string blockAttribute =
            blocked
                ? "blockedby=\"ExampleAdmin\""
                : string.Empty;

        string messagesAttribute =
            hasMessages
                ? "messages=\"\""
                : string.Empty;

        XmlDocument document = new();

        document.LoadXml(
            $"""
        <api>
          <query>
            <userinfo
                id="{id}"
                name="{name}"
                {blockAttribute}
                {messagesAttribute}>
              <groups>
                {groups}
              </groups>
              <rights>
                {rights}
              </rights>
            </userinfo>
            <notifications rawcount="{notifications}" />
          </query>
        </api>
        """);

        return new UserInfo(document);
    }
    #endregion

    #region Concurrent authentication access

    [Test]
    public void AuthenticationSessionId_ConcurrentReads_PreserveIdentifier()
    {
        ApiEdit editor = CreateEditor();

        Guid originalId = editor.AuthenticationSessionId;

        Guid[] identifiers = new Guid[1000];

        Parallel.For(
            0,
            identifiers.Length,
            index =>
            {
                identifiers[index] =
                    editor.AuthenticationSessionId;
            });

        Assert.That(
            identifiers,
            Is.All.EqualTo(originalId));
    }

    [Test]
    public void AuthenticationSessionId_ConcurrentCloneReads_PreserveSharedIdentifier()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone = (ApiEdit)editor.Clone();

        Guid originalId = editor.AuthenticationSessionId;

        Guid[] identifiers = new Guid[1000];

        Parallel.For(
            0,
            identifiers.Length,
            index =>
            {
                identifiers[index] =
                    index % 2 == 0
                        ? editor.AuthenticationSessionId
                        : clone.AuthenticationSessionId;
            });

        Assert.That(
            identifiers,
            Is.All.EqualTo(originalId));
    }

    #endregion

    #region Authentication initialization

    [Test]
    public void AuthenticationSessionId_WhenEditorCreated_IsNotEmpty()
    {
        ApiEdit editor = CreateEditor();

        Assert.That(
            editor.AuthenticationSessionId,
            Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void AuthenticationSessionId_IndependentEditorsHaveDifferentIdentifiers()
    {
        ApiEdit first = CreateEditor();
        ApiEdit second = CreateEditor();

        Assert.That(
            first.AuthenticationSessionId,
            Is.Not.EqualTo(second.AuthenticationSessionId));
    }

    [Test]
    public void AuthenticationSessionId_RepeatedAccessPreservesIdentifier()
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        Assert.That(
            editor.AuthenticationSessionId,
            Is.EqualTo(original));
    }

    #endregion

    #region State preservation

    [Test]
    public void Reset_PreservesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        editor.Reset();

        Assert.That(
            editor.AuthenticationSessionId,
            Is.EqualTo(original));
    }

    [TestCase("badtoken")]
    [TestCase("editconflict")]
    [TestCase("permissiondenied")]
    [TestCase("assertbotfailed")]
    [TestCase("protectedpage")]
    public void CheckForErrors_OrdinaryApiError_PreservesAuthenticationSessionId(
        string errorCode)
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        Assert.Throws<ApiErrorException>(() =>
            editor.CheckForErrors(
                CreateErrorResponse(errorCode),
                "edit"));

        Assert.That(
            editor.AuthenticationSessionId,
            Is.EqualTo(original));
    }

    [Test]
    public void CheckForErrors_WhenMaxlagOccurs_PreservesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        const string xml = """
            <api>
              <error code="maxlag"
                     info="Waiting for host: 5 seconds lagged" />
            </api>
            """;

        Assert.Throws<MaxlagException>(() =>
            editor.CheckForErrors(xml, "edit"));

        Assert.That(
            editor.AuthenticationSessionId,
            Is.EqualTo(original));
    }

    [Test]
    public void CheckForErrors_WhenCaptchaRequired_PreservesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        const string xml = """
            <api>
              <edit result="Failure">
                <captcha type="question"
                         id="example-challenge-id"
                         question="What is two plus two?" />
              </edit>
            </api>
            """;

        Assert.Throws<CaptchaException>(() =>
            editor.CheckForErrors(xml, "edit"));

        Assert.That(
            editor.AuthenticationSessionId,
            Is.EqualTo(original));
    }

    [TestCase("bot")]
    [TestCase("other")]
    public void CheckForErrors_NonUserAssertionFailure_PreservesAuthenticationSessionId(
        string assertion)
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        string xml = $"""
            <api>
              <edit result="Failure"
                    assert="{assertion}" />
            </api>
            """;

        Assert.Throws<AssertionFailedException>(() =>
            editor.CheckForErrors(xml, "edit"));

        Assert.That(
            editor.AuthenticationSessionId,
            Is.EqualTo(original));
    }

    #endregion

    #region Clone behavior

    [Test]
    public void Clone_SharesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone =
            (ApiEdit)editor.Clone();

        Assert.Multiple(() =>
        {
            Assert.That(
                clone,
                Is.Not.SameAs(editor));

            Assert.That(
                clone.AuthenticationSessionId,
                Is.EqualTo(editor.AuthenticationSessionId));
        });
    }

    [Test]
    public void Clone_ResetPreservesSharedAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone =
            (ApiEdit)editor.Clone();

        Guid original =
            editor.AuthenticationSessionId;

        clone.Reset();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(original));

            Assert.That(
                clone.AuthenticationSessionId,
                Is.EqualTo(original));
        });
    }

    [Test]
    public void Clone_WhenOriginalAuthenticationInvalidated_ObservesNewIdentifier()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone =
            (ApiEdit)editor.Clone();

        Guid original =
            editor.AuthenticationSessionId;

        Assert.Throws<LoggedOffException>(() =>
            editor.CheckForErrors(
                CreateErrorResponse("assertuserfailed"),
                "edit"));

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(original));

            Assert.That(
                clone.AuthenticationSessionId,
                Is.EqualTo(editor.AuthenticationSessionId));
        });
    }

    [Test]
    public void Clone_WhenCloneAuthenticationInvalidated_OriginalObservesNewIdentifier()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone =
            (ApiEdit)editor.Clone();

        Guid original =
            editor.AuthenticationSessionId;

        Assert.Throws<LoggedOffException>(() =>
            clone.CheckForErrors(
                CreateErrorResponse("assertuserfailed"),
                "edit"));

        Assert.Multiple(() =>
        {
            Assert.That(
                clone.AuthenticationSessionId,
                Is.Not.EqualTo(original));

            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(clone.AuthenticationSessionId));
        });
    }

    [Test]
    public void Clone_MultipleClonesObserveAuthenticationInvalidation()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit firstClone =
            (ApiEdit)editor.Clone();

        ApiEdit secondClone =
            (ApiEdit)editor.Clone();

        Guid original =
            editor.AuthenticationSessionId;

        Assert.Throws<LoggedOffException>(() =>
            firstClone.CheckForErrors(
                CreateErrorResponse("assertuserfailed"),
                "edit"));

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(original));

            Assert.That(
                firstClone.AuthenticationSessionId,
                Is.EqualTo(editor.AuthenticationSessionId));

            Assert.That(
                secondClone.AuthenticationSessionId,
                Is.EqualTo(editor.AuthenticationSessionId));
        });
    }

    [Test]
    public void AuthenticationInvalidation_DoesNotAffectIndependentEditor()
    {
        ApiEdit editor = CreateEditor();
        ApiEdit independent = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        Guid independentOriginal =
            independent.AuthenticationSessionId;

        Assert.Throws<LoggedOffException>(() =>
            editor.CheckForErrors(
                CreateErrorResponse("assertuserfailed"),
                "edit"));

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(original));

            Assert.That(
                independent.AuthenticationSessionId,
                Is.EqualTo(independentOriginal));
        });
    }

    #endregion

    #region Authentication failures

    [TestCase("wrnotloggedin")]
    [TestCase("assertuserfailed")]
    [TestCase("assertnameduserfailed")]
    [TestCase("ASSERTUSERFAILED")]
    public void CheckForErrors_AuthenticationFailure_InvalidatesAuthenticationSessionId(
        string errorCode)
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        Assert.Throws<LoggedOffException>(() =>
            editor.CheckForErrors(
                CreateErrorResponse(errorCode),
                "edit"));

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(original));

            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(Guid.Empty));
        });
    }

    [Test]
    public void CheckForErrors_LegacyUserAssertionFailure_InvalidatesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        const string xml = """
            <api>
              <edit result="Failure"
                    assert="user" />
            </api>
            """;

        Assert.Throws<LoggedOffException>(() =>
            editor.CheckForErrors(xml, "edit"));

        Assert.That(
            editor.AuthenticationSessionId,
            Is.Not.EqualTo(original));
    }

    [Test]
    public void Open_WhenNotLoggedIn_InvalidatesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        Assert.Throws<LoggedOffException>(() =>
            editor.Open("Sandbox", false));

        Assert.That(
            editor.AuthenticationSessionId,
            Is.Not.EqualTo(original));
    }

    [Test]
    public void AuthenticationFailure_RepeatedFailuresGenerateNewIdentifiers()
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        string xml =
            CreateErrorResponse("assertuserfailed");

        Assert.Throws<LoggedOffException>(() =>
            editor.CheckForErrors(xml, "edit"));

        Guid firstInvalidation =
            editor.AuthenticationSessionId;

        Assert.Throws<LoggedOffException>(() =>
            editor.CheckForErrors(xml, "edit"));

        Guid secondInvalidation =
            editor.AuthenticationSessionId;

        Assert.Multiple(() =>
        {
            Assert.That(
                firstInvalidation,
                Is.Not.EqualTo(original));

            Assert.That(
                secondInvalidation,
                Is.Not.EqualTo(firstInvalidation));

            Assert.That(
                secondInvalidation,
                Is.Not.EqualTo(original));
        });
    }

    #endregion

    #region Authentication context renewal

    [Test]
    public void PrepareForLogin_RenewsAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        editor.PrepareForLogin();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(original));

            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(Guid.Empty));
        });
    }

    [Test]
    public void PrepareForLogin_ReplacesCookieContainer()
    {
        ApiEdit editor = CreateEditor();

        var originalCookies =
            editor.Cookies;

        editor.PrepareForLogin();

        Assert.That(
            editor.Cookies,
            Is.Not.SameAs(originalCookies));
    }

    [Test]
    public void PrepareForLogin_ReplacesUserInformation()
    {
        ApiEdit editor = CreateEditor();

        UserInfo originalUser =
            editor.User;

        editor.PrepareForLogin();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.User,
                Is.Not.SameAs(originalUser));

            Assert.That(
                editor.User.IsLoggedIn,
                Is.False);
        });
    }

    [Test]
    public void PrepareForLogin_ResetsPageContext()
    {
        ApiEdit editor = CreateEditor();

        PageInfo originalPage =
            editor.Page;

        editor.PrepareForLogin();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.Page,
                Is.Not.SameAs(originalPage));

            Assert.That(
                editor.Page.PageID,
                Is.EqualTo(-1L));

            Assert.That(
                editor.Page.RevisionID,
                Is.EqualTo(-1L));
        });
    }

    [Test]
    public void PrepareForLogin_InvalidatesPreviousCloneAuthenticationContext()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone =
            (ApiEdit)editor.Clone();

        Guid original =
            editor.AuthenticationSessionId;

        editor.PrepareForLogin();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(original));

            Assert.That(
                clone.AuthenticationSessionId,
                Is.Not.EqualTo(original));

            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(clone.AuthenticationSessionId));
        });
    }

    [Test]
    public void PrepareForLogin_SeparatesCookieContainers()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone =
            (ApiEdit)editor.Clone();

        var originalCookies =
            editor.Cookies;

        editor.PrepareForLogin();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.Cookies,
                Is.Not.SameAs(originalCookies));

            Assert.That(
                clone.Cookies,
                Is.SameAs(originalCookies));

            Assert.That(
                editor.Cookies,
                Is.Not.SameAs(clone.Cookies));
        });
    }

    [Test]
    public void PrepareForLogin_WhenCalledOnClone_SeparatesAuthenticationContexts()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone =
            (ApiEdit)editor.Clone();

        Guid original =
            editor.AuthenticationSessionId;

        clone.PrepareForLogin();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(original));

            Assert.That(
                clone.AuthenticationSessionId,
                Is.Not.EqualTo(original));

            Assert.That(
                clone.AuthenticationSessionId,
                Is.Not.EqualTo(editor.AuthenticationSessionId));
        });
    }

    [Test]
    public void PrepareForLogin_SubsequentInvalidationDoesNotAffectPreviousClone()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone =
            (ApiEdit)editor.Clone();

        editor.PrepareForLogin();

        Guid cloneIdentifier =
            clone.AuthenticationSessionId;

        Guid editorIdentifier =
            editor.AuthenticationSessionId;

        Assert.Throws<LoggedOffException>(() =>
            editor.CheckForErrors(
                CreateErrorResponse("assertuserfailed"),
                "edit"));

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(editorIdentifier));

            Assert.That(
                clone.AuthenticationSessionId,
                Is.EqualTo(cloneIdentifier));
        });
    }

    [Test]
    public void PrepareForLogin_NewCloneSharesRenewedAuthenticationContext()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit previousClone =
            (ApiEdit)editor.Clone();

        editor.PrepareForLogin();

        ApiEdit newClone =
            (ApiEdit)editor.Clone();

        Assert.Multiple(() =>
        {
            Assert.That(
                newClone.AuthenticationSessionId,
                Is.EqualTo(editor.AuthenticationSessionId));

            Assert.That(
                newClone.AuthenticationSessionId,
                Is.Not.EqualTo(
                    previousClone.AuthenticationSessionId));

            Assert.That(
                newClone.Cookies,
                Is.SameAs(editor.Cookies));
        });
    }

    [Test]
    public void PrepareForLogin_RepeatedCallsGenerateNewIdentifiers()
    {
        ApiEdit editor = CreateEditor();

        Guid original =
            editor.AuthenticationSessionId;

        editor.PrepareForLogin();

        Guid firstRenewal =
            editor.AuthenticationSessionId;

        editor.PrepareForLogin();

        Guid secondRenewal =
            editor.AuthenticationSessionId;

        Assert.Multiple(() =>
        {
            Assert.That(
                firstRenewal,
                Is.Not.EqualTo(original));

            Assert.That(
                secondRenewal,
                Is.Not.EqualTo(firstRenewal));

            Assert.That(
                secondRenewal,
                Is.Not.EqualTo(original));
        });
    }
    #endregion

    #region Authentication reset

    /// <summary>
    /// Verifies that resetting authentication clears an
    /// authenticated user's identity and permissions.
    /// </summary>
    [Test]
    public void ResetAuthenticationState_WhenAuthenticated_ClearsUser()
    {
        ApiEdit editor = CreateEditor();

        UserInfo authenticatedUser = CreateUserInfo(
            groups: "<g>user</g><g>sysop</g>",
            rights: "<r>edit</r><r>delete</r>",
            hasMessages: true,
            notifications: 5);

        editor.ApplyRefreshedUserInfo(
            editor.User,
            authenticatedUser);

        Guid originalId = editor.AuthenticationSessionId;

        Assert.That(editor.User.IsLoggedIn, Is.True);
        Assert.That(editor.User.IsSysop, Is.True);
        Assert.That(editor.User.HasRight("edit"), Is.True);

        editor.ResetAuthenticationState();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.User,
                Is.Not.SameAs(authenticatedUser));

            Assert.That(editor.User.IsLoggedIn, Is.False);
            Assert.That(editor.User.IsSysop, Is.False);
            Assert.That(editor.User.HasRight("edit"), Is.False);
            Assert.That(editor.User.HasRight("delete"), Is.False);
            Assert.That(editor.User.HasMessages, Is.False);
            Assert.That(editor.User.Notifications, Is.Zero);

            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(originalId));

            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(Guid.Empty));
        });
    }

    /// <summary>
    /// Verifies that authentication reset discards populated
    /// cookies from the previous authentication session.
    /// </summary>
    [Test]
    public void ResetAuthenticationState_DiscardsAuthenticationCookies()
    {
        ApiEdit editor = CreateEditor();

        Uri wikiUri = new(WikiUrl);

        CookieContainer originalCookies = editor.Cookies;

        originalCookies.Add(
            wikiUri,
            new Cookie("session", "example-session"));

        originalCookies.Add(
            wikiUri,
            new Cookie("token", "example-token"));

        Assert.That(
            originalCookies.GetCookies(wikiUri).Count,
            Is.EqualTo(2));

        editor.ResetAuthenticationState();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.Cookies,
                Is.Not.SameAs(originalCookies));

            Assert.That(editor.Cookies.Count, Is.Zero);

            Assert.That(
                editor.Cookies.GetCookies(wikiUri).Count,
                Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that authentication reset discards the previous
    /// page context while preserving the configured wiki.
    /// </summary>
    [Test]
    public void ResetAuthenticationState_ResetsPageContextAndPreservesWiki()
    {
        ApiEdit editor = CreateEditor();

        PageInfo originalPage = editor.Page;

        string originalUrl = editor.URL;

        editor.ResetAuthenticationState();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.Page,
                Is.Not.SameAs(originalPage));

            Assert.That(
                editor.Page.PageID,
                Is.EqualTo(-1L));

            Assert.That(
                editor.Page.RevisionID,
                Is.EqualTo(-1L));

            Assert.That(
                editor.URL,
                Is.EqualTo(originalUrl));
        });
    }

    /// <summary>
    /// Verifies that resetting authentication invalidates the
    /// previous shared authentication context and separates
    /// the editor from existing clones.
    /// </summary>
    [Test]
    public void ResetAuthenticationState_InvalidatesPreviousCloneContext()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone = (ApiEdit)editor.Clone();

        Guid originalId = editor.AuthenticationSessionId;

        editor.ResetAuthenticationState();

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(originalId));

            Assert.That(
                clone.AuthenticationSessionId,
                Is.Not.EqualTo(originalId));

            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(clone.AuthenticationSessionId));

            Assert.That(
                editor.Cookies,
                Is.Not.SameAs(clone.Cookies));
        });
    }

    #endregion

    #region User information refresh

    [Test]
    public void ApplyRefreshedUserInfo_SameUser_PreservesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        UserInfo previousUser = CreateUserInfo();
        UserInfo refreshedUser = CreateUserInfo();

        Guid originalId = editor.AuthenticationSessionId;

        editor.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalId));

            Assert.That(
                editor.User,
                Is.SameAs(refreshedUser));
        });
    }

    [Test]
    public void ApplyRefreshedUserInfo_ChangedRights_PreservesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        UserInfo previousUser = CreateUserInfo();

        UserInfo refreshedUser = CreateUserInfo(
            rights: "<r>edit</r><r>delete</r>");

        Guid originalId = editor.AuthenticationSessionId;

        editor.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalId));

            Assert.That(
                previousUser.HasRight("delete"),
                Is.False);

            Assert.That(
                editor.User.HasRight("delete"),
                Is.True);
        });
    }

    [Test]
    public void ApplyRefreshedUserInfo_ChangedGroups_PreservesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        UserInfo previousUser = CreateUserInfo();

        UserInfo refreshedUser = CreateUserInfo(
            groups: "<g>user</g><g>sysop</g>");

        Guid originalId = editor.AuthenticationSessionId;

        editor.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalId));

            Assert.That(previousUser.IsSysop, Is.False);

            Assert.That(editor.User.IsSysop, Is.True);
        });
    }

    [TestCase(false, true)]
    [TestCase(true, false)]
    public void ApplyRefreshedUserInfo_ChangedBlockStatus_PreservesAuthenticationSessionId(
        bool previouslyBlocked,
        bool currentlyBlocked)
    {
        ApiEdit editor = CreateEditor();

        UserInfo previousUser = CreateUserInfo(
            blocked: previouslyBlocked);

        UserInfo refreshedUser = CreateUserInfo(
            blocked: currentlyBlocked);

        Guid originalId = editor.AuthenticationSessionId;

        editor.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalId));

            Assert.That(
                previousUser.IsBlocked,
                Is.EqualTo(previouslyBlocked));

            Assert.That(
                editor.User.IsBlocked,
                Is.EqualTo(currentlyBlocked));
        });
    }

    [TestCase(false, true)]
    [TestCase(true, false)]
    public void ApplyRefreshedUserInfo_ChangedMessages_PreservesAuthenticationSessionId(
        bool previousMessages,
        bool currentMessages)
    {
        ApiEdit editor = CreateEditor();

        UserInfo previousUser = CreateUserInfo(
            hasMessages: previousMessages);

        UserInfo refreshedUser = CreateUserInfo(
            hasMessages: currentMessages);

        Guid originalId = editor.AuthenticationSessionId;

        editor.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalId));

            Assert.That(
                previousUser.HasMessages,
                Is.EqualTo(previousMessages));

            Assert.That(
                editor.User.HasMessages,
                Is.EqualTo(currentMessages));
        });
    }

    [TestCase(0, 5)]
    [TestCase(5, 0)]
    [TestCase(5, 10)]
    public void ApplyRefreshedUserInfo_ChangedNotifications_PreservesAuthenticationSessionId(
        int previousNotifications,
        int currentNotifications)
    {
        ApiEdit editor = CreateEditor();

        UserInfo previousUser = CreateUserInfo(
            notifications: previousNotifications);

        UserInfo refreshedUser = CreateUserInfo(
            notifications: currentNotifications);

        Guid originalId = editor.AuthenticationSessionId;

        editor.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalId));

            Assert.That(
                previousUser.Notifications,
                Is.EqualTo(previousNotifications));

            Assert.That(
                editor.User.Notifications,
                Is.EqualTo(currentNotifications));
        });
    }

    [TestCase(123, "ExampleUser", 456, "ExampleUser")]
    [TestCase(123, "ExampleUser", 123, "AnotherUser")]
    [TestCase(123, "ExampleUser", 123, "Exampleuser")]
    [TestCase(123, "ExampleUser", 456, "AnotherUser")]
    public void ApplyRefreshedUserInfo_ChangedIdentity_InvalidatesAuthenticationSessionId(
        int previousId,
        string previousName,
        int refreshedId,
        string refreshedName)
    {
        ApiEdit editor = CreateEditor();

        UserInfo previousUser = CreateUserInfo(
            id: previousId,
            name: previousName);

        UserInfo refreshedUser = CreateUserInfo(
            id: refreshedId,
            name: refreshedName);

        Guid originalId = editor.AuthenticationSessionId;

        editor.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(originalId));

            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(Guid.Empty));

            Assert.That(
                editor.User,
                Is.SameAs(refreshedUser));

            Assert.That(
                editor.User.Id,
                Is.EqualTo(refreshedId));

            Assert.That(
                editor.User.Name,
                Is.EqualTo(refreshedName));
        });
    }

    [Test]
    public void ApplyRefreshedUserInfo_AuthenticatedUserBecomesAnonymous_InvalidatesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        UserInfo previousUser = CreateUserInfo();

        UserInfo refreshedUser = CreateUserInfo(
            id: 0,
            name: "192.0.2.1");

        Guid originalId = editor.AuthenticationSessionId;

        editor.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                previousUser.IsLoggedIn,
                Is.True);

            Assert.That(
                editor.User.IsLoggedIn,
                Is.False);

            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(originalId));
        });
    }

    [Test]
    public void ApplyRefreshedUserInfo_AnonymousUserBecomesAuthenticated_InvalidatesAuthenticationSessionId()
    {
        ApiEdit editor = CreateEditor();

        UserInfo previousUser = CreateUserInfo(
            id: 0,
            name: "192.0.2.1");

        UserInfo refreshedUser = CreateUserInfo();

        Guid originalId = editor.AuthenticationSessionId;

        editor.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                previousUser.IsLoggedIn,
                Is.False);

            Assert.That(
                editor.User.IsLoggedIn,
                Is.True);

            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(originalId));
        });
    }

    [Test]
    public void ApplyRefreshedUserInfo_IdentityChangeInvalidatesSharedAuthenticationContext()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone = (ApiEdit)editor.Clone();

        UserInfo previousUser = CreateUserInfo();

        UserInfo refreshedUser = CreateUserInfo(
            id: 456,
            name: "AnotherUser");

        Guid originalId = editor.AuthenticationSessionId;

        editor.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.Not.EqualTo(originalId));

            Assert.That(
                clone.AuthenticationSessionId,
                Is.EqualTo(editor.AuthenticationSessionId));
        });
    }

    [Test]
    public void ApplyRefreshedUserInfo_IdentityChangeDetectedByClone_InvalidatesOriginalContext()
    {
        ApiEdit editor = CreateEditor();

        ApiEdit clone = (ApiEdit)editor.Clone();

        UserInfo previousUser = CreateUserInfo();

        UserInfo refreshedUser = CreateUserInfo(
            id: 456,
            name: "AnotherUser");

        Guid originalId = editor.AuthenticationSessionId;

        clone.ApplyRefreshedUserInfo(
            previousUser,
            refreshedUser);

        Assert.Multiple(() =>
        {
            Assert.That(
                clone.AuthenticationSessionId,
                Is.Not.EqualTo(originalId));

            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(clone.AuthenticationSessionId));
        });
    }

    [Test]
    public void ApplyRefreshedUserInfo_NullPreviousUser_ThrowsArgumentNullException()
    {
        ApiEdit editor = CreateEditor();

        UserInfo originalUser = editor.User;
        Guid originalId = editor.AuthenticationSessionId;

        Assert.Throws<ArgumentNullException>(() =>
            editor.ApplyRefreshedUserInfo(
                null,
                CreateUserInfo()));

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalId));

            Assert.That(
                editor.User,
                Is.SameAs(originalUser));
        });
    }

    [Test]
    public void ApplyRefreshedUserInfo_NullRefreshedUser_ThrowsArgumentNullException()
    {
        ApiEdit editor = CreateEditor();

        UserInfo originalUser = editor.User;
        Guid originalId = editor.AuthenticationSessionId;

        Assert.Throws<ArgumentNullException>(() =>
            editor.ApplyRefreshedUserInfo(
                CreateUserInfo(),
                null));

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalId));

            Assert.That(
                editor.User,
                Is.SameAs(originalUser));
        });
    }

    #endregion


}