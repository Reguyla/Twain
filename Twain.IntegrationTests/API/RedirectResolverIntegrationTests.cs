using Twain.Core;
using Twain.Core.API;

namespace Twain.IntegrationTests.API;

/// <summary>
/// Verifies redirect resolution against a live MediaWiki API.
///
/// These tests exercise the production API request,
/// asynchronous operation, JSON parsing and redirect
/// resolution infrastructure.
///
/// All network operations are read-only and require
/// no authentication.
/// </summary>
[TestFixture]
[Category("Integration")]
[Category("LiveAPI")]
[Explicit("Requires access to a live MediaWiki API.")]
[NonParallelizable]
public sealed class RedirectResolverIntegrationTests
{
    #region Constants

    private const string WikiUrl =
        "https://en.wikipedia.org/w/";

    private const string MissingPageTitle =
        "TwainRedirectVerificationNonexistentPage123456789";

    private static readonly TimeSpan RequestTimeout =
        TimeSpan.FromSeconds(60);

    #endregion

    #region Helpers

    /// <summary>
    /// Creates a redirect resolver using the production
    /// asynchronous MediaWiki API implementation.
    /// </summary>
    private static RedirectResolver CreateResolver(
        int batchSize = RedirectResolver.DefaultBatchSize)
    {
        Assert.That(
            Globals.UnitTestMode,
            Is.False,
            "Live API tests cannot execute in offline unit test mode.");

        var editor = new AsyncApiEditModern(
            WikiUrl,
            new SynchronizationContext());

        return new RedirectResolver(editor, batchSize);
    }

    #endregion

    #region Ordinary redirects

    /// <summary>
    /// Verifies that an ordinary redirect resolves to
    /// an existing destination page.
    /// </summary>
    [TestCase("USA", "United States")]
    [TestCase("NYC", "New York City")]
    public async Task ResolveAsync_OrdinaryRedirect_ResolvesDestination(
        string source,
        string destination)
    {
        var resolver = CreateResolver();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        var results = await resolver.ResolveAsync(
            new[] { source },
            cancellation.Token);

        Assert.That(results.ContainsKey(source), Is.True);

        var result = results[source];

        Assert.Multiple(() =>
        {
            Assert.That(result.OriginalTitle, Is.EqualTo(source));
            Assert.That(result.IsRedirect, Is.True);
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.TargetTitle, Is.EqualTo(destination));
            Assert.That(result.TargetExists, Is.True);
            Assert.That(result.RedirectCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(result.IsCircular, Is.False);
            Assert.That(result.IsBrokenRedirect, Is.False);
            Assert.That(
                result.DestinationStatus,
                Is.EqualTo(RedirectDestinationStatus.Exists));
        });
    }

    #endregion

    #region Existing pages

    /// <summary>
    /// Verifies that an existing non-redirect page
    /// is correctly identified.
    /// </summary>
    [Test]
    public async Task ResolveAsync_ExistingPage_IsNotRedirect()
    {
        var resolver = CreateResolver();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        var results = await resolver.ResolveAsync(
            new[] { "United States" },
            cancellation.Token);

        var result = results["United States"];

        Assert.Multiple(() =>
        {
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsRedirect, Is.False);
            Assert.That(result.TargetExists, Is.True);
            Assert.That(result.RedirectCount, Is.Zero);
            Assert.That(result.TargetTitle, Is.EqualTo("United States"));
            Assert.That(result.TargetNamespace, Is.EqualTo(0));
            Assert.That(
                result.DestinationStatus,
                Is.EqualTo(RedirectDestinationStatus.Exists));
        });
    }

    #endregion

    #region Missing pages

    /// <summary>
    /// Verifies that a nonexistent page is distinguished
    /// from a broken redirect.
    /// </summary>
    [Test]
    public async Task ResolveAsync_MissingPage_IsNotBrokenRedirect()
    {
        var resolver = CreateResolver();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        var results = await resolver.ResolveAsync(
            new[] { MissingPageTitle },
            cancellation.Token);

        var result = results[MissingPageTitle];

        Assert.Multiple(() =>
        {
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsRedirect, Is.False);
            Assert.That(result.TargetExists, Is.False);
            Assert.That(result.IsBrokenRedirect, Is.False);
            Assert.That(
                result.DestinationStatus,
                Is.EqualTo(RedirectDestinationStatus.Missing));
        });
    }

    #endregion

    #region Title normalization

    /// <summary>
    /// Verifies that MediaWiki title normalization
    /// is captured without losing the original title.
    /// </summary>
    [TestCase("United_States", "United States")]
    [TestCase("united States", "United States")]
    public async Task ResolveAsync_NormalizedTitle_PreservesOriginalTitle(
        string source,
        string normalizedTitle)
    {
        var resolver = CreateResolver();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        var results = await resolver.ResolveAsync(
            new[] { source },
            cancellation.Token);

        var result = results[source];

        Assert.Multiple(() =>
        {
            Assert.That(result.OriginalTitle, Is.EqualTo(source));
            Assert.That(
                result.NormalizedTitle,
                Is.EqualTo(normalizedTitle));
            Assert.That(result.TargetTitle, Is.EqualTo(normalizedTitle));
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsRedirect, Is.False);
            Assert.That(result.TargetExists, Is.True);
        });
    }

    #endregion

    #region Batch resolution

    /// <summary>
    /// Verifies that redirects, existing pages and missing
    /// pages can be resolved within the same request.
    /// </summary>
    [Test]
    public async Task ResolveAsync_MixedTitles_ResolvesAllTitles()
    {
        var resolver = CreateResolver();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        string[] titles =
        {
            "USA",
            "NYC",
            "United States",
            "United_States",
            MissingPageTitle
        };

        var results = await resolver.ResolveAsync(
            titles,
            cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(results.Count, Is.EqualTo(titles.Length));
            Assert.That(results.Keys, Is.EquivalentTo(titles));

            Assert.That(results["USA"].IsRedirect, Is.True);
            Assert.That(results["NYC"].IsRedirect, Is.True);

            Assert.That(
                results["United States"].IsRedirect,
                Is.False);

            Assert.That(
                results["United_States"].NormalizedTitle,
                Is.EqualTo("United States"));

            Assert.That(
                results[MissingPageTitle].DestinationStatus,
                Is.EqualTo(RedirectDestinationStatus.Missing));
        });
    }

    /// <summary>
    /// Verifies that results from multiple API batches
    /// are combined without losing requested titles.
    /// </summary>
    [Test]
    public async Task ResolveAsync_MultipleBatches_CombinesResults()
    {
        var resolver = CreateResolver(batchSize: 2);

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        string[] titles =
        {
            "USA",
            "NYC",
            "United States",
            "New York City",
            MissingPageTitle
        };

        var results = await resolver.ResolveAsync(
            titles,
            cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(results.Count, Is.EqualTo(titles.Length));
            Assert.That(results.Keys, Is.EquivalentTo(titles));

            Assert.That(
                results["USA"].TargetTitle,
                Is.EqualTo("United States"));

            Assert.That(
                results["NYC"].TargetTitle,
                Is.EqualTo("New York City"));

            Assert.That(results["United States"].TargetExists, Is.True);
            Assert.That(results["New York City"].TargetExists, Is.True);

            Assert.That(
                results[MissingPageTitle].DestinationStatus,
                Is.EqualTo(RedirectDestinationStatus.Missing));
        });
    }

    #endregion

    #region Namespace information

    /// <summary>
    /// Verifies that destination namespace information
    /// is captured from the MediaWiki API.
    /// </summary>
    [Test]
    public async Task ResolveAsync_NamespacedPages_ReturnsNamespaceInformation()
    {
        var resolver = CreateResolver();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        var results = await resolver.ResolveAsync(
            new[]
            {
                "United States",
                "Wikipedia:About"
            },
            cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(
                results["United States"].TargetNamespace,
                Is.EqualTo(0));

            Assert.That(
                results["Wikipedia:About"].TargetNamespace,
                Is.EqualTo(4));

            Assert.That(
                results["United States"].TargetExists,
                Is.True);

            Assert.That(
                results["Wikipedia:About"].TargetExists,
                Is.True);
        });
    }

    #endregion

    #region Cancellation

    /// <summary>
    /// Verifies that an already cancelled operation
    /// is rejected before redirect resolution begins.
    /// </summary>
    [Test]
    public async Task ResolveAsync_PreCancelled_ThrowsCancellationException()
    {
        var resolver = CreateResolver();

        using var cancellation =
            new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThatAsync(
            async () => await resolver.ResolveAsync(
                new[] { "USA" },
                cancellation.Token),
            Throws.InstanceOf<OperationCanceledException>());
    }

    #endregion

    #region Section redirects

    /// <summary>
    /// Verifies that a redirect to a specific section
    /// preserves the destination page and section fragment.
    /// </summary>
    [Test]
    public async Task ResolveAsync_SectionRedirect_PreservesFragment()
    {
        var resolver = CreateResolver();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        const string source = "Wikipedia:!--";

        var results = await resolver.ResolveAsync(
            new[] { source },
            cancellation.Token);

        var result = results[source];

        Assert.Multiple(() =>
        {
            Assert.That(result.OriginalTitle, Is.EqualTo(source));
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsRedirect, Is.True);
            Assert.That(result.IsSectionRedirect, Is.True);
            Assert.That(result.TargetExists, Is.True);
            Assert.That(result.RedirectCount, Is.EqualTo(1));

            Assert.That(
                result.TargetTitle,
                Is.EqualTo("Wikipedia:Manual of Style"));

            Assert.That(
                result.TargetFragment,
                Is.EqualTo("Invisible comments"));

            Assert.That(
                result.FullTarget,
                Is.EqualTo(
                    "Wikipedia:Manual of Style#Invisible comments"));

            Assert.That(result.TargetNamespace, Is.EqualTo(4));
            Assert.That(result.IsCircular, Is.False);
            Assert.That(result.IsIncomplete, Is.False);
            Assert.That(result.HasAmbiguousFragment, Is.False);
        });
    }

    #endregion

    #region Namespace alias normalization

    /// <summary>
    /// Verifies that namespace aliases are normalized before
    /// resolving the corresponding redirect.
    /// </summary>
    [Test]
    public async Task ResolveAsync_NamespaceAlias_ResolvesRedirect()
    {
        var resolver = CreateResolver();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        const string source = "WP:ABOUT";

        var results = await resolver.ResolveAsync(
            new[] { source },
            cancellation.Token);

        var result = results[source];

        Assert.Multiple(() =>
        {
            Assert.That(result.OriginalTitle, Is.EqualTo(source));

            Assert.That(
                result.NormalizedTitle,
                Is.EqualTo("Wikipedia:ABOUT"));

            Assert.That(
                result.TargetTitle,
                Is.EqualTo("Wikipedia:About"));

            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsRedirect, Is.True);
            Assert.That(result.TargetExists, Is.True);
            Assert.That(result.TargetNamespace, Is.EqualTo(4));
            Assert.That(result.RedirectCount, Is.EqualTo(1));
            Assert.That(result.IsIncomplete, Is.False);
        });
    }

    #endregion

    #region Interwiki destinations

    /// <summary>
    /// Verifies that interwiki destinations are identified
    /// without being incorrectly classified as missing
    /// local pages or eligible redirect replacements.
    /// </summary>
    [TestCase("commons:Main Page")]
    [TestCase("fr:Paris")]
    public async Task ResolveAsync_InterwikiTitle_IsNotLocalPage(
        string source)
    {
        var resolver = CreateResolver();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        var results = await resolver.ResolveAsync(
            new[] { source },
            cancellation.Token);

        var result = results[source];

        Assert.Multiple(() =>
        {
            Assert.That(result.OriginalTitle, Is.EqualTo(source));
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsInterwiki, Is.True);
            Assert.That(result.IsRedirect, Is.False);
            Assert.That(result.IsBrokenRedirect, Is.False);
            Assert.That(result.TargetExists, Is.False);
            Assert.That(result.CanBypass, Is.False);
            Assert.That(result.IsIncomplete, Is.False);

            Assert.That(
                result.DestinationStatus,
                Is.EqualTo(RedirectDestinationStatus.Interwiki));
        });
    }

    #endregion
    }