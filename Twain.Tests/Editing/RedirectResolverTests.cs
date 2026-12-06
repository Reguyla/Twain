using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Twain.Core.API;

namespace Twain.Tests.Editing;

/// <summary>
/// Tests batched MediaWiki redirect resolution using controlled
/// JSON responses without requiring network access.
/// </summary>
[TestFixture]
[Category("RedirectResolver")]
public class RedirectResolverTests
{
    /// <summary>
    /// Creates a resolver that returns a controlled API response.
    /// </summary>
    private static RedirectResolver CreateResolver(string response) =>
        new((query, token) => Task.FromResult(response));

    /// <summary>
    /// Resolves a single title using a supplied query response object.
    /// </summary>
    private static async Task<RedirectResolution> Resolve(string query, string title = "A") =>
        (await CreateResolver("{\"query\":" + query + "}").ResolveAsync(new[] { title }))[title];

    [Test]
    public async Task ResolveAsync_WhenPageIsNotRedirect_ReturnsOriginalTitle()
    {
        var r = await Resolve("""
            {
                "pages": [
                    {
                        "title": "A",
                        "ns": 0,
                        "pageid": 1
                    }
                ]
            }
            """);
        Assert.That(r.OriginalTitle, Is.EqualTo("A"));
        Assert.That(r.NormalizedTitle, Is.EqualTo("A"));
        Assert.That(r.TargetTitle, Is.EqualTo("A"));
        Assert.That(r.IsCircular, Is.False);
        Assert.That(r.FullTarget, Is.EqualTo("A"));
        Assert.That(r.IsResolved, Is.True);
        Assert.That(r.TargetExists, Is.True);
        Assert.That(r.IsRedirect, Is.False);
        Assert.That(r.RedirectCount, Is.Zero);
        Assert.That(r.CanBypass, Is.False);
    }

    [Test]
    public async Task ResolveAsync_WhenPageIsRedirect_ReturnsDestination()
    {
        var r = await Resolve("""
            {
                "redirects": [
                    {
                        "from": "A",
                        "to": "B"
                    }
                ],
                "pages": [
                    {
                        "title": "B",
                        "ns": 0,
                        "pageid": 1
                    }
                ]
            }
            """);
        Assert.That(r.OriginalTitle, Is.EqualTo("A"));
        Assert.That(r.NormalizedTitle, Is.EqualTo("A"));
        Assert.That(r.IsRedirect, Is.True);
        Assert.That(r.RedirectCount, Is.EqualTo(1));
        Assert.That(r.TargetTitle, Is.EqualTo("B"));
        Assert.That(r.FullTarget, Is.EqualTo("B"));
        Assert.That(r.RedirectChain, Is.EqualTo(new[] { new RedirectStep("A", "B", "") }));
        Assert.That(r.IsResolved, Is.True);
        Assert.That(r.TargetExists, Is.True);
        Assert.That(r.IsCircular, Is.False);
        Assert.That(r.SourceNamespace, Is.Null);
        Assert.That(r.TargetNamespace, Is.EqualTo(0));
        Assert.That(r.CanBypass, Is.True);
    }

    [Test]
    public async Task ResolveAsync_WhenMultipleTitlesSubmitted_ResolvesEachTitle()
    {
        var resolver = CreateResolver("""
            {
                "query": {
                    "redirects": [
                        {
                            "from": "USA",
                            "to": "United States"
                        },
                        {
                            "from": "UK",
                            "to": "United Kingdom"
                        }
                    ],
                    "pages": [
                        {
                            "title": "United States",
                            "pageid": 1
                        },
                        {
                            "title": "United Kingdom",
                            "pageid": 2
                        },
                        {
                            "title": "France",
                            "pageid": 3
                        }
                    ]
                }
            }
            """);
        var r = await resolver.ResolveAsync(new[] { "USA", "UK", "France" });
        Assert.That(r.Count, Is.EqualTo(3));
        Assert.That(r["USA"].TargetTitle, Is.EqualTo("United States"));
        Assert.That(r["UK"].TargetTitle, Is.EqualTo("United Kingdom"));
        Assert.That(r["USA"].CanBypass, Is.True);
        Assert.That(r["UK"].CanBypass, Is.True);
        Assert.That(r["France"].TargetTitle, Is.EqualTo("France"));
        Assert.That(r["France"].CanBypass, Is.False);
    }

    [Test]
    public async Task ResolveAsync_WhenTitleIsNormalized_PreservesOriginalTitle()
    {
        var r = await Resolve("""
            {
                "normalized": [
                    {
                        "from": "example_redirect",
                        "to": "Example redirect"
                    }
                ],
                "redirects": [
                    {
                        "from": "Example redirect",
                        "to": "Example article"
                    }
                ],
                "pages": [
                    {
                        "title": "Example article",
                        "pageid": 1
                    }
                ]
            }
            """, "example_redirect");
        Assert.That(r.OriginalTitle, Is.EqualTo("example_redirect"));
        Assert.That(r.NormalizedTitle, Is.EqualTo("Example redirect"));
        Assert.That(r.TargetTitle, Is.EqualTo("Example article"));
        Assert.That(r.IsRedirect, Is.True);
        Assert.That(r.IsResolved, Is.True);
        Assert.That(r.CanBypass, Is.True);
    }

    [Test]
    public async Task ResolveAsync_WhenTitleIsConverted_PreservesCanonicalTitle()
    {
        var r = await Resolve("""
            {
                "normalized": [
                    {
                        "from": "a",
                        "to": "A"
                    }
                ],
                "converted": [
                    {
                        "from": "A",
                        "to": "B"
                    }
                ],
                "redirects": [
                    {
                        "from": "B",
                        "to": "C"
                    }
                ],
                "pages": [
                    {
                        "title": "C",
                        "pageid": 1
                    }
                ]
            }
            """, "a");
        Assert.That(r.NormalizedTitle, Is.EqualTo("A"));
        Assert.That(r.ConvertedTitle, Is.EqualTo("B"));
        Assert.That(r.TargetTitle, Is.EqualTo("C"));
        Assert.That(r.CanBypass, Is.True);
    }

    [Test]
    public async Task ResolveAsync_WhenTitlesRepeat_DeduplicatesAndEncodesQuery()
    {
        var queries = new List<string>();
        var resolver = new RedirectResolver((query, token) =>
        {
            queries.Add(query);
            return Task.FromResult("""
                {
                    "query": {
                        "pages": []
                    }
                }
                """);
        });
        var r = await resolver.ResolveAsync(new[] { "A & B", "A & B", "C" });
        Assert.That(r.Count, Is.EqualTo(2));
        Assert.That(queries, Is.EqualTo(new[] { "titles=A%20%26%20B%7CC&redirects=1&prop=info&converttitles=1&formatversion=2" }));
    }

    [Test]
    public async Task ResolveAsync_WhenChainTargetsSection_PreservesStepsAndFragment()
    {
        var r = await Resolve("""
            {
                "redirects": [
                    {
                        "from": "A",
                        "to": "B"
                    },
                    {
                        "from": "B",
                        "to": "C",
                        "tofragment": "History"
                    }
                ],
                "pages": [
                    {
                        "title": "C",
                        "pageid": 1
                    }
                ]
            }
            """);
        Assert.That(r.RedirectCount, Is.EqualTo(2));
        Assert.That(r.IsMultipleLevelRedirect, Is.True);
        Assert.That(r.IsSectionRedirect, Is.True);
        Assert.That(r.FullTarget, Is.EqualTo("C#History"));
        Assert.That(r.RedirectChain[1].Fragment, Is.EqualTo("History"));
        Assert.That(r.CanBypass, Is.True);
    }

    [Test]
    public async Task ResolveAsync_WhenFragmentsConflict_DisallowsBypass()
    {
        var r = await Resolve("""
            {
                "redirects": [
                    {
                        "from": "A",
                        "to": "B",
                        "tofragment": "One"
                    },
                    {
                        "from": "B",
                        "to": "C",
                        "tofragment": "Two"
                    }
                ],
                "pages": [
                    {
                        "title": "C",
                        "pageid": 1
                    }
                ]
            }
            """);
        Assert.That(r.HasAmbiguousFragment, Is.True);
        Assert.That(r.CanBypass, Is.False);
    }

    [Test]
    public async Task ResolveAsync_WhenChainIsCircular_DisallowsBypass()
    {
        var r = await Resolve("""
            {
                "redirects": [
                    {
                        "from": "A",
                        "to": "B"
                    },
                    {
                        "from": "B",
                        "to": "A"
                    }
                ]
            }
            """);
        Assert.That(r.IsCircular, Is.True);
        Assert.That(r.RedirectCount, Is.EqualTo(2));
        Assert.That(r.IsBrokenRedirect, Is.False);
        Assert.That(r.CanBypass, Is.False);
    }

    [TestCase("""{"title":"B","missing":true}""", RedirectDestinationStatus.Missing, true)]
    [TestCase("""{"title":"B","invalid":true}""", RedirectDestinationStatus.Invalid, false)]
    [TestCase("""{"title":"B"}""", RedirectDestinationStatus.Unconfirmed, false)]
    public async Task ResolveAsync_WhenDestinationStatusVaries_ClassifiesResult(string page, RedirectDestinationStatus status, bool broken)
    {
        var r = await Resolve("{\"redirects\":[{\"from\":\"A\",\"to\":\"B\"}],\"pages\":[" + page + "]}");
        Assert.That(r.DestinationStatus, Is.EqualTo(status));
        Assert.That(r.IsBrokenRedirect, Is.EqualTo(broken));
        Assert.That(r.CanBypass, Is.False);
    }

    [Test]
    public async Task ResolveAsync_WhenOrdinaryPageIsMissing_IsNotBrokenRedirect()
    {
        var r = await Resolve("""
            {
                "pages": [
                    {
                        "title": "A",
                        "missing": true
                    }
                ]
            }
            """);
        Assert.That(r.IsBrokenRedirect, Is.False);
        Assert.That(r.DestinationStatus, Is.EqualTo(RedirectDestinationStatus.Missing));
    }

    [Test]
    public async Task ResolveAsync_WhenDestinationIsStillRedirect_MarksIncomplete()
    {
        var r = await Resolve("""
            {
                "redirects": [
                    {
                        "from": "A",
                        "to": "B"
                    }
                ],
                "pages": [
                    {
                        "title": "B",
                        "pageid": 1,
                        "redirect": true
                    }
                ]
            }
            """);
        Assert.That(r.IsIncomplete, Is.True);
        Assert.That(r.CanBypass, Is.False);
    }

    [Test]
    public async Task ResolveAsync_WhenDestinationIsOmitted_MarksIncomplete()
    {
        var r = await Resolve("""
            {
                "redirects": [
                    {
                        "from": "A",
                        "to": "B"
                    }
                ]
            }
            """);
        Assert.That(r.IsIncomplete, Is.True);
        Assert.That(r.IsCircular, Is.False);
        Assert.That(r.IsBrokenRedirect, Is.False);
        Assert.That(r.CanBypass, Is.False);
    }

    [Test]
    public async Task ResolveAsync_WhenNamespacesDiffer_IdentifiesCrossNamespaceRedirect()
    {
        var r = await Resolve("""
            {
                "redirects": [
                    {
                        "from": "A",
                        "to": "Project:B"
                    }
                ],
                "pages": [
                    {
                        "title": "A",
                        "ns": 0,
                        "pageid": 1,
                        "redirect": true
                    },
                    {
                        "title": "Project:B",
                        "ns": 4,
                        "pageid": 2
                    }
                ]
            }
            """);
        Assert.That(r.SourceNamespace, Is.EqualTo(0));
        Assert.That(r.TargetNamespace, Is.EqualTo(4));
        Assert.That(r.IsCrossNamespaceRedirect, Is.True);
        Assert.That(r.CanBypass, Is.False);
    }

    [Test]
    public async Task ResolveAsync_WhenDestinationIsInterwiki_DisallowsBypass()
    {
        var r = await Resolve("""
            {
                "redirects": [
                    {
                        "from": "A",
                        "to": "w:B"
                    }
                ],
                "interwiki": [
                    {
                        "title": "w:B",
                        "iw": "w"
                    }
                ]
            }
            """);
        Assert.That(r.IsInterwiki, Is.True);
        Assert.That(r.IsBrokenRedirect, Is.False);
        Assert.That(r.CanBypass, Is.False);
    }

    [Test]
    public async Task ResolveAsync_WhenResponseHasContinuation_MarksIncomplete()
    {
        var resolver = CreateResolver("""
            {
                "continue": {
                    "continue": "x"
                },
                "query": {
                    "redirects": [
                        {
                            "from": "A",
                            "to": "B"
                        }
                    ],
                    "pages": [
                        {
                            "title": "B",
                            "pageid": 1
                        }
                    ]
                }
            }
            """);
        var r = (await resolver.ResolveAsync(new[] { "A" }))["A"];
        Assert.That(r.IsIncomplete, Is.True);
        Assert.That(r.CanBypass, Is.False);
    }

    [Test]
    public async Task ResolveAsync_WhenTitlesExceedBatchLimit_SplitsRequests()
    {
        var sizes = new List<int>();
        var resolver = new RedirectResolver((query, token) =>
        {
            sizes.Add(Uri.UnescapeDataString(query.Split('&')[0][7..]).Split('|').Length);
            return Task.FromResult("""
                {
                    "query": {
                        "pages": []
                    }
                }
                """);
        });
        var r = await resolver.ResolveAsync(Enumerable.Range(1, 101).Select(i => $"Page {i}"));
        Assert.That(sizes, Is.EqualTo(new[] { 50, 50, 1 }));
        Assert.That(r.Count, Is.EqualTo(101));
    }

    [Test]
    public async Task ResolveAsync_WhenInputIsEmptyOrInvalid_DoesNotQuery()
    {
        var resolver = new RedirectResolver((query, token) => throw new AssertionException("Unexpected query"));
        Assert.That(await resolver.ResolveAsync(Array.Empty<string>()), Is.Empty);
        var r = await resolver.ResolveAsync(new[] { "", " ", "A|B", "A#Section" });
        Assert.That(r.Count, Is.EqualTo(2));
        Assert.That(r["A|B"].CanBypass, Is.False);
        Assert.That(r["A#Section"].DestinationStatus, Is.EqualTo(RedirectDestinationStatus.Invalid));
    }

    [TestCase(0)]
    [TestCase(51)]
    public void InvalidBatchSize(int size) => Assert.Throws<ArgumentOutOfRangeException>(() =>
        new RedirectResolver((query, token) => Task.FromResult(""), size));

    [TestCase("""{"error":{"code":"badvalue"}}""")]
    [TestCase("{}")]
    public async Task ResolveAsync_WhenApiResponseIsInvalid_Throws(string response) => await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        await CreateResolver(response).ResolveAsync(new[] { "A" }));

    [Test]
    public async Task ResolveAsync_WhenJsonIsMalformed_Throws() => await Assert.CatchAsync<JsonException>(async () =>
        await CreateResolver("not JSON").ResolveAsync(new[] { "A" }));

    [Test]
    public async Task ResolveAsync_WhenAlreadyCancelled_DoesNotQuery()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var resolver = new RedirectResolver((query, token) => throw new AssertionException("Unexpected query"));
        await Assert.CatchAsync<OperationCanceledException>(async () => await resolver.ResolveAsync(new[] { "A" }, cts.Token));
    }

    [Test]
    public async Task ResolveAsync_WhenCancelledDuringQuery_Throws()
    {
        using var cts = new CancellationTokenSource();
        var resolver = new RedirectResolver((query, token) =>
        {
            Assert.That(token, Is.EqualTo(cts.Token));
            cts.Cancel();
            return Task.FromResult("""
                {
                    "query": {
                        "pages": []
                    }
                }
                """);
        });
        await Assert.CatchAsync<OperationCanceledException>(async () => await resolver.ResolveAsync(new[] { "A" }, cts.Token));
    }

    [Test]
    public async Task ResolveAsync_WhenRedirectTitleRepeats_ResolvesOnce()
    {
        int queryCount = 0;
        string submittedQuery = string.Empty;
        RedirectResolver resolver = new((query, token) =>
        {
            queryCount++;
            submittedQuery = query;
            return Task.FromResult("""
                {
                    "query": {
                        "redirects": [{ "from": "USA", "to": "United States" }],
                        "pages": [{ "title": "United States", "pageid": 200 }]
                    }
                }
                """);
        });

        var results = await resolver.ResolveAsync(new[] { "USA", "USA", "USA" });

        Assert.That(queryCount, Is.EqualTo(1));
        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(submittedQuery, Is.EqualTo(
            "titles=USA&redirects=1&prop=info&converttitles=1&formatversion=2"));
        Assert.That(results["USA"].CanBypass, Is.True);
    }

    [TestCase("normalized")]
    [TestCase("converted")]
    [TestCase("redirects")]
    public async Task ResolveAsync_WhenMappingsAreIdentical_AcceptsDuplicates(string property)
    {
        string query = "{\"" + property + "\":[{\"from\":\"A\",\"to\":\"B\"}," +
            "{\"from\":\"A\",\"to\":\"B\"}],\"pages\":[{\"title\":\"B\",\"pageid\":1}]}";

        RedirectResolution result = await Resolve(query);

        Assert.That(result.TargetTitle, Is.EqualTo("B"));
        Assert.That(result.IsResolved, Is.True);
        Assert.That(result.RedirectCount, Is.EqualTo(property == "redirects" ? 1 : 0));
    }

    [TestCase("normalized")]
    [TestCase("converted")]
    [TestCase("redirects")]
    public async Task ResolveAsync_WhenMappingsConflict_Throws(string property)
    {
        string query = "{\"" + property + "\":[{\"from\":\"A\",\"to\":\"B\"}," +
            "{\"from\":\"A\",\"to\":\"C\"}]}";

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Resolve(query));
    }

    [TestCase("""{"pages":[{"title":"A","pageid":1},{"title":"A","missing":true}]}""")]
    [TestCase("""{"pages":[{"title":"A","pageid":1}],"interwiki":[{"title":"A"}]}""")]
    [TestCase("""{"pages":{}}""")]
    public async Task ResolveAsync_WhenResponseDataConflictsOrHasWrongShape_Throws(string query)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Resolve(query));
    }

    [Test]
    public async Task ResolveAsync_WhenCancelledDuringEnumeration_DoesNotQuery()
    {
        using var cts = new CancellationTokenSource();
        IEnumerable<string> Titles()
        {
            yield return "A";
            cts.Cancel();
            yield return "B";
        }

        RedirectResolver resolver = new((query, token) =>
            throw new AssertionException("Unexpected query"));

        await Assert.CatchAsync<OperationCanceledException>(async () =>
            await resolver.ResolveAsync(Titles(), cts.Token));
    }

    [Test]
    public async Task ResolveAsync_WhenCustomBatchSizeUsed_ResolvesEveryTitle()
    {
        List<int> sizes = new();
        RedirectResolver resolver = new((query, token) =>
        {
            string[] titles = Uri.UnescapeDataString(query.Split('&')[0][7..]).Split('|');
            sizes.Add(titles.Length);
            return Task.FromResult(JsonSerializer.Serialize(new
            {
                query = new
                {
                    redirects = titles.Select(title => new { from = title, to = title + " target" }),
                    pages = titles.Select(title => new { title = title + " target", pageid = 1 })
                }
            }));
        }, batchSize: 2);

        string[] input = { "A", "B", "C", "D", "E" };
        var results = await resolver.ResolveAsync(input);

        Assert.That(sizes, Is.EqualTo(new[] { 2, 2, 1 }));
        Assert.That(results.Count, Is.EqualTo(input.Length));
        foreach (string title in input)
        {
            Assert.That(results[title].TargetTitle, Is.EqualTo(title + " target"));
            Assert.That(results[title].CanBypass, Is.True);
        }
    }

    [Test]
    public async Task ResolveAsync_WhenTitlesAreNull_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await CreateResolver("{}").ResolveAsync(null!));
    }

    [Test]
    public void Constructor_WhenQueryDelegateIsNull_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new RedirectResolver((Func<string, CancellationToken, Task<string>>)null!));
    }

    [Test]
    public async Task ResolveAsync_WhenQueryFails_PropagatesException()
    {
        var expected = new InvalidOperationException("Query failed");
        RedirectResolver resolver = new((query, token) => Task.FromException<string>(expected));

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await resolver.ResolveAsync(new[] { "A" }));

        Assert.That(actual, Is.SameAs(expected));
    }

    [Test]
    public async Task ResolveAsync_WhenNamespacesAreOmitted_PreservesUnknownValues()
    {
        RedirectResolution result = await Resolve("""
            {
                "redirects": [{ "from": "A", "to": "B" }],
                "pages": [{ "title": "B", "pageid": 1 }]
            }
            """);

        Assert.That(result.SourceNamespace, Is.Null);
        Assert.That(result.TargetNamespace, Is.Null);
        Assert.That(result.IsCrossNamespaceRedirect, Is.False);
    }
}
