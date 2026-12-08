using NUnit.Framework;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.Editing;
using Twain.Core.Parse;

namespace Twain.IntegrationTests.Editing;

/// <summary>
/// Verifies session-aware wikilink analysis against
/// a live MediaWiki installation.
/// </summary>
/// <remarks>
/// Uses the production API editor, site information,
/// wikilink extractor and redirect resolver.
///
/// All requests are read-only. Authentication and
/// editing permissions are not required.
/// </remarks>
[TestFixture]
[Category("Integration")]
[Category("LiveAPI")]
[Explicit("Requires access to a live MediaWiki API.")]
[NonParallelizable]
public sealed class SessionWikilinkAnalysisIntegrationTests
{
    private const string WikiUrl =
        "https://en.wikipedia.org/w/";

    private const string MissingPageTitle =
        "TwainIntegrationTestNonexistentPage987654321";

    private static readonly TimeSpan TestTimeout =
        TimeSpan.FromSeconds(60);

    private SiteInfo _site = null!;

    #region Setup

    /// <summary>
    /// Loads live site metadata once for the fixture.
    /// </summary>
    [OneTimeSetUp]
    public void InitializeSiteInformation()
    {
        Assert.That(
            Globals.UnitTestMode,
            Is.False,
            "Live integration tests require network access.");

        ApiEdit editor = new(WikiUrl);

        _site = new SiteInfo(editor);

        Assert.That(_site.NamespaceMetadata, Is.Not.Null);
        Assert.That(_site.InterwikiMetadata, Is.Not.Null);
    }

    /// <summary>
    /// Creates an independent API editor and associates
    /// it with the previously loaded site information.
    /// </summary>
    private Session CreateSession()
    {
        AsyncApiEdit editor = new(WikiUrl);

        return new Session(editor, _site);
    }

    /// <summary>
    /// Performs session-aware wikilink analysis using
    /// a bounded cancellation timeout.
    /// </summary>
    private static async Task<ArticleWikilinkAnalysis> AnalyzeAsync(
        Session session,
        string articleText)
    {
        using CancellationTokenSource cancellation =
            new(TestTimeout);

        return await session.AnalyzeWikilinksAsync(
            articleText,
            cancellation.Token);
    }

    #endregion

    #region Session metadata

    [Test]
    public void Session_UsesLiveWikiMetadata()
    {
        Session session = CreateSession();

        WikilinkMetadata? metadata =
            session.CreateWikilinkMetadata();

        Assert.That(metadata, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata!.MatchesWiki(session.Editor.URL),
                Is.True);

            Assert.That(
                metadata.NamespaceMetadata,
                Is.SameAs(_site.NamespaceMetadata));

            Assert.That(
                metadata.InterwikiMetadata,
                Is.SameAs(_site.InterwikiMetadata));

            Assert.That(
                metadata.HasCompleteMetadata,
                Is.True);
        });
    }

    [Test]
    public async Task Analyze_RecognizesLiveInterwikiMetadata()
    {
        Session session = CreateSession();

        ArticleWikilinkAnalysis analysis =
            await AnalyzeAsync(
                session,
                "[[commons:Main Page]] [[fr:Paris]]");

        Assert.That(
            analysis.Results,
            Has.Count.EqualTo(2));

        foreach (WikilinkAnalysisResult result in analysis.Results)
        {
            Assert.Multiple(() =>
            {
                Assert.That(result.IsExcluded, Is.True);

                Assert.That(
                    result.Occurrence.LinkKind,
                    Is.EqualTo(WikilinkKind.Interwiki));

                Assert.That(
                    result.Occurrence.IsInterwiki,
                    Is.True);

                Assert.That(result.Resolution, Is.Null);
            });
        }
    }

    [TestCase("[[WP:ABOUT]]", 4)]
    [TestCase("[[MOS:CAPS]]", 126)]
    public async Task Analyze_RecognizesLiveNamespaceMetadata(
        string articleText,
        int expectedNamespace)
    {
        Session session = CreateSession();

        ArticleWikilinkAnalysis analysis =
            await AnalyzeAsync(session, articleText);

        WikilinkAnalysisResult result =
            analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Occurrence.NamespaceId,
                Is.EqualTo(expectedNamespace));

            Assert.That(
                result.SourceNamespace,
                Is.EqualTo(expectedNamespace));

            Assert.That(result.IsRedirect, Is.True);
            Assert.That(result.TargetExists, Is.True);
        });
    }

    #endregion

    #region Destination resolution

    [Test]
    public async Task Analyze_ExistingPage_ReturnsResolvedDestination()
    {
        Session session = CreateSession();

        ArticleWikilinkAnalysis analysis =
            await AnalyzeAsync(session, "[[London]]");

        WikilinkAnalysisResult result =
            analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.TargetExists, Is.True);
            Assert.That(result.IsRedirect, Is.False);
            Assert.That(result.IsRedlink, Is.False);

            Assert.That(
                result.Resolution!.TargetTitle,
                Is.EqualTo("London"));
        });
    }

    [TestCase("USA", "United States")]
    [TestCase("NYC", "New York City")]
    public async Task Analyze_RedirectedPage_ReturnsDestination(
        string sourceTitle,
        string expectedDestination)
    {
        Session session = CreateSession();

        ArticleWikilinkAnalysis analysis =
            await AnalyzeAsync(
                session,
                $"[[{sourceTitle}]]");

        WikilinkAnalysisResult result =
            analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsRedirect, Is.True);
            Assert.That(result.TargetExists, Is.True);
            Assert.That(result.IsRedlink, Is.False);

            Assert.That(
                result.Resolution!.TargetTitle,
                Is.EqualTo(expectedDestination));
        });
    }

    [Test]
    public async Task Analyze_MissingPage_ReturnsRedlink()
    {
        Session session = CreateSession();

        ArticleWikilinkAnalysis analysis =
            await AnalyzeAsync(
                session,
                $"[[{MissingPageTitle}]]");

        WikilinkAnalysisResult result =
            analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsRedlink, Is.True);
            Assert.That(result.IsRedirect, Is.False);
            Assert.That(result.TargetExists, Is.False);

            Assert.That(
                result.DestinationStatus,
                Is.EqualTo(RedirectDestinationStatus.Missing));
        });
    }

    [Test]
    public async Task Analyze_SectionRedirect_PreservesFragment()
    {
        Session session = CreateSession();

        ArticleWikilinkAnalysis analysis =
            await AnalyzeAsync(
                session,
                "[[Wikipedia:!--]]");

        WikilinkAnalysisResult result =
            analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsRedirect, Is.True);
            Assert.That(result.IsSectionRedirect, Is.True);
            Assert.That(result.TargetExists, Is.True);

            Assert.That(
                result.Resolution!.TargetTitle,
                Is.EqualTo("Wikipedia:Manual of Style"));

            Assert.That(
                result.Resolution.TargetFragment,
                Is.EqualTo("Invisible comments"));
        });
    }

    [Test]
    public async Task Analyze_MixedWikilinks_ClassifiesEachOccurrence()
    {
        Session session = CreateSession();

        string articleText =
            "[[London]] [[USA]] " +
            $"[[{MissingPageTitle}]] " +
            "[[commons:Main Page]] [[#History]]";

        ArticleWikilinkAnalysis analysis =
            await AnalyzeAsync(session, articleText);

        Assert.That(
            analysis.Results,
            Has.Count.EqualTo(5));

        Assert.Multiple(() =>
        {
            Assert.That(
                analysis.OriginalText,
                Is.EqualTo(articleText));

            Assert.That(
                analysis.Results[0].TargetExists,
                Is.True);

            Assert.That(
                analysis.Results[0].IsRedirect,
                Is.False);

            Assert.That(
                analysis.Results[1].IsRedirect,
                Is.True);

            Assert.That(
                analysis.Results[2].IsRedlink,
                Is.True);

            Assert.That(
                analysis.Results[3].IsExcluded,
                Is.True);

            Assert.That(
                analysis.Results[4].IsExcluded,
                Is.True);

            Assert.That(
                analysis.UniqueAnalyzedTargetCount,
                Is.EqualTo(3));
        });
    }

    [Test]
    public async Task Analyze_RepeatedTargets_SharesResolution()
    {
        Session session = CreateSession();

        ArticleWikilinkAnalysis analysis =
            await AnalyzeAsync(
                session,
                "[[USA]] [[USA|America]] [[USA#History]]");

        Assert.That(
            analysis.Results,
            Has.Count.EqualTo(3));

        Assert.Multiple(() =>
        {
            Assert.That(
                analysis.UniqueAnalyzedTargetCount,
                Is.EqualTo(1));

            Assert.That(
                analysis.Results[0].IsRedirect,
                Is.True);

            Assert.That(
                analysis.Results[1].Resolution,
                Is.SameAs(analysis.Results[0].Resolution));

            Assert.That(
                analysis.Results[2].Resolution,
                Is.SameAs(analysis.Results[0].Resolution));
        });
    }

    #endregion

    #region Editor lifecycle

    [Test]
    public async Task Analyze_PreservesExistingEditor()
    {
        Session session = CreateSession();

        AsyncApiEdit originalEditor = session.Editor;

        ApiEdit originalApiEditor =
            originalEditor.SynchronousEditor;

        var originalState = originalEditor.State;

        await AnalyzeAsync(session, "[[USA]]");

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Editor,
                Is.SameAs(originalEditor));

            Assert.That(
                session.Editor.SynchronousEditor,
                Is.SameAs(originalApiEditor));

            Assert.That(
                session.Editor.State,
                Is.EqualTo(originalState));

            Assert.That(
                session.Editor.IsActive,
                Is.False);
        });
    }

    [Test]
    public async Task Analyze_EditorRemainsAvailableForSubsequentQueries()
    {
        Session session = CreateSession();

        await AnalyzeAsync(session, "[[USA]]");

        using CancellationTokenSource cancellation =
            new(TestTimeout);

        string response =
            await session.Editor.QueryApiJsonAsync(
                "titles=London&prop=info&formatversion=2",
                cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(response, Is.Not.Empty);
            Assert.That(response, Does.Contain("\"London\""));
            Assert.That(session.Editor.IsActive, Is.False);
        });
    }

    [Test]
    public async Task Analyze_RepeatedAnalysis_EditorRemainsUsable()
    {
        Session session = CreateSession();

        ArticleWikilinkAnalysis first =
            await AnalyzeAsync(session, "[[USA]]");

        ArticleWikilinkAnalysis second =
            await AnalyzeAsync(session, "[[London]]");

        Assert.Multiple(() =>
        {
            Assert.That(
                first.Results.Single().IsRedirect,
                Is.True);

            Assert.That(
                second.Results.Single().TargetExists,
                Is.True);

            Assert.That(
                second.Results.Single().IsRedirect,
                Is.False);

            Assert.That(session.Editor.IsActive, Is.False);
        });
    }

    #endregion

    #region Cancellation

    [Test]
    public async Task Analyze_WhenAlreadyCancelled_EditorRemainsUsable()
    {
        Session session = CreateSession();

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        Task<ArticleWikilinkAnalysis> analysisTask =
            session.AnalyzeWikilinksAsync(
                "[[USA]]",
                cancellation.Token);

        await Assert.ThatAsync(
            async () => await analysisTask,
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That(analysisTask.IsCanceled, Is.True);
        Assert.That(session.Editor.IsActive, Is.False);

        ArticleWikilinkAnalysis subsequentAnalysis =
            await AnalyzeAsync(session, "[[USA]]");

        Assert.That(
            subsequentAnalysis.Results.Single().IsRedirect,
            Is.True);
    }

    #endregion
}