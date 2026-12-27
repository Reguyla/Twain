using System.Net;
using System.Reflection;
using NUnit.Framework;
using Twain.Core;
using Twain.Core.Lists.Providers;

namespace Twain.Tests.Lists;

[TestFixture]
public class WikiSearchListProviderTests
{
    [TestCase(typeof(WikiSearchListProvider),
        0, "0", "Example")]
    [TestCase(typeof(WikiSearchAllNSListProvider),
        0, "*", "Example")]
    [TestCase(typeof(WikiTitleSearchListProvider),
        0, "0", "intitle:Example")]
    [TestCase(typeof(WikiTitleSearchAllNSListProvider),
        0, "*", "intitle:Example")]
    [TestCase(typeof(WikiSearchListProvider),
        14, "14", "Example")]
    [TestCase(typeof(WikiSearchAllNSListProvider),
        14, "*", "Example")]
    [TestCase(typeof(WikiTitleSearchListProvider),
        14, "14", "intitle:Example")]
    [TestCase(typeof(WikiTitleSearchAllNSListProvider),
        14, "*", "intitle:Example")]
    public void BuildSearchQuery_UsesCorrectParameters(
        Type providerType,
        int namespaceId,
        string expectedNamespace,
        string expectedSearch)
    {
        var provider = Activator.CreateInstance(
            providerType,
            new Session());

        var method = typeof(WikiSearchListProvider)
            .GetMethod(
                "BuildSearchQuery",
                BindingFlags.Instance |
                BindingFlags.NonPublic);

        Assert.That(method, Is.Not.Null);

        string query = (string)method!.Invoke(
            provider,
            new object[] { "Example", namespaceId })!;

        Assert.Multiple(() =>
        {
            Assert.That(query, Does.Contain(
                "&srnamespace=" + expectedNamespace + "&"));

            Assert.That(query, Does.Contain(
                "&srsearch=" +
                WebUtility.UrlEncode(expectedSearch) + "&"));
        });
    }
}
