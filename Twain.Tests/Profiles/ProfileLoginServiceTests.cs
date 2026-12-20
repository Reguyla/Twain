using NUnit.Framework;
using System.Net;
using System.Net.Http;
using System.Xml;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.Profiles;
using Twain.Tests.Infrastructure;
using Session = Twain.Core.Session;

namespace Twain.Tests.Profiles;

/// <summary>
/// Tests profile authentication, registration verification,
/// and authentication cleanup without contacting a live wiki.
/// </summary>
[TestFixture]
[NonParallelizable]
[Category("Profiles")]
[Category("Authentication")]
[Category("Registration")]
public sealed class ProfileLoginServiceTests
{
    #region Test helpers

    private const string WikiUrl =
        "https://example.invalid/w/";

    private const string Username = "ExampleUser";

    private const string Password = "ExamplePassword";

    private const string LoginDomain = "ExampleDomain";

    /// <summary>
    /// Creates authenticated user information for testing.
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

    /// <summary>
    /// Simulates successful authentication and populates
    /// the editor with user information and session cookies.
    /// </summary>
    private static void AuthenticateEditor(ApiEdit editor)
    {
        editor.PrepareForLogin();

        editor.ApplyRefreshedUserInfo(
            editor.User,
            CreateUserInfo());

        editor.Cookies.Add(
            new Uri(WikiUrl),
            new Cookie("session", "example-session"));
    }

    /// <summary>
    /// Creates a controlled operations adapter supporting
    /// successful authentication and logout.
    /// </summary>
    private static FakeApiEditModernOperations CreateOperations()
    {
        return new FakeApiEditModernOperations
        {
            LoginHandler =
                (editor, username, password, domain, token) =>
                {
                    token.ThrowIfCancellationRequested();

                    AuthenticateEditor(editor);
                },

            LogoutHandler =
                (editor, token) =>
                {
                    token.ThrowIfCancellationRequested();

                    editor.ResetAuthenticationState();
                }
        };
    }

    /// <summary>
    /// Creates a wiki session using controlled API operations.
    /// </summary>
    private static Session CreateSession(
        FakeApiEditModernOperations operations)
    {
        ApiEdit apiEditor = new(WikiUrl);

        AsyncApiEdit editor = new(
            apiEditor,
            operations);

        return new Session(
            editor,
            null,
            WikiStatusResult.PendingUpdate);
    }

    /// <summary>
    /// Verifies that authentication has been discarded
    /// following an unsuccessful profile login.
    /// </summary>
    private static void AssertAuthenticationCleared(
        Session session)
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                session.User.IsLoggedIn,
                Is.False);

            Assert.That(
                session.Editor.SynchronousEditor.Cookies.Count,
                Is.Zero);

            Assert.That(
                session.Status,
                Is.EqualTo(WikiStatusResult.PendingUpdate));

            Assert.That(session.IsBot, Is.False);

            Assert.That(session.Editor.IsActive, Is.False);
        });
    }

    #endregion

    #region Registration outcomes

    /// <summary>
    /// Verifies that successful registration verification
    /// preserves the authenticated API editor.
    /// </summary>
    [Test]
    public async Task LoginAsync_WhenRegistered_PreservesAuthentication()
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        Session session = CreateSession(operations);

        int verificationCount = 0;

        Guid verifiedAuthenticationId = Guid.Empty;

        ProfileLoginService.LoginResult result =
            await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    verificationCount++;

                    Assert.That(
                        wikiSession,
                        Is.SameAs(session));

                    Assert.That(
                        wikiSession.User.IsLoggedIn,
                        Is.True);

                    verifiedAuthenticationId =
                        wikiSession.Editor.SynchronousEditor
                            .AuthenticationSessionId;

                    return Task.FromResult(
                        WikiStatusResult.Registered);
                });

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    ProfileLoginService.LoginStatus.Success));

            Assert.That(verificationCount, Is.EqualTo(1));

            Assert.That(operations.LoginCallCount, Is.EqualTo(1));

            Assert.That(
                operations.LoginUsername,
                Is.EqualTo(Username));

            Assert.That(
                operations.LoginPassword,
                Is.EqualTo(Password));

            Assert.That(
                operations.LoginDomain,
                Is.EqualTo(LoginDomain));

            Assert.That(operations.LogoutCallCount, Is.Zero);

            Assert.That(session.User.IsLoggedIn, Is.True);

            Assert.That(
                session.User.Name,
                Is.EqualTo(Username));

            Assert.That(
                session.Editor.SynchronousEditor.Cookies.Count,
                Is.EqualTo(1));

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationSessionId,
                Is.EqualTo(verifiedAuthenticationId));

            Assert.That(session.Editor.IsActive, Is.False);
        });
    }

    /// <summary>
    /// Verifies that unsuccessful registration verification
    /// discards authentication and returns the appropriate
    /// login result.
    /// </summary>
    [TestCase(
        WikiStatusResult.NotRegistered,
        ProfileLoginService.LoginStatus.NotRegistered)]
    [TestCase(
        WikiStatusResult.Error,
        ProfileLoginService.LoginStatus.RegistrationFailed)]
    [TestCase(
        WikiStatusResult.NoRights,
        ProfileLoginService.LoginStatus.RegistrationFailed)]
    [TestCase(
        WikiStatusResult.OldVersion,
        ProfileLoginService.LoginStatus.RegistrationFailed)]
    [TestCase(
        WikiStatusResult.PendingUpdate,
        ProfileLoginService.LoginStatus.RegistrationFailed)]
    public async Task LoginAsync_WhenRegistrationRejected_ClearsAuthentication(
        WikiStatusResult registrationStatus,
        ProfileLoginService.LoginStatus expectedStatus)
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        Session session = CreateSession(operations);

        Guid authenticatedSessionId = Guid.Empty;

        ProfileLoginService.LoginResult result =
            await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    Assert.That(
                        wikiSession.User.IsLoggedIn,
                        Is.True);

                    authenticatedSessionId =
                        wikiSession.Editor.SynchronousEditor
                            .AuthenticationSessionId;

                    return Task.FromResult(registrationStatus);
                });

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(expectedStatus));

            Assert.That(result.Message, Is.Not.Empty);
            Assert.That(result.Title, Is.Not.Empty);

            Assert.That(operations.LoginCallCount, Is.EqualTo(1));
            Assert.That(operations.LogoutCallCount, Is.EqualTo(1));

            Assert.That(
                operations.LogoutEditor,
                Is.SameAs(session.Editor.SynchronousEditor));

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationSessionId,
                Is.Not.EqualTo(authenticatedSessionId));
        });

        AssertAuthenticationCleared(session);
    }

    /// <summary>
    /// Verifies that authentication lost during registration
    /// verification does not trigger an unnecessary logout.
    /// </summary>
    [Test]
    public async Task LoginAsync_WhenAuthenticationLost_ReturnsLoginFailed()
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        Session session = CreateSession(operations);

        ProfileLoginService.LoginResult result =
            await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    wikiSession.Editor.ResetAuthenticationState();

                    return Task.FromResult(
                        WikiStatusResult.NotLoggedIn);
                });

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    ProfileLoginService.LoginStatus.LoginFailed));

            Assert.That(operations.LoginCallCount, Is.EqualTo(1));

            Assert.That(operations.LogoutCallCount, Is.Zero);
        });

        AssertAuthenticationCleared(session);
    }

    /// <summary>
    /// Verifies that a server-side logout failure cannot
    /// prevent local authentication cleanup or replace
    /// the original registration failure.
    /// </summary>
    [TestCase(
        WikiStatusResult.NotRegistered,
        ProfileLoginService.LoginStatus.NotRegistered)]
    [TestCase(
        WikiStatusResult.Error,
        ProfileLoginService.LoginStatus.RegistrationFailed)]
    public async Task LoginAsync_WhenLogoutFails_StillClearsAuthentication(
        WikiStatusResult registrationStatus,
        ProfileLoginService.LoginStatus expectedStatus)
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        operations.LogoutHandler =
            (_, _) => throw new HttpRequestException(
                "Simulated logout failure.");

        Session session = CreateSession(operations);

        Guid authenticatedSessionId = Guid.Empty;

        ProfileLoginService.LoginResult result =
            await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    authenticatedSessionId =
                        wikiSession.Editor.SynchronousEditor
                            .AuthenticationSessionId;

                    return Task.FromResult(registrationStatus);
                });

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(expectedStatus));

            Assert.That(operations.LoginCallCount, Is.EqualTo(1));

            Assert.That(operations.LogoutCallCount, Is.EqualTo(1));

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationSessionId,
                Is.Not.EqualTo(authenticatedSessionId));
        });

        AssertAuthenticationCleared(session);
    }

    #endregion

    #region Exception handling

    /// <summary>
    /// Verifies that an unexpected authentication exception
    /// is preserved and partially established authentication
    /// is discarded.
    /// </summary>
    [Test]
    public async Task LoginAsync_WhenAuthenticationThrows_ClearsAuthentication()
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        InvalidOperationException expectedException =
            new("Simulated authentication failure.");

        operations.LoginHandler =
            (editor, username, password, domain, token) =>
            {
                AuthenticateEditor(editor);

                throw expectedException;
            };

        Session session = CreateSession(operations);

        int verificationCount = 0;

        await Assert.ThatAsync(
            async () => await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    verificationCount++;

                    return Task.FromResult(
                        WikiStatusResult.Registered);
                }),
            Throws.TypeOf<InvalidOperationException>()
                .And.SameAs(expectedException));

        Assert.That(verificationCount, Is.Zero);
        Assert.That(operations.LoginCallCount, Is.EqualTo(1));
        Assert.That(operations.LogoutCallCount, Is.EqualTo(1));

        AssertAuthenticationCleared(session);
    }

    /// <summary>
    /// Verifies that an unexpected registration verification
    /// exception is preserved after authentication cleanup.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task LoginAsync_WhenVerificationThrows_ClearsAuthentication(
        bool logoutFails)
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        InvalidOperationException expectedException =
            new("Simulated registration verification failure.");

        if (logoutFails)
        {
            operations.LogoutHandler =
                (_, _) => throw new HttpRequestException(
                    "Simulated logout failure.");
        }

        Session session = CreateSession(operations);

        await Assert.ThatAsync(
            async () => await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    Assert.That(
                        wikiSession.User.IsLoggedIn,
                        Is.True);

                    throw expectedException;
                }),
            Throws.TypeOf<InvalidOperationException>()
                .And.SameAs(expectedException));

        Assert.That(operations.LoginCallCount, Is.EqualTo(1));
        Assert.That(operations.LogoutCallCount, Is.EqualTo(1));

        AssertAuthenticationCleared(session);
    }

    /// <summary>
    /// Verifies that a rejected login returns the appropriate
    /// failure message and discards partially established
    /// authentication.
    /// </summary>
    [Test]
    public async Task LoginAsync_WhenLoginExceptionOccurs_ReturnsLoginFailed()
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        operations.LoginHandler =
            (editor, username, password, domain, token) =>
            {
                AuthenticateEditor(editor);

                throw new LoginException(
                    editor,
                    "wrongpass");
            };

        Session session = CreateSession(operations);

        int verificationCount = 0;

        ProfileLoginService.LoginResult result =
            await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    verificationCount++;

                    return Task.FromResult(
                        WikiStatusResult.Registered);
                });

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    ProfileLoginService.LoginStatus.LoginFailed));

            Assert.That(
                result.Message,
                Is.EqualTo(
                    "The password you provided is incorrect"));

            Assert.That(
                result.Title,
                Is.EqualTo("Login failed"));

            Assert.That(verificationCount, Is.Zero);

            Assert.That(operations.LoginCallCount, Is.EqualTo(1));

            Assert.That(operations.LogoutCallCount, Is.EqualTo(1));
        });

        AssertAuthenticationCleared(session);
    }

    /// <summary>
    /// Verifies that a request scheme change returns the
    /// original exception message and header while discarding
    /// partially established authentication.
    /// </summary>
    [Test]
    public async Task LoginAsync_WhenUriChangedExceptionOccurs_ReturnsUriChanged()
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        UriChangedException expectedException =
            new("http", "https");

        operations.LoginHandler =
            (editor, username, password, domain, token) =>
            {
                AuthenticateEditor(editor);

                throw expectedException;
            };

        Session session = CreateSession(operations);

        int verificationCount = 0;

        ProfileLoginService.LoginResult result =
            await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    verificationCount++;

                    return Task.FromResult(
                        WikiStatusResult.Registered);
                });

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    ProfileLoginService.LoginStatus.UriChanged));

            Assert.That(
                result.Message,
                Is.EqualTo(expectedException.Message));

            Assert.That(
                result.Title,
                Is.EqualTo(expectedException.Header));

            Assert.That(verificationCount, Is.Zero);

            Assert.That(operations.LoginCallCount, Is.EqualTo(1));

            Assert.That(operations.LogoutCallCount, Is.EqualTo(1));
        });

        AssertAuthenticationCleared(session);
    }

    #endregion

    #region Cancellation

    /// <summary>
    /// Verifies that cancellation before login begins does not
    /// disturb an existing authenticated session.
    /// </summary>
    [Test]
    public async Task LoginAsync_WhenAlreadyCanceled_PreservesAuthentication()
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        Session session = CreateSession(operations);

        ApiEdit editor = session.Editor.SynchronousEditor;

        AuthenticateEditor(editor);

        Guid originalId = editor.AuthenticationSessionId;

        UserInfo originalUser = editor.User;

        var originalCookies = editor.Cookies;

        WikiStatusResult originalStatus = session.Status;

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        int verificationCount = 0;

        await Assert.ThatAsync(
            async () => await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    verificationCount++;

                    return Task.FromResult(
                        WikiStatusResult.Registered);
                },
                cancellation.Token),
            Throws.InstanceOf<OperationCanceledException>());

        Assert.Multiple(() =>
        {
            Assert.That(operations.LoginCallCount, Is.Zero);
            Assert.That(operations.LogoutCallCount, Is.Zero);
            Assert.That(verificationCount, Is.Zero);

            Assert.That(editor.User.IsLoggedIn, Is.True);

            Assert.That(
                editor.AuthenticationSessionId,
                Is.EqualTo(originalId));

            Assert.That(
                editor.User,
                Is.SameAs(originalUser));

            Assert.That(
                editor.Cookies,
                Is.SameAs(originalCookies));

            Assert.That(
                session.Status,
                Is.EqualTo(originalStatus));

            Assert.That(session.Editor.IsActive, Is.False);
        });
    }

    /// <summary>
    /// Verifies that cancellation after authentication prevents
    /// registration verification and discards authentication.
    /// </summary>
    [Test]
    public async Task LoginAsync_WhenCanceledAfterAuthentication_ClearsAuthentication()
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        using CancellationTokenSource cancellation = new();

        operations.LoginHandler =
            (editor, username, password, domain, token) =>
            {
                AuthenticateEditor(editor);

                cancellation.Cancel();

                token.ThrowIfCancellationRequested();
            };

        Session session = CreateSession(operations);

        int verificationCount = 0;

        await Assert.ThatAsync(
            async () => await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    verificationCount++;

                    return Task.FromResult(
                        WikiStatusResult.Registered);
                },
                cancellation.Token),
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That(verificationCount, Is.Zero);
        Assert.That(operations.LoginCallCount, Is.EqualTo(1));
        Assert.That(operations.LogoutCallCount, Is.EqualTo(1));

        Assert.That(
            operations.LogoutCancellationToken.IsCancellationRequested,
            Is.False);

        AssertAuthenticationCleared(session);
    }

    /// <summary>
    /// Verifies that cancellation during registration verification
    /// discards authentication even if verification returns
    /// a successful registration result.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task LoginAsync_WhenCanceledDuringVerification_ClearsAuthentication(
        bool logoutFails)
    {
        FakeApiEditModernOperations operations =
            CreateOperations();

        using CancellationTokenSource cancellation = new();

        if (logoutFails)
        {
            operations.LogoutHandler =
                (_, _) => throw new HttpRequestException(
                    "Simulated logout failure.");
        }

        Session session = CreateSession(operations);

        int verificationCount = 0;

        await Assert.ThatAsync(
            async () => await ProfileLoginService.LoginAsync(
                session,
                Username,
                Password,
                LoginDomain,
                (wikiSession, token) =>
                {
                    verificationCount++;

                    Assert.That(
                        wikiSession.User.IsLoggedIn,
                        Is.True);

                    cancellation.Cancel();

                    return Task.FromResult(
                        WikiStatusResult.Registered);
                },
                cancellation.Token),
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That(verificationCount, Is.EqualTo(1));
        Assert.That(operations.LoginCallCount, Is.EqualTo(1));
        Assert.That(operations.LogoutCallCount, Is.EqualTo(1));

        Assert.That(
            operations.LogoutCancellationToken.IsCancellationRequested,
            Is.False);

        AssertAuthenticationCleared(session);
    }

    #endregion

    #region Busy session protection

    /// <summary>
    /// Verifies that attempting to log in while an API operation
    /// is active does not interrupt the operation, invalidate
    /// registration, or discard existing authentication.
    /// </summary>
    [Test]
    public async Task LoginAsync_WhenSessionBusy_PreservesExistingAuthentication()
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        TimeSpan timeout = TimeSpan.FromSeconds(10);

        FakeApiEditModernOperations operations =
            CreateOperations();

        operations.QueryApiHandler =
            (editor, parameters, token) =>
            {
                started.Set();

                if (!release.Wait(timeout))
                {
                    throw new TimeoutException(
                        "The blocked query was not released.");
                }

                return "Completed query";
            };

        Session session = CreateSession(operations);

        ApiEdit editor = session.Editor.SynchronousEditor;

        AuthenticateEditor(editor);

        Guid originalAuthenticationId =
            editor.AuthenticationSessionId;

        UserInfo originalUser = editor.User;

        var originalCookies = editor.Cookies;

        WikiStatusResult originalStatus = session.Status;

        int verificationCount = 0;

        Task<string> runningQuery =
            session.Editor.QueryApiAsync(
                "action=query&meta=userinfo");

        try
        {
            Assert.That(
                started.Wait(timeout),
                Is.True);

            Assert.That(session.IsBusy, Is.True);

            ProfileLoginService.LoginResult result =
                await ProfileLoginService.LoginAsync(
                    session,
                    Username,
                    Password,
                    LoginDomain,
                    (wikiSession, token) =>
                    {
                        verificationCount++;

                        return Task.FromResult(
                            WikiStatusResult.Registered);
                    });

            Assert.Multiple(() =>
            {
                Assert.That(
                    result.Status,
                    Is.EqualTo(
                        ProfileLoginService.LoginStatus.SessionBusy));

                Assert.That(
                    result.Title,
                    Is.EqualTo("Session busy"));

                Assert.That(result.Message, Is.Not.Empty);

                Assert.That(verificationCount, Is.Zero);

                Assert.That(operations.LoginCallCount, Is.Zero);

                Assert.That(operations.LogoutCallCount, Is.Zero);

                Assert.That(operations.QueryApiCallCount, Is.EqualTo(1));

                Assert.That(session.IsBusy, Is.True);

                Assert.That(runningQuery.IsCompleted, Is.False);

                Assert.That(editor.User.IsLoggedIn, Is.True);

                Assert.That(
                    editor.AuthenticationSessionId,
                    Is.EqualTo(originalAuthenticationId));

                Assert.That(
                    editor.User,
                    Is.SameAs(originalUser));

                Assert.That(
                    editor.Cookies,
                    Is.SameAs(originalCookies));

                Assert.That(
                    session.Status,
                    Is.EqualTo(originalStatus));
            });
        }
        finally
        {
            release.Set();
        }

        Assert.That(
            await runningQuery.WaitAsync(timeout),
            Is.EqualTo("Completed query"));

        Assert.That(session.IsBusy, Is.False);

        Assert.That(editor.User.IsLoggedIn, Is.True);

        Assert.That(
            editor.AuthenticationSessionId,
            Is.EqualTo(originalAuthenticationId));
    }

    #endregion
}