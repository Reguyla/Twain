using NUnit.Framework;
using System.Net.Http;
using Twain.Core;
using Twain.Core.Versioning;

namespace Twain.Tests.Networking;

/// <summary>
/// Verifies application version information and formatting
/// in outgoing HTTP user-agent strings.
/// </summary>
[TestFixture]
public class UserAgentTests
{
    [Test]
    public void DefaultUserAgent_ContainsReleaseVersion()
    {
        Assert.That(
            Tools.DefaultUserAgentString,
            Does.StartWith(
                $"Twain.Core/{ApplicationVersionInfo.ReleaseVersion} "));
    }

    [Test]
    public void AuthUserAgent_ContainsReleaseVersion()
    {
        Assert.That(
            Tools.AuthUserAgentString,
            Does.StartWith(
                $"Twain.Core/{ApplicationVersionInfo.ReleaseVersion} "));
    }

    [Test]
    public void AuthUserAgent_PreservesAuthenticationPlaceholder()
    {
        Assert.That(
            Tools.AuthUserAgentString,
            Does.Contain("(###)"));
    }

    [Test]
    public void DefaultUserAgent_IsValidHttpHeader()
    {
        using var client = new HttpClient();

        Assert.DoesNotThrow(() =>
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                Tools.DefaultUserAgentString));
    }

    [Test]
    public void AuthUserAgent_IsValidHttpHeader()
    {
        using var client = new HttpClient();

        Assert.DoesNotThrow(() =>
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                Tools.AuthUserAgentString));
    }
}