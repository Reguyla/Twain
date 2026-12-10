
using System;
using System.Xml;
using NUnit.Framework;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

[TestFixture]
public class CaptchaResponseParserTests
{
    private static XmlElement CreateActionElement(string xml)
    {
        XmlDocument document = new();
        document.LoadXml(xml);

        return document.DocumentElement!;
    }

    [Test]
    public void ParseXml_HCaptcha_PreservesChallengeParameters()
    {
        XmlElement actionElement = CreateActionElement(
            """
            <edit result="Failure">
                <captcha
                    type="hcaptcha"
                    mime="application/javascript"
                    key="example-site-key"
                    error="missing-token" />
            </edit>
            """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type,
                Is.EqualTo("hcaptcha"));

            Assert.That(challenge.MimeType,
                Is.EqualTo("application/javascript"));

            Assert.That(challenge.GetParameter("key"),
                Is.EqualTo("example-site-key"));

            Assert.That(challenge.Error,
                Is.EqualTo("missing-token"));

            Assert.That(challenge.Parameters.Count,
                Is.EqualTo(4));
        });
    }

    [Test]
    public void ParseXml_ImageCaptcha_PreservesChallengeParameters()
    {
        XmlElement actionElement = CreateActionElement(
            """
            <edit result="Failure">
                <captcha
                    type="image"
                    mime="image/png"
                    id="12345"
                    url="/captcha/example.png" />
            </edit>
            """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type,
                Is.EqualTo("image"));

            Assert.That(challenge.MimeType,
                Is.EqualTo("image/png"));

            Assert.That(challenge.Id,
                Is.EqualTo("12345"));

            Assert.That(challenge.GetParameter("url"),
                Is.EqualTo("/captcha/example.png"));
        });
    }

    [Test]
    public void ParseXml_QuestionCaptcha_PreservesQuestion()
    {
        XmlElement actionElement = CreateActionElement(
            """
            <edit result="Failure">
                <captcha
                    type="question"
                    mime="text/plain"
                    id="12345"
                    question="What is two plus two?" />
            </edit>
            """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type,
                Is.EqualTo("question"));

            Assert.That(challenge.Id,
                Is.EqualTo("12345"));

            Assert.That(challenge.GetParameter("question"),
                Is.EqualTo("What is two plus two?"));
        });
    }

    [Test]
    public void ParseXml_UnknownProvider_PreservesCustomParameters()
    {
        XmlElement actionElement = CreateActionElement(
            """
            <edit result="Failure">
                <captcha
                    type="custom-provider"
                    custom-field="custom-value" />
            </edit>
            """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type,
                Is.EqualTo("custom-provider"));

            Assert.That(challenge.GetParameter("custom-field"),
                Is.EqualTo("custom-value"));
        });
    }

    [Test]
    public void ParseXml_EmptyCaptcha_ReturnsEmptyChallenge()
    {
        XmlElement actionElement = CreateActionElement(
            """
            <edit result="Failure">
                <captcha />
            </edit>
            """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(challenge.Type, Is.Empty);
            Assert.That(challenge.Id, Is.Empty);
            Assert.That(challenge.Error, Is.Empty);
            Assert.That(challenge.Parameters, Is.Empty);
        });
    }

    [Test]
    public void ParseXml_FailedVerification_PreservesError()
    {
        XmlElement actionElement = CreateActionElement(
            """
            <edit result="Failure">
                <captcha
                    type="hcaptcha"
                    error="invalid-token" />
            </edit>
            """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Not.Null);

        Assert.That(challenge.Error,
            Is.EqualTo("invalid-token"));
    }

    [Test]
    public void ParseXml_SuccessfulEdit_ReturnsNull()
    {
        XmlElement actionElement = CreateActionElement(
            """
            <edit
                result="Success"
                pageid="12345"
                title="Example"
                newrevid="67890" />
            """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Null);
    }

    [Test]
    public void ParseXml_FailedEditWithoutCaptcha_ReturnsNull()
    {
        XmlElement actionElement = CreateActionElement(
            """
            <edit result="Failure" />
            """);

        CaptchaChallenge challenge =
            CaptchaResponseParser.ParseXml(actionElement);

        Assert.That(challenge, Is.Null);
    }

    [Test]
    public void ParseXml_NullActionElement_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CaptchaResponseParser.ParseXml(null!));
    }
}
