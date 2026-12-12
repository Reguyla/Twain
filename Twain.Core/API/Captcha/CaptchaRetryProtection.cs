using System;
using System.Collections.Generic;
using System.Globalization;
using Twain.Core.API.Capabilities;

namespace Twain.Core.API.Captcha;

/// <summary>
/// Constructs server-side protection parameters for
/// retrying an edit following CAPTCHA verification.
/// </summary>
/// <remarks>
/// Protection parameters are derived from the original
/// editing context and the capabilities advertised by
/// the target MediaWiki API.
///
/// Missing required capabilities prevent construction
/// of a protected retry request.
/// </remarks>
public static class CaptchaRetryProtection
{
    /// <summary>
    /// Attempts to construct the server-side protection
    /// parameters required for a CAPTCHA retry.
    /// </summary>
    /// <param name="context">
    /// The original editing context.
    /// </param>
    /// <param name="capabilities">
    /// The capabilities advertised by the target API.
    /// </param>
    /// <param name="parameters">
    /// The protection parameters when construction succeeds;
    /// otherwise, null.
    /// </param>
    /// <returns>
    /// True when the required protection parameters can
    /// be constructed; otherwise, false.
    /// </returns>
    public static bool TryCreateParameters(
        CaptchaEditContext context,
        ApiCapabilitiesSnapshot capabilities,
        out IReadOnlyDictionary<string, string>? parameters)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(capabilities);

        parameters = null;

        if (!capabilities.MatchesEndpoint(context.ApiUrl))
        {
            return false;
        }

        if (context.UserId <= 0 ||
            string.IsNullOrWhiteSpace(context.UserName) ||
            string.IsNullOrWhiteSpace(context.StartTimestamp))
        {
            return false;
        }

        if (!capabilities.TryGetModule(
                "main",
                out ApiModuleCapabilities? main) ||
            main is null)
        {
            return false;
        }

        if (!capabilities.TryGetModule(
                "edit",
                out ApiModuleCapabilities? edit) ||
            edit is null)
        {
            return false;
        }

        if (!main.SupportsParameter("assert") ||
            !main.SupportsParameter("assertuser") ||
            !edit.SupportsParameter("starttimestamp"))
        {
            return false;
        }

        Dictionary<string, string> protection =
            new(StringComparer.Ordinal)
            {
                ["assert"] = "user",
                ["assertuser"] = context.UserName,
                ["starttimestamp"] = context.StartTimestamp
            };

        bool existingPage =
            context.PageId > 0 &&
            context.RevisionId > 0;

        bool newPage =
            context.PageId == -1 &&
            context.RevisionId == -1;

        if (existingPage)
        {
            if (string.IsNullOrWhiteSpace(
                    context.BaseTimestamp) ||
                !edit.SupportsParameter("baserevid") ||
                !edit.SupportsParameter("nocreate"))
            {
                return false;
            }

            protection["baserevid"] =
                context.RevisionId.ToString(
                    CultureInfo.InvariantCulture);

            protection["nocreate"] = "1";
        }
        else if (newPage)
        {
            if (!edit.SupportsParameter("createonly"))
            {
                return false;
            }

            protection["createonly"] = "1";
        }
        else
        {
            return false;
        }

        parameters =
            new System.Collections.ObjectModel
                .ReadOnlyDictionary<string, string>(
                    protection);

        return true;
    }
}