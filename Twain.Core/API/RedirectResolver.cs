using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Twain.Core.API;

/// <summary>
/// Resolves MediaWiki page redirects in batches without opening
/// individual pages or modifying the active article.
///
/// Provides shared redirect resolution information for article
/// processing, redirect bypassing, editor highlighting,
/// article alerts, and diagnostics.
/// </summary>
public sealed class RedirectResolver
{
    /// <summary>
    /// The maximum number of page titles submitted in a single
    /// redirect resolution request.
    /// </summary>
    public const int DefaultBatchSize = 50;

    private readonly Func<string, CancellationToken, Task<string>>
        QueryJsonAsync;

    private readonly int BatchSize;

    /// <summary>
    /// Creates a redirect resolver using the modern API editor.
    /// </summary>
    public RedirectResolver(
        AsyncApiEditModern editor,
        int batchSize = DefaultBatchSize)
        : this(
            (editor ?? throw new ArgumentNullException(nameof(editor)))
                .QueryApiJsonAsync,
            batchSize)
    {
    }

    /// <summary>
    /// Creates a redirect resolver using an injected JSON query
    /// operation, allowing resolution to be tested without
    /// connecting to a MediaWiki server.
    /// </summary>
    public RedirectResolver(
        Func<string, CancellationToken, Task<string>> queryJsonAsync,
        int batchSize = DefaultBatchSize)
    {
        ArgumentNullException.ThrowIfNull(queryJsonAsync);

        if (batchSize < 1 || batchSize > DefaultBatchSize)
            throw new ArgumentOutOfRangeException(nameof(batchSize));

        QueryJsonAsync = queryJsonAsync;
        BatchSize = batchSize;
    }

    /// <summary>
    /// Resolves the supplied page titles in batches.
    ///
    /// Duplicate titles are submitted only once. Invalid query
    /// titles are identified without submitting them to the API.
    /// </summary>
    public async Task<IReadOnlyDictionary<string, RedirectResolution>>
        ResolveAsync(
            IEnumerable<string> titles,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(titles);

        cancellationToken.ThrowIfCancellationRequested();

        Dictionary<string, RedirectResolution> results =
            new(StringComparer.Ordinal);

        List<string> validTitles = new();

        HashSet<string> uniqueTitles =
            new(StringComparer.Ordinal);

        foreach (string title in titles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(title))
                continue;

            if (!uniqueTitles.Add(title))
                continue;

            if (!IsValidQueryTitle(title))
            {
                results[title] = CreateInvalidResolution(title);
                continue;
            }

            validTitles.Add(title);
        }

        foreach (string[] batch in validTitles.Chunk(BatchSize))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string queryParameters = BuildQuery(batch);

            string response = await QueryJsonAsync(
                queryParameters,
                cancellationToken).ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();

            ParseResponse(
                batch,
                response,
                results,
                cancellationToken);
        }

        return results;
    }

    /// <summary>
    /// Determines whether a title can safely be submitted as
    /// part of a batched MediaWiki title query.
    ///
    /// Section fragments must be separated from page titles
    /// by the calling article analysis component.
    ///
    /// This is not a comprehensive MediaWiki title validator.
    /// </summary>
    private static bool IsValidQueryTitle(string title)
    {
        return !title.Contains('|') &&
               !title.Contains('#') &&
               !title.Contains('\u001f');
    }

    /// <summary>
    /// Creates a resolution result for a title that cannot
    /// safely be submitted to the API.
    /// </summary>
    private static RedirectResolution CreateInvalidResolution(
        string title)
    {
        return new RedirectResolution
        {
            OriginalTitle = title,
            NormalizedTitle = title,
            ConvertedTitle = title,
            TargetTitle = title,
            DestinationStatus = RedirectDestinationStatus.Invalid
        };
    }

    /// <summary>
    /// Constructs a MediaWiki API redirect resolution query.
    ///
    /// QueryApiJson supplies action=query and format=json.
    /// Titles are URL encoded before being submitted.
    ///
    /// Page information is requested to identify destination
    /// metadata, including whether a returned destination
    /// remains a redirect.
    /// </summary>
    private static string BuildQuery(IEnumerable<string> titles)
    {
        string encodedTitles = Uri.EscapeDataString(
            string.Join("|", titles));

        return $"titles={encodedTitles}" +
               "&redirects=1" +
               "&prop=info" +
               "&converttitles=1" +
               "&formatversion=2";
    }

    /// <summary>
    /// Parses a batch response and resolves each submitted title.
    /// </summary>
    private static void ParseResponse(
        IEnumerable<string> titles,
        string response,
        Dictionary<string, RedirectResolution> results,
        CancellationToken cancellationToken)
    {
        using JsonDocument document = JsonDocument.Parse(response);

        JsonElement root = document.RootElement;

        if (root.TryGetProperty("error", out JsonElement error))
        {
            throw new InvalidOperationException(
                $"Redirect resolution API error: {error.GetRawText()}");
        }

        if (!root.TryGetProperty("query", out JsonElement query))
        {
            throw new InvalidOperationException(
                "The redirect resolution response contains no query data.");
        }

        Dictionary<string, string> normalizedTitles =
            ReadTitleMappings(
                query,
                "normalized",
                cancellationToken);

        Dictionary<string, string> convertedTitles =
            ReadTitleMappings(
                query,
                "converted",
                cancellationToken);

        Dictionary<string, RedirectStep> redirects =
            ReadRedirects(
                query,
                cancellationToken);

        Dictionary<string, PageResult> pages =
            ReadPages(
                query,
                cancellationToken);

        ReadInterwikiPages(
            query,
            pages,
            cancellationToken);

        // A continued response may not contain sufficient
        // information to safely perform automatic changes.
        bool hasContinuation =
            root.TryGetProperty("continue", out _);

        foreach (string title in titles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            results[title] = ResolveTitle(
                title,
                normalizedTitles,
                convertedTitles,
                redirects,
                pages,
                hasContinuation,
                cancellationToken);
        }
    }

    /// <summary>
    /// Reads title mappings returned by MediaWiki.
    ///
    /// Used for both ordinary title normalization and
    /// language-specific title conversion.
    /// </summary>
    private static Dictionary<string, string> ReadTitleMappings(
        JsonElement query,
        string propertyName,
        CancellationToken cancellationToken)
    {
        Dictionary<string, string> results =
            new(StringComparer.Ordinal);

        foreach (JsonElement item in ReadArray(query, propertyName))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string from = ReadString(item, "from");
            string to = ReadString(item, "to");

            if (string.IsNullOrEmpty(from) ||
                string.IsNullOrEmpty(to))
            {
                continue;
            }

            if (results.TryGetValue(from, out string? existing) &&
                !string.Equals(existing, to, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Conflicting title mappings returned for '{from}'.");
            }

            results[from] = to;
        }

        return results;
    }

    /// <summary>
    /// Reads redirect mappings returned by MediaWiki,
    /// including destination section fragments.
    /// </summary>
    private static Dictionary<string, RedirectStep> ReadRedirects(
        JsonElement query,
        CancellationToken cancellationToken)
    {
        Dictionary<string, RedirectStep> results =
            new(StringComparer.Ordinal);

        foreach (JsonElement item in ReadArray(query, "redirects"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string from = ReadString(item, "from");
            string to = ReadString(item, "to");
            string fragment = ReadString(item, "tofragment");

            if (string.IsNullOrEmpty(from) ||
                string.IsNullOrEmpty(to))
            {
                continue;
            }

            RedirectStep step = new(
                from,
                to,
                fragment);

            if (results.TryGetValue(from, out RedirectStep? existing) &&
                existing != step)
            {
                throw new InvalidOperationException(
                    $"Conflicting redirect mappings returned for '{from}'.");
            }

            results[from] = step;
        }

        return results;
    }

    /// <summary>
    /// Reads destination page information, including existence,
    /// namespace, validity, and unresolved redirect status.
    /// </summary>
    private static Dictionary<string, PageResult> ReadPages(
        JsonElement query,
        CancellationToken cancellationToken)
    {
        Dictionary<string, PageResult> results =
            new(StringComparer.Ordinal);

        foreach (JsonElement page in ReadArray(query, "pages"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string title = ReadString(page, "title");

            if (string.IsNullOrEmpty(title))
                continue;

            RedirectDestinationStatus status =
                ReadDestinationStatus(page);

            int? pageNamespace = ReadNamespace(page);

            bool isRedirect = HasFlag(page, "redirect");

            PageResult pageResult = new(
                status,
                pageNamespace,
                isRedirect);

            if (results.TryGetValue(title, out PageResult? existing) &&
                existing != pageResult)
            {
                throw new InvalidOperationException(
                    $"Conflicting page information returned for '{title}'.");
            }

            results[title] = pageResult;
        }

        return results;
    }

    /// <summary>
    /// Determines the destination status of a page returned
    /// by the MediaWiki API.
    ///
    /// A missing page is distinguished from a page whose
    /// existence could not be confirmed.
    /// </summary>
    private static RedirectDestinationStatus ReadDestinationStatus(
        JsonElement page)
    {
        if (HasFlag(page, "invalid"))
            return RedirectDestinationStatus.Invalid;

        if (HasFlag(page, "missing"))
            return RedirectDestinationStatus.Missing;

        if (page.TryGetProperty("pageid", out JsonElement pageId) &&
            pageId.ValueKind == JsonValueKind.Number &&
            pageId.TryGetInt64(out long id) &&
            id > 0)
        {
            return RedirectDestinationStatus.Exists;
        }

        return RedirectDestinationStatus.Unconfirmed;
    }

    /// <summary>
    /// Reads interwiki destinations returned by MediaWiki.
    ///
    /// Interwiki destinations are not treated as missing
    /// local pages and are not eligible for automatic bypassing.
    /// </summary>
    private static void ReadInterwikiPages(
        JsonElement query,
        Dictionary<string, PageResult> pages,
        CancellationToken cancellationToken)
    {
        foreach (JsonElement item in ReadArray(query, "interwiki"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string title = ReadString(item, "title");

            if (string.IsNullOrEmpty(title))
                continue;

            PageResult pageResult = new(
                RedirectDestinationStatus.Interwiki,
                null,
                false);

            if (pages.TryGetValue(title, out PageResult? existing) &&
                existing != pageResult)
            {
                throw new InvalidOperationException(
                    $"Conflicting interwiki information returned for '{title}'.");
            }

            pages[title] = pageResult;
        }
    }

    /// <summary>
    /// Resolves an individual title using the normalization,
    /// conversion, redirect, and page mappings returned
    /// in the batch response.
    /// </summary>
    private static RedirectResolution ResolveTitle(
        string originalTitle,
        Dictionary<string, string> normalizedTitles,
        Dictionary<string, string> convertedTitles,
        Dictionary<string, RedirectStep> redirects,
        Dictionary<string, PageResult> pages,
        bool hasContinuation,
        CancellationToken cancellationToken)
    {
        string normalizedTitle =
            normalizedTitles.GetValueOrDefault(
                originalTitle,
                originalTitle);

        string convertedTitle =
            convertedTitles.GetValueOrDefault(
                normalizedTitle,
                normalizedTitle);

        string currentTitle = convertedTitle;

        string fragment = string.Empty;

        bool isCircular = false;
        bool hasAmbiguousFragment = false;

        List<RedirectStep> redirectChain = new();

        HashSet<string> visited =
            new(StringComparer.Ordinal);

        while (redirects.TryGetValue(
            currentTitle,
            out RedirectStep? step))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!visited.Add(currentTitle))
            {
                isCircular = true;
                break;
            }

            redirectChain.Add(step);

            currentTitle = step.To;

            if (string.IsNullOrEmpty(step.Fragment))
                continue;

            if (!string.IsNullOrEmpty(fragment) &&
                !string.Equals(
                    fragment,
                    step.Fragment,
                    StringComparison.Ordinal))
            {
                hasAmbiguousFragment = true;
            }

            fragment = step.Fragment;
        }

        pages.TryGetValue(
            convertedTitle,
            out PageResult? source);

        pages.TryGetValue(
            currentTitle,
            out PageResult? destination);

        RedirectDestinationStatus destinationStatus =
            isCircular
                ? RedirectDestinationStatus.Unconfirmed
                : destination?.Status ??
                  RedirectDestinationStatus.Unconfirmed;

        bool isIncomplete =
            hasContinuation ||
            destinationStatus == RedirectDestinationStatus.Unconfirmed ||
            destination?.IsRedirect == true;

        return new RedirectResolution
        {
            OriginalTitle = originalTitle,
            NormalizedTitle = normalizedTitle,
            ConvertedTitle = convertedTitle,

            TargetTitle = currentTitle,
            TargetFragment = fragment,

            SourceNamespace = source?.Namespace,
            TargetNamespace = isCircular
                ? null
                : destination?.Namespace,

            DestinationStatus = destinationStatus,

            RedirectChain = redirectChain.AsReadOnly(),

            IsCircular = isCircular,
            HasAmbiguousFragment = hasAmbiguousFragment,
            IsIncomplete = isIncomplete
        };
    }

    /// <summary>
    /// Enumerates an optional JSON array returned by MediaWiki.
    /// </summary>
    private static IEnumerable<JsonElement> ReadArray(
        JsonElement element,
        string propertyName)
    {
        if (!element.TryGetProperty(
            propertyName,
            out JsonElement array))
        {
            yield break;
        }

        if (array.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException(
                $"Expected an array for API property '{propertyName}'.");
        }

        foreach (JsonElement item in array.EnumerateArray())
        {
            yield return item;
        }
    }

    /// <summary>
    /// Reads an optional string property from a JSON object.
    /// </summary>
    private static string ReadString(
        JsonElement element,
        string propertyName)
    {
        return element.TryGetProperty(
                   propertyName,
                   out JsonElement value) &&
               value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;
    }

    /// <summary>
    /// Reads a Boolean flag from a MediaWiki JSON response
    /// using formatversion=2.
    /// </summary>
    private static bool HasFlag(
        JsonElement element,
        string propertyName)
    {
        return element.TryGetProperty(
                   propertyName,
                   out JsonElement value) &&
               value.ValueKind == JsonValueKind.True;
    }

    /// <summary>
    /// Reads the namespace identifier of a page when
    /// provided by the API.
    /// </summary>
    private static int? ReadNamespace(JsonElement element)
    {
        return element.TryGetProperty(
                   "ns",
                   out JsonElement value) &&
               value.ValueKind == JsonValueKind.Number &&
               value.TryGetInt32(out int pageNamespace)
            ? pageNamespace
            : null;
    }

    /// <summary>
    /// Represents destination page information returned
    /// by the MediaWiki API.
    /// </summary>
    private sealed record PageResult(
        RedirectDestinationStatus Status,
        int? Namespace,
        bool IsRedirect);
}