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

    #region CAPTCHA challenge replacement

    private static CaptchaPendingEdit CreatePendingEditForReplacement()
    {
        CaptchaEditContext context = new(
            "https://example.invalid/w/api.php",
            123,
            "ExampleUser",
            Guid.NewGuid(),
            "Sandbox",
            456,
            789,
            "2026-12-10T11:00:00Z",
            "2026-12-10T12:00:00Z");

        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "original-challenge",
                ["question"] = "Original question"
            });

        return new CaptchaPendingEdit(
            context,
            "Modified article text.",
            "Example edit summary",
            true,
            WatchOptions.NoChange,
            "wikitext",
            challenge);
    }

    private static CaptchaChallenge CreateReplacementChallenge(
        string id = "replacement-challenge",
        string type = "question")
    {
        return new CaptchaChallenge(
            new Dictionary<string, string>
            {
                ["type"] = type,
                ["id"] = id
            });
    }

    [Test]
    public void WithChallenge_ReturnsNewPendingEdit()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge replacement =
            CreateReplacementChallenge();

        CaptchaPendingEdit updated =
            original.WithChallenge(replacement);

        Assert.That(updated, Is.Not.SameAs(original));
    }

    [Test]
    public void WithChallenge_PreservesReplacementChallenge()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge replacement =
            CreateReplacementChallenge();

        CaptchaPendingEdit updated =
            original.WithChallenge(replacement);

        Assert.That(
            updated.Challenge,
            Is.SameAs(replacement));
    }

    [Test]
    public void WithChallenge_PreservesOriginalEditingContext()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaPendingEdit updated =
            original.WithChallenge(
                CreateReplacementChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(
                updated.Context,
                Is.SameAs(original.Context));

            Assert.That(
                updated.PageTitle,
                Is.EqualTo(original.PageTitle));
        });
    }

    [Test]
    public void WithChallenge_PreservesAllOriginalSaveParameters()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaPendingEdit updated =
            original.WithChallenge(
                CreateReplacementChallenge());

        Assert.Multiple(() =>
        {
            Assert.That(
                updated.PageText,
                Is.EqualTo(original.PageText));

            Assert.That(
                updated.Summary,
                Is.EqualTo(original.Summary));

            Assert.That(
                updated.Minor,
                Is.EqualTo(original.Minor));

            Assert.That(
                updated.Watch,
                Is.EqualTo(original.Watch));

            Assert.That(
                updated.ContentModel,
                Is.EqualTo(original.ContentModel));
        });
    }

    [Test]
    public void WithChallenge_DoesNotModifyOriginalPendingEdit()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge originalChallenge =
            original.Challenge;

        CaptchaChallenge replacement =
            CreateReplacementChallenge();

        CaptchaPendingEdit updated =
            original.WithChallenge(replacement);

        Assert.Multiple(() =>
        {
            Assert.That(
                original.Challenge,
                Is.SameAs(originalChallenge));

            Assert.That(
                original.Challenge.Id,
                Is.EqualTo("original-challenge"));

            Assert.That(
                updated.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                updated.Challenge,
                Is.Not.SameAs(original.Challenge));
        });
    }

    [Test]
    public void WithChallenge_WithNullChallenge_ThrowsArgumentNullException()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        Assert.Throws<ArgumentNullException>(() =>
            original.WithChallenge(null!));
    }

    [Test]
    public void WithChallenge_WithSameChallenge_ReturnsNewPendingEdit()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaPendingEdit updated =
            original.WithChallenge(original.Challenge);

        Assert.Multiple(() =>
        {
            Assert.That(
                updated,
                Is.Not.SameAs(original));

            Assert.That(
                updated.Challenge,
                Is.SameAs(original.Challenge));

            Assert.That(
                updated.Context,
                Is.SameAs(original.Context));
        });
    }

    [Test]
    public void WithChallenge_WithSameChallengeId_PreservesNewChallengeInstance()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge replacement =
            CreateReplacementChallenge(
                id: original.Challenge.Id);

        CaptchaPendingEdit updated =
            original.WithChallenge(replacement);

        Assert.Multiple(() =>
        {
            Assert.That(
                updated.Challenge.Id,
                Is.EqualTo(original.Challenge.Id));

            Assert.That(
                updated.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                updated.Challenge,
                Is.Not.SameAs(original.Challenge));
        });
    }

    [TestCase("simple")]
    [TestCase("question")]
    [TestCase("image")]
    [TestCase("hcaptcha")]
    [TestCase("turnstile")]
    [TestCase("unknown-provider")]
    public void WithChallenge_AllowsDifferentChallengeTypes(
        string challengeType)
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge replacement =
            CreateReplacementChallenge(
                type: challengeType);

        CaptchaPendingEdit updated =
            original.WithChallenge(replacement);

        Assert.Multiple(() =>
        {
            Assert.That(
                updated.Challenge.Type,
                Is.EqualTo(challengeType));

            Assert.That(
                updated.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                updated.Context,
                Is.SameAs(original.Context));
        });
    }

    [Test]
    public void WithChallenge_RepeatedReplacement_PreservesOriginalEdit()
    {
        CaptchaPendingEdit original =
            CreatePendingEditForReplacement();

        CaptchaChallenge firstChallenge =
            CreateReplacementChallenge("first-replacement");

        CaptchaChallenge secondChallenge =
            CreateReplacementChallenge("second-replacement");

        CaptchaPendingEdit first =
            original.WithChallenge(firstChallenge);

        CaptchaPendingEdit second =
            first.WithChallenge(secondChallenge);

        Assert.Multiple(() =>
        {
            Assert.That(
                original.Challenge.Id,
                Is.EqualTo("original-challenge"));

            Assert.That(
                first.Challenge,
                Is.SameAs(firstChallenge));

            Assert.That(
                second.Challenge,
                Is.SameAs(secondChallenge));

            Assert.That(
                first.Context,
                Is.SameAs(original.Context));

            Assert.That(
                second.Context,
                Is.SameAs(original.Context));

            Assert.That(
                second.PageText,
                Is.EqualTo(original.PageText));

            Assert.That(
                second.Summary,
                Is.EqualTo(original.Summary));

            Assert.That(
                second.Minor,
                Is.EqualTo(original.Minor));

            Assert.That(
                second.Watch,
                Is.EqualTo(original.Watch));

            Assert.That(
                second.ContentModel,
                Is.EqualTo(original.ContentModel));
        });
    }

    #endregion
}