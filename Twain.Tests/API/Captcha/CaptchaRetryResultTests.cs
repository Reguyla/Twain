using System;
using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

[TestFixture]
[Category("Captcha")]
public sealed class CaptchaRetryResultTests
{
    #region Test helpers

    private static CaptchaChallenge CreateChallenge()
    {
        return new CaptchaChallenge(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "replacement-challenge-id",
                ["question"] = "Example verification question"
            });
    }

    #endregion

    #region Standard retry outcomes

    [TestCase(CaptchaRetryStatus.Saved)]
    [TestCase(CaptchaRetryStatus.NoPendingEdit)]
    [TestCase(CaptchaRetryStatus.AlreadyInProgress)]
    [TestCase(CaptchaRetryStatus.ChallengeMismatch)]
    [TestCase(CaptchaRetryStatus.Cancelled)]
    [TestCase(CaptchaRetryStatus.Failed)]
    public void StandardOutcome_ReturnsExpectedResult(
        CaptchaRetryStatus status)
    {
        CaptchaRetryResult result = status switch
        {
            CaptchaRetryStatus.Saved =>
                CaptchaRetryResult.Saved(),

            CaptchaRetryStatus.NoPendingEdit =>
                CaptchaRetryResult.NoPendingEdit(),

            CaptchaRetryStatus.AlreadyInProgress =>
                CaptchaRetryResult.AlreadyInProgress(),

            CaptchaRetryStatus.ChallengeMismatch =>
                CaptchaRetryResult.ChallengeMismatch(),

            CaptchaRetryStatus.Cancelled =>
                CaptchaRetryResult.Cancelled(),

            CaptchaRetryStatus.Failed =>
                CaptchaRetryResult.Failed(),

            _ => throw new ArgumentOutOfRangeException(
                nameof(status))
        };

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(status));

            Assert.That(
                result.IsSaved,
                Is.EqualTo(status == CaptchaRetryStatus.Saved));

            Assert.That(
                result.RequiresVerification,
                Is.False);

            Assert.That(
                result.ValidationResult,
                Is.Null);

            Assert.That(
                result.ReplacementChallenge,
                Is.Null);

            Assert.That(
                result.HasReplacementChallenge,
                Is.False);
        });
    }

    #endregion

    #region Invalid editing context

    [TestCase(CaptchaContextValidationResult.WikiChanged)]
    [TestCase(CaptchaContextValidationResult.AuthenticationSessionChanged)]
    [TestCase(CaptchaContextValidationResult.UserNotAuthenticated)]
    [TestCase(CaptchaContextValidationResult.UserIdChanged)]
    [TestCase(CaptchaContextValidationResult.UserNameChanged)]
    [TestCase(CaptchaContextValidationResult.PageTitleChanged)]
    [TestCase(CaptchaContextValidationResult.PageIdChanged)]
    [TestCase(CaptchaContextValidationResult.RevisionIdChanged)]
    [TestCase(CaptchaContextValidationResult.BaseTimestampChanged)]
    [TestCase(CaptchaContextValidationResult.StartTimestampChanged)]
    [TestCase(CaptchaContextValidationResult.PageNotOpenForEditing)]
    [TestCase(CaptchaContextValidationResult.InsufficientPageMetadata)]
    public void InvalidContext_PreservesValidationFailure(
        CaptchaContextValidationResult validationResult)
    {
        CaptchaRetryResult result =
            CaptchaRetryResult.InvalidContext(
                validationResult);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(CaptchaRetryStatus.InvalidContext));

            Assert.That(
                result.ValidationResult,
                Is.EqualTo(validationResult));

            Assert.That(result.IsSaved, Is.False);

            Assert.That(
                result.RequiresVerification,
                Is.False);

            Assert.That(
                result.ReplacementChallenge,
                Is.Null);

            Assert.That(
                result.HasReplacementChallenge,
                Is.False);
        });
    }

    [Test]
    public void InvalidContext_WithValidContext_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CaptchaRetryResult.InvalidContext(
                CaptchaContextValidationResult.Valid));
    }

    [TestCase(-1)]
    [TestCase(999)]
    [TestCase(int.MaxValue)]
    public void InvalidContext_WithUndefinedValidationResult_ThrowsArgumentOutOfRangeException(
        int validationResult)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CaptchaRetryResult.InvalidContext(
                (CaptchaContextValidationResult)validationResult));
    }

    #endregion

    #region Replacement CAPTCHA challenges

    [Test]
    public void VerificationRequired_WithReplacementChallenge_PreservesChallenge()
    {
        CaptchaChallenge challenge =
            CreateChallenge();

        CaptchaRetryResult result =
            CaptchaRetryResult.VerificationRequired(
                challenge);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    CaptchaRetryStatus.VerificationRequired));

            Assert.That(result.IsSaved, Is.False);

            Assert.That(
                result.RequiresVerification,
                Is.True);

            Assert.That(
                result.HasReplacementChallenge,
                Is.True);

            Assert.That(
                result.ReplacementChallenge,
                Is.SameAs(challenge));

            Assert.That(
                result.ValidationResult,
                Is.Null);
        });
    }

    [Test]
    public void VerificationRequired_WithoutReplacementChallenge_ReturnsValidResult()
    {
        CaptchaRetryResult result =
            CaptchaRetryResult.VerificationRequired();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    CaptchaRetryStatus.VerificationRequired));

            Assert.That(result.IsSaved, Is.False);

            Assert.That(
                result.RequiresVerification,
                Is.True);

            Assert.That(
                result.HasReplacementChallenge,
                Is.False);

            Assert.That(
                result.ReplacementChallenge,
                Is.Null);

            Assert.That(
                result.ValidationResult,
                Is.Null);
        });
    }

    [Test]
    public void VerificationRequired_WithExplicitNullChallenge_ReturnsValidResult()
    {
        CaptchaRetryResult result =
            CaptchaRetryResult.VerificationRequired(null!);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    CaptchaRetryStatus.VerificationRequired));

            Assert.That(
                result.RequiresVerification,
                Is.True);

            Assert.That(
                result.HasReplacementChallenge,
                Is.False);

            Assert.That(
                result.ReplacementChallenge,
                Is.Null);
        });
    }

    [Test]
    public void VerificationRequired_PreservesReplacementChallengeParameters()
    {
        CaptchaChallenge challenge =
            CreateChallenge();

        CaptchaRetryResult result =
            CaptchaRetryResult.VerificationRequired(
                challenge);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.ReplacementChallenge.Type,
                Is.EqualTo("question"));

            Assert.That(
                result.ReplacementChallenge.Id,
                Is.EqualTo("replacement-challenge-id"));

            Assert.That(
                result.ReplacementChallenge.Parameters["question"],
                Is.EqualTo("Example verification question"));
        });
    }

    #endregion

    #region Result independence

    [Test]
    public void SeparateResults_DoNotShareOutcomeState()
    {
        CaptchaChallenge challenge =
            CreateChallenge();

        CaptchaRetryResult verificationResult =
            CaptchaRetryResult.VerificationRequired(
                challenge);

        CaptchaRetryResult savedResult =
            CaptchaRetryResult.Saved();

        CaptchaRetryResult invalidResult =
            CaptchaRetryResult.InvalidContext(
                CaptchaContextValidationResult.WikiChanged);

        Assert.Multiple(() =>
        {
            Assert.That(
                verificationResult.RequiresVerification,
                Is.True);

            Assert.That(
                verificationResult.ReplacementChallenge,
                Is.SameAs(challenge));

            Assert.That(
                verificationResult.ValidationResult,
                Is.Null);

            Assert.That(savedResult.IsSaved, Is.True);

            Assert.That(
                savedResult.ReplacementChallenge,
                Is.Null);

            Assert.That(
                savedResult.ValidationResult,
                Is.Null);

            Assert.That(
                invalidResult.ValidationResult,
                Is.EqualTo(
                    CaptchaContextValidationResult.WikiChanged));

            Assert.That(
                invalidResult.ReplacementChallenge,
                Is.Null);

            Assert.That(invalidResult.IsSaved, Is.False);
        });
    }

    #endregion
}