using NUnit.Framework;
using Twain.Core;
using Twain.Core.Plugin;
using Twain.Core.Versioning;

namespace Twain.Tests.Plugin;

[TestFixture]
public class TwainHostTests
{
    [Test]
    public void ApplicationVersion_MatchesCurrentReleaseVersion()
    {
        var session = new Session();

        var host = new TwainHost(
            session,
            () => false,
            () => { },
            _ => { });

        Assert.That(
            host.ApplicationVersion,
            Is.EqualTo(
                Version.Parse(ApplicationVersionInfo.ReleaseVersion)));
    }
}