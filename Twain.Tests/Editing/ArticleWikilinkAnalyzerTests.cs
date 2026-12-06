using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.Editing;
using Twain.Core.Parse;

namespace Twain.Tests.Editing;

/// <summary>
/// Verifies article-level wikilink analysis using the real extractor
/// and resolver with deterministic MediaWiki API responses.
/// </summary>
[TestFixture]
public sealed class ArticleWikilinkAnalyzerTests
{
    /// <summary>
    /// Creates an extractor with deterministic example wiki metadata.
    /// </summary>
    private static WikilinkExtractor CreateExtractor() => new(
        new Dictionary<string, int>
        {
            ["Category"] = Namespace.Category,
            ["File"] = Namespace.File,
            ["Template"] = Namespace.Template,
            ["Special"] = Namespace.Special,
            ["Media"] = Namespace.Media
        },
        new[] { "fr", "commons" });

    /// <summary>
    /// Creates an analyzer without a live wiki session.
    /// </summary>
    private static ArticleWikilinkAnalyzer CreateAnalyzer(
        Func<string, CancellationToken, Task<string>> query,
        int batchSize = RedirectResolver.DefaultBatchSize) =>
        new(CreateExtractor(), new RedirectResolver(query, batchSize));

    private static ArticleWikilinkAnalyzer WithResponse(string json) =>
        CreateAnalyzer((_, _) => Task.FromResult(json));

    private static Task<string> UnexpectedQuery(string query, CancellationToken token) =>
        throw new InvalidOperationException("Unexpected API request: " + query);

    private static string[] QueryTitles(string query) =>
        Uri.UnescapeDataString(query.Split('&').Single(x => x.StartsWith("titles=", StringComparison.Ordinal))[7..]).Split('|');

    #region Article analysis and API integration

    [TestCase("")]
    [TestCase("Plain text")]
    [TestCase("<!-- [[Hidden]] -->")]
    public async Task Analyze_NoOccurrences_DoesNotQuery(string text)
    {
        var analysis = await CreateAnalyzer(UnexpectedQuery).AnalyzeAsync(text);
        Assert.That(analysis.OriginalText, Is.EqualTo(text));
        Assert.That(analysis.Results, Is.Empty);
        Assert.That(analysis.HasWikilinks, Is.False);
        Assert.That(analysis.UniqueAnalyzedTargetCount, Is.Zero);
    }

    [Test]
    public async Task Analyze_RepeatedTargets_SharesResolutionAndPreservesOccurrences()
    {
        const string text = "😀 [[USA]] [[Canada]] [[USA|United States]] [[USA#History]] [[#References]]";
        int calls = 0;
        var analyzer = CreateAnalyzer((query, _) =>
        {
            calls++;
            Assert.That(QueryTitles(query), Is.EqualTo(new[] { "USA", "Canada" }));
            return Task.FromResult("""
                {"query":{"redirects":[{"from":"USA","to":"United States"}],
                "pages":[{"title":"United States","ns":0,"pageid":1},{"title":"Canada","ns":0,"pageid":2}]}}
                """);
        });
        var analysis = await analyzer.AnalyzeAsync(text);
        Assert.Multiple(() =>
        {
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(analysis.TotalOccurrenceCount, Is.EqualTo(5));
            Assert.That(analysis.AnalyzedOccurrenceCount, Is.EqualTo(4));
            Assert.That(analysis.ResolvedOccurrenceCount, Is.EqualTo(4));
            Assert.That(analysis.ExcludedOccurrenceCount, Is.EqualTo(1));
            Assert.That(analysis.UniqueAnalyzedTargetCount, Is.EqualTo(2));
            Assert.That(analysis.RedirectOccurrenceCount, Is.EqualTo(3));
            Assert.That(analysis.UniqueRedirectSourceCount, Is.EqualTo(1));
            Assert.That(analysis.HasRedirects, Is.True);
            Assert.That(analysis.Results[1].TargetExists, Is.True);
            Assert.That(analysis.Results[2].Resolution, Is.SameAs(analysis.Results[0].Resolution));
            Assert.That(analysis.Results[3].Resolution, Is.SameAs(analysis.Results[0].Resolution));
            Assert.That(analysis.Results[2].Occurrence.DisplayText, Is.EqualTo("United States"));
            Assert.That(analysis.Results[3].Occurrence.SectionFragment, Is.EqualTo("History"));
            Assert.That(analysis.Results[4].Resolution, Is.Null);
        });
        foreach (var result in analysis.Results)
        {
            var link = result.Occurrence;
            Assert.That(text.Substring(link.StartIndex, link.Length), Is.EqualTo(link.OriginalText));
            Assert.That(text.Substring(link.TargetStartIndex, link.TargetLength), Is.EqualTo(link.OriginalTarget));
        }
    }

    [Test]
    public async Task Analyze_CaseVariants_PreservesOriginalKeysAndApiNormalization()
    {
        var analyzer = CreateAnalyzer((query, _) =>
        {
            Assert.That(QueryTitles(query), Is.EqualTo(new[] { "london", "London" }));
            return Task.FromResult("""
                {"query":{"normalized":[{"from":"london","to":"London"}],
                "pages":[{"title":"London","ns":0,"pageid":1}]}}
                """);
        });
        var analysis = await analyzer.AnalyzeAsync("[[london]] [[London]]");
        Assert.That(analysis.UniqueAnalyzedTargetCount, Is.EqualTo(2));
        Assert.That(analysis.Results.Select(x => x.Resolution!.OriginalTitle), Is.EqualTo(new[] { "london", "London" }));
        Assert.That(analysis.Results.Select(x => x.Resolution!.TargetTitle), Is.EqualTo(new[] { "London", "London" }));
    }

    [Test]
    public async Task Analyze_MultipleBatches_AssociatesAllResults()
    {
        var batches = new List<string[]>();
        var analyzer = CreateAnalyzer((query, _) =>
        {
            var titles = QueryTitles(query);
            batches.Add(titles);
            return Task.FromResult(System.Text.Json.JsonSerializer.Serialize(new
            {
                query = new { pages = titles.Select(title => new { title, ns = 0, pageid = 1 }) }
            }));
        }, 2);
        var analysis = await analyzer.AnalyzeAsync("[[A]] [[B]] [[C]] [[A]] [[D]] [[E]]");
        Assert.That(batches.Select(x => x.Length), Is.EqualTo(new[] { 2, 2, 1 }));
        Assert.That(batches.SelectMany(x => x), Is.EqualTo(new[] { "A", "B", "C", "D", "E" }));
        Assert.That(analysis.ResolvedOccurrenceCount, Is.EqualTo(6));
        Assert.That(analysis.Results.All(x => x.TargetExists), Is.True);
    }

    [Test]
    public async Task Analyze_RepeatedAnalysis_ObtainsFreshResults()
    {
        int calls = 0;
        var analyzer = CreateAnalyzer((_, _) => Task.FromResult(++calls == 1
            ? """{"query":{"pages":[{"title":"A","ns":0,"missing":true}]}}"""
            : """{"query":{"pages":[{"title":"A","ns":0,"pageid":1}]}}"""));
        var first = await analyzer.AnalyzeAsync("[[A]]");
        var second = await analyzer.AnalyzeAsync("[[A]]");
        Assert.That(calls, Is.EqualTo(2));
        Assert.That(first.HasRedlinks, Is.True);
        Assert.That(second.HasRedlinks, Is.False);
        Assert.That(second.Results[0].TargetExists, Is.True);
    }

    #endregion

    #region Excluded and nested occurrences

    [TestCase("[[#History]]", WikilinkKind.LocalSection)]
    [TestCase("[[/Archive]]", WikilinkKind.Relative)]
    [TestCase("[[../Archive]]", WikilinkKind.Relative)]
    [TestCase("[[fr:Paris]]", WikilinkKind.Interwiki)]
    [TestCase("[[Special:RecentChanges]]", WikilinkKind.Local)]
    [TestCase("[[Media:A.jpg]]", WikilinkKind.Local)]
    public async Task Analyze_ExcludedOccurrence_RetainsOriginalClassification(string text, WikilinkKind kind)
    {
        var analysis = await CreateAnalyzer(UnexpectedQuery).AnalyzeAsync(text);
        Assert.That(analysis.TotalOccurrenceCount, Is.EqualTo(1));
        var result = analysis.Results.Single();
        Assert.That(result.IsExcluded, Is.True);
        Assert.That(result.Occurrence.LinkKind, Is.EqualTo(kind));
        Assert.That(result.Resolution, Is.Null);
        Assert.That(result.IsRedlink, Is.False);
        Assert.That(analysis.AnalyzedOccurrenceCount, Is.Zero);
    }

    [TestCase("[[|label]]")]
    [TestCase("[[{{Example}}]]")]
    [TestCase("[[File:]]")]
    public async Task Analyze_UnsupportedOccurrence_IsRetainedWithoutQuery(string text)
    {
        var analysis = await CreateAnalyzer(UnexpectedQuery).AnalyzeAsync(text);
        Assert.That(analysis.UnsupportedOccurrenceCount, Is.EqualTo(1));
        Assert.That(analysis.Results.Single().IsUnsupported, Is.True);
        Assert.That(analysis.Results.Single().Resolution, Is.Null);
    }

    [Test]
    public async Task Analyze_UnknownPrefix_QueriesWithoutChangingClassification()
    {
        var analyzer = CreateAnalyzer((query, _) =>
        {
            Assert.That(QueryTitles(query), Is.EqualTo(new[] { "Unknown:Example" }));
            return Task.FromResult("""{"query":{"pages":[{"title":"Unknown:Example","ns":0,"missing":true}]}}""");
        });
        var result = (await analyzer.AnalyzeAsync("[[Unknown:Example]]")).Results.Single();
        Assert.That(result.Occurrence.LinkKind, Is.EqualTo(WikilinkKind.Unknown));
        Assert.That(result.IsMissingPage, Is.True);
        Assert.That(result.IsRedlink, Is.False);
    }

    [Test]
    public async Task Analyze_NestedFileCaption_RetainsOverlappingSourceRanges()
    {
        const string text = "[[File:A.jpg|thumb|[[USA]]]]";
        var analysis = await WithResponse("""
            {"query":{"redirects":[{"from":"USA","to":"United States"}],"pages":[
            {"title":"File:A.jpg","ns":6,"pageid":1},{"title":"United States","ns":0,"pageid":2}]}}
            """).AnalyzeAsync(text);
        Assert.That(analysis.TotalOccurrenceCount, Is.EqualTo(2));
        Assert.That(analysis.Results[0].Occurrence.IsFileEmbedding, Is.True);
        Assert.That(analysis.Results[1].Occurrence.IsNested, Is.True);
        Assert.That(analysis.Results[1].IsRedirect, Is.True);
        Assert.That(analysis.Results[1].Occurrence.StartIndex, Is.EqualTo(text.IndexOf("[[USA]]", StringComparison.Ordinal)));
        Assert.That(analysis.Results[1].Occurrence.EndIndex, Is.LessThan(analysis.Results[0].Occurrence.EndIndex));
    }

    #endregion

    #region Redirect and destination classification

    [Test]
    public async Task Analyze_RedirectClassifications_RetainsObservedChains()
    {
        var analysis = await WithResponse("""
            {"query":{"redirects":[
            {"from":"A","to":"B"},{"from":"B","to":"C","tofragment":"History"},
            {"from":"Broken","to":"Missing"},{"from":"Loop","to":"Loop"},
            {"from":"Cross","to":"Template:X"}],"pages":[
            {"title":"C","ns":0,"pageid":1},{"title":"Missing","ns":0,"missing":true},
            {"title":"Template:X","ns":10,"pageid":2}]}}
            """).AnalyzeAsync("[[A]] [[Broken]] [[Loop]] [[Cross]]");
        Assert.Multiple(() =>
        {
            Assert.That(analysis.RedirectOccurrenceCount, Is.EqualTo(4));
            Assert.That(analysis.MultipleLevelRedirectOccurrenceCount, Is.EqualTo(1));
            Assert.That(analysis.SectionRedirectOccurrenceCount, Is.EqualTo(1));
            Assert.That(analysis.BrokenRedirectOccurrenceCount, Is.EqualTo(1));
            Assert.That(analysis.CircularRedirectOccurrenceCount, Is.EqualTo(1));
            Assert.That(analysis.CrossNamespaceRedirectOccurrenceCount, Is.EqualTo(1));
            Assert.That(analysis.IncompleteRedirectOccurrenceCount, Is.EqualTo(1));
            Assert.That(analysis.UnconfirmedOccurrenceCount, Is.EqualTo(1));
            Assert.That(analysis.RedlinkOccurrenceCount, Is.Zero);
            Assert.That(analysis.MissingPageOccurrenceCount, Is.Zero);
            Assert.That(analysis.Results[0].RedirectCount, Is.EqualTo(2));
            Assert.That(analysis.Results[0].Resolution!.FullTarget, Is.EqualTo("C#History"));
            Assert.That(analysis.Results[3].SourceNamespace, Is.EqualTo(0));
            Assert.That(analysis.Results[3].TargetNamespace, Is.EqualTo(10));
        });
    }

    [Test]
    public async Task Analyze_ConflictingFragments_RetainsUnconfirmedRedirect()
    {
        var analysis = await WithResponse("""
            {"query":{"redirects":[{"from":"A","to":"B","tofragment":"One"},
            {"from":"B","to":"C","tofragment":"Two"}],"pages":[{"title":"C","ns":0,"pageid":1}]}}
            """).AnalyzeAsync("[[A]]");
        Assert.That(analysis.AmbiguousFragmentRedirectOccurrenceCount, Is.EqualTo(1));
        Assert.That(analysis.Results[0].IsUnconfirmed, Is.True);
        Assert.That(analysis.Results[0].TargetExists, Is.False);
        Assert.That(analysis.Results[0].IsRedirect, Is.True);
    }

    [Test]
    public async Task Analyze_MissingPages_DistinguishesNavigationFromMetadata()
    {
        var analysis = await WithResponse("""
            {"query":{"pages":[{"title":"Missing","ns":0,"missing":true},
            {"title":"Category:X","ns":14,"missing":true},{"title":"File:X.jpg","ns":6,"missing":true},
            {"title":"Invalid","invalid":true}]}}
            """).AnalyzeAsync("[[Missing]] [[Missing|label]] [[Category:X]] [[:Category:X]] [[File:X.jpg]] [[:File:X.jpg]] [[Invalid]]");
        Assert.That(analysis.MissingPageOccurrenceCount, Is.EqualTo(6));
        Assert.That(analysis.RedlinkOccurrenceCount, Is.EqualTo(4));
        Assert.That(analysis.UniqueRedlinkTargetCount, Is.EqualTo(3));
        Assert.That(analysis.InvalidDestinationOccurrenceCount, Is.EqualTo(1));
        Assert.That(analysis.Redlinks.Select(x => x.Occurrence.OriginalText), Is.EqualTo(new[]
        { "[[Missing]]", "[[Missing|label]]", "[[:Category:X]]", "[[:File:X.jpg]]" }));
    }

    [Test]
    public async Task Analyze_InterwikiResponse_IsNotMissingPage()
    {
        var analysis = await WithResponse("""
            {"query":{"interwiki":[{"title":"Other:Example","iw":"other"}]}}
            """).AnalyzeAsync("[[Other:Example]] [[fr:Paris]]");
        Assert.That(analysis.InterwikiOccurrenceCount, Is.EqualTo(2));
        Assert.That(analysis.Results[0].IsResolved, Is.True);
        Assert.That(analysis.Results[1].IsExcluded, Is.True);
        Assert.That(analysis.HasRedlinks, Is.False);
    }

    [Test]
    public async Task Analyze_NamespaceConflict_SuppressesRedlinkClassification()
    {
        var analysis = await WithResponse("""
            {"query":{"pages":[{"title":"A","ns":10,"missing":true}]}}
            """).AnalyzeAsync("[[A]]");
        Assert.That(analysis.NamespaceConflictOccurrenceCount, Is.EqualTo(1));
        Assert.That(analysis.Results[0].SourceNamespace, Is.EqualTo(10));
        Assert.That(analysis.Results[0].IsMissingPage, Is.True);
        Assert.That(analysis.HasRedlinks, Is.False);
    }

    [TestCase("""{"query":{}}""")]
    [TestCase("""{"continue":{"continue":"-||"},"query":{"pages":[{"title":"A","missing":true}]}}""")]
    [TestCase("""{"query":{"pages":[{"title":"A","ns":0,"pageid":1,"redirect":true}]}}""")]
    public async Task Analyze_IncompleteResponse_DoesNotProduceRedlinks(string json)
    {
        var analysis = await WithResponse(json).AnalyzeAsync("[[A]]");
        Assert.That(analysis.HasUnconfirmedOccurrences, Is.True);
        Assert.That(analysis.Results[0].IsIncomplete, Is.True);
        Assert.That(analysis.HasRedlinks, Is.False);
        Assert.That(analysis.Results[0].TargetExists, Is.False);
    }

    #endregion

    #region Result model and snapshot validation

    private static WikilinkOccurrence Occurrence(string title = "A") =>
        CreateExtractor().Extract($"[[{title}]]").Single();

    private static RedirectResolution Existing(string title = "A") => new()
    {
        OriginalTitle = title,
        TargetTitle = title,
        DestinationStatus = RedirectDestinationStatus.Exists
    };

    [Test]
    public void Result_NullOccurrence_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new WikilinkAnalysisResult(null!, WikilinkAnalysisStatus.Excluded));
    }

    [Test]
    public void Result_InvalidStatus_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WikilinkAnalysisResult(Occurrence(), (WikilinkAnalysisStatus)999));
    }

    [Test]
    public void Result_ResolvedWithoutResolution_Throws()
    {
        Assert.Throws<ArgumentException>(() => new WikilinkAnalysisResult(Occurrence(), WikilinkAnalysisStatus.Resolved));
    }

    [TestCase(WikilinkAnalysisStatus.Unconfirmed)]
    [TestCase(WikilinkAnalysisStatus.Excluded)]
    [TestCase(WikilinkAnalysisStatus.Unsupported)]
    public void Result_InconsistentStatus_Throws(WikilinkAnalysisStatus status)
    {
        Assert.Throws<ArgumentException>(() => new WikilinkAnalysisResult(Occurrence(), status, Existing()));
    }

    [Test]
    public void Result_MismatchedOriginalTitle_Throws()
    {
        Assert.Throws<ArgumentException>(() => new WikilinkAnalysisResult(Occurrence(), WikilinkAnalysisStatus.Resolved, Existing("B")));
    }

    [Test]
    public void Result_UnconfirmedWithoutResolution_IsNotMissing()
    {
        var result = new WikilinkAnalysisResult(Occurrence(), WikilinkAnalysisStatus.Unconfirmed);
        Assert.That(result.DestinationStatus, Is.EqualTo(RedirectDestinationStatus.Unconfirmed));
        Assert.That(result.IsMissingPage, Is.False);
        Assert.That(result.IsRedlink, Is.False);
    }

    [Test]
    public void Snapshot_CopiesAndSortsResults()
    {
        const string text = "[[A]] [[B]]";
        var input = CreateExtractor().Extract(text).Reverse().Select(x => new WikilinkAnalysisResult(x, WikilinkAnalysisStatus.Unconfirmed)).ToList();
        var analysis = new ArticleWikilinkAnalysis(text, input);
        input.Clear();
        Assert.That(analysis.Results.Select(x => x.Occurrence.TargetTitle), Is.EqualTo(new[] { "A", "B" }));
        Assert.That(analysis.MatchesArticleText(text), Is.True);
        Assert.That(analysis.MatchesArticleText("[[B]] [[A]]"), Is.False);
        Assert.That(analysis.MatchesArticleText(text + " "), Is.False);
    }

    [Test]
    public void Snapshot_MismatchedSource_Throws()
    {
        var result = new WikilinkAnalysisResult(Occurrence(), WikilinkAnalysisStatus.Unconfirmed);
        Assert.Throws<ArgumentException>(() => new ArticleWikilinkAnalysis("[[B]]", new[] { result }));
    }

    [Test]
    public void Snapshot_InvalidTargetRange_Throws()
    {
        var link = new WikilinkOccurrence { OriginalText = "[[A]]", OriginalTarget = "A", StartIndex = 0, TargetStartIndex = 6 };
        var result = new WikilinkAnalysisResult(link, WikilinkAnalysisStatus.Unconfirmed);
        Assert.Throws<ArgumentException>(() => new ArticleWikilinkAnalysis("[[A]] A", new[] { result }));
    }

    [Test]
    public void Snapshot_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new ArticleWikilinkAnalysis(null!, Array.Empty<WikilinkAnalysisResult>()));
        Assert.Throws<ArgumentNullException>(() => new ArticleWikilinkAnalysis("", null!));
        Assert.Throws<ArgumentNullException>(() => new ArticleWikilinkAnalysis("", new WikilinkAnalysisResult[] { null! }));
    }

    #endregion

    #region Error handling and cancellation

    [Test]
    public void Analyzer_NullDependencies_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new ArticleWikilinkAnalyzer(null!, new RedirectResolver(UnexpectedQuery)));
        Assert.Throws<ArgumentNullException>(() => new ArticleWikilinkAnalyzer(CreateExtractor(), null!));
    }

    [Test]
    public async Task Analyze_NullText_Throws()
    {
        await Assert.ThatAsync(async () => await CreateAnalyzer(UnexpectedQuery).AnalyzeAsync(null!), Throws.TypeOf<ArgumentNullException>());
    }

    [TestCase("")]
    [TestCase("[[A]]")]
    public async Task Analyze_PreCancelledToken_DoesNotQuery(string text)
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThatAsync(async () => await CreateAnalyzer(UnexpectedQuery).AnalyzeAsync(text, cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public async Task Analyze_CancellationDuringQuery_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var analyzer = CreateAnalyzer((_, token) =>
        {
            Assert.That(token, Is.EqualTo(cancellation.Token));
            cancellation.Cancel();
            return Task.FromResult("""{"query":{"pages":[]}}""");
        });
        await Assert.ThatAsync(async () => await analyzer.AnalyzeAsync("[[A]]", cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public async Task Analyze_ApiError_PropagatesFailure()
    {
        var analyzer = WithResponse("""{"error":{"code":"failed","info":"Example failure"}}""");
        await Assert.ThatAsync(async () => await analyzer.AnalyzeAsync("[[A]]"), Throws.TypeOf<InvalidOperationException>());
    }

    [Test]
    public async Task Analyze_QueryException_PropagatesFailure()
    {
        var failure = new InvalidOperationException(
            "Example transport failure");

        var analyzer = CreateAnalyzer(
            (_, _) => Task.FromException<string>(failure));

        await Assert.ThatAsync(
            async () => await analyzer.AnalyzeAsync("[[A]]"),
            Throws.TypeOf<InvalidOperationException>()
                .And.SameAs(failure));
    }

    #endregion
}
