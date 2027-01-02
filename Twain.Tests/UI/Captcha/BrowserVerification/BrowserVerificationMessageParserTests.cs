using NUnit.Framework;
using System.Text.Json;
using Twain.UI.Captcha.BrowserVerification;

namespace Twain.Tests.UI.Captcha;

/// <summary>
/// Provides regression coverage for shared CAPTCHA
/// browser message validation and correlation.
/// </summary>
[TestFixture]
[Category("Captcha")]
public class BrowserVerificationMessageParserTests
{
    private const string VerificationId =
        "verification-123";

    /// <summary>
    /// Verifies that correctly correlated messages
    /// return their original message type.
    /// </summary>
    [TestCase("initialized")]
    [TestCase("success")]
    [TestCase("error")]
    [TestCase("expired")]
    [TestCase("initialization-error")]
    [TestCase("unknown")]
    [TestCase("")]
    [TestCase(" ")]
    public void TryGetMessageType_ValidMessage_ReturnsType(
        string expectedMessageType)
    {
        string message = JsonSerializer.Serialize(new
        {
            verificationId = VerificationId,
            type = expectedMessageType
        });

        using JsonDocument document =
            JsonDocument.Parse(message);

        bool result =
            BrowserVerificationMessageParser.TryGetMessageType(
                document.RootElement,
                VerificationId,
                out string? messageType);

        Assert.That(result, Is.True);
        Assert.That(messageType, Is.EqualTo(expectedMessageType));
    }

    /// <summary>
    /// Verifies that messages with invalid root
    /// structures are rejected.
    /// </summary>
    [TestCase("null")]
    [TestCase("true")]
    [TestCase("false")]
    [TestCase("123")]
    [TestCase("\"example\"")]
    [TestCase("[]")]
    [TestCase("{}")]
    public void TryGetMessageType_InvalidRoot_ReturnsFalse(
        string message)
    {
        AssertInvalidMessage(message);
    }

    /// <summary>
    /// Verifies that missing, invalid or unrelated
    /// verification identifiers are rejected.
    /// </summary>
    [TestCase("{\"type\":\"success\"}")]
    [TestCase("{\"verificationId\":null,\"type\":\"success\"}")]
    [TestCase("{\"verificationId\":123,\"type\":\"success\"}")]
    [TestCase("{\"verificationId\":true,\"type\":\"success\"}")]
    [TestCase("{\"verificationId\":[],\"type\":\"success\"}")]
    [TestCase("{\"verificationId\":{},\"type\":\"success\"}")]
    [TestCase("{\"verificationId\":\"\",\"type\":\"success\"}")]
    [TestCase("{\"verificationId\":\"stale\",\"type\":\"success\"}")]
    [TestCase("{\"verificationId\":\"VERIFICATION-123\",\"type\":\"success\"}")]
    public void TryGetMessageType_InvalidVerificationId_ReturnsFalse(
        string message)
    {
        AssertInvalidMessage(message);
    }

    /// <summary>
    /// Verifies that missing or non-string message
    /// types are rejected.
    /// </summary>
    [TestCase("{\"verificationId\":\"verification-123\"}")]
    [TestCase("{\"verificationId\":\"verification-123\",\"type\":null}")]
    [TestCase("{\"verificationId\":\"verification-123\",\"type\":123}")]
    [TestCase("{\"verificationId\":\"verification-123\",\"type\":true}")]
    [TestCase("{\"verificationId\":\"verification-123\",\"type\":false}")]
    [TestCase("{\"verificationId\":\"verification-123\",\"type\":[]}")]
    [TestCase("{\"verificationId\":\"verification-123\",\"type\":{}}")]
    public void TryGetMessageType_InvalidMessageType_ReturnsFalse(
        string message)
    {
        AssertInvalidMessage(message);
    }

    /// <summary>
    /// Verifies that an invalid browser message is rejected
    /// without returning a message type.
    /// </summary>
    private static void AssertInvalidMessage(string message)
    {
        using JsonDocument document =
            JsonDocument.Parse(message);

        bool result =
            BrowserVerificationMessageParser.TryGetMessageType(
                document.RootElement,
                VerificationId,
                out string? messageType);

        Assert.That(result, Is.False);
        Assert.That(messageType, Is.Null);
    }
}