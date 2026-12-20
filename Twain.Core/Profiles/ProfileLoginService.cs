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
    public static async Task<LoginResult> LoginAsync(
        Session session,
        string username,
        string password,
        string loginDomain,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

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
                await Task.Run(
                    session.Update,
                    cancellationToken).ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();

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
            session.RequireUpdate();
            throw;
        }
        catch (UriChangedException ex)
        {
            return new LoginResult(
                LoginStatus.UriChanged,
                ex.Message,
                ex.Header);
        }
        catch (LoginException ex)
        {
            return new LoginResult(
                LoginStatus.LoginFailed,
                ex.Message,
                "Login failed");
        }
    }
}