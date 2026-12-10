using System;
using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

/// <summary>
/// Verifies the safe incorporation of CAPTCHA verification
/// parameters into existing API edit requests.
/// </summary>
[TestFixture]
[Category("Captcha")]
public sealed class CaptchaRequestTests
{
    #region Test helpers

    private static Dictionary<string, string> CreatePostParameters()
    {
        return new Dictionary<string, string>
        {
            ["md5"] = "example-hash",
            ["summary"] = "Example edit summary",
            ["basetimestamp"] = "2026-12-10T11:00:00Z",
            ["text"] = "Example article text.",
            ["starttimestamp"] = "2026-12-10T12:00:00Z",
            ["token"] = "example-edit-token"
        };
    }

    private static CaptchaResponse CreateResponse()
    {
        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "example-challenge-id"
            });

        return new CaptchaResponse(
            challenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = "example-challenge-id",
                ["captchaword"] = "example-answer"
            });
    }

    #endregion

    #region Request construction

    [Test]
    public void ApplyCaptchaResponse_WhenResponseIsNull_PreservesRequest()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        Dictionary<string, string> original = new(post);

        ApiEdit.ApplyCaptchaResponse(post, null);

        Assert.That(post, Is.EqualTo(original));
    }

    [Test]
    public void ApplyCaptchaResponse_AppendsVerificationParameters()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        int originalCount = post.Count;

        ApiEdit.ApplyCaptchaResponse(
            post,
            CreateResponse());

        Assert.Multiple(() =>
        {
            Assert.That(
                post.Count,
                Is.EqualTo(originalCount + 2));

            Assert.That(
                post["captchaid"],
                Is.EqualTo("example-challenge-id"));

            Assert.That(
                post["captchaword"],
                Is.EqualTo("example-answer"));
        });
    }

    [Test]
    public void ApplyCaptchaResponse_PreservesExistingEditParameters()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        Dictionary<string, string> original = new(post);

        ApiEdit.ApplyCaptchaResponse(
            post,
            CreateResponse());

        Assert.Multiple(() =>
        {
            foreach (KeyValuePair<string, string> parameter
                in original)
            {
                Assert.That(
                    post[parameter.Key],
                    Is.EqualTo(parameter.Value));
            }
        });
    }

    [TestCase("captchaid", "example-id")]
    [TestCase("captchaword", " Example Answer ")]
    [TestCase("wgConfirmEditForceShowCaptcha", "1")]
    public void ApplyCaptchaResponse_PreservesExactParameterValue(
        string parameterName,
        string parameterValue)
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        CaptchaResponse response = new(
            CreateResponse().Challenge,
            new Dictionary<string, string>
            {
                [parameterName] = parameterValue
            });

        ApiEdit.ApplyCaptchaResponse(post, response);

        Assert.That(
            post[parameterName],
            Is.EqualTo(parameterValue));
    }

    [Test]
    public void ApplyCaptchaResponse_DoesNotModifyResponse()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        CaptchaResponse response = CreateResponse();

        ApiEdit.ApplyCaptchaResponse(post, response);

        post["captchaword"] = "modified-answer";

        Assert.That(
            response.Parameters["captchaword"],
            Is.EqualTo("example-answer"));
    }

    #endregion

    #region Conflict protection

    [TestCase("captchaid")]
    [TestCase("captchaword")]
    [TestCase("CAPTCHAID")]
    [TestCase("CAPTCHAWORD")]
    [TestCase("CaptchaId")]
    [TestCase("CaptchaWord")]
    public void ApplyCaptchaResponse_WhenParameterConflicts_Throws(
        string existingParameter)
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        post.Add(
            existingParameter,
            "existing-value");

        Dictionary<string, string> original = new(post);

        Assert.That(
            () => ApiEdit.ApplyCaptchaResponse(
                post,
                CreateResponse()),
            Throws.TypeOf<InvalidOperationException>());

        Assert.That(
            post,
            Is.EqualTo(original));
    }

    [Test]
    public void ApplyCaptchaResponse_WhenAppliedTwice_Throws()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        CaptchaResponse response = CreateResponse();

        ApiEdit.ApplyCaptchaResponse(post, response);

        Dictionary<string, string> original = new(post);

        Assert.That(
            () => ApiEdit.ApplyCaptchaResponse(
                post,
                response),
            Throws.TypeOf<InvalidOperationException>());

        Assert.That(
            post,
            Is.EqualTo(original));
    }

    [Test]
    public void ApplyCaptchaResponse_WhenPostIsNull_Throws()
    {
        Assert.That(
            () => ApiEdit.ApplyCaptchaResponse(
                null,
                CreateResponse()),
            Throws.TypeOf<ArgumentNullException>());
    }

    #endregion

    #region Diagnostic protection

    [Test]
    public void ApplyCaptchaResponse_VerificationParametersAreRedacted()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        ApiEdit.ApplyCaptchaResponse(
            post,
            CreateResponse());

        Dictionary<string, string> diagnostics =
            ApiEdit.CreateSafeDiagnosticCopy(post);

        Assert.Multiple(() =>
        {
            Assert.That(
                diagnostics["captchaid"],
                Is.EqualTo("<redacted>"));

            Assert.That(
                diagnostics["captchaword"],
                Is.EqualTo("<redacted>"));

            Assert.That(
                diagnostics["token"],
                Is.EqualTo("<redacted>"));

            Assert.That(
                diagnostics["text"],
                Is.EqualTo("Example article text."));

            Assert.That(
                diagnostics["summary"],
                Is.EqualTo("Example edit summary"));

            Assert.That(
                post["captchaid"],
                Is.EqualTo("example-challenge-id"));

            Assert.That(
                post["captchaword"],
                Is.EqualTo("example-answer"));
        });
    }

    [Test]
    public void ApplyCaptchaResponse_WhenConflictOccurs_DoesNotExposeValues()
    {
        Dictionary<string, string> post =
            CreatePostParameters();

        post.Add(
            "captchaword",
            "existing-sensitive-answer");

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                () => ApiEdit.ApplyCaptchaResponse(
                    post,
                    CreateResponse()));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception.Message,
                Does.Not.Contain("existing-sensitive-answer"));

            Assert.That(
                exception.Message,
                Does.Not.Contain("example-answer"));
        });
    }

    #endregion
}