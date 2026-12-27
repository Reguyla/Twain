
using System.Linq;
using NUnit.Framework;
using Twain.Core.Lists;
using Twain.Core.Lists.Providers;

namespace Twain.Tests.Lists;

[TestFixture]
public class ListProviderRegistryTests
{
    [Test]
    public void CreateProviders_ReturnsProviders()
    {
        var providers = ListProviderRegistry.CreateProviders();

        Assert.That(providers, Is.Not.Empty);
        Assert.That(providers, Has.None.Null);
    }

    [Test]
    public void CreateProviders_ReturnsIndependentCollections()
    {
        var first = ListProviderRegistry.CreateProviders();
        var second = ListProviderRegistry.CreateProviders();

        Assert.That(first, Is.Not.SameAs(second));
        Assert.That(first.Count, Is.EqualTo(second.Count));
    }

    [Test]
    public void CreateProviders_PreservesProviderTypesAndOrder()
    {
        var first = ListProviderRegistry.CreateProviders();
        var second = ListProviderRegistry.CreateProviders();

        Assert.That(
            second.Select(provider => provider.GetType()),
            Is.EqualTo(
                first.Select(provider => provider.GetType())));
    }

    [Test]
    public void CreateProviders_ReturnsIndependentProviderInstances()
    {
        var first = ListProviderRegistry.CreateProviders();
        var second = ListProviderRegistry.CreateProviders();

        Assert.That(first.Count, Is.EqualTo(second.Count));

        for (int index = 0; index < first.Count; index++)
        {
            Assert.That(
                first[index],
                Is.Not.SameAs(second[index]),
                $"Provider {first[index].GetType().Name} is shared.");
        }
    }

    [Test]
    public void CreateProviders_XmlProviderLimitsAreIndependent()
    {
        var first = ListProviderRegistry.CreateProviders()
            .OfType<CategoryListProvider>()
            .Single();

        var second = ListProviderRegistry.CreateProviders()
            .OfType<CategoryListProvider>()
            .Single();

        int originalLimit = second.Limit;

        first.Limit = originalLimit + 100;

        Assert.That(second.Limit, Is.EqualTo(originalLimit));
    }

    [Test]
    public void CreateProviders_JsonProviderLimitsAreIndependent()
    {
        var first = ListProviderRegistry.CreateProviders()
            .OfType<PagesWithPropJsonListProvider>()
            .Single();

        var second = ListProviderRegistry.CreateProviders()
            .OfType<PagesWithPropJsonListProvider>()
            .Single();

        int originalLimit = second.Limit;

        first.Limit = originalLimit + 100;

        Assert.That(second.Limit, Is.EqualTo(originalLimit));
    }

    [Test]
    public void CreateProviders_CategoryDepthIsIndependent()
    {
        var first = ListProviderRegistry.CreateProviders()
            .OfType<CategoryRecursiveUserDefinedLevelListProvider>()
            .Single();

        var second = ListProviderRegistry.CreateProviders()
            .OfType<CategoryRecursiveUserDefinedLevelListProvider>()
            .Single();

        int originalDepth = second.Depth;

        first.Depth = originalDepth == 5 ? 6 : 5;

        Assert.That(second.Depth, Is.EqualTo(originalDepth));
    }

    [Test]
    public void CreateProviders_ContributionCountIsIndependent()
    {
        var first = ListProviderRegistry.CreateProviders()
            .OfType<UserContribUserDefinedNumberListProvider>()
            .Single();

        var second = ListProviderRegistry.CreateProviders()
            .OfType<UserContribUserDefinedNumberListProvider>()
            .Single();

        int originalCount = second.ContributionCount;

        first.ContributionCount =
            originalCount == 100 ? 200 : 100;

        Assert.That(
            second.ContributionCount,
            Is.EqualTo(originalCount));
    }
}
