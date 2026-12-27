using NUnit.Framework;
using Twain.Core;
using Twain.Core.Lists;
using Twain.Core.Lists.Providers;

namespace Twain.Tests.Lists;

[TestFixture]
public class ListProviderRegistryTests
{
    [Test]
    public void CreateProviders_ReturnsProviders()
    {
        var providers = ListProviderRegistry.CreateProviders(new Session());

        Assert.That(providers, Is.Not.Empty);
        Assert.That(providers, Has.None.Null);
    }

    [Test]
    public void CreateProviders_ReturnsIndependentCollections()
    {
        var first = ListProviderRegistry.CreateProviders(new Session());
        var second = ListProviderRegistry.CreateProviders(new Session());

        Assert.That(first, Is.Not.SameAs(second));
        Assert.That(first.Count, Is.EqualTo(second.Count));
    }

    [Test]
    public void CreateProviders_PreservesProviderTypesAndOrder()
    {
        var first = ListProviderRegistry.CreateProviders(new Session());
        var second = ListProviderRegistry.CreateProviders(new Session());

        Assert.That(
            second.Select(provider => provider.GetType()),
            Is.EqualTo(
                first.Select(provider => provider.GetType())));
    }

    [Test]
    public void CreateProviders_ReturnsIndependentProviderInstances()
    {
        var first = ListProviderRegistry.CreateProviders(new Session());
        var second = ListProviderRegistry.CreateProviders(new Session());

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
        var first = ListProviderRegistry.CreateProviders(new Session())
            .OfType<CategoryListProvider>()
            .Single();

        var second = ListProviderRegistry.CreateProviders(new Session())
            .OfType<CategoryListProvider>()
            .Single();

        int originalLimit = second.Limit;

        first.Limit = originalLimit + 100;

        Assert.That(second.Limit, Is.EqualTo(originalLimit));
    }

    [Test]
    public void CreateProviders_JsonProviderLimitsAreIndependent()
    {
        var first = ListProviderRegistry.CreateProviders(new Session())
            .OfType<PagesWithPropJsonListProvider>()
            .Single();

        var second = ListProviderRegistry.CreateProviders(new Session())
            .OfType<PagesWithPropJsonListProvider>()
            .Single();

        int originalLimit = second.Limit;

        first.Limit = originalLimit + 100;

        Assert.That(second.Limit, Is.EqualTo(originalLimit));
    }

    [Test]
    public void CreateProviders_CategoryDepthIsIndependent()
    {
        var first = ListProviderRegistry.CreateProviders(new Session())
            .OfType<CategoryRecursiveUserDefinedLevelListProvider>()
            .Single();

        var second = ListProviderRegistry.CreateProviders(new Session())
            .OfType<CategoryRecursiveUserDefinedLevelListProvider>()
            .Single();

        int originalDepth = second.Depth;

        first.Depth = originalDepth == 5 ? 6 : 5;

        Assert.That(second.Depth, Is.EqualTo(originalDepth));
    }

    [Test]
    public void CreateProviders_ContributionCountIsIndependent()
    {
        var first = ListProviderRegistry.CreateProviders(new Session())
            .OfType<UserContribUserDefinedNumberListProvider>()
            .Single();

        var second = ListProviderRegistry.CreateProviders(new Session())
            .OfType<UserContribUserDefinedNumberListProvider>()
            .Single();

        int originalCount = second.ContributionCount;

        first.ContributionCount =
            originalCount == 100 ? 200 : 100;

        Assert.That(
            second.ContributionCount,
            Is.EqualTo(originalCount));
    }

    [Test]
    public void CreateProviders_RejectsNullSession()
    {
        Assert.Throws<ArgumentNullException>(
            () => ListProviderRegistry.CreateProviders(null!));
    }

    [Test]
    public void JsonProvider_RejectsNullSession()
    {
        Assert.Throws<ArgumentNullException>(
            () => new PagesWithPropJsonListProvider(null!));
    }

    [Test]
    public void JsonProvider_AcceptsValidSession()
    {
        Session session = new();

        Assert.DoesNotThrow(
            () => new PagesWithPropJsonListProvider(session));
    }


    [Test]
    public void CategoryProvider_RejectsNullSession()
    {
        Assert.Throws<ArgumentNullException>(
            () => new CategoryListProvider(null!));
    }

    [Test]
    public void CategoryRecursiveProvider_RejectsNullSession()
    {
        Assert.Throws<ArgumentNullException>(
            () => new CategoryRecursiveListProvider(null!));
    }

    [Test]
    public void CategoryRecursiveOneLevelProvider_RejectsNullSession()
    {
        Assert.Throws<ArgumentNullException>(
            () => new CategoryRecursiveOneLevelListProvider(null!));
    }

    [Test]
    public void CategoryRecursiveUserDefinedProvider_RejectsNullSession()
    {
        Assert.Throws<ArgumentNullException>(
            () => new CategoryRecursiveUserDefinedLevelListProvider(null!));
    }


    [TestCase(typeof(WhatLinksHereListProvider))]
    [TestCase(typeof(WhatLinksHereAllNSListProvider))]
    [TestCase(typeof(WhatLinksHereAndToRedirectsListProvider))]
    [TestCase(typeof(WhatLinksHereAndToRedirectsAllNSListProvider))]
    [TestCase(typeof(WhatLinksHereExcludingPageRedirectsListProvider))]
    [TestCase(typeof(WhatLinksHereAndPageRedirectsExcludingTheRedirectsListProvider))]
    [TestCase(typeof(RedirectsListProvider))]
    [TestCase(typeof(RedirectsAllNSListProvider))]
    public void BacklinksProvider_RejectsNullSession(Type providerType)
    {
        var exception = Assert.Throws<System.Reflection.TargetInvocationException>(
            () => Activator.CreateInstance(
                providerType,
                new object[] { null! }));

        Assert.That(
            exception!.InnerException,
            Is.TypeOf<ArgumentNullException>());
    }

    [TestCase(typeof(WhatLinksHereListProvider))]
    [TestCase(typeof(WhatLinksHereAndToRedirectsListProvider))]
    [TestCase(typeof(WhatLinksHereAndToRedirectsAllNSListProvider))]
    [TestCase(typeof(WhatLinksHereExcludingPageRedirectsListProvider))]
    [TestCase(typeof(WhatLinksHereAndPageRedirectsExcludingTheRedirectsListProvider))]
    public void BacklinksProvider_PreservesConfiguredLimit(Type providerType)
    {
        const int expectedLimit = 250;

        var provider = (ApiListProviderBase)Activator.CreateInstance(
            providerType,
            new Session(),
            expectedLimit)!;

        Assert.That(provider.Limit, Is.EqualTo(expectedLimit));
    }


    [TestCase(typeof(CategoriesOnPageListProvider))]
    [TestCase(typeof(CategoriesOnPageOnlyHiddenListProvider))]
    [TestCase(typeof(CategoriesOnPageNoHiddenListProvider))]
    public void CategoriesOnPageProvider_RejectsNullSession(
        Type providerType)
    {
        var exception =
            Assert.Throws<System.Reflection.TargetInvocationException>(
                () => Activator.CreateInstance(
                    providerType,
                    new object[] { null! }));

        Assert.That(
            exception!.InnerException,
            Is.TypeOf<ArgumentNullException>());
    }


    [TestCase(typeof(WhatTranscludesPageListProvider))]
    [TestCase(typeof(WhatTranscludesPageAllNSListProvider))]
    [TestCase(typeof(DisambiguationPagesSpecialPageProvider))]
    [TestCase(typeof(LinksOnPageListProvider))]
    [TestCase(typeof(LinksOnPageOnlyRedListProvider))]
    [TestCase(typeof(LinksOnPageOnlyBlueListProvider))]
    [TestCase(typeof(FilesOnPageListProvider))]
    [TestCase(typeof(TransclusionsOnPageListProvider))]
    public void PageRelationshipProvider_RejectsNullSession(
        Type providerType)
    {
        var exception =
            Assert.Throws<System.Reflection.TargetInvocationException>(
                () => Activator.CreateInstance(
                    providerType,
                    new object[] { null! }));

        Assert.That(
            exception!.InnerException,
            Is.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void RedLinkProvider_PreservesDefaultLimit()
    {
        var provider =
            new LinksOnPageOnlyRedListProvider(new Session());

        Assert.That(provider.Limit, Is.EqualTo(5000));
    }

    [Test]
    public void BlueLinkProvider_PreservesDefaultLimit()
    {
        var provider =
            new LinksOnPageOnlyBlueListProvider(new Session());

        Assert.That(provider.Limit, Is.EqualTo(5000));
    }


    [TestCase(typeof(UserContribsListProvider))]
    [TestCase(typeof(UserContribUserDefinedNumberListProvider))]
    [TestCase(typeof(MyWatchlistListProvider))]
    public void AccountRelatedProvider_RejectsNullSession(
        Type providerType)
    {
        var exception =
            Assert.Throws<System.Reflection.TargetInvocationException>(
                () => Activator.CreateInstance(
                    providerType,
                    new object[] { null! }));

        Assert.That(
            exception!.InnerException,
            Is.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void UserDefinedContributionProvider_PreservesDefaultLimit()
    {
        var provider =
            new UserContribUserDefinedNumberListProvider(new Session());

        Assert.That(
            provider.Limit,
            Is.EqualTo(provider.ContributionCount));
    }


    [TestCase(typeof(WikiSearchListProvider))]
    [TestCase(typeof(WikiSearchAllNSListProvider))]
    [TestCase(typeof(WikiTitleSearchListProvider))]
    [TestCase(typeof(WikiTitleSearchAllNSListProvider))]
    public void WikiSearchProvider_RejectsNullSession(
        Type providerType)
    {
        var exception =
            Assert.Throws<System.Reflection.TargetInvocationException>(
                () => Activator.CreateInstance(
                    providerType,
                    new object[] { null! }));

        Assert.That(
            exception!.InnerException,
            Is.TypeOf<ArgumentNullException>());
    }

    [TestCase(typeof(WikiSearchListProvider))]
    [TestCase(typeof(WikiSearchAllNSListProvider))]
    [TestCase(typeof(WikiTitleSearchListProvider))]
    [TestCase(typeof(WikiTitleSearchAllNSListProvider))]
    public void WikiSearchProvider_PreservesDefaultLimit(
        Type providerType)
    {
        var provider = (ApiListProviderBase)
            Activator.CreateInstance(
                providerType,
                new Session())!;

        Assert.That(provider.Limit, Is.EqualTo(1000));
    }


    [TestCase(typeof(AllPagesSpecialPageProvider))]
    [TestCase(typeof(AllCategoriesSpecialPageProvider))]
    [TestCase(typeof(AllFilesSpecialPageProvider))]
    [TestCase(typeof(AllRedirectsSpecialPageProvider))]
    [TestCase(typeof(AllPagesNoRedirectsSpecialPageProvider))]
    [TestCase(typeof(ProtectedPagesSpecialPageProvider))]
    [TestCase(typeof(PagesWithoutLanguageLinksSpecialPageProvider))]
    [TestCase(typeof(PagesWithoutLanguageLinksNoRedirectsSpecialPageProvider))]
    [TestCase(typeof(PrefixIndexSpecialPageProvider))]
    public void AllPagesProvider_RejectsNullSession(
        Type providerType)
    {
        var exception =
            Assert.Throws<System.Reflection.TargetInvocationException>(
                () => Activator.CreateInstance(
                    providerType,
                    new object[] { null! }));

        Assert.That(
            exception!.InnerException,
            Is.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void ProtectedPagesProvider_PreservesDefaultProtectionSettings()
    {
        var provider =
            new ProtectedPagesSpecialPageProvider(new Session());

        Assert.Multiple(() =>
        {
            Assert.That(
                provider.ProtectionType,
                Is.EqualTo("edit"));

            Assert.That(
                provider.ProtectionLevel,
                Is.EqualTo("autoconfirmed"));
        });
    }


    [TestCase(typeof(RandomPagesSpecialPageProvider))]
    [TestCase(typeof(RandomRedirectsSpecialPageProvider))]
    [TestCase(typeof(RecentChangesSpecialPageProvider))]
    [TestCase(typeof(NewPagesListProvider))]
    [TestCase(typeof(AllUsersSpecialPageProvider))]
    [TestCase(typeof(LinkSearchSpecialPageProvider))]
    [TestCase(typeof(GalleryNewFilesSpecialPageProvider))]
    public void SpecialPageProvider_RejectsNullSession(
        Type providerType)
    {
        var exception =
            Assert.Throws<System.Reflection.TargetInvocationException>(
                () => Activator.CreateInstance(
                    providerType,
                    new object[] { null! }));

        Assert.That(
            exception!.InnerException,
            Is.TypeOf<ArgumentNullException>());
    }

    [TestCase(typeof(RandomPagesSpecialPageProvider), 100)]
    [TestCase(typeof(RandomRedirectsSpecialPageProvider), 100)]
    [TestCase(typeof(NewPagesListProvider), 500)]
    [TestCase(typeof(GalleryNewFilesSpecialPageProvider), 1000)]
    public void SpecialPageProvider_PreservesDefaultLimit(
        Type providerType,
        int expectedLimit)
    {
        var provider = (ApiListProviderBase)
            Activator.CreateInstance(
                providerType,
                new Session())!;

        Assert.That(
            provider.Limit,
            Is.EqualTo(expectedLimit));
    }


    [TestCase(typeof(ImageFileLinksListProvider))]
    [TestCase(typeof(PagesWithPropListProvider))]
    public void RemainingXmlProvider_RejectsNullSession(
        Type providerType)
    {
        var exception =
            Assert.Throws<System.Reflection.TargetInvocationException>(
                () => Activator.CreateInstance(
                    providerType,
                    new object[] { null! }));

        Assert.That(
            exception!.InnerException,
            Is.TypeOf<ArgumentNullException>());
    }

    [TestCase(typeof(ImageFileLinksListProvider))]
    [TestCase(typeof(PagesWithPropListProvider))]
    public void RemainingXmlProvider_PreservesDefaultLimit(
        Type providerType)
    {
        var provider = (ApiListProviderBase)
            Activator.CreateInstance(
                providerType,
                new Session())!;

        Assert.That(
            provider.Limit,
            Is.EqualTo(25000));
    }


    [TestCase(typeof(ApiListProviderBase))]
    [TestCase(typeof(ApiJsonListProviderBase))]
    public void ApiProviderBase_RequiresSessionConstructor(
        Type providerType)
    {
        var constructors = providerType.GetConstructors(
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.NonPublic);

        Assert.That(constructors, Has.Length.EqualTo(1));

        var parameters = constructors[0].GetParameters();

        Assert.That(parameters, Has.Length.EqualTo(1));

        Assert.That(
            parameters[0].ParameterType,
            Is.EqualTo(typeof(Session)));
    }

    [TestCase(typeof(ApiListProviderBase))]
    [TestCase(typeof(ApiJsonListProviderBase))]
    public void ApiProviderBase_SessionFieldIsReadOnly(
        Type providerType)
    {
        var field = providerType.GetField(
            "_session",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic);

        Assert.That(field, Is.Not.Null);

        Assert.That(
            field!.FieldType,
            Is.EqualTo(typeof(Session)));

        Assert.That(field.IsInitOnly, Is.True);
    }

    [TestCase(typeof(ApiListProviderBase))]
    [TestCase(typeof(ApiJsonListProviderBase))]
    public void ApiProviderBase_DoesNotExposeSetSession(
        Type providerType)
    {
        var method = providerType.GetMethod(
            "SetSession",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.NonPublic);

        Assert.That(method, Is.Null);
    }

    /// <summary>
    /// Retrieves all concrete API list provider types defined
    /// in Twain.Core.
    /// </summary>
    private static IEnumerable<Type> GetApiProviderTypes()
    {
        return typeof(ApiListProviderBase)
            .Assembly
            .GetTypes()
            .Where(type =>
                type.IsClass &&
                !type.IsAbstract &&
                (typeof(ApiListProviderBase).IsAssignableFrom(type) ||
                 typeof(ApiJsonListProviderBase).IsAssignableFrom(type)));
    }

    [TestCaseSource(nameof(GetApiProviderTypes))]
    public void ApiProvider_AllPublicConstructorsRequireSession(
    Type providerType)
    {
        var constructors = providerType.GetConstructors();

        Assert.That(
            constructors,
            Is.Not.Empty,
            $"{providerType.Name} has no public constructors.");

        foreach (var constructor in constructors)
        {
            var parameters = constructor.GetParameters();

            Assert.That(
                parameters.Any(parameter =>
                    parameter.ParameterType == typeof(Session) &&
                    !parameter.IsOptional),
                Is.True,
                $"{providerType.Name} exposes a constructor " +
                "that does not require a session.");
        }
    }

    [TestCaseSource(nameof(GetApiProviderTypes))]
    public void ApiProvider_RejectsNullSession(
    Type providerType)
    {
        var constructor = providerType.GetConstructor(
            new[] { typeof(Session) });

        Assert.That(
            constructor,
            Is.Not.Null,
            $"{providerType.Name} does not expose " +
            "a session-based constructor.");

        var exception =
            Assert.Throws<System.Reflection.TargetInvocationException>(
                () => constructor!.Invoke(new object[] { null! }));

        Assert.That(
            exception!.InnerException,
            Is.TypeOf<ArgumentNullException>());
    }

    [TestCaseSource(nameof(GetApiProviderTypes))]
    public void ApiProvider_AcceptsValidSession(
    Type providerType)
    {
        var session = new Session();

        var provider = Activator.CreateInstance(
            providerType,
            session);

        Assert.That(
            provider,
            Is.InstanceOf<IListProvider>());
    }
}
