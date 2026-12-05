#nullable enable

using NUnit.Framework;
using System.Reflection;
using Twain.Core;
using Twain.Core.Versioning;

namespace Twain.Tests.Versioning;

[TestFixture]
public class ApplicationVersionInfoTests
{
    [Test]
    public void ReleaseVersion_ContainsThreeNumericComponents()
    {
        Assert.That(
            ApplicationVersionInfo.ReleaseVersion,
            Does.Match(@"^\d+\.\d+\.\d+$"));
    }

    [Test]
    public void ReleaseVersion_MatchesBuildVersion()
    {
        Version buildVersion =
            Version.Parse(ApplicationVersionInfo.BuildVersion);

        Assert.That(
            ApplicationVersionInfo.ReleaseVersion,
            Is.EqualTo(buildVersion.ToString(3)));
    }

    [Test]
    public void BuildVersion_IsValidVersion()
    {
        Assert.That(
            Version.TryParse(
                ApplicationVersionInfo.BuildVersion,
                out _),
            Is.True);
    }

    [Test]
    public void BuildVersion_MatchesAssemblyMetadata()
    {
        Assembly assembly =
            typeof(ApplicationVersionInfo).Assembly;

        string? expectedVersion =
            assembly
                .GetCustomAttribute<AssemblyFileVersionAttribute>()?
                .Version;

        Assert.That(
            ApplicationVersionInfo.BuildVersion,
            Is.EqualTo(expectedVersion));
    }

    [Test]
    public void InformationalVersion_MatchesAssemblyMetadata()
    {
        Assembly assembly =
            typeof(ApplicationVersionInfo).Assembly;

        string? expectedVersion =
            assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                .InformationalVersion;

        Assert.That(
            ApplicationVersionInfo.InformationalVersion,
            Is.EqualTo(expectedVersion));
    }

    [Test]
    public void AssemblyVersion_MatchesAssemblyIdentity()
    {
        Assembly assembly =
            typeof(ApplicationVersionInfo).Assembly;

        Assert.That(
            ApplicationVersionInfo.AssemblyVersion,
            Is.EqualTo(assembly.GetName().Version?.ToString()));
    }

    [Test]
    public void GitCommitIdShort_DoesNotExceedTenCharacters()
    {
        Assert.That(
            ApplicationVersionInfo.GitCommitIdShort.Length,
            Is.LessThanOrEqualTo(10));
    }

    [Test]
    public void GitCommitIdShort_MatchesFullCommitId()
    {
        Assert.That(
            ApplicationVersionInfo.GitCommitId.StartsWith(
                ApplicationVersionInfo.GitCommitIdShort,
                StringComparison.Ordinal),
            Is.True);
    }

    [Test]
    public void BuildConfiguration_IsNotEmpty()
    {
        Assert.That(
            ApplicationVersionInfo.BuildConfiguration,
            Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public void SessionVersion_MatchesCurrentReleaseVersion()
    {
        Assert.That(
            Session.AWBVersion,
            Is.EqualTo(ApplicationVersionInfo.ReleaseVersion));
    }
}