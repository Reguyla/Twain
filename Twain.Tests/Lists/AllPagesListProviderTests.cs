using System.Reflection;
using NUnit.Framework;
using Twain.Core;
using Twain.Core.Lists.Providers;

namespace Twain.Tests.Lists;

[TestFixture]
public class AllPagesListProviderTests
{
    private static string[] PrepareCriteria(
        AllPagesSpecialPageProvider provider,
        params string[] criteria)
    {
        var method = typeof(AllPagesSpecialPageProvider)
            .GetMethod(
                "PrepareSearchCriteria",
                BindingFlags.Instance |
                BindingFlags.NonPublic);

        Assert.That(method, Is.Not.Null);

        return (string[])method!.Invoke(
            provider,
            new object[] { criteria })!;
    }

    [TestCase(typeof(AllPagesSpecialPageProvider))]
    [TestCase(typeof(AllCategoriesSpecialPageProvider))]
    [TestCase(typeof(AllFilesSpecialPageProvider))]
    [TestCase(typeof(AllRedirectsSpecialPageProvider))]
    [TestCase(typeof(AllPagesNoRedirectsSpecialPageProvider))]
    [TestCase(typeof(ProtectedPagesSpecialPageProvider))]
    [TestCase(typeof(PagesWithoutLanguageLinksSpecialPageProvider))]
    [TestCase(typeof(PagesWithoutLanguageLinksNoRedirectsSpecialPageProvider))]
    public void PrepareSearchCriteria_OptionalInputAllowsEmptyCriteria(
        Type providerType)
    {
        var provider =
            (AllPagesSpecialPageProvider)Activator.CreateInstance(
                providerType,
                new Session())!;

        string[] result = PrepareCriteria(provider);

        Assert.That(
            result,
            Is.EqualTo(new[] { string.Empty }));
    }

    [Test]
    public void PrepareSearchCriteria_PreservesStartingTitle()
    {
        var provider =
            new AllPagesSpecialPageProvider(new Session());

        string[] result =
            PrepareCriteria(provider, "Example");

        Assert.That(
            result,
            Is.EqualTo(new[] { "Example" }));
    }

    [Test]
    public void PrepareSearchCriteria_RemovesBlankEntries()
    {
        var provider =
            new AllPagesSpecialPageProvider(new Session());

        string[] result =
            PrepareCriteria(provider, "", "Example", " ");

        Assert.That(
            result,
            Is.EqualTo(new[] { "Example" }));
    }

    [Test]
    public void PrepareSearchCriteria_WhitespaceOnlyAllowsDefaultQuery()
    {
        var provider =
            new AllPagesSpecialPageProvider(new Session());

        string[] result =
            PrepareCriteria(provider, "", " ", "\t");

        Assert.That(
            result,
            Is.EqualTo(new[] { string.Empty }));
    }

    [Test]
    public void PrepareSearchCriteria_PrefixIndexRequiresInput()
    {
        var provider =
            new PrefixIndexSpecialPageProvider(new Session());

        Assert.That(
            PrepareCriteria(provider),
            Is.Empty);
    }

    [Test]
    public void PrepareSearchCriteria_PrefixIndexRejectsBlankInput()
    {
        var provider =
            new PrefixIndexSpecialPageProvider(new Session());

        Assert.That(
            PrepareCriteria(provider, "", " "),
            Is.Empty);
    }

    [Test]
    public void PrepareSearchCriteria_PrefixIndexPreservesPrefix()
    {
        var provider =
            new PrefixIndexSpecialPageProvider(new Session());

        Assert.That(
            PrepareCriteria(provider, "Example"),
            Is.EqualTo(new[] { "Example" }));
    }
}
