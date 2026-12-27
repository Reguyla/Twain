using NUnit.Framework;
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
}
