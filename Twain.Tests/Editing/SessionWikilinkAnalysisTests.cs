using NUnit.Framework;
using System.Xml;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.Editing;
using Twain.Core.Parse.Wikilinks;
using Twain.Tests.Infrastructure;

namespace Twain.Tests.Editing;

/// <summary>
/// Tests session-aware wikilink analysis without contacting
/// a live MediaWiki installation.
/// </summary>
/// <remarks>
/// Uses the production session, metadata, extraction and
/// redirect resolution components with controlled API responses.
/// </remarks>
[TestFixture]
[Category("SessionWikilinkAnalysis")]
public sealed class SessionWikilinkAnalysisTests
{
    private const string WikiUrl =
        "https://example.invalid/w/";

    private const string OtherWikiUrl =
        "https://other.example.invalid/w/";

    private static readonly TimeSpan TestTimeout =
        TimeSpan.FromSeconds(5);

    private const string ExistingPageResponse = """
        {
            "query": {
                "pages": [
                    {
                        "pageid": 123,
                        "ns": 0,
                        "title": "Sandbox"
                    }
                ]
            }
        }
        """;

    #region Test infrastructure

    /// <summary>
    /// Creates an API editor using controlled API operations.
    /// </summary>
    private static AsyncApiEdit CreateEditor(
        FakeApiEditModernOperations operations,
        string wikiUrl = WikiUrl)
    {
        return new AsyncApiEdit(
            new ApiEdit(wikiUrl),
            operations);
    }

    /// <summary>
    /// Creates controlled site information without network
    /// requests or global cache access.
    /// </summary>
    private static SiteInfo CreateSite(
        AsyncApiEdit editor,
        bool includeNamespaces = true,
        bool includeInterwikis = true)
    {
        XmlDocument document = new();

        document.LoadXml("""
            <query>
                <namespaces>
                    <ns id="0" canonical="" />
                    <ns id="1" canonical="Talk">Talk</ns>
                    <ns id="4" canonical="Project">Wikipedia</ns>
                    <ns id="6" canonical="File">File</ns>
                    <ns id="10" canonical="Template">Template</ns>
                    <ns id="12" canonical="Help">Help</ns>
                    <ns id="14" canonical="Category">Category</ns>
                </namespaces>
                <namespacealiases>
                    <ns id="4">WP</ns>
                    <ns id="6">Image</ns>
                </namespacealiases>
                <interwikimap>
                    <iw prefix="commons"
                        url="https://commons.wikimedia.org/wiki/$1" />
                    <iw prefix="fr"
                        url="https://fr.wikipedia.org/wiki/$1" />
                </interwikimap>
            </query>
            """);

        XmlElement query = document.DocumentElement!;

        SiteNamespaceMetadata? namespaceMetadata = null;
        SiteInterwikiMetadata? interwikiMetadata = null;

        if (includeNamespaces)
        {
            Assert.That(
                SiteNamespaceParser.TryParse(
                    query,
                    out namespaceMetadata),
                Is.True);

            Assert.That(namespaceMetadata, Is.Not.Null);
        }

        if (includeInterwikis)
        {
            Assert.That(
                SiteInterwikiParser.TryParse(
                    query,
                    out interwikiMetadata),
                Is.True);

            Assert.That(interwikiMetadata, Is.Not.Null);
        }

        return new SiteInfo(
            editor.SynchronousEditor,
            namespaceMetadata,
            interwikiMetadata);
    }

    /// <summary>
    /// Creates a controlled session with matching wiki metadata.
    /// </summary>
    private static Session CreateSession(
        FakeApiEditModernOperations operations)
    {
        AsyncApiEdit editor = CreateEditor(operations);

        return new Session(
            editor,
            CreateSite(editor));
    }

    #endregion

    #region Constructor validation

    [Test]
    public void Constructor_WhenEditorIsNull_Throws()
    {
        Assert.That(
            () => new Session(null!, null),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void Constructor_PreservesEditorAndSite()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);
        SiteInfo site = CreateSite(editor);

        Session session = new(editor, site);

        Assert.Multiple(() =>
        {
            Assert.That(session.Editor, Is.SameAs(editor));
            Assert.That(session.Site, Is.SameAs(site));
            Assert.That(operations.QueryApiCallCount, Is.Zero);
            Assert.That(operations.QueryApiJsonCallCount, Is.Zero);
        });
    }

    [Test]
    public void Constructor_AllowsMissingSiteInformation()
    {
        AsyncApiEdit editor = CreateEditor(new());

        Session session = new(editor, null);

        Assert.That(session.Editor, Is.SameAs(editor));
        Assert.That(session.Site, Is.Null);
    }

    #endregion

    #region Input validation

    [Test]
    public async Task Analyze_WhenArticleTextIsNull_Throws()
    {
        FakeApiEditModernOperations operations = new();

        Session session = CreateSession(operations);

        await Assert.ThatAsync(
            async () => await session.AnalyzeWikilinksAsync(null!),
            Throws.TypeOf<ArgumentNullException>());

        Assert.That(operations.QueryApiJsonCallCount, Is.Zero);
    }

    [Test]
    public async Task Analyze_WhenAlreadyCancelled_DoesNotQuery()
    {
        FakeApiEditModernOperations operations = new();

        Session session = CreateSession(operations);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        Task<ArticleWikilinkAnalysis> analysisTask =
            session.AnalyzeWikilinksAsync(
                "[[Sandbox]]",
                cancellation.Token);

        await Assert.ThatAsync(
            async () => await analysisTask,
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That(analysisTask.IsCanceled, Is.True);
        Assert.That(operations.QueryApiJsonCallCount, Is.Zero);
    }

    #endregion

    #region Metadata validation

    [Test]
    public async Task Analyze_WhenSiteIsMissing_Throws()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        Session session = new(editor, null);

        await Assert.ThatAsync(
            async () => await session.AnalyzeWikilinksAsync(
                "[[Sandbox]]"),
            Throws.TypeOf<InvalidOperationException>());

        Assert.That(operations.QueryApiJsonCallCount, Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Analyze_WhenNamespaceMetadataIsMissing_Throws(
        bool includeInterwikis)
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        SiteInfo site = CreateSite(
            editor,
            includeNamespaces: false,
            includeInterwikis: includeInterwikis);

        Session session = new(editor, site);

        await Assert.ThatAsync(
            async () => await session.AnalyzeWikilinksAsync(
                "[[Sandbox]]"),
            Throws.TypeOf<InvalidOperationException>());

        Assert.That(operations.QueryApiJsonCallCount, Is.Zero);
    }

    [Test]
    public async Task Analyze_WhenMetadataBelongsToAnotherWiki_Throws()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        AsyncApiEdit otherEditor = CreateEditor(
            new FakeApiEditModernOperations(),
            OtherWikiUrl);

        SiteInfo site = CreateSite(otherEditor);

        Session session = new(editor, site);

        await Assert.ThatAsync(
            async () => await session.AnalyzeWikilinksAsync(
                "[[Sandbox]]"),
            Throws.TypeOf<InvalidOperationException>());

        Assert.That(operations.QueryApiJsonCallCount, Is.Zero);
    }

    [Test]
    public async Task Analyze_WhenInterwikiMetadataIsMissing_ResolvesLocalLinks()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = ExistingPageResponse
        };

        AsyncApiEdit editor = CreateEditor(operations);

        SiteInfo site = CreateSite(
            editor,
            includeInterwikis: false);

        Session session = new(editor, site);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync("[[Sandbox]]");

        Assert.Multiple(() =>
        {
            Assert.That(analysis.Results, Has.Count.EqualTo(1));
            Assert.That(analysis.Results.Single().TargetExists, Is.True);
            Assert.That(operations.QueryApiJsonCallCount, Is.EqualTo(1));
        });
    }

    #endregion

    #region Analysis without API requests

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("Article text without wikilinks.")]
    public async Task Analyze_WhenNoWikilinksExist_DoesNotQuery(
        string articleText)
    {
        FakeApiEditModernOperations operations = new();

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync(articleText);

        Assert.Multiple(() =>
        {
            Assert.That(analysis.OriginalText, Is.EqualTo(articleText));
            Assert.That(analysis.Results, Is.Empty);
            Assert.That(operations.QueryApiJsonCallCount, Is.Zero);
            Assert.That(operations.QueryApiCallCount, Is.Zero);
        });
    }

    [TestCase("[[#History]]")]
    [TestCase("[[#History|History section]]")]
    [TestCase("[[commons:Example]]")]
    [TestCase("[[fr:Paris]]")]
    public async Task Analyze_WhenLinksDoNotRequireResolution_DoesNotQuery(
        string articleText)
    {
        FakeApiEditModernOperations operations = new();

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync(articleText);

        Assert.Multiple(() =>
        {
            Assert.That(analysis.Results, Has.Count.EqualTo(1));
            Assert.That(analysis.Results.Single().IsExcluded, Is.True);
            Assert.That(analysis.AnalyzedOccurrenceCount, Is.Zero);
            Assert.That(operations.QueryApiJsonCallCount, Is.Zero);
        });
    }

    #endregion

    #region Destination resolution

    [Test]
    public async Task Analyze_ExistingPage_ReturnsResolvedDestination()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = ExistingPageResponse
        };

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync("[[Sandbox]]");

        WikilinkAnalysisResult result = analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.TargetExists, Is.True);
            Assert.That(result.IsRedirect, Is.False);
            Assert.That(result.IsRedlink, Is.False);
            Assert.That(result.Resolution!.TargetTitle, Is.EqualTo("Sandbox"));
            Assert.That(operations.QueryApiJsonCallCount, Is.EqualTo(1));
            Assert.That(result.IsNormalWikilink, Is.True);
        });
    }

    [Test]
    public async Task Analyze_RedirectedPage_ReturnsRedirectResolution()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = """
                {
                    "query": {
                        "redirects": [
                            {
                                "from": "USA",
                                "to": "United States"
                            }
                        ],
                        "pages": [
                            {
                                "pageid": 123,
                                "ns": 0,
                                "title": "United States"
                            }
                        ]
                    }
                }
                """
        };

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync("[[USA]]");

        WikilinkAnalysisResult result = analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsRedirect, Is.True);
            Assert.That(result.TargetExists, Is.True);
            Assert.That(result.IsRedlink, Is.False);
            Assert.That(result.RedirectCount, Is.EqualTo(1));
            Assert.That(
                result.Resolution!.TargetTitle,
                Is.EqualTo("United States"));
            Assert.That(result.IsNormalWikilink, Is.False);
        });
    }

    [Test]
    public async Task Analyze_MissingPage_ReturnsRedlink()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = """
                {
                    "query": {
                        "pages": [
                            {
                                "ns": 0,
                                "title": "Missing page",
                                "missing": true
                            }
                        ]
                    }
                }
                """
        };

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync("[[Missing page]]");

        WikilinkAnalysisResult result = analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsResolved, Is.True);
            Assert.That(result.IsRedlink, Is.True);
            Assert.That(result.IsRedirect, Is.False);
            Assert.That(result.TargetExists, Is.False);
            Assert.That(
                result.DestinationStatus,
                Is.EqualTo(RedirectDestinationStatus.Missing));
            Assert.That(result.IsNormalWikilink, Is.False);
        });
    }

    [Test]
    public async Task Analyze_RepeatedWikilinks_DeduplicatesQueries()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = ExistingPageResponse
        };

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync(
                "[[Sandbox]] [[Sandbox|Example]] [[Sandbox#History]]");

        Assert.Multiple(() =>
        {
            Assert.That(analysis.Results, Has.Count.EqualTo(3));
            Assert.That(analysis.UniqueAnalyzedTargetCount, Is.EqualTo(1));
            Assert.That(operations.QueryApiJsonCallCount, Is.EqualTo(1));

            Assert.That(
                analysis.Results[1].Resolution,
                Is.SameAs(analysis.Results[0].Resolution));

            Assert.That(
                analysis.Results[2].Resolution,
                Is.SameAs(analysis.Results[0].Resolution));

            Assert.That(
                analysis.Results.All(result => result.IsNormalWikilink),
                Is.True);
        });
    }

    [Test]
    public async Task Analyze_MixedLinks_UsesWikiSpecificMetadata()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = ExistingPageResponse
        };

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync(
                "[[Sandbox]] [[commons:Example]] [[#History]]");

        Assert.Multiple(() =>
        {
            Assert.That(analysis.Results, Has.Count.EqualTo(3));
            Assert.That(analysis.Results[0].TargetExists, Is.True);
            Assert.That(analysis.Results[1].IsExcluded, Is.True);
            Assert.That(analysis.Results[1].Occurrence.IsInterwiki, Is.True);
            Assert.That(analysis.Results[2].IsExcluded, Is.True);
            Assert.That(analysis.UniqueAnalyzedTargetCount, Is.EqualTo(1));
            Assert.That(operations.QueryApiJsonCallCount, Is.EqualTo(1));
            Assert.That(
                analysis.Results[0].IsNormalWikilink,
                Is.True);

            Assert.That(
                analysis.Results[1].IsNormalWikilink,
                Is.False);

            Assert.That(
                analysis.Results[2].IsNormalWikilink,
                Is.False);
        });
    }

    [Test]
    public async Task Analyze_BrokenRedirect_IsNotNormalWikilinkOrRedlink()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = """
            {
                "query": {
                    "redirects": [
                        {
                            "from": "Old page",
                            "to": "Missing page"
                        }
                    ],
                    "pages": [
                        {
                            "ns": 0,
                            "title": "Missing page",
                            "missing": true
                        }
                    ]
                }
            }
            """
        };

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync("[[Old page]]");

        WikilinkAnalysisResult result =
            analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsRedirect, Is.True);
            Assert.That(result.IsNormalWikilink, Is.False);
            Assert.That(result.IsRedlink, Is.False);
            Assert.That(result.TargetExists, Is.False);

            Assert.That(
                result.DestinationStatus,
                Is.EqualTo(RedirectDestinationStatus.Missing));
        });
    }

    [Test]
    public async Task Analyze_InvalidDestination_IsNotHighlighted()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = """
            {
                "query": {
                    "pages": [
                        {
                            "ns": 0,
                            "title": "Invalid page",
                            "invalid": true
                        }
                    ]
                }
            }
            """
        };

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync("[[Invalid page]]");

        WikilinkAnalysisResult result =
            analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsNormalWikilink, Is.False);
            Assert.That(result.IsRedlink, Is.False);
            Assert.That(result.IsRedirect, Is.False);

            Assert.That(
                result.DestinationStatus,
                Is.EqualTo(RedirectDestinationStatus.Invalid));
        });
    }

    [TestCase("Category:Example", 14)]
    [TestCase("File:Example.png", 6)]
    public async Task Analyze_ExistingNonArticleLink_IsNotNormalWikilink(
    string title,
    int namespaceId)
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = $$"""
            {
                "query": {
                    "pages": [
                        {
                            "pageid": 123,
                            "ns": {{namespaceId}},
                            "title": "{{title}}"
                        }
                    ]
                }
            }
            """
        };

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync($"[[{title}]]");

        WikilinkAnalysisResult result =
            analysis.Results.Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.TargetExists, Is.True);
            Assert.That(result.IsNormalWikilink, Is.False);
            Assert.That(result.IsRedlink, Is.False);
            Assert.That(result.IsRedirect, Is.False);
        });
    }
    #endregion

    #region Editor integration

    [Test]
    public async Task Analyze_ReusesExistingApiEditor()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = ExistingPageResponse
        };

        Session session = CreateSession(operations);

        AsyncApiEdit originalEditor = session.Editor;
        ApiEdit originalApiEditor = originalEditor.SynchronousEditor;

        var originalState = originalEditor.State;

        await session.AnalyzeWikilinksAsync("[[Sandbox]]");

        Assert.Multiple(() =>
        {
            Assert.That(session.Editor, Is.SameAs(originalEditor));

            Assert.That(
                operations.QueryApiJsonEditor,
                Is.SameAs(originalApiEditor));

            Assert.That(
                originalEditor.SynchronousEditor,
                Is.SameAs(originalApiEditor));

            Assert.That(originalEditor.State, Is.EqualTo(originalState));
            Assert.That(originalEditor.IsActive, Is.False);
            Assert.That(operations.ResetCallCount, Is.Zero);
            Assert.That(operations.QueryApiCallCount, Is.Zero);
            Assert.That(operations.QueryApiJsonCallCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Analyze_RepeatedAnalysis_UsesFreshApiResults()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonResult = ExistingPageResponse
        };

        Session session = CreateSession(operations);

        ArticleWikilinkAnalysis first =
            await session.AnalyzeWikilinksAsync("[[Sandbox]]");

        ArticleWikilinkAnalysis second =
            await session.AnalyzeWikilinksAsync("[[Sandbox]]");

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Not.SameAs(second));
            Assert.That(first.Results.Single().TargetExists, Is.True);
            Assert.That(second.Results.Single().TargetExists, Is.True);
            Assert.That(operations.QueryApiJsonCallCount, Is.EqualTo(2));
        });
    }

    #endregion

    #region Failure handling

    [Test]
    public async Task Analyze_WhenApiQueryFails_PropagatesFailure()
    {
        InvalidOperationException expectedException =
            new("Controlled API failure.");

        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonHandler =
                (_, _, _) => throw expectedException
        };

        Session session = CreateSession(operations);

        await Assert.ThatAsync(
            async () => await session.AnalyzeWikilinksAsync(
                "[[Sandbox]]"),
            Throws.Exception.SameAs(expectedException));

        Assert.Multiple(() =>
        {
            Assert.That(session.Editor.IsActive, Is.False);
            Assert.That(operations.QueryApiJsonCallCount, Is.EqualTo(1));
            Assert.That(operations.ResetCallCount, Is.Zero);
        });
    }

    [Test]
    public async Task Analyze_AfterApiFailure_CanAnalyzeAgain()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonHandler = (_, _, _) =>
                throw new InvalidOperationException(
                    "Controlled API failure.")
        };

        Session session = CreateSession(operations);

        await Assert.ThatAsync(
            async () => await session.AnalyzeWikilinksAsync(
                "[[Sandbox]]"),
            Throws.TypeOf<InvalidOperationException>());

        operations.QueryApiJsonHandler = null;
        operations.QueryApiJsonResult = ExistingPageResponse;

        ArticleWikilinkAnalysis analysis =
            await session.AnalyzeWikilinksAsync("[[Sandbox]]");

        Assert.Multiple(() =>
        {
            Assert.That(analysis.Results.Single().TargetExists, Is.True);
            Assert.That(operations.QueryApiJsonCallCount, Is.EqualTo(2));
            Assert.That(session.Editor.IsActive, Is.False);
            Assert.That(operations.ResetCallCount, Is.Zero);
        });
    }

    #endregion

    #region Cancellation

    [TestCase(false)]
    [TestCase(true)]
    public async Task Analyze_ActiveQuery_SupportsCancellation(
        bool cancelThroughAbort)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);
        using CancellationTokenSource cancellation = new();

        FakeApiEditModernOperations operations = new()
        {
            QueryApiJsonHandler = (_, _, token) =>
            {
                started.Set();

                if (!release.Wait(TimeSpan.FromSeconds(10)))
                {
                    throw new TimeoutException(
                        "The blocked query was not released.");
                }

                token.ThrowIfCancellationRequested();

                return ExistingPageResponse;
            }
        };

        Session session = CreateSession(operations);

        Task<ArticleWikilinkAnalysis> analysisTask =
            session.AnalyzeWikilinksAsync(
                "[[Sandbox]]",
                cancellation.Token);

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True,
                "The analysis query did not start.");

            Assert.That(session.Editor.IsActive, Is.True);

            if (cancelThroughAbort)
            {
                session.Editor.Abort();
            }
            else
            {
                cancellation.Cancel();
            }

            Assert.That(
                operations.QueryApiJsonCancellationToken
                    .IsCancellationRequested,
                Is.True);
        }
        finally
        {
            release.Set();
        }

        await Assert.ThatAsync(
            async () => await analysisTask.WaitAsync(TestTimeout),
            Throws.InstanceOf<OperationCanceledException>());

        Assert.Multiple(() =>
        {
            Assert.That(analysisTask.IsCanceled, Is.True);
            Assert.That(session.Editor.IsActive, Is.False);
            Assert.That(operations.ResetCallCount, Is.Zero);
        });

        // Verify that cancellation does not prevent
        // subsequent analysis using the same editor.

        operations.QueryApiJsonHandler = null;
        operations.QueryApiJsonResult = ExistingPageResponse;

        ArticleWikilinkAnalysis subsequentAnalysis =
            await session.AnalyzeWikilinksAsync("[[Sandbox]]");

        Assert.Multiple(() =>
        {
            Assert.That(
                subsequentAnalysis.Results.Single().TargetExists,
                Is.True);

            Assert.That(operations.QueryApiJsonCallCount, Is.EqualTo(2));
            Assert.That(session.Editor.IsActive, Is.False);
        });
    }

    #endregion
}