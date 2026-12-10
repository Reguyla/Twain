using System;
using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

/// <summary>
/// Verifies CAPTCHA response construction, validation,
/// immutability and protection of sensitive verification data.
/// </summary>
[TestFixture]
[Category("Captcha")]
public sealed class CaptchaResponseTests
{
    #region Test helpers

    private static CaptchaChallenge CreateChallenge(
        string type = "hcaptcha")
    {
        return new CaptchaChallenge(
            new Dictionary<string, string>
            {
                ["type"] = type,
                ["id"] = "example-challenge-id"
            });
    }

    #endregion

    #region Response construction

    [Test]
    public void Constructor_PreservesAssociatedChallenge()
    {
        CaptchaChallenge challenge = CreateChallenge();

        CaptchaResponse response = new(
            challenge,
            new Dictionary<string, string>
            {
                ["captchaword"] = "example-response"
            });

        Assert.That(
            response.Challenge,
            Is.SameAs(challenge));
    }

    [TestCase("captchaid", "example-id")]
    [TestCase("captchaword", "example-answer")]
    [TestCase("wgConfirmEditForceShowCaptcha", "1")]
    public void Constructor_PreservesSupportedParameter(
        string parameterName,
        string parameterValue)
    {
        CaptchaResponse response = new(
            CreateChallenge(),
            new Dictionary<string, string>
            {
                [parameterName] = parameterValue
            });

        Assert.That(
            response.Parameters[parameterName],
            Is.EqualTo(parameterValue));
    }

    [Test]
    public void Constructor_PreservesMultipleParameters()
    {
        CaptchaResponse response = new(
            CreateChallenge(),
            new Dictionary<string, string>
            {
                ["captchaid"] = "example-id",
                ["captchaword"] = "example-answer"
            });

        Assert.Multiple(() =>
        {
            Assert.That(
                response.Parameters.Count,
                Is.EqualTo(2));

            Assert.That(
                response.Parameters["captchaid"],
                Is.EqualTo("example-id"));

            Assert.That(
                response.Parameters["captchaword"],
                Is.EqualTo("example-answer"));
        });
    }

    [Test]
    public void Constructor_PreservesExactParameterValue()
    {
        const string answer = " Example Answer ";

        CaptchaResponse response = new(
            CreateChallenge(),
            new Dictionary<string, string>
            {
                ["captchaword"] = answer
            });

        Assert.That(
            response.Parameters["captchaword"],
            Is.EqualTo(answer));
    }

    #endregion

    #region Immutability

    [Test]
    public void Constructor_CopiesOriginalParameters()
    {
        Dictionary<string, string> parameters = new()
        {
            ["captchaid"] = "original-id",
            ["captchaword"] = "original-answer"
        };

        CaptchaResponse response = new(
            CreateChallenge(),
            parameters);

        parameters["captchaid"] = "modified-id";
        parameters["captchaword"] = "modified-answer";
        parameters.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(
                response.Parameters.Count,
                Is.EqualTo(2));

            Assert.That(
                response.Parameters["captchaid"],
                Is.EqualTo("original-id"));

            Assert.That(
                response.Parameters["captchaword"],
                Is.EqualTo("original-answer"));
        });
    }

    [Test]
    public void Parameters_CannotBeModified()
    {
        CaptchaResponse response = new(
            CreateChallenge(),
            new Dictionary<string, string>
            {
                ["captchaword"] = "original-answer"
            });

        IDictionary<string, string> parameters =
            (IDictionary<string, string>)response.Parameters;

        Assert.That(
            () => parameters["captchaword"] = "modified-answer",
            Throws.TypeOf<NotSupportedException>());

        Assert.That(
            response.Parameters["captchaword"],
            Is.EqualTo("original-answer"));
    }

    #endregion

    #region Parameter validation

    [Test]
    public void Constructor_WhenChallengeIsNull_Throws()
    {
        Assert.That(
            () => new CaptchaResponse(
                null,
                new Dictionary<string, string>
                {
                    ["captchaword"] = "example-answer"
                }),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void Constructor_WhenParametersAreNull_Throws()
    {
        Assert.That(
            () => new CaptchaResponse(
                CreateChallenge(),
                null),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void Constructor_WhenParametersAreEmpty_Throws()
    {
        Assert.That(
            () => new CaptchaResponse(
                CreateChallenge(),
                new Dictionary<string, string>()),
            Throws.TypeOf<ArgumentException>());
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("   ")]
    public void Constructor_WhenParameterNameIsEmpty_Throws(
        string parameterName)
    {
        Assert.That(
            () => new CaptchaResponse(
                CreateChallenge(),
                new Dictionary<string, string>
                {
                    [parameterName] = "example-value"
                }),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Constructor_WhenParameterValueIsNull_Throws()
    {
        Assert.That(
            () => new CaptchaResponse(
                CreateChallenge(),
                new Dictionary<string, string>
                {
                    ["captchaword"] = null
                }),
            Throws.TypeOf<ArgumentException>());
    }

    #endregion

    #region Unsupported parameter protection

    /// <summary>
    /// Verifies that CAPTCHA responses cannot supply unrelated
    /// API parameters or overwrite the original edit request.
    /// </summary>
    [TestCase("action")]
    [TestCase("title")]
    [TestCase("text")]
    [TestCase("summary")]
    [TestCase("token")]
    [TestCase("basetimestamp")]
    [TestCase("starttimestamp")]
    [TestCase("contentmodel")]
    [TestCase("watchlist")]
    [TestCase("minor")]
    [TestCase("bot")]
    [TestCase("unknownparameter")]
    public void Constructor_WhenParameterIsUnsupported_Throws(
        string parameterName)
    {
        Assert.That(
            () => new CaptchaResponse(
                CreateChallenge(),
                new Dictionary<string, string>
                {
                    [parameterName] = "example-value"
                }),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Constructor_WhenMixedParametersContainUnsupportedParameter_Throws()
    {
        Assert.That(
            () => new CaptchaResponse(
                CreateChallenge(),
                new Dictionary<string, string>
                {
                    ["captchaid"] = "example-id",
                    ["captchaword"] = "example-answer",
                    ["text"] = "unexpected article text"
                }),
            Throws.TypeOf<ArgumentException>());
    }

    #endregion

    #region Sensitive information protection

    [Test]
    public void ToString_DoesNotExposeVerificationData()
    {
        CaptchaResponse response = new(
            CreateChallenge(),
            new Dictionary<string, string>
            {
                ["captchaid"] = "sensitive-challenge-id",
                ["captchaword"] = "sensitive-verification-answer"
            });

        string result = response.ToString();

        Assert.Multiple(() =>
        {
            Assert.That(
                result,
                Is.EqualTo("CAPTCHA response"));

            Assert.That(
                result,
                Does.Not.Contain("sensitive-challenge-id"));

            Assert.That(
                result,
                Does.Not.Contain("sensitive-verification-answer"));
        });
    }

    [Test]
    public void Constructor_WhenParameterIsRejected_DoesNotExposeValue()
    {
        ArgumentException exception =
            Assert.Throws<ArgumentException>(
                () => new CaptchaResponse(
                    CreateChallenge(),
                    new Dictionary<string, string>
                    {
                        ["unsupported"] = "sensitive-value"
                    }));

        Assert.That(
            exception.Message,
            Does.Not.Contain("sensitive-value"));
    }

    #endregion
}