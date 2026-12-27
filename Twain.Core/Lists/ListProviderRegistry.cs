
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
    private static readonly List<Func<Session, IListProvider>> RegisteredFactories =
        CreateBuiltInFactories();

    /// <summary>
    /// Creates an independent collection of registered list
    /// providers for the supplied wiki session.
    /// </summary>
    /// <param name="session">
    /// The wiki session associated with the providers.
    /// </param>
    public static IReadOnlyList<IListProvider> CreateProviders(
        Session session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return RegisteredFactories
            .Select(factory => factory(session))
            .ToList();
    }

    /// <summary>
    /// Registers a factory for an additional list provider.
    /// </summary>
    /// <param name="factory">
    /// A factory that accepts a wiki session and creates
    /// a new provider instance each time it is invoked.
    /// </param>
    public static void Add(Func<Session, IListProvider> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        RegisteredFactories.Add(factory);
        ProviderAdded?.Invoke(factory);
    }

    /// <summary>
    /// Creates the factories for Twain's built-in list providers.
    /// </summary>
    private static List<Func<Session, IListProvider>> CreateBuiltInFactories()
    {
        return
        [
            static session => new PagesWithPropJsonListProvider(session),
            static session => new CategoryListProvider(session),
            static session => new CategoryRecursiveListProvider(session),
            static session => new CategoryRecursiveOneLevelListProvider(session),
            static session => new CategoryRecursiveUserDefinedLevelListProvider(session),
            static session => new CategoriesOnPageListProvider(session),
            static session => new CategoriesOnPageOnlyHiddenListProvider(session),
            static session => new CategoriesOnPageNoHiddenListProvider(session),
            static session => new WhatLinksHereListProvider(session),
            static session => new WhatLinksHereAllNSListProvider(session),
            static session => new WhatLinksHereAndToRedirectsListProvider(session),
            static session => new WhatLinksHereAndToRedirectsAllNSListProvider(session),
            static session => new WhatLinksHereExcludingPageRedirectsListProvider(session),
            static session => new WhatLinksHereAndPageRedirectsExcludingTheRedirectsListProvider(session),
            static session => new WhatTranscludesPageListProvider(session),
            static session => new WhatTranscludesPageAllNSListProvider(session),
            static session => new LinksOnPageListProvider(session),
            static session => new LinksOnPageOnlyBlueListProvider(session),
            static session => new LinksOnPageOnlyRedListProvider(session),
            static session => new FilesOnPageListProvider(session),
            static session => new TransclusionsOnPageListProvider(session),
            static session => new UserContribsListProvider(session),
            static session => new UserContribUserDefinedNumberListProvider(session),
            static session => new MyWatchlistListProvider(session),
            static session => new WikiSearchListProvider(session),
            static session => new WikiSearchAllNSListProvider(session),
            static session => new WikiTitleSearchListProvider(session),
            static session => new WikiTitleSearchAllNSListProvider(session),
            static session => new RandomPagesSpecialPageProvider(session),
            static session => new RedirectsListProvider(session),
            static session => new RedirectsAllNSListProvider(session),
            static session => new NewPagesListProvider(session),
            static _ => new TextFileListProviderUFT8(),
            static _ => new TextFileListProviderWindows1252(),
            static _ => new GoogleSearchListProvider(),
            static _ => new SpecialPageListAdapter(),
            static session => new ImageFileLinksListProvider(session),
            static session => new PagesWithPropListProvider(session)
        ];
    }

    /// <summary>
    /// Occurs when a list provider factory is registered at runtime.
    /// </summary>
    public static event Action<Func<Session, IListProvider>>? ProviderAdded;
}
