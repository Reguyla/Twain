
using System;
using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

[TestFixture]
public class CaptchaPendingEditTests
{
    private static CaptchaChallenge CreateChallenge()
    {
        return new CaptchaChallenge(
            new Dictionary<string, string>
            {
                ["type"] = "hcaptcha",
                ["key"] = "example-site-key",
                ["error"] = "missing-token"
            });
    }

    [Test]
    public void Constructor_PreservesSubmittedEditParameters()
    {
        CaptchaChallenge challenge = CreateChallenge();

        CaptchaPendingEdit pendingEdit = new(
            "Example article",
            "Original submitted article text",
            "Corrected edit summary",
            true,
            WatchOptions.NoChange,
            "wikitext",
            challenge);

        Assert.Multiple(() =>
        {
            Assert.That(pendingEdit.PageTitle,
                Is.EqualTo("Example article"));

            Assert.That(pendingEdit.PageText,
                Is.EqualTo("Original submitted article text"));

            Assert.That(pendingEdit.Summary,
                Is.EqualTo("Corrected edit summary"));

            Assert.That(pendingEdit.Minor,
                Is.True);

            Assert.That(pendingEdit.Watch,
                Is.EqualTo(WatchOptions.NoChange));

            Assert.That(pendingEdit.ContentModel,
                Is.EqualTo("wikitext"));

            Assert.That(pendingEdit.Challenge,
                Is.SameAs(challenge));
        });
    }

    [Test]
    public void Constructor_PreservesExactTextAndSummary()
    {
        const string pageText =
            " First paragraph.\r\n\r\nSecond paragraph.\n ";

        const string summary =
            "/* History */ Corrected links and formatting ";

        CaptchaPendingEdit pendingEdit = new(
            "Example article",
            pageText,
            summary,
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(pendingEdit.PageText,
                Is.EqualTo(pageText));

            Assert.That(pendingEdit.Summary,
                Is.EqualTo(summary));

            Assert.That(pendingEdit.Minor,
                Is.False);
        });
    }

    [Test]
    public void Constructor_PreservesChallengeParameters()
    {
        CaptchaPendingEdit pendingEdit = new(
            "Example article",
            "Article text",
            "Edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(pendingEdit.Challenge.Type,
                Is.EqualTo("hcaptcha"));

            Assert.That(
                pendingEdit.Challenge.GetParameter("key"),
                Is.EqualTo("example-site-key"));

            Assert.That(pendingEdit.Challenge.Error,
                Is.EqualTo("missing-token"));
        });
    }

    [Test]
    public void Constructor_AllowsEmptyPageText()
    {
        CaptchaPendingEdit pendingEdit = new(
            "Example article",
            string.Empty,
            "Edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.That(pendingEdit.PageText, Is.Empty);
    }

    [Test]
    public void Constructor_AllowsEmptySummary()
    {
        CaptchaPendingEdit pendingEdit = new(
            "Example article",
            "Article text",
            string.Empty,
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.That(pendingEdit.Summary, Is.Empty);
    }

    [Test]
    public void Constructor_PreservesAlternativeContentModel()
    {
        const string pageText = "{\"example\":true}";

        CaptchaPendingEdit pendingEdit = new(
            "Example.json",
            pageText,
            "Updated JSON data",
            false,
            WatchOptions.NoChange,
            "json",
            CreateChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(pendingEdit.ContentModel,
                Is.EqualTo("json"));

            Assert.That(pendingEdit.PageText,
                Is.EqualTo(pageText));
        });
    }

    [Test]
    public void Constructor_NullPageTitle_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaPendingEdit(
                null!,
                "Article text",
                "Edit summary",
                false,
                WatchOptions.NoChange,
                "wikitext",
                CreateChallenge()));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Constructor_InvalidPageTitle_ThrowsArgumentException(
        string pageTitle)
    {
        Assert.Throws<ArgumentException>(() =>
            new CaptchaPendingEdit(
                pageTitle,
                "Article text",
                "Edit summary",
                false,
                WatchOptions.NoChange,
                "wikitext",
                CreateChallenge()));
    }

    [Test]
    public void Constructor_NullPageText_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaPendingEdit(
                "Example article",
                null!,
                "Edit summary",
                false,
                WatchOptions.NoChange,
                "wikitext",
                CreateChallenge()));
    }

    [Test]
    public void Constructor_NullSummary_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaPendingEdit(
                "Example article",
                "Article text",
                null!,
                false,
                WatchOptions.NoChange,
                "wikitext",
                CreateChallenge()));
    }

    [Test]
    public void Constructor_NullContentModel_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaPendingEdit(
                "Example article",
                "Article text",
                "Edit summary",
                false,
                WatchOptions.NoChange,
                null!,
                CreateChallenge()));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Constructor_InvalidContentModel_ThrowsArgumentException(
        string contentModel)
    {
        Assert.Throws<ArgumentException>(() =>
            new CaptchaPendingEdit(
                "Example article",
                "Article text",
                "Edit summary",
                false,
                WatchOptions.NoChange,
                contentModel,
                CreateChallenge()));
    }

    [Test]
    public void Constructor_NullChallenge_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaPendingEdit(
                "Example article",
                "Article text",
                "Edit summary",
                false,
                WatchOptions.NoChange,
                "wikitext",
                null!));
    }
}
