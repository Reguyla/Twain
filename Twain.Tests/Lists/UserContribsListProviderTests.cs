using NUnit.Framework;
using Twain.Core;
using Twain.Core.Lists.Providers;

namespace Twain.Tests.Lists;

[TestFixture]
public class UserContribsListProviderTests
{
    [TestCase("Example", "User:", "Example")]
    [TestCase("User:Example", "User:", "Example")]
    [TestCase("user:Example", "User:", "Example")]
    [TestCase("USER:Example", "User:", "Example")]
    [TestCase("User: Example", "User:", "Example")]
    [TestCase("Category:Example", "User:", "Category:Example")]
    [TestCase("ExampleUser:Name", "User:", "ExampleUser:Name")]
    [TestCase("Benutzer:Example", "Benutzer:", "Example")]
    [TestCase("Utilisateur:Example", "Utilisateur:", "Example")]
    [TestCase("Usuario:Example", "Usuario:", "Example")]
    [TestCase("2001:db8::1", "User:", "2001:db8::1")]
    [TestCase("192.0.2.1", "User:", "192.0.2.1")]
    public void NormalizeUsername_RemovesOnlyUserNamespace(
        string username,
        string userNamespace,
        string expected)
    {
        string result =
            UserContribsListProvider.NormalizeUsername(
                username,
                userNamespace);

        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void NormalizeUsername_RejectsNullUsername()
    {
        Assert.Throws<ArgumentNullException>(() =>
            UserContribsListProvider.NormalizeUsername(
                null!,
                "User:"));
    }

    [Test]
    public void NormalizeUsername_RejectsEmptyNamespace()
    {
        Assert.Throws<ArgumentException>(() =>
            UserContribsListProvider.NormalizeUsername(
                "Example",
                string.Empty));
    }


    [TestCase(1, 1)]
    [TestCase(100, 100)]
    [TestCase(25000, 25000)]
    [TestCase(0, 1)]
    [TestCase(-10, 1)]
    [TestCase(30000, 25000)]
    public void ContributionCount_EnforcesValidRange(
        int requestedCount,
        int expectedCount)
    {
        var provider =
            new UserContribUserDefinedNumberListProvider(
                new Session());

        provider.ContributionCount = requestedCount;

        Assert.That(
            provider.ContributionCount,
            Is.EqualTo(expectedCount));
    }

    [TestCase("Default")]
    [TestCase("IntegerNamespace")]
    [TestCase("StringNamespace")]
    public void MakeList_AllOverloadsApplyContributionLimit(
        string overload)
    {
        var provider =
            new UserContribUserDefinedNumberListProvider(
                new Session());

        provider.ContributionCount = 125;

        switch (overload)
        {
            case "Default":
                provider.MakeList(Array.Empty<string>());
                break;

            case "IntegerNamespace":
                provider.MakeList(0, Array.Empty<string>());
                break;

            case "StringNamespace":
                provider.MakeList("0", Array.Empty<string>());
                break;

            default:
                Assert.Fail("Unknown overload.");
                break;
        }

        Assert.That(provider.Limit, Is.EqualTo(125));

        var field = typeof(UserContribsListProvider)
            .GetField(
                "uclimit",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);

        Assert.That(field, Is.Not.Null);

        Assert.That(
            field!.GetValue(provider),
            Is.EqualTo("125"));
    }

    [Test]
    public void MakeList_AppliesUpdatedContributionCount()
    {
        var provider =
            new UserContribUserDefinedNumberListProvider(
                new Session());

        provider.ContributionCount = 100;
        provider.MakeList(Array.Empty<string>());

        Assert.That(provider.Limit, Is.EqualTo(100));

        provider.ContributionCount = 25;
        provider.MakeList(0, Array.Empty<string>());

        Assert.That(provider.Limit, Is.EqualTo(25));
    }

}
