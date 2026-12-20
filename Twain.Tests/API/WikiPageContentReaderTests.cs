using NUnit.Framework;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using Twain.Core.API;

namespace Twain.Tests.API;

/// <summary>
/// Verifies MediaWiki page-content response parsing and ensures
/// that missing pages are distinguished from inaccessible,
/// malformed or empty pages.
/// </summary>
[TestFixture]
public class WikiPageContentReaderTests
{
    #region Successful content retrieval

    [Test]
    public void ParseResponse_ExistingPage_ReturnsExactContent()
    {
        const string content =
            """
            {
                "allusersenabled": false,
                "allusersenabledusermode": true
            }
            """;

        string response = CreatePageResponse(content);

        string? result =
            WikiPageContentReader.ParseResponse(response);

        Assert.That(result, Is.EqualTo(content));
    }

    [Test]
    public void ParseResponse_EmptyPage_ReturnsEmptyString()
    {
        string response = CreatePageResponse(string.Empty);

        string? result =
            WikiPageContentReader.ParseResponse(response);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Empty);
    }

    [TestCase(" ")]
    [TestCase("\t")]
    [TestCase("\r\n")]
    [TestCase(" \t\r\n ")]
    public void ParseResponse_WhitespaceContent_PreservesContent(
        string content)
    {
        string response = CreatePageResponse(content);

        string? result =
            WikiPageContentReader.ParseResponse(response);

        Assert.That(result, Is.EqualTo(content));
    }

    [Test]
    public void ParseResponse_UnicodeContent_PreservesContent()
    {
        const string content =
            "{\"message\":\"日本語 العربية Français\"}";

        string response = CreatePageResponse(content);

        string? result =
            WikiPageContentReader.ParseResponse(response);

        Assert.That(result, Is.EqualTo(content));
    }

    [Test]
    public void ParseResponse_MalformedPageContent_ReturnsUnchangedContent()
    {
        const string content = "{ invalid configuration";

        string response = CreatePageResponse(content);

        string? result =
            WikiPageContentReader.ParseResponse(response);

        Assert.That(result, Is.EqualTo(content));
    }

    #endregion

    #region Missing pages

    [Test]
    public void ParseResponse_ExplicitlyMissingPage_ReturnsNull()
    {
        const string response =
            """
            {
                "batchcomplete": true,
                "query": {
                    "pages": [
                        {
                            "ns": 4,
                            "title": "Project:AutoWikiBrowser/Config",
                            "missing": true
                        }
                    ]
                }
            }
            """;

        string? result =
            WikiPageContentReader.ParseResponse(response);

        Assert.That(result, Is.Null);
    }

    [Test]
    public void ParseResponse_MissingFlagFalse_ReturnsContent()
    {
        string response = CreatePageResponse("{}");

        JsonNode root = JsonNode.Parse(response)!;

        root["query"]!["pages"]![0]!["missing"] = false;

        string? result =
            WikiPageContentReader.ParseResponse(
                root.ToJsonString());

        Assert.That(result, Is.EqualTo("{}"));
    }

    [TestCase("false")]
    [TestCase("\"true\"")]
    [TestCase("1")]
    [TestCase("null")]
    public void ParseResponse_InvalidMissingIndicator_Throws(
        string missingValue)
    {
        string response =
            $$"""
            {
                "query": {
                    "pages": [
                        {
                            "ns": 4,
                            "title": "Project:AutoWikiBrowser/Config",
                            "missing": {{missingValue}}
                        }
                    ]
                }
            }
            """;

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    #endregion

    #region Invalid and inaccessible pages

    [Test]
    public void ParseResponse_InvalidPageTitle_Throws()
    {
        const string response =
            """
            {
                "query": {
                    "pages": [
                        {
                            "title": "Invalid title",
                            "invalid": true,
                            "invalidreason": "The title is invalid."
                        }
                    ]
                }
            }
            """;

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    [Test]
    public void ParseResponse_KnownButInaccessiblePage_Throws()
    {
        const string response =
            """
            {
                "query": {
                    "pages": [
                        {
                            "ns": 4,
                            "title": "Project:AutoWikiBrowser/Config",
                            "known": true,
                            "missing": true
                        }
                    ]
                }
            }
            """;

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    [Test]
    public void ParseResponse_InvalidAndMissingPage_Throws()
    {
        const string response =
            """
            {
                "query": {
                    "pages": [
                        {
                            "title": "Invalid title",
                            "invalid": true,
                            "missing": true
                        }
                    ]
                }
            }
            """;

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    #endregion

    #region Revision content failures

    [TestCase("{}")]
    [TestCase("{\"revisions\":null}")]
    [TestCase("{\"revisions\":[]}")]
    [TestCase("{\"revisions\":{}}")]
    [TestCase("{\"revisions\":[null]}")]
    [TestCase("{\"revisions\":[{},{}]}")]
    public void ParseResponse_InvalidRevisionInformation_Throws(
        string page)
    {
        string response = CreateResponseFromPage(page);

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    [TestCase("{}")]
    [TestCase("{\"slots\":null}")]
    [TestCase("{\"slots\":[]}")]
    [TestCase("{\"slots\":{}}")]
    [TestCase("{\"slots\":{\"main\":null}}")]
    [TestCase("{\"slots\":{\"main\":[]}}")]
    [TestCase("{\"slots\":{\"other\":{\"content\":\"{}\"}}}")]
    public void ParseResponse_MissingOrInvalidMainSlot_Throws(
        string revision)
    {
        string response =
            CreateResponseFromRevision(revision);

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    [TestCase("{}")]
    [TestCase("{\"content\":null}")]
    [TestCase("{\"content\":123}")]
    [TestCase("{\"content\":true}")]
    [TestCase("{\"content\":{}}")]
    [TestCase("{\"content\":[]}")]
    [TestCase("{\"texthidden\":true}")]
    [TestCase("{\"suppressed\":true}")]
    public void ParseResponse_UnavailableOrInvalidContent_Throws(
        string mainSlot)
    {
        string response =
            CreateResponseFromMainSlot(mainSlot);

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    [Test]
    public void ParseResponse_HiddenRevision_Throws()
    {
        const string revision =
            """
            {
                "texthidden": true,
                "slots": {
                    "main": {
                        "contentmodel": "wikitext"
                    }
                }
            }
            """;

        string response =
            CreateResponseFromRevision(revision);

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    #endregion

    #region API errors

    [TestCase("readapidenied")]
    [TestCase("permissiondenied")]
    [TestCase("assertuserfailed")]
    [TestCase("badtitle")]
    [TestCase("maxlag")]
    [TestCase("internal_api_error")]
    public void ParseResponse_MediaWikiApiError_Throws(
        string errorCode)
    {
        string response =
            $$"""
            {
                "error": {
                    "code": "{{errorCode}}",
                    "info": "The request could not be completed."
                }
            }
            """;

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    [Test]
    public void ParseResponse_ModernApiErrorsArray_Throws()
    {
        const string response =
            """
            {
                "errors": [
                    {
                        "code": "permissiondenied",
                        "text": "Permission denied."
                    }
                ]
            }
            """;

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    [Test]
    public void ParseResponse_ApiErrorWithMissingPage_Throws()
    {
        const string response =
            """
            {
                "error": {
                    "code": "permissiondenied",
                    "info": "Permission denied."
                },
                "query": {
                    "pages": [
                        {
                            "missing": true
                        }
                    ]
                }
            }
            """;

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    #endregion

    #region Invalid response structures

    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("\"response\"")]
    [TestCase("123")]
    [TestCase("true")]
    [TestCase("{}")]
    [TestCase("{\"query\":null}")]
    [TestCase("{\"query\":[]}")]
    [TestCase("{\"query\":{}}")]
    [TestCase("{\"query\":{\"pages\":null}}")]
    [TestCase("{\"query\":{\"pages\":{}}}")]
    [TestCase("{\"query\":{\"pages\":[]}}")]
    [TestCase("{\"query\":{\"pages\":[null]}}")]
    [TestCase("{\"query\":{\"pages\":[123]}}")]
    public void ParseResponse_UnexpectedResponseStructure_Throws(
        string response)
    {
        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    [Test]
    public void ParseResponse_MultiplePages_Throws()
    {
        const string response =
            """
            {
                "query": {
                    "pages": [
                        {
                            "title": "Project:AutoWikiBrowser/Config",
                            "missing": true
                        },
                        {
                            "title": "Project:AutoWikiBrowser/CheckPageJSON",
                            "missing": true
                        }
                    ]
                }
            }
            """;

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.ParseResponse(response));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("{")]
    [TestCase("{\"query\":")]
    [TestCase("Not JSON")]
    [TestCase("<html>Access denied</html>")]
    public void ParseResponse_MalformedJson_Throws(
        string response)
    {
        Assert.That(
            () => WikiPageContentReader.ParseResponse(response),
            Throws.InstanceOf<JsonException>());
    }

    #endregion

    #region Argument validation

    /// <summary>
    /// Verifies that page-content retrieval requires an API editor.
    /// </summary>
    [Test]
    public void Read_NullEditor_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            WikiPageContentReader.Read(
                (IApiEdit)null!,
                "Project:AutoWikiBrowser/Config"));

        Assert.That(
            exception!.ParamName,
            Is.EqualTo("editor"));
    }

    /// <summary>
    /// Verifies that a null page title is rejected before
    /// performing an API request.
    /// </summary>
    [Test]
    public void Read_NullTitle_ThrowsArgumentNullException()
    {
        ApiEdit editor = new(
            "https://example.invalid/w/");

        var exception = Assert.Throws<ArgumentNullException>(() =>
            WikiPageContentReader.Read(
                editor,
                null!));

        Assert.That(
            exception!.ParamName,
            Is.EqualTo("title"));
    }

    /// <summary>
    /// Verifies that empty and whitespace-only page titles
    /// are rejected before performing an API request.
    /// </summary>
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    [TestCase("\r\n")]
    [TestCase(" \t\r\n ")]
    public void Read_EmptyOrWhitespaceTitle_ThrowsArgumentException(
        string title)
    {
        ApiEdit editor = new(
            "https://example.invalid/w/");

        var exception = Assert.Throws<ArgumentException>(() =>
            WikiPageContentReader.Read(
                editor,
                title));

        Assert.That(
            exception!.ParamName,
            Is.EqualTo("title"));
    }

    #endregion

    #region API request construction

    /// <summary>
    /// Verifies that page-content retrieval requests the latest
    /// revision content from the main revision slot.
    /// </summary>
    [Test]
    public void Read_UsesExpectedApiParameters()
    {
        string? capturedQuery = null;
        int queryCount = 0;

        string? result = WikiPageContentReader.Read(
            parameters =>
            {
                capturedQuery = parameters;
                queryCount++;

                return CreatePageResponse("{}");
            },
            "Project:AutoWikiBrowser/Config");

        Assert.Multiple(() =>
        {
            Assert.That(queryCount, Is.EqualTo(1));

            Assert.That(
                capturedQuery,
                Is.EqualTo(
                    "action=query" +
                    "&prop=revisions" +
                    "&rvprop=content" +
                    "&rvslots=main" +
                    "&rvlimit=1" +
                    "&formatversion=2" +
                    "&titles=Project%3AAutoWikiBrowser%2FConfig"));

            Assert.That(result, Is.EqualTo("{}"));
        });
    }

    /// <summary>
    /// Verifies that page titles are correctly encoded without
    /// introducing unintended API query parameters.
    /// </summary>
    [TestCase(
        "Project:AutoWikiBrowser/Config",
        "Project%3AAutoWikiBrowser%2FConfig")]
    [TestCase(
        "Military Wiki:AutoWikiBrowser/Config",
        "Military%20Wiki%3AAutoWikiBrowser%2FConfig")]
    [TestCase(
        "Project:Example & Test",
        "Project%3AExample%20%26%20Test")]
    [TestCase(
        "Project:Example+Test",
        "Project%3AExample%2BTest")]
    [TestCase(
        "Project:Example%20Test",
        "Project%3AExample%2520Test")]
    [TestCase(
        "Project:Example?Test=1",
        "Project%3AExample%3FTest%3D1")]
    [TestCase(
        "Project:Example#Section",
        "Project%3AExample%23Section")]
    [TestCase(
        "Project:日本語",
        "Project%3A%E6%97%A5%E6%9C%AC%E8%AA%9E")]
    [TestCase(
        "Project:Français",
        "Project%3AFran%C3%A7ais")]
    public void Read_PageTitle_IsCorrectlyEncoded(
        string title,
        string expectedEncodedTitle)
    {
        string? capturedQuery = null;

        WikiPageContentReader.Read(
            parameters =>
            {
                capturedQuery = parameters;

                return CreatePageResponse("{}");
            },
            title);

        Assert.That(
            capturedQuery,
            Does.EndWith("&titles=" + expectedEncodedTitle));
    }

    /// <summary>
    /// Verifies that registration-page retrieval does not
    /// automatically follow redirects.
    /// </summary>
    [Test]
    public void Read_DoesNotRequestRedirectResolution()
    {
        string? capturedQuery = null;

        WikiPageContentReader.Read(
            parameters =>
            {
                capturedQuery = parameters;

                return CreatePageResponse("{}");
            },
            "Project:AutoWikiBrowser/Config");

        Assert.That(
            capturedQuery,
            Does.Not.Contain("&redirects"));
    }

    #endregion

    #region API retrieval results

    /// <summary>
    /// Verifies that successfully retrieved page content is
    /// returned without modification.
    /// </summary>
    [TestCase("{}")]
    [TestCase("")]
    [TestCase(" \t\r\n ")]
    [TestCase("{\"allusersenabled\":false}")]
    public void Read_ExistingPage_ReturnsExactContent(
        string content)
    {
        string? result = WikiPageContentReader.Read(
            _ => CreatePageResponse(content),
            "Project:AutoWikiBrowser/Config");

        Assert.That(result, Is.EqualTo(content));
    }

    /// <summary>
    /// Verifies that an explicitly missing wiki page returns null.
    /// </summary>
    [Test]
    public void Read_ExplicitlyMissingPage_ReturnsNull()
    {
        const string response =
            """
        {
            "query": {
                "pages": [
                    {
                        "ns": 4,
                        "title": "Project:AutoWikiBrowser/Config",
                        "missing": true
                    }
                ]
            }
        }
        """;

        string? result = WikiPageContentReader.Read(
            _ => response,
            "Project:AutoWikiBrowser/Config");

        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Verifies that API permission errors are not interpreted
    /// as missing registration or configuration pages.
    /// </summary>
    [Test]
    public void Read_ApiPermissionError_Throws()
    {
        const string response =
            """
        {
            "error": {
                "code": "permissiondenied",
                "info": "Permission denied."
            }
        }
        """;

        Assert.Throws<InvalidOperationException>(() =>
            WikiPageContentReader.Read(
                _ => response,
                "Project:AutoWikiBrowser/Config"));
    }

    #endregion

    #region Transport exception propagation

    /// <summary>
    /// Verifies that HTTP failures are propagated unchanged
    /// rather than being interpreted as missing wiki pages.
    /// </summary>
    [TestCase(HttpStatusCode.Unauthorized)]
    [TestCase(HttpStatusCode.Forbidden)]
    [TestCase(HttpStatusCode.NotFound)]
    [TestCase(HttpStatusCode.TooManyRequests)]
    [TestCase(HttpStatusCode.InternalServerError)]
    [TestCase(HttpStatusCode.BadGateway)]
    [TestCase(HttpStatusCode.ServiceUnavailable)]
    [TestCase(HttpStatusCode.GatewayTimeout)]
    public void Read_HttpFailure_PropagatesOriginalException(
        HttpStatusCode statusCode)
    {
        HttpRequestException expectedException = new(
            "Simulated HTTP request failure.",
            null,
            statusCode);

        int queryCount = 0;

        var actualException =
            Assert.Throws<HttpRequestException>(() =>
                WikiPageContentReader.Read(
                    _ =>
                    {
                        queryCount++;

                        throw expectedException;
                    },
                    "Project:AutoWikiBrowser/Config"));

        Assert.Multiple(() =>
        {
            Assert.That(
                actualException,
                Is.SameAs(expectedException));

            Assert.That(
                actualException!.StatusCode,
                Is.EqualTo(statusCode));

            Assert.That(queryCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Verifies that a network failure without an HTTP status
    /// code is propagated unchanged.
    /// </summary>
    [Test]
    public void Read_NetworkFailure_PropagatesOriginalException()
    {
        HttpRequestException expectedException = new(
            "Simulated network connection failure.");

        var actualException =
            Assert.Throws<HttpRequestException>(() =>
                WikiPageContentReader.Read(
                    _ => throw expectedException,
                    "Project:AutoWikiBrowser/Config"));

        Assert.Multiple(() =>
        {
            Assert.That(
                actualException,
                Is.SameAs(expectedException));

            Assert.That(
                actualException!.StatusCode,
                Is.Null);
        });
    }

    /// <summary>
    /// Verifies that timeout failures are propagated unchanged.
    /// </summary>
    [Test]
    public void Read_Timeout_PropagatesOriginalException()
    {
        TimeoutException expectedException = new(
            "Simulated request timeout.");

        var actualException =
            Assert.Throws<TimeoutException>(() =>
                WikiPageContentReader.Read(
                    _ => throw expectedException,
                    "Project:AutoWikiBrowser/Config"));

        Assert.That(
            actualException,
            Is.SameAs(expectedException));
    }

    /// <summary>
    /// Verifies that operation cancellation is propagated
    /// rather than converted into a missing-page result.
    /// </summary>
    [Test]
    public void Read_OperationCanceled_PropagatesOriginalException()
    {
        OperationCanceledException expectedException = new(
            "Simulated request cancellation.");

        var actualException =
            Assert.Throws<OperationCanceledException>(() =>
                WikiPageContentReader.Read(
                    _ => throw expectedException,
                    "Project:AutoWikiBrowser/Config"));

        Assert.That(
            actualException,
            Is.SameAs(expectedException));
    }

    #endregion

    #region Query delegate validation

    /// <summary>
    /// Verifies that page-content retrieval requires a valid
    /// query operation.
    /// </summary>
    [Test]
    public void Read_NullQueryDelegate_ThrowsArgumentNullException()
    {
        var exception =
            Assert.Throws<ArgumentNullException>(() =>
                WikiPageContentReader.Read(
                    (Func<string, string>)null!,
                    "Project:AutoWikiBrowser/Config"));

        Assert.That(
            exception!.ParamName,
            Is.EqualTo("queryApiJson"));
    }

    /// <summary>
    /// Verifies that invalid page titles are rejected before
    /// invoking the query operation.
    /// </summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    [TestCase("\r\n")]
    [TestCase(" \t\r\n ")]
    public void Read_InvalidTitle_DoesNotExecuteQuery(
        string? title)
    {
        int queryCount = 0;

        Assert.That(
            () => WikiPageContentReader.Read(
                _ =>
                {
                    queryCount++;

                    return CreatePageResponse("{}");
                },
                title!),
            Throws.InstanceOf<ArgumentException>());

        Assert.That(queryCount, Is.Zero);
    }

    #endregion

    #region Test helpers

    /// <summary>
    /// Creates a successful MediaWiki page-content response
    /// containing the supplied revision text.
    /// </summary>
    private static string CreatePageResponse(string content)
    {
        JsonObject mainSlot = new()
        {
            ["contentmodel"] = "wikitext",
            ["contentformat"] = "text/x-wiki",
            ["content"] = content
        };

        return CreateResponseFromMainSlot(
            mainSlot.ToJsonString());
    }

    /// <summary>
    /// Creates a response containing the supplied main revision slot.
    /// </summary>
    private static string CreateResponseFromMainSlot(
        string mainSlot)
    {
        string revision =
            $$"""
            {
                "slots": {
                    "main": {{mainSlot}}
                }
            }
            """;

        return CreateResponseFromRevision(revision);
    }

    /// <summary>
    /// Creates a response containing the supplied revision.
    /// </summary>
    private static string CreateResponseFromRevision(
        string revision)
    {
        string page =
            $$"""
            {
                "pageid": 123,
                "ns": 4,
                "title": "Project:AutoWikiBrowser/Config",
                "revisions": [
                    {{revision}}
                ]
            }
            """;

        return CreateResponseFromPage(page);
    }

    /// <summary>
    /// Wraps the supplied page object in a MediaWiki query response.
    /// </summary>
    private static string CreateResponseFromPage(
        string page)
    {
        return
            $$"""
            {
                "batchcomplete": true,
                "query": {
                    "pages": [
                        {{page}}
                    ]
                }
            }
            """;
    }

    #endregion
}