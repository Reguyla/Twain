using System;
using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

[TestFixture]
[Category("Captcha")]
public class CaptchaPendingEditTests
{
    #region Helpers

    private static CaptchaEditContext CreateContext(
        string pageTitle = "Example article")
    {
        return new CaptchaEditContext(
            "https://example.invalid/w/api.php",
            123,
            "ExampleUser",
            Guid.NewGuid(),
            pageTitle,
            456,
            789,
            "2026-12-10T12:00:00Z",
            "2026-12-10T12:05:00Z");
    }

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

    #endregion

    #region Submitted edit parameters

    [Test]
    public void Constructor_PreservesSubmittedEditParameters()
    {
        CaptchaEditContext context = CreateContext();
        CaptchaChallenge challenge = CreateChallenge();

        CaptchaPendingEdit pendingEdit = new(
            context,
            "Original submitted article text",
            "Corrected edit summary",
            true,
            WatchOptions.NoChange,
            "wikitext",
            challenge);

        Assert.Multiple(() =>
        {
            Assert.That(pendingEdit.Context,
                Is.SameAs(context));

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
            CreateContext(),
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
    public void Constructor_AllowsEmptyPageText()
    {
        CaptchaPendingEdit pendingEdit = new(
            CreateContext(),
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
            CreateContext(),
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
            CreateContext("Example.json"),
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

            Assert.That(pendingEdit.PageTitle,
                Is.EqualTo("Example.json"));
        });
    }

    #endregion

    #region Editing context preservation

    [Test]
    public void Constructor_PreservesOriginalContextInstance()
    {
        CaptchaEditContext context = CreateContext();

        CaptchaPendingEdit pendingEdit = new(
            context,
            "Article text",
            "Edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.That(
            pendingEdit.Context,
            Is.SameAs(context));
    }

    [Test]
    public void Constructor_PreservesOriginalContextMetadata()
    {
        CaptchaEditContext context = CreateContext();

        CaptchaPendingEdit pendingEdit = new(
            context,
            "Article text",
            "Edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(
                pendingEdit.Context.ApiUrl,
                Is.EqualTo(context.ApiUrl));

            Assert.That(
                pendingEdit.Context.UserId,
                Is.EqualTo(context.UserId));

            Assert.That(
                pendingEdit.Context.UserName,
                Is.EqualTo(context.UserName));

            Assert.That(
                pendingEdit.Context.AuthenticationSessionId,
                Is.EqualTo(context.AuthenticationSessionId));

            Assert.That(
                pendingEdit.Context.PageTitle,
                Is.EqualTo(context.PageTitle));

            Assert.That(
                pendingEdit.Context.PageId,
                Is.EqualTo(context.PageId));

            Assert.That(
                pendingEdit.Context.RevisionId,
                Is.EqualTo(context.RevisionId));

            Assert.That(
                pendingEdit.Context.BaseTimestamp,
                Is.EqualTo(context.BaseTimestamp));

            Assert.That(
                pendingEdit.Context.StartTimestamp,
                Is.EqualTo(context.StartTimestamp));
        });
    }

    [TestCase("Example article")]
    [TestCase("User:ExampleUser/Sandbox")]
    [TestCase("Template:Example")]
    [TestCase("Example.json")]
    public void PageTitle_ReturnsOriginalContextPageTitle(
        string pageTitle)
    {
        CaptchaEditContext context =
            CreateContext(pageTitle);

        CaptchaPendingEdit pendingEdit = new(
            context,
            "Article text",
            "Edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            CreateChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(
                pendingEdit.PageTitle,
                Is.EqualTo(pageTitle));

            Assert.That(
                pendingEdit.PageTitle,
                Is.EqualTo(pendingEdit.Context.PageTitle));
        });
    }

    #endregion

    #region CAPTCHA challenge preservation

    [Test]
    public void Constructor_PreservesChallengeParameters()
    {
        CaptchaPendingEdit pendingEdit = new(
            CreateContext(),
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

    #endregion

    #region Argument validation

    [Test]
    public void Constructor_NullContext_ThrowsArgumentNullException()
    {
        ArgumentNullException exception =
            Assert.Throws<ArgumentNullException>(() =>
                new CaptchaPendingEdit(
                    null!,
                    "Article text",
                    "Edit summary",
                    false,
                    WatchOptions.NoChange,
                    "wikitext",
                    CreateChallenge()));

        Assert.That(
            exception.ParamName,
            Is.EqualTo("context"));
    }

    [Test]
    public void Constructor_NullPageText_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CaptchaPendingEdit(
                CreateContext(),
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
                CreateContext(),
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
                CreateContext(),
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
                CreateContext(),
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
                CreateContext(),
                "Article text",
                "Edit summary",
                false,
                WatchOptions.NoChange,
                "wikitext",
                null!));
    }

    #endregion
}