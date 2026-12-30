using NUnit.Framework;
using System;
using System.Collections.Generic;
using Twain.Core.API;
using Twain.Core.API.Captcha;
using Twain.UI.Captcha.BrowserVerification;

namespace Twain.Tests.UI.Captcha;

[TestFixture]
[Category("Captcha")]
public sealed class HCaptchaConfigurationResolverTests
{
    private const string ApiUrl =
        "https://example.invalid/w/api.php";

    private const string SiteKey =
        "example-site-key";

    private const string ChallengeId =
        "challenge-123";

    private const string ScriptUrl =
        "https://js.hcaptcha.com/1/api.js?render=explicit";

    #region Helpers

    private static CaptchaPendingEdit CreatePendingEdit(
        string apiUrl = ApiUrl,
        string type = "hcaptcha",
        string? siteKey = SiteKey,
        string? challengeId = ChallengeId)
    {
        CaptchaEditContext context = new(
            apiUrl,
            123,
            "ExampleUser",
            Guid.NewGuid(),
            "Sandbox",
            456,
            789,
            "2026-12-10T12:00:00Z",
            "2026-12-10T12:05:00Z");

        Dictionary<string, string> parameters = new()
        {
            ["type"] = type
        };

        if (siteKey is not null)
        {
            parameters["key"] = siteKey;
        }

        if (challengeId is not null)
        {
            parameters["id"] = challengeId;
        }

        CaptchaChallenge challenge = new(parameters);

        return new CaptchaPendingEdit(
            context,
            "Modified article text.",
            "Example edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            challenge);
    }

    #endregion

    #region Valid configuration

    [Test]
    public void Resolve_ValidChallenge_ReturnsConfiguration()
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit();

        HCaptchaConfiguration configuration =
            HCaptchaConfigurationResolver.Resolve(
                pendingEdit);

        Assert.Multiple(() =>
        {
            Assert.That(
                configuration.SiteKey,
                Is.EqualTo(SiteKey));

            Assert.That(
                configuration.ScriptUri.AbsoluteUri,
                Is.EqualTo(ScriptUrl));

            Assert.That(
                configuration.ScriptUri.Scheme,
                Is.EqualTo(Uri.UriSchemeHttps));

            Assert.That(
                configuration.ScriptUri.UserInfo,
                Is.Empty);
        });
    }

    [Test]
    public void Resolve_PreservesExactSiteKey()
    {
        const string siteKey =
            "Example-Site-Key-123";

        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit(siteKey: siteKey);

        HCaptchaConfiguration configuration =
            HCaptchaConfigurationResolver.Resolve(
                pendingEdit);

        Assert.That(
            configuration.SiteKey,
            Is.EqualTo(siteKey));
    }

    #endregion

    #region Argument validation

    [Test]
    public void Resolve_NullPendingEdit_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            HCaptchaConfigurationResolver.Resolve(null!));
    }

    #endregion

    #region Provider validation

    [TestCase("simple")]
    [TestCase("question")]
    [TestCase("image")]
    [TestCase("recaptcha")]
    [TestCase("turnstile")]
    [TestCase("custom-provider")]
    [TestCase("")]
    public void Resolve_NonHCaptchaChallenge_ThrowsInvalidOperationException(
        string type)
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit(type: type);

        Assert.That(
            () => HCaptchaConfigurationResolver.Resolve(
                pendingEdit),
            Throws.TypeOf<InvalidOperationException>()
                .With.Message.EqualTo(
                    "The challenge is not an hCaptcha challenge."));
    }

    #endregion

    #region Site key validation

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("   ")]
    [TestCase("\t")]
    public void Resolve_MissingSiteKey_ThrowsInvalidOperationException(
        string? siteKey)
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit(siteKey: siteKey);

        Assert.That(
            () => HCaptchaConfigurationResolver.Resolve(
                pendingEdit),
            Throws.TypeOf<InvalidOperationException>()
                .With.Message.EqualTo(
                    "The hCaptcha challenge does not contain a site key."));
    }

    #endregion

    #region Challenge ID validation

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("   ")]
    [TestCase("\t")]
    public void Resolve_MissingChallengeId_ThrowsInvalidOperationException(
        string? challengeId)
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit(challengeId: challengeId);

        Assert.That(
            () => HCaptchaConfigurationResolver.Resolve(
                pendingEdit),
            Throws.TypeOf<InvalidOperationException>()
                .With.Message.EqualTo(
                    "The hCaptcha challenge does not contain a challenge ID."));
    }

    #endregion

    #region Wikimedia privacy safeguards

    [TestCase("wikipedia.org")]
    [TestCase("wikimedia.org")]
    [TestCase("wikidata.org")]
    [TestCase("wiktionary.org")]
    [TestCase("wikibooks.org")]
    [TestCase("wikiquote.org")]
    [TestCase("wikisource.org")]
    [TestCase("wikinews.org")]
    [TestCase("wikiversity.org")]
    [TestCase("wikivoyage.org")]
    [TestCase("mediawiki.org")]
    [TestCase("wikifunctions.org")]
    [TestCase("wikimediafoundation.org")]
    [TestCase("wmflabs.org")]
    [TestCase("wmcloud.org")]
    public void Resolve_WikimediaDomain_ThrowsNotSupportedException(
        string domain)
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit(
                apiUrl: $"https://{domain}/w/api.php");

        Assert.Throws<NotSupportedException>(() =>
            HCaptchaConfigurationResolver.Resolve(
                pendingEdit));
    }

    [TestCase("en.wikipedia.org")]
    [TestCase("de.wikipedia.org")]
    [TestCase("commons.wikimedia.org")]
    [TestCase("meta.wikimedia.org")]
    [TestCase("www.wikidata.org")]
    [TestCase("www.mediawiki.org")]
    [TestCase("en.m.wikipedia.org")]
    [TestCase("test.wikipedia.org")]
    [TestCase("example.wmcloud.org")]
    [TestCase("example.wmflabs.org")]
    public void Resolve_WikimediaSubdomain_ThrowsNotSupportedException(
        string host)
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit(
                apiUrl: $"https://{host}/w/api.php");

        Assert.Throws<NotSupportedException>(() =>
            HCaptchaConfigurationResolver.Resolve(
                pendingEdit));
    }

    [TestCase("EN.WIKIPEDIA.ORG")]
    [TestCase("En.Wikipedia.Org")]
    [TestCase("COMMONS.WIKIMEDIA.ORG")]
    public void Resolve_WikimediaHostWithDifferentCasing_ThrowsNotSupportedException(
        string host)
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit(
                apiUrl: $"https://{host}/w/api.php");

        Assert.Throws<NotSupportedException>(() =>
            HCaptchaConfigurationResolver.Resolve(
                pendingEdit));
    }

    [TestCase("wikipedia.org.")]
    [TestCase("en.wikipedia.org.")]
    [TestCase("commons.wikimedia.org.")]
    public void Resolve_WikimediaHostWithTrailingDot_ThrowsNotSupportedException(
        string host)
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit(
                apiUrl: $"https://{host}/w/api.php");

        Assert.Throws<NotSupportedException>(() =>
            HCaptchaConfigurationResolver.Resolve(
                pendingEdit));
    }

    [Test]
    public void Resolve_WikimediaChallenge_ReportsPrivacyRequirement()
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit(
                apiUrl: "https://en.wikipedia.org/w/api.php");

        Assert.That(
            () => HCaptchaConfigurationResolver.Resolve(
                pendingEdit),
            Throws.TypeOf<NotSupportedException>()
                .With.Message.Contains("privacy proxy"));
    }

    #endregion

    #region Non-Wikimedia compatibility

    [TestCase("example.invalid")]
    [TestCase("example.miraheze.org")]
    [TestCase("example.fandom.com")]
    [TestCase("notwikipedia.org")]
    [TestCase("notwikimedia.org")]
    [TestCase("wikipedia.org.example.invalid")]
    [TestCase("wikimedia.org.example.invalid")]
    [TestCase("mediawiki.example.invalid")]
    public void Resolve_NonWikimediaHost_ReturnsConfiguration(
        string host)
    {
        CaptchaPendingEdit pendingEdit =
            CreatePendingEdit(
                apiUrl: $"https://{host}/w/api.php");

        HCaptchaConfiguration configuration =
            HCaptchaConfigurationResolver.Resolve(
                pendingEdit);

        Assert.Multiple(() =>
        {
            Assert.That(
                configuration.SiteKey,
                Is.EqualTo(SiteKey));

            Assert.That(
                configuration.ScriptUri.AbsoluteUri,
                Is.EqualTo(ScriptUrl));
        });
    }

    #endregion
}