
using Twain.Core.Lists.Providers;

namespace Twain.Core.Lists;

/// <summary>
/// Registers factories for the list providers available to Twain.
/// </summary>
/// <remarks>
/// Provider instances are created independently for each consumer
/// to prevent shared session and configuration state.
/// </remarks>
public static class ListProviderRegistry
{
    private static readonly List<Func<IListProvider>> RegisteredFactories =
        CreateBuiltInFactories();

    /// <summary>
    /// Creates an independent collection of registered list providers.
    /// </summary>
    public static IReadOnlyList<IListProvider> CreateProviders()
    {
        return RegisteredFactories
            .Select(factory => factory())
            .ToList();
    }

    /// <summary>
    /// Registers a factory for an additional list provider.
    /// </summary>
    /// <param name="factory">
    /// A factory that creates a new provider instance each time
    /// it is invoked.
    /// </param>
    public static void Add(Func<IListProvider> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        RegisteredFactories.Add(factory);
        ProviderAdded?.Invoke(factory);
    }

    /// <summary>
    /// Creates the factories for Twain's built-in list providers.
    /// </summary>
    private static List<Func<IListProvider>> CreateBuiltInFactories()
    {
        return
        [
            static () => new PagesWithPropJsonListProvider(),
            static () => new CategoryListProvider(),
            static () => new CategoryRecursiveListProvider(),
            static () => new CategoryRecursiveOneLevelListProvider(),
            static () => new CategoryRecursiveUserDefinedLevelListProvider(),
            static () => new CategoriesOnPageListProvider(),
            static () => new CategoriesOnPageOnlyHiddenListProvider(),
            static () => new CategoriesOnPageNoHiddenListProvider(),
            static () => new WhatLinksHereListProvider(),
            static () => new WhatLinksHereAllNSListProvider(),
            static () => new WhatLinksHereAndToRedirectsListProvider(),
            static () => new WhatLinksHereAndToRedirectsAllNSListProvider(),
            static () => new WhatLinksHereExcludingPageRedirectsListProvider(),
            static () => new WhatLinksHereAndPageRedirectsExcludingTheRedirectsListProvider(),
            static () => new WhatTranscludesPageListProvider(),
            static () => new WhatTranscludesPageAllNSListProvider(),
            static () => new LinksOnPageListProvider(),
            static () => new LinksOnPageOnlyBlueListProvider(),
            static () => new LinksOnPageOnlyRedListProvider(),
            static () => new FilesOnPageListProvider(),
            static () => new TransclusionsOnPageListProvider(),
            static () => new TextFileListProviderUFT8(),
            static () => new TextFileListProviderWindows1252(),
            static () => new GoogleSearchListProvider(),
            static () => new UserContribsListProvider(),
            static () => new UserContribUserDefinedNumberListProvider(),
            static () => new SpecialPageListAdapter(),
            static () => new ImageFileLinksListProvider(),
            static () => new MyWatchlistListProvider(),
            static () => new WikiSearchListProvider(),
            static () => new WikiSearchAllNSListProvider(),
            static () => new WikiTitleSearchListProvider(),
            static () => new WikiTitleSearchAllNSListProvider(),
            static () => new RandomPagesSpecialPageProvider(),
            static () => new RedirectsListProvider(),
            static () => new RedirectsAllNSListProvider(),
            static () => new NewPagesListProvider(),
            static () => new PagesWithPropListProvider()
        ];
    }

    /// <summary>
    /// Occurs when a list provider factory is registered at runtime.
    /// </summary>
    public static event Action<Func<IListProvider>>? ProviderAdded;
}
