using Twain.Core;
using Twain.Core.API;
using Twain.Core.Editing;
using Twain.Core.Parse;
using Twain.Core.Parse.Wikilinks;

namespace Twain.IntegrationTests.Editing;

/// <summary>
/// Verifies article-level wikilink analysis against
/// a live MediaWiki API.
/// </summary>
[TestFixture]
[Category("Integration")]
[Category("LiveAPI")]
[Explicit("Requires access to a live MediaWiki API.")]
[NonParallelizable]
public sealed class ArticleWikilinkAnalyzerIntegrationTests
{
    #region Constants

    private const string WikiUrl =
        "https://en.wikipedia.org/w/";

    private static readonly TimeSpan RequestTimeout =
        TimeSpan.FromSeconds(60);

    #endregion

    #region Helpers

    /// <summary>
    /// Creates an article wikilink analyzer using a live
    /// API editor and controlled namespace metadata.
    /// </summary>
    private static ArticleWikilinkAnalyzer CreateAnalyzer()
    {
        Assert.That(Globals.UnitTestMode, Is.False);

        var editor = new AsyncApiEditModern(
            WikiUrl,
            new SynchronizationContext());

        var namespacePrefixes =
            new Dictionary<string, int>
            {
                ["Wikipedia"] = 4,
                ["WP"] = 4,
                ["Help"] = 12,
                ["MOS"] = 126,
                ["Template"] = 10
            };

        var extractor = new WikilinkExtractor(
            namespacePrefixes,
            hasCompletePrefixInformation: true);

        var resolver = new RedirectResolver(editor);

        return new ArticleWikilinkAnalyzer(
            extractor,
            resolver);
    }

    #endregion

    #region Cross-namespace redirects

    /// <summary>
    /// Verifies that article-level analysis combines
    /// source namespace classification with live
    /// destination namespace information.
    /// </summary>
    [TestCase(
        "Wikipedia:Main Page",
        "Main Page",
        4, 0)]
    [TestCase(
        "Help:Sandbox",
        "Wikipedia:About the sandbox",
        12, 4)]
    [TestCase(
        "MOS:CAPS",
        "Wikipedia:Manual of Style/Capital letters",
        126, 4)]
    [TestCase(
        "MOS:LINK",
        "Wikipedia:Manual of Style/Linking",
        126, 4)]
    [TestCase(
        "H:EDIT",
        "Help:Editing",
        0, 12)]
    public async Task AnalyzeAsync_CrossNamespaceRedirect_IsIdentified(
        string source,
        string destination,
        int sourceNamespace,
        int targetNamespace)
    {
        var analyzer = CreateAnalyzer();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        string articleText = $"[[{source}]]";

        var analysis = await analyzer.AnalyzeAsync(
            articleText,
            cancellation.Token);

        Assert.That(
            analysis.TotalOccurrenceCount,
            Is.EqualTo(1));

        var result = analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsRedirect, Is.True);
            Assert.That(result.TargetExists, Is.True);

            Assert.That(
                result.SourceNamespace,
                Is.EqualTo(sourceNamespace));

            Assert.That(
                result.TargetNamespace,
                Is.EqualTo(targetNamespace));

            Assert.That(
                result.Resolution?.TargetTitle,
                Is.EqualTo(destination));

            Assert.That(
                result.HasNamespaceInformation,
                Is.True);

            Assert.That(
                result.HasNamespaceConflict,
                Is.False);

            Assert.That(
                result.IsCrossNamespaceRedirect,
                Is.True);

            Assert.That(
                analysis.CrossNamespaceRedirectOccurrenceCount,
                Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Verifies that a cross-namespace redirect is
    /// identified but not automatically bypassed.
    /// </summary>
    [Test]
    public async Task Process_CrossNamespaceRedirect_PreservesOriginalText()
    {
        var analyzer = CreateAnalyzer();

        using var cancellation =
            new CancellationTokenSource(RequestTimeout);

        const string articleText =
            "Example [[Wikipedia:Main Page]] link.";

        var analysis = await analyzer.AnalyzeAsync(
            articleText,
            cancellation.Token);

        var processor = new RedirectBypassProcessor();

        var result = processor.Process(
            articleText,
            analysis,
            cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(result.HasChanges, Is.False);

            Assert.That(
                result.ModifiedText,
                Is.EqualTo(articleText));

            Assert.That(
                result.ChangedOccurrenceCount,
                Is.Zero);

            Assert.That(
                result.SkippedOccurrenceCount,
                Is.EqualTo(1));

            Assert.That(
                result.GetSkippedCount(
                    RedirectBypassSkipReason.CrossNamespaceRedirect),
                Is.EqualTo(1));
        });
    }

    #endregion
}