using NUnit.Framework;
using System;
using Twain.UI.Captcha.BrowserVerification;

namespace Twain.Tests.UI.Captcha;

/// <summary>
/// Provides regression coverage for shared CAPTCHA
/// browser base URI resolution.
/// </summary>
[TestFixture]
[Category("Captcha")]
public class BrowserVerificationUriResolverTests
{
    /// <summary>
    /// Verifies that valid wiki API URLs resolve to
    /// their corresponding base URIs.
    /// </summary>
    [TestCase(
        "https://en.wikipedia.org/w/api.php",
        "https://en.wikipedia.org/")]
    [TestCase(
        "https://example.org/api.php",
        "https://example.org/")]
    [TestCase(
        "https://example.org/wiki/w/api.php",
        "https://example.org/")]
    [TestCase(
        "https://example.org/w/api.php?action=query",
        "https://example.org/")]
    [TestCase(
        "https://example.org/w/api.php#section",
        "https://example.org/")]
    [TestCase(
        "https://example.org/w/api.php?action=query#section",
        "https://example.org/")]
    [TestCase(
        "https://example.org:8443/w/api.php",
        "https://example.org:8443/")]
    [TestCase(
        "http://example.org:8080/w/api.php",
        "http://example.org:8080/")]
    [TestCase(
        "http://localhost/w/api.php",
        "http://localhost/")]
    [TestCase(
        "https://example.org/",
        "https://example.org/")]
    [TestCase(
        "HTTPS://EXAMPLE.ORG/w/api.php",
        "https://example.org/")]
    [TestCase(
        "http://127.0.0.1:8080/w/api.php",
        "http://127.0.0.1:8080/")]
    public void ResolveBaseUri_ValidApiUrl_ReturnsBaseUri(
        string apiUrl,
        string expectedBaseUri)
    {
        Uri result =
            BrowserVerificationUriResolver.ResolveBaseUri(
                apiUrl);

        Assert.That(
            result.AbsoluteUri,
            Is.EqualTo(expectedBaseUri));
    }

    /// <summary>
    /// Verifies that invalid URLs and unsupported URI
    /// schemes are rejected.
    /// </summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("not-a-url")]
    [TestCase("/w/api.php")]
    [TestCase("example.org/w/api.php")]
    [TestCase("https://")]
    [TestCase("ftp://example.org/w/api.php")]
    [TestCase("file:///C:/wiki/api.php")]
    [TestCase("javascript:alert(1)")]
    [TestCase("data:text/html,example")]
    [TestCase("ws://example.org/w/api.php")]
    [TestCase("wss://example.org/w/api.php")]
    public void ResolveBaseUri_InvalidApiUrl_ThrowsException(
        string? apiUrl)
    {
        InvalidOperationException? exception =
            Assert.Throws<InvalidOperationException>(
                () =>
                {
                    BrowserVerificationUriResolver
                        .ResolveBaseUri(apiUrl!);
                });

        Assert.That(
            exception?.Message,
            Is.EqualTo("The wiki API URL is invalid."));
    }
}