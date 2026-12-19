using System.Threading;
using System.Threading.Tasks;

namespace Twain.Core.API.Authentication;

/// <summary>
/// Provides authentication verification codes without requiring
/// a dependency on a particular user interface framework.
/// </summary>
public interface IAuthenticationCodeProvider
{
    /// <summary>
    /// Requests a verification code required to continue authentication.
    /// </summary>
    /// <param name="request">
    /// The authentication code request.
    /// </param>
    /// <param name="cancellationToken">
    /// The token used to cancel the request.
    /// </param>
    /// <returns>
    /// The supplied verification code, or null if the request
    /// was dismissed without providing a code.
    /// </returns>
    /// <remarks>
    /// Implementations that display a user interface must marshal
    /// the request to the appropriate UI thread.
    ///
    /// Callers using a synchronous authentication pipeline must
    /// execute that pipeline on a background thread when the
    /// provider requires interaction with the UI thread.
    ///
    /// Implementations should honor cancellation while waiting
    /// for the user to supply a verification code.
    /// </remarks>
    Task<string?> RequestCodeAsync(
        AuthenticationCodeRequest request,
        CancellationToken cancellationToken = default);
}