using System;

namespace Twain.Core.API.Captcha;

/// <summary>
/// Validates whether the current API editing context still
/// matches the original context of a pending CAPTCHA edit.
/// </summary>
/// <remarks>
/// Validation is read-only and does not perform network
/// requests, renew authentication, or modify editor state.
/// </remarks>
public static class CaptchaContextValidator
{
    /// <summary>
    /// Validates the current editing context against the
    /// context captured before the original save request.
    /// </summary>
    public static CaptchaContextValidationResult Validate(
        CaptchaEditContext originalContext,
        ApiEdit editor)
    {
        ArgumentNullException.ThrowIfNull(originalContext);
        ArgumentNullException.ThrowIfNull(editor);

        if (!string.Equals(
                originalContext.ApiUrl,
                editor.ApiURL,
                StringComparison.Ordinal))
        {
            return CaptchaContextValidationResult.WikiChanged;
        }

        if (originalContext.AuthenticationSessionId !=
            editor.AuthenticationSessionId)
        {
            return CaptchaContextValidationResult
                .AuthenticationSessionChanged;
        }

        UserInfo user = editor.User;

        if (!user.IsLoggedIn ||
            originalContext.UserId <= 0 ||
            string.IsNullOrWhiteSpace(originalContext.UserName))
        {
            return CaptchaContextValidationResult
                .UserNotAuthenticated;
        }

        if (originalContext.UserId != user.Id)
        {
            return CaptchaContextValidationResult.UserIdChanged;
        }

        if (!string.Equals(
                originalContext.UserName,
                user.Name,
                StringComparison.Ordinal))
        {
            return CaptchaContextValidationResult.UserNameChanged;
        }

        PageInfo page = editor.Page;

        if (page is null ||
            !string.Equals(
                editor.Action,
                "edit",
                StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(page.EditToken))
        {
            return CaptchaContextValidationResult
                .PageNotOpenForEditing;
        }

        if (!string.Equals(
                originalContext.PageTitle,
                page.Title,
                StringComparison.Ordinal))
        {
            return CaptchaContextValidationResult.PageTitleChanged;
        }

        if (originalContext.PageId != page.PageID)
        {
            return CaptchaContextValidationResult.PageIdChanged;
        }

        if (originalContext.RevisionId != page.RevisionID)
        {
            return CaptchaContextValidationResult.RevisionIdChanged;
        }

        if (!string.Equals(
                originalContext.BaseTimestamp,
                page.Timestamp ?? string.Empty,
                StringComparison.Ordinal))
        {
            return CaptchaContextValidationResult
                .BaseTimestampChanged;
        }

        if (!string.Equals(
                originalContext.StartTimestamp,
                page.TokenTimestamp ?? string.Empty,
                StringComparison.Ordinal))
        {
            return CaptchaContextValidationResult
                .StartTimestampChanged;
        }

        if (string.IsNullOrWhiteSpace(
                originalContext.StartTimestamp))
        {
            return CaptchaContextValidationResult
                .InsufficientPageMetadata;
        }

        if (page.Exists)
        {
            if (originalContext.PageId <= 0 ||
                originalContext.RevisionId <= 0 ||
                string.IsNullOrWhiteSpace(
                    originalContext.BaseTimestamp))
            {
                return CaptchaContextValidationResult
                    .InsufficientPageMetadata;
            }
        }
        else
        {
            // A new page must not have an existing page
            // or revision identifier.
            if (originalContext.PageId != -1 ||
                originalContext.RevisionId != -1)
            {
                return CaptchaContextValidationResult
                    .InsufficientPageMetadata;
            }
        }

        return CaptchaContextValidationResult.Valid;
    }
}