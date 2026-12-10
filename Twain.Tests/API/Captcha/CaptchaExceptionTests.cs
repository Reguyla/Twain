
using System;
using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

[TestFixture]
public class CaptchaExceptionTests
{
    [Test]
    public void Constructor_WithoutChallenge_PreservesLegacyBehavior()
    {
        ApiEdit editor = new("https://example.org/w/");

        CaptchaException exception = new(editor);

        Assert.Multiple(() =>
        {
            Assert.That(exception.Editor, Is.SameAs(editor));
            Assert.That(exception.Message, Is.EqualTo("Captcha required"));
            Assert.That(exception.HasChallenge, Is.False);
            Assert.That(exception.Challenge, Is.Null);
        });
    }

    [Test]
    public void Constructor_WithChallenge_PreservesChallenge()
    {
        ApiEdit editor = new("https://example.org/w/");

        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "hcaptcha",
                ["key"] = "example-site-key",
                ["error"] = "missing-token"
            });

        CaptchaException exception = new(editor, challenge);

        Assert.Multiple(() =>
        {
            Assert.That(exception.Editor, Is.SameAs(editor));
            Assert.That(exception.HasChallenge, Is.True);
            Assert.That(exception.Challenge, Is.SameAs(challenge));
            Assert.That(exception.Challenge.Type, Is.EqualTo("hcaptcha"));
            Assert.That(exception.Challenge.GetParameter("key"),
                Is.EqualTo("example-site-key"));
        });
    }

    [Test]
    public void Constructor_NullChallenge_ThrowsArgumentNullException()
    {
        ApiEdit editor = new("https://example.org/w/");

        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaException(editor, null!));
    }

    [Test]
    public void DiagnosticInformation_DoesNotExposeChallengeParameters()
    {
        ApiEdit editor = new("https://example.org/w/");

        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "hcaptcha",
                ["key"] = "example-site-key",
                ["id"] = "example-challenge-id"
            });

        CaptchaException exception = new(editor, challenge);

        Assert.Multiple(() =>
        {
            Assert.That(exception.Message,
                Is.EqualTo("Captcha required"));

            Assert.That(exception.ToString(),
                Does.Not.Contain("example-site-key"));

            Assert.That(exception.ToString(),
                Does.Not.Contain("example-challenge-id"));

            Assert.That(exception.GetExtraSpecificInformation(),
                Is.Empty);
        });
    }
}
