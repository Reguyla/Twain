using System;
using System.Text.Json;

namespace Twain.UI.Captcha.BrowserVerification;

/// <summary>
/// Provides shared parsing and correlation of messages
/// received from CAPTCHA verification browsers.
/// </summary>
internal static class BrowserVerificationMessageParser
{
    /// <summary>
    /// Validates a browser message and extracts its message type
    /// when it belongs to the current verification operation.
    /// </summary>
    /// <param name="root">
    /// The root element of the browser message.
    /// </param>
    /// <param name="verificationId">
    /// The identifier of the current verification operation.
    /// </param>
    /// <param name="messageType">
    /// The message type when validation succeeds.
    /// </param>
    /// <returns>
    /// True when the message has a valid structure and
    /// matches the current verification operation.
    /// </returns>
    internal static bool TryGetMessageType(
        JsonElement root,
        string verificationId,
        out string? messageType)
    {
        messageType = null;

        if (root.ValueKind != JsonValueKind.Object)
            return false;

        if (!root.TryGetProperty(
                "verificationId",
                out JsonElement verificationElement) ||
            verificationElement.ValueKind != JsonValueKind.String ||
            !string.Equals(
                verificationElement.GetString(),
                verificationId,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (!root.TryGetProperty(
                "type",
                out JsonElement typeElement) ||
            typeElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        messageType = typeElement.GetString();

        return true;
    }
}