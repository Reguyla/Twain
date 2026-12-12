using System;
using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API.Capabilities;
using Twain.Core.API.Captcha;

namespace Twain.Tests.API.Captcha;

/// <summary>
/// Verifies construction of server-side CAPTCHA
/// retry protection parameters.
/// </summary>
[TestFixture]
[Category("Captcha")]
public sealed class CaptchaRetryProtectionTests
{
    private const string ApiUrl =
        "https://example.invalid/w/api.php";

    private const string UserName = "ExampleUser";

    private const string BaseTimestamp =
        "2026-12-12T10:00:00Z";

    private const string StartTimestamp =
        "2026-12-12T10:05:00Z";

    #region Helpers

    private static CaptchaEditContext CreateContext(
        string apiUrl = ApiUrl,
        int userId = 123,
        string userName = UserName,
        long pageId = 456,
        long revisionId = 789,
        string baseTimestamp = BaseTimestamp,
        string startTimestamp = StartTimestamp)
    {
        return new CaptchaEditContext(
            apiUrl,
            userId,
            userName,
            Guid.NewGuid(),
            "Sandbox",
            pageId,
            revisionId,
            baseTimestamp,
            startTimestamp);
    }

    private static ApiCapabilitiesSnapshot CreateCapabilities(
        string apiUrl = ApiUrl,
        string? excludedMainParameter = null,
        string? excludedEditParameter = null,
        bool includeMain = true,
        bool includeEdit = true)
    {
        List<ApiModuleCapabilities> modules = new();

        if (includeMain)
        {
            List<string> parameters = new()
            {
                "assert",
                "assertuser"
            };

            if (excludedMainParameter is not null)
            {
                parameters.Remove(excludedMainParameter);
            }

            modules.Add(
                new ApiModuleCapabilities(
                    "main",
                    parameters));
        }

        if (includeEdit)
        {
            List<string> parameters = new()
            {
                "baserevid",
                "basetimestamp",
                "starttimestamp",
                "createonly",
                "nocreate"
            };

            if (excludedEditParameter is not null)
            {
                parameters.Remove(excludedEditParameter);
            }

            modules.Add(
                new ApiModuleCapabilities(
                    "edit",
                    parameters));
        }

        return new ApiCapabilitiesSnapshot(
            apiUrl,
            modules);
    }

    private static void AssertProtectionRejected(
        CaptchaEditContext context,
        ApiCapabilitiesSnapshot capabilities)
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                context,
                capabilities,
                out var parameters);

        Assert.Multiple(() =>
        {
            Assert.That(created, Is.False);
            Assert.That(parameters, Is.Null);
        });
    }

    #endregion

    #region Existing page protection

    [Test]
    public void TryCreateParameters_ExistingPage_ReturnsProtection()
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(),
                CreateCapabilities(),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(parameters!.Count, Is.EqualTo(5));

            Assert.That(
                parameters["assert"],
                Is.EqualTo("user"));

            Assert.That(
                parameters["assertuser"],
                Is.EqualTo(UserName));

            Assert.That(
                parameters["baserevid"],
                Is.EqualTo("789"));

            Assert.That(
                parameters["nocreate"],
                Is.EqualTo("1"));

            Assert.That(
                parameters["starttimestamp"],
                Is.EqualTo(StartTimestamp));

            Assert.That(
                parameters.ContainsKey("createonly"),
                Is.False);

            Assert.That(
                parameters.ContainsKey("basetimestamp"),
                Is.False);
        });
    }

    [TestCase(1L, "1")]
    [TestCase(123456789L, "123456789")]
    [TestCase(long.MaxValue, "9223372036854775807")]
    public void TryCreateParameters_ExistingPage_PreservesRevisionId(
        long revisionId,
        string expected)
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(revisionId: revisionId),
                CreateCapabilities(),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);

        Assert.That(
            parameters!["baserevid"],
            Is.EqualTo(expected));
    }

    [Test]
    public void TryCreateParameters_ExistingPage_DoesNotRequireCreateOnly()
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(),
                CreateCapabilities(
                    excludedEditParameter: "createonly"),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);
    }

    [Test]
    public void TryCreateParameters_ExistingPage_DoesNotRequireBaseTimestampParameter()
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(),
                CreateCapabilities(
                    excludedEditParameter: "basetimestamp"),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);
    }

    #endregion

    #region New page protection

    [Test]
    public void TryCreateParameters_NewPage_ReturnsProtection()
    {
        CaptchaEditContext context = CreateContext(
            pageId: -1,
            revisionId: -1,
            baseTimestamp: string.Empty);

        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                context,
                CreateCapabilities(),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(parameters!.Count, Is.EqualTo(4));

            Assert.That(
                parameters["assert"],
                Is.EqualTo("user"));

            Assert.That(
                parameters["assertuser"],
                Is.EqualTo(UserName));

            Assert.That(
                parameters["createonly"],
                Is.EqualTo("1"));

            Assert.That(
                parameters["starttimestamp"],
                Is.EqualTo(StartTimestamp));

            Assert.That(
                parameters.ContainsKey("baserevid"),
                Is.False);

            Assert.That(
                parameters.ContainsKey("basetimestamp"),
                Is.False);

            Assert.That(
                parameters.ContainsKey("nocreate"),
                Is.False);
        });
    }

    [TestCase("baserevid")]
    [TestCase("nocreate")]
    [TestCase("basetimestamp")]
    public void TryCreateParameters_NewPage_DoesNotRequireExistingPageParameter(
        string parameterName)
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(
                    pageId: -1,
                    revisionId: -1,
                    baseTimestamp: string.Empty),
                CreateCapabilities(
                    excludedEditParameter: parameterName),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);
    }

    #endregion

    #region Missing API capabilities

    [TestCase("assert")]
    [TestCase("assertuser")]
    public void TryCreateParameters_MissingMainParameter_RejectsProtection(
        string parameterName)
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(
                excludedMainParameter: parameterName));
    }

    [TestCase("baserevid")]
    [TestCase("nocreate")]
    [TestCase("starttimestamp")]
    public void TryCreateParameters_ExistingPage_MissingRequiredParameter_RejectsProtection(
        string parameterName)
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(
                excludedEditParameter: parameterName));
    }

    [TestCase("createonly")]
    [TestCase("starttimestamp")]
    public void TryCreateParameters_NewPage_MissingRequiredParameter_RejectsProtection(
        string parameterName)
    {
        AssertProtectionRejected(
            CreateContext(
                pageId: -1,
                revisionId: -1,
                baseTimestamp: string.Empty),
            CreateCapabilities(
                excludedEditParameter: parameterName));
    }

    [Test]
    public void TryCreateParameters_MissingMainModule_RejectsProtection()
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(includeMain: false));
    }

    [Test]
    public void TryCreateParameters_MissingEditModule_RejectsProtection()
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(includeEdit: false));
    }

    [Test]
    public void TryCreateParameters_EmptySnapshot_RejectsProtection()
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(
                includeMain: false,
                includeEdit: false));
    }

    #endregion

    #region Endpoint protection

    [TestCase("https://other.invalid/w/api.php")]
    [TestCase("http://example.invalid/w/api.php")]
    [TestCase("https://example.invalid/api.php")]
    [TestCase("https://example.invalid/w/api.php5")]
    public void TryCreateParameters_DifferentEndpoint_RejectsProtection(
        string apiUrl)
    {
        AssertProtectionRejected(
            CreateContext(),
            CreateCapabilities(apiUrl: apiUrl));
    }

    #endregion

    #region Authentication protection

    [Test]
    public void TryCreateParameters_AnonymousUser_RejectsProtection()
    {
        AssertProtectionRejected(
            CreateContext(userId: 0),
            CreateCapabilities());
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void TryCreateParameters_MissingUserName_RejectsProtection(
        string userName)
    {
        AssertProtectionRejected(
            CreateContext(userName: userName),
            CreateCapabilities());
    }

    [TestCase("Example User")]
    [TestCase("Example_User")]
    [TestCase("Éditeur")]
    public void TryCreateParameters_PreservesOriginalUserName(
        string userName)
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(userName: userName),
                CreateCapabilities(),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);

        Assert.That(
            parameters!["assertuser"],
            Is.EqualTo(userName));
    }

    #endregion

    #region Page metadata validation

    [TestCase(0L, 0L)]
    [TestCase(0L, 789L)]
    [TestCase(456L, 0L)]
    [TestCase(-1L, 789L)]
    [TestCase(456L, -1L)]
    [TestCase(-1L, 0L)]
    [TestCase(0L, -1L)]
    public void TryCreateParameters_InconsistentPageMetadata_RejectsProtection(
        long pageId,
        long revisionId)
    {
        AssertProtectionRejected(
            CreateContext(
                pageId: pageId,
                revisionId: revisionId),
            CreateCapabilities());
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void TryCreateParameters_ExistingPage_MissingBaseTimestamp_RejectsProtection(
        string timestamp)
    {
        AssertProtectionRejected(
            CreateContext(baseTimestamp: timestamp),
            CreateCapabilities());
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void TryCreateParameters_MissingStartTimestamp_RejectsProtection(
        string timestamp)
    {
        AssertProtectionRejected(
            CreateContext(startTimestamp: timestamp),
            CreateCapabilities());
    }

    [Test]
    public void TryCreateParameters_NewPage_MissingStartTimestamp_RejectsProtection()
    {
        AssertProtectionRejected(
            CreateContext(
                pageId: -1,
                revisionId: -1,
                baseTimestamp: string.Empty,
                startTimestamp: string.Empty),
            CreateCapabilities());
    }

    #endregion

    #region Parameter immutability

    [Test]
    public void TryCreateParameters_ReturnsReadOnlyParameters()
    {
        bool created =
            CaptchaRetryProtection.TryCreateParameters(
                CreateContext(),
                CreateCapabilities(),
                out var parameters);

        Assert.That(created, Is.True);
        Assert.That(parameters, Is.Not.Null);

        var dictionary =
            (IDictionary<string, string>)parameters!;

        Assert.Multiple(() =>
        {
            Assert.That(dictionary.IsReadOnly, Is.True);

            Assert.Throws<NotSupportedException>(
                () => dictionary.Add(
                    "unexpected",
                    "value"));

            Assert.Throws<NotSupportedException>(
                () => dictionary["assertuser"] =
                    "DifferentUser");

            Assert.Throws<NotSupportedException>(
                () => dictionary.Remove("baserevid"));

            Assert.Throws<NotSupportedException>(
                () => dictionary.Clear());
        });
    }

    [Test]
    public void TryCreateParameters_RepeatedCalls_ReturnIndependentParameters()
    {
        CaptchaEditContext context = CreateContext();

        ApiCapabilitiesSnapshot capabilities =
            CreateCapabilities();

        bool firstCreated =
            CaptchaRetryProtection.TryCreateParameters(
                context,
                capabilities,
                out var first);

        bool secondCreated =
            CaptchaRetryProtection.TryCreateParameters(
                context,
                capabilities,
                out var second);

        Assert.Multiple(() =>
        {
            Assert.That(firstCreated, Is.True);
            Assert.That(secondCreated, Is.True);

            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.Not.Null);

            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(second, Is.EquivalentTo(first));
        });
    }

    #endregion

    #region Argument validation

    [Test]
    public void TryCreateParameters_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => CaptchaRetryProtection.TryCreateParameters(
                null!,
                CreateCapabilities(),
                out _));
    }

    [Test]
    public void TryCreateParameters_NullCapabilities_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => CaptchaRetryProtection.TryCreateParameters(
                CreateContext(),
                null!,
                out _));
    }

    #endregion
}