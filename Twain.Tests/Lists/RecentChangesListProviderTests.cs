
using System.Reflection;
using NUnit.Framework;
using Twain.Core.Lists.Providers;

namespace Twain.Tests.Lists;

[TestFixture]
public class RecentChangesListProviderTests
{
    private static string BuildQuery(int namespaceId)
    {
        var method = typeof(RecentChangesSpecialPageProvider)
            .GetMethod(
                "BuildRecentChangesQuery",
                BindingFlags.Static |
                BindingFlags.NonPublic);

        Assert.That(method, Is.Not.Null);

        return (string)method!.Invoke(
            null,
            new object[] { namespaceId })!;
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(6)]
    [TestCase(10)]
    [TestCase(14)]
    public void BuildRecentChangesQuery_UsesSelectedNamespace(
        int namespaceId)
    {
        string query = BuildQuery(namespaceId);

        Assert.That(
            query,
            Is.EqualTo(
                "list=recentchanges" +
                "&rcnamespace=" + namespaceId +
                "&rclimit=max"));
    }

    [Test]
    public void BuildRecentChangesQuery_DoesNotIncludeTitleFilter()
    {
        string query = BuildQuery(0);

        Assert.That(
            query,
            Does.Not.Contain("rctitles="));
    }
}
