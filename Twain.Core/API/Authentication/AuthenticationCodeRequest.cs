using System;

namespace Twain.Core.API.Authentication;

/// <summary>
/// Describes a request for an authentication verification code
/// required to continue a login operation.
/// </summary>
/// <param name="Prompt">
/// Instructions describing the requested verification code.
/// </param>
/// <param name="Title">
/// The title displayed when requesting the code.
/// </param>
/// <param name="DefaultResponse">
/// The initial response displayed to the user.
/// </param>
/// <param name="ValidateCode">
/// An optional validation function that returns an error message
/// for an invalid code, or null when the code is valid.
/// </param>
public sealed record AuthenticationCodeRequest(
    string Prompt,
    string Title,
    string DefaultResponse = "",
    Func<string, string?>? ValidateCode = null);