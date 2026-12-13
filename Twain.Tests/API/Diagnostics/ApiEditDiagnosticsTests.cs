using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API;

namespace Twain.Tests.API.Diagnostics;

/// <summary>
/// Verifies that API request diagnostics redact sensitive
/// information without modifying the original request.
/// </summary>
[TestFixture]
[Category("ApiEdit")]
[Category("Diagnostics")]
public sealed class ApiEditDiagnosticsTests
{
    private const string SensitiveValue =
        "example-sensitive-value";

    private const string RedactedValue =
        "<redacted>";

    #region Sensitive parameter redaction

    /// <summary>
    /// Verifies that authentication credentials and CAPTCHA
    /// verification parameters are removed from diagnostics.
    /// </summary>
    [TestCase("password")]
    [TestCase("lgpassword")]
    [TestCase("Password")]
    [TestCase("token")]
    [TestCase("lgtoken")]
    [TestCase("logintoken")]
    [TestCase("csrftoken")]
    [TestCase("TOKEN")]
    [TestCase("captchaid")]
    [TestCase("captchaword")]
    [TestCase("captchatoken")]
    [TestCase("captcharesponse")]
    [TestCase("h-captcha-response")]
    [TestCase("CaptchaId")]
    [TestCase("CAPTCHAWORD")]
    public void CreateSafeDiagnosticCopy_RedactsSensitiveParameter(
        string parameterName)
    {
        Dictionary<string, string> parameters = new()
        {
            [parameterName] = SensitiveValue
        };

        Dictionary<string, string> result =
            ApiEdit.CreateSafeDiagnosticCopy(parameters);

        Assert.Multiple(() =>
        {
            Assert.That(
                result[parameterName],
                Is.EqualTo(RedactedValue));

            Assert.That(
                parameters[parameterName],
                Is.EqualTo(SensitiveValue));
        });
    }

    #endregion

    #region Ordinary parameter preservation

    /// <summary>
    /// Verifies that ordinary API parameters retain their
    /// original values in diagnostic copies.
    /// </summary>
    [TestCase("action", "edit")]
    [TestCase("title", "Sandbox")]
    [TestCase("text", "Example article text.")]
    [TestCase("summary", "Example edit summary")]
    [TestCase("contentmodel", "wikitext")]
    [TestCase("watchlist", "nochange")]
    [TestCase("minor", "")]
    [TestCase("basetimestamp", "2026-12-10T12:00:00Z")]
    public void CreateSafeDiagnosticCopy_PreservesOrdinaryParameter(
        string parameterName,
        string parameterValue)
    {
        Dictionary<string, string> parameters = new()
        {
            [parameterName] = parameterValue
        };

        Dictionary<string, string> result =
            ApiEdit.CreateSafeDiagnosticCopy(parameters);

        Assert.That(
            result[parameterName],
            Is.EqualTo(parameterValue));
    }

    #endregion

    #region Request dictionary preservation

    /// <summary>
    /// Verifies that redaction does not modify the original
    /// request parameters submitted to the wiki.
    /// </summary>
    [Test]
    public void CreateSafeDiagnosticCopy_DoesNotModifyOriginalRequest()
    {
        Dictionary<string, string> parameters = new()
        {
            ["text"] = "Example article text.",
            ["summary"] = "Example edit summary",
            ["token"] = "example-edit-token",
            ["captchaid"] = "example-captcha-id",
            ["captchaword"] = "example-captcha-answer"
        };

        Dictionary<string, string> result =
            ApiEdit.CreateSafeDiagnosticCopy(parameters);

        Assert.Multiple(() =>
        {
            Assert.That(
                result,
                Is.Not.SameAs(parameters));

            Assert.That(
                result.Count,
                Is.EqualTo(parameters.Count));

            Assert.That(
                result["text"],
                Is.EqualTo(parameters["text"]));

            Assert.That(
                result["summary"],
                Is.EqualTo(parameters["summary"]));

            Assert.That(
                result["token"],
                Is.EqualTo(RedactedValue));

            Assert.That(
                result["captchaid"],
                Is.EqualTo(RedactedValue));

            Assert.That(
                result["captchaword"],
                Is.EqualTo(RedactedValue));

            Assert.That(
                parameters["token"],
                Is.EqualTo("example-edit-token"));

            Assert.That(
                parameters["captchaid"],
                Is.EqualTo("example-captcha-id"));

            Assert.That(
                parameters["captchaword"],
                Is.EqualTo("example-captcha-answer"));
        });
    }

    /// <summary>
    /// Verifies that modifying the diagnostic copy does not
    /// modify the original request dictionary.
    /// </summary>
    [Test]
    public void CreateSafeDiagnosticCopy_ReturnsIndependentDictionary()
    {
        Dictionary<string, string> parameters = new()
        {
            ["summary"] = "Original summary"
        };

        Dictionary<string, string> result =
            ApiEdit.CreateSafeDiagnosticCopy(parameters);

        result["summary"] = "Modified summary";

        Assert.That(
            parameters["summary"],
            Is.EqualTo("Original summary"));
    }

    #endregion

    #region Empty and null parameters

    [Test]
    public void CreateSafeDiagnosticCopy_WhenParametersAreEmpty_ReturnsEmpty()
    {
        Dictionary<string, string> parameters = new();

        Dictionary<string, string> result =
            ApiEdit.CreateSafeDiagnosticCopy(parameters);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void CreateSafeDiagnosticCopy_WhenParametersAreNull_ReturnsEmpty()
    {
        Dictionary<string, string> result =
            ApiEdit.CreateSafeDiagnosticCopy(null);

        Assert.That(result, Is.Empty);
    }

    #endregion
}