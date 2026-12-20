using System.Text.Json;
using System.Text.Json.Nodes;

namespace Twain.Core.API;

/// <summary>
/// Retrieves page content through the MediaWiki API without
/// modifying the active page-editing context.
/// </summary>
internal static class WikiPageContentReader
{
    /// <summary>
    /// Retrieves the latest revision content of the specified page
    /// using the supplied API editor.
    /// </summary>
    /// <param name="editor">
    /// The API editor associated with the current wiki session.
    /// </param>
    /// <param name="title">
    /// The title of the page to retrieve.
    /// </param>
    /// <returns>
    /// The page content, including an empty string when the page
    /// exists but contains no content, or null when the API
    /// explicitly reports that the page does not exist.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The API reports an error or does not return the expected
    /// page or revision information.
    /// </exception>
    /// <exception cref="JsonException">
    /// The API response contains invalid JSON.
    /// </exception>
    /// <remarks>
    /// Network and access failures are propagated to the caller.
    /// An inaccessible page is never treated as a missing page.
    /// Redirects are not automatically followed.
    /// </remarks>
    internal static string? Read(
        IApiEdit editor,
        string title)
    {
        ArgumentNullException.ThrowIfNull(editor);

        return Read(
            parameters => editor.QueryApiJson(parameters),
            title);
    }

    /// <summary>
    /// Retrieves page content using the supplied API query delegate.
    /// </summary>
    /// <param name="queryApiJson">
    /// The operation used to execute the MediaWiki JSON API query.
    /// </param>
    /// <param name="title">
    /// The title of the page to retrieve.
    /// </param>
    /// <returns>
    /// The latest revision content, or null when the API
    /// explicitly reports that the page does not exist.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// The query delegate or page title is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The page title is empty or contains only whitespace.
    /// </exception>
    /// <remarks>
    /// Separates request construction and response parsing from
    /// the underlying API transport, allowing deterministic
    /// testing without contacting a live wiki.
    /// Network and API failures are propagated to the caller.
    /// </remarks>
    internal static string? Read(
        Func<string, string> queryApiJson,
        string title)
    {
        ArgumentNullException.ThrowIfNull(queryApiJson);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        string response = queryApiJson(
            "action=query" +
            "&prop=revisions" +
            "&rvprop=content" +
            "&rvslots=main" +
            "&rvlimit=1" +
            "&formatversion=2" +
            "&titles=" + Uri.EscapeDataString(title));

        return ParseResponse(response);
    }

    /// <summary>
    /// Extracts page content from a MediaWiki revisions API response.
    /// </summary>
    /// <param name="response">
    /// The JSON response returned by the MediaWiki API.
    /// </param>
    /// <returns>
    /// The page content, or null when the page is explicitly missing.
    /// </returns>
    internal static string? ParseResponse(
        string response)
    {
        JsonNode? root = JsonNode.Parse(
            response,
            documentOptions: new JsonDocumentOptions
            {
                MaxDepth = 32
            });

        if (root is not JsonObject result)
        {
            throw new InvalidOperationException(
                "The page-content API response is invalid.");
        }

        if (result.ContainsKey("error") ||
            result.ContainsKey("errors"))
        {
            throw new InvalidOperationException(
                "The MediaWiki API reported a page-content error.");
        }

        if (result["query"] is not JsonObject query ||
            query["pages"] is not JsonArray pages ||
            pages.Count != 1 ||
            pages[0] is not JsonObject page)
        {
            throw new InvalidOperationException(
                "The API response did not contain the expected page.");
        }

        if (page.ContainsKey("invalid") ||
            page.ContainsKey("known"))
        {
            throw new InvalidOperationException(
                "The requested page could not be verified.");
        }

        if (page["missing"] is JsonValue missing &&
            missing.TryGetValue<bool>(out bool isMissing) &&
            isMissing)
        {
            return null;
        }

        if (page["revisions"] is not JsonArray revisions ||
            revisions.Count != 1 ||
            revisions[0] is not JsonObject revision ||
            revision["slots"] is not JsonObject slots ||
            slots["main"] is not JsonObject mainSlot)
        {
            throw new InvalidOperationException(
                "The API response did not contain the expected revision.");
        }

        if (mainSlot["content"] is not JsonValue content ||
            !content.TryGetValue<string>(out string? text) ||
            text is null)
        {
            throw new InvalidOperationException(
                "The requested revision content is unavailable.");
        }

        return text;
    }
}