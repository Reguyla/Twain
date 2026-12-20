using System.Threading;
using Twain.Core.API;

namespace Twain.Core.Profiles;

/// <summary>
/// Provides profile-based authentication for a wiki session.
/// </summary>
public static class ProfileLoginService
{
    /// <summary>
    /// Describes the outcome of a profile login attempt.
    /// </summary>
    public enum LoginStatus
    {
        Success,
        SessionBusy,
        UriChanged,
        LoginFailed,
        NotRegistered,
        RegistrationFailed
    }

    /// <summary>
    /// Represents the result of a profile login attempt.
    /// </summary>
    /// <param name="Status">
    /// The outcome of the login attempt.
    /// </param>
    /// <param name="Message">
    /// The message associated with the outcome.
    /// </param>
    /// <param name="Title">
    /// The suggested title for an error message.
    /// </param>
    public readonly record struct LoginResult(
        LoginStatus Status,
        string Message = "",
        string Title = "");

    /// <summary>
    /// Asynchronously authenticates the specified wiki session and
    /// verifies the user's registration and editing eligibility.
    /// </summary>
    /// <param name="session">
    /// The wiki session to authenticate.
    /// </param>
    /// <param name="username">
    /// The username to use for authentication.
    /// </param>
    /// <param name="password">
    /// The password to use for authentication.
    /// </param>
    /// <param name="loginDomain">
    /// The optional login domain.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel the login operation.
    /// </param>
    /// <returns>
    /// The result of the login attempt.
    /// </returns>
    public static Task<LoginResult> LoginAsync(
        Session session,
        string username,
        string password,
        string loginDomain,
        CancellationToken cancellationToken = default)
    {
        return LoginAsync(
            session,
            username,
            password,
            loginDomain,
            static (wikiSession, token) =>
                Task.Run(wikiSession.Update, token),
            cancellationToken);
    }

    /// <summary>
    /// Authenticates a wiki session using the supplied
    /// registration verification operation.
    /// </summary>
    /// <param name="session">
    /// The wiki session to authenticate.
    /// </param>
    /// <param name="username">
    /// The username to use for authentication.
    /// </param>
    /// <param name="password">
    /// The password to use for authentication.
    /// </param>
    /// <param name="loginDomain">
    /// The optional login domain.
    /// </param>
    /// <param name="verifyRegistrationAsync">
    /// The operation used to verify registration and editing
    /// eligibility after authentication.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel the login operation.
    /// </param>
    /// <returns>
    /// The result of the login attempt.
    /// </returns>
    /// <remarks>
    /// Allows registration verification to be controlled
    /// independently of live wiki network operations.
    /// </remarks>
    internal static async Task<LoginResult> LoginAsync(
        Session session,
        string username,
        string password,
        string loginDomain,
        Func<Session, CancellationToken, Task<WikiStatusResult>>
            verifyRegistrationAsync,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(verifyRegistrationAsync);

        cancellationToken.ThrowIfCancellationRequested();

        if (session.IsBusy)
        {
            return new LoginResult(
                LoginStatus.SessionBusy,
                "Cannot log in because the session is busy.\r\n\r\n" +
                "Please wait for the current page-saving operation to complete.",
                "Session busy");
        }

        session.RequireUpdate();

        try
        {
            await session.Editor.LoginAsync(
                username,
                password,
                loginDomain,
                cancellationToken).ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();

            WikiStatusResult registrationStatus =
                await verifyRegistrationAsync(
                    session,
                    cancellationToken).ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();

            if (registrationStatus != WikiStatusResult.Registered)
            {
                await ClearFailedAuthenticationAsync(
                    session).ConfigureAwait(false);
            }

            return registrationStatus switch
            {
                WikiStatusResult.Registered =>
                    new LoginResult(LoginStatus.Success),

                WikiStatusResult.NotRegistered =>
                    new LoginResult(
                        LoginStatus.NotRegistered,
                        "Your account has authenticated successfully, but " +
                        "is not registered or permitted to use Twain on this wiki.",
                        "Registration required"),

                WikiStatusResult.NotLoggedIn =>
                    new LoginResult(
                        LoginStatus.LoginFailed,
                        "The wiki session is no longer authenticated.",
                        "Login failed"),

                _ =>
                    new LoginResult(
                        LoginStatus.RegistrationFailed,
                        "Unable to verify your registration and editing " +
                        "eligibility on this wiki.",
                        "Registration verification failed")
            };
        }
        catch (OperationCanceledException)
        {
            await ClearFailedAuthenticationAsync(
                session).ConfigureAwait(false);

            throw;
        }
        catch (UriChangedException ex)
        {
            await ClearFailedAuthenticationAsync(
                session).ConfigureAwait(false);

            return new LoginResult(
                LoginStatus.UriChanged,
                ex.Message,
                ex.Header);
        }
        catch (LoginException ex)
        {
            await ClearFailedAuthenticationAsync(
                session).ConfigureAwait(false);

            return new LoginResult(
                LoginStatus.LoginFailed,
                ex.Message,
                "Login failed");
        }
        catch
        {
            await ClearFailedAuthenticationAsync(
                session).ConfigureAwait(false);

            throw;
        }
    }

    /// <summary>
    /// Discards authentication following an unsuccessful
    /// registration verification.
    /// </summary>
    /// <param name="session">
    /// The wiki session whose authentication must be discarded.
    /// </param>
    /// <returns>
    /// A task representing completion of authentication cleanup.
    /// </returns>
    /// <remarks>
    /// Attempts server-side logout before discarding local
    /// authentication state.
    ///
    /// Cleanup is independent of the original login cancellation
    /// token so that cancellation cannot prevent authentication
    /// from being discarded.
    /// </remarks>
    private static async Task ClearFailedAuthenticationAsync(
        Session session)
    {
        session.RequireUpdate();

        AsyncApiEdit editor = session.Editor;

        try
        {
            if (editor.User.IsLoggedIn)
            {
                await editor.LogoutAsync(
                    CancellationToken.None).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            Tools.WriteDebug(
                nameof(ClearFailedAuthenticationAsync),
                "Server-side logout failed: " +
                ex.GetType().Name);
        }
        finally
        {
            try
            {
                editor.ResetAuthenticationState();
            }
            catch (Exception ex)
            {
                Tools.WriteDebug(
                    nameof(ClearFailedAuthenticationAsync),
                    "Local authentication reset failed: " +
                    ex.GetType().Name);
            }
        }
    }
}