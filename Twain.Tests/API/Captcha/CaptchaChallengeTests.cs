
using NUnit.Framework;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

[TestFixture]
public class CaptchaChallengeTests
{
    [Test]
    public void Constructor_PreservesChallengeParameters()
    {
        Dictionary<string, string> parameters = new()
        {
            ["type"] = "hcaptcha",
            ["mime"] = "application/javascript",
            ["key"] = "example-site-key",
            ["error"] = "missing-token"
        };

        CaptchaChallenge challenge = new(parameters);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type, Is.EqualTo("hcaptcha"));
            Assert.That(challenge.MimeType,
                Is.EqualTo("application/javascript"));
            Assert.That(challenge.Error,
                Is.EqualTo("missing-token"));
            Assert.That(challenge.GetParameter("key"),
                Is.EqualTo("example-site-key"));
            Assert.That(challenge.Parameters.Count, Is.EqualTo(4));
        });
    }

    [Test]
    public void Constructor_PreservesTraditionalCaptchaParameters()
    {
        Dictionary<string, string> parameters = new()
        {
            ["type"] = "image",
            ["mime"] = "image/png",
            ["id"] = "12345",
            ["url"] = "/captcha/example.png"
        };

        CaptchaChallenge challenge = new(parameters);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type, Is.EqualTo("image"));
            Assert.That(challenge.MimeType, Is.EqualTo("image/png"));
            Assert.That(challenge.Id, Is.EqualTo("12345"));
            Assert.That(challenge.GetParameter("url"),
                Is.EqualTo("/captcha/example.png"));
        });
    }

    [Test]
    public void Constructor_PreservesUnknownCaptchaType()
    {
        Dictionary<string, string> parameters = new()
        {
            ["type"] = "custom-provider",
            ["custom-field"] = "custom-value"
        };

        CaptchaChallenge challenge = new(parameters);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type,
                Is.EqualTo("custom-provider"));
            Assert.That(challenge.GetParameter("custom-field"),
                Is.EqualTo("custom-value"));
        });
    }

    [Test]
    public void Constructor_MissingParameters_ReturnsEmptyStrings()
    {
        CaptchaChallenge challenge =
            new(new Dictionary<string, string>());

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type, Is.Empty);
            Assert.That(challenge.MimeType, Is.Empty);
            Assert.That(challenge.Id, Is.Empty);
            Assert.That(challenge.Error, Is.Empty);
            Assert.That(challenge.GetParameter("unknown"), Is.Empty);
        });
    }

    [Test]
    public void Constructor_CopiesOriginalParameters()
    {
        Dictionary<string, string> parameters = new()
        {
            ["type"] = "hcaptcha"
        };

        CaptchaChallenge challenge = new(parameters);

        parameters["type"] = "modified";
        parameters["new-field"] = "new-value";

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type, Is.EqualTo("hcaptcha"));
            Assert.That(challenge.GetParameter("type"),
                Is.EqualTo("hcaptcha"));
            Assert.That(challenge.GetParameter("new-field"), Is.Empty);
            Assert.That(challenge.Parameters.Count, Is.EqualTo(1));
        });
    }

    [Test]
    public void Constructor_NullParameters_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaChallenge(null!));
    }
}
