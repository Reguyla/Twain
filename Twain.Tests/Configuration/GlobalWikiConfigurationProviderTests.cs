using NUnit.Framework;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using Twain.Core.Configuration;

namespace Twain.Tests.Configuration;

/// <summary>
/// Verifies global wiki configuration retrieval,
/// validation, caching and failure recovery.
/// </summary>
[TestFixture]
public sealed class GlobalWikiConfigurationProviderTests
{
    private const string ValidConfiguration = """
        {
            "globalusers": ["ExampleUser"],
            "badnames": ["Blocked.*"],
            "messages": [
                {
                    "version": "*",
                    "text": "Example message",
                    "enabled": true
                }
            ],
            "enabledversions": [
                {
                    "version": "6.5.0.0"
                }
            ]
        }
        """;

    [Test]
    public void Constructor_NullDownloader_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new GlobalWikiConfigurationProvider(null!));
    }

    [Test]
    public void NewProvider_HasNoCachedConfiguration()
    {
        var provider = new GlobalWikiConfigurationProvider(
            _ => ValidConfiguration);

        Assert.Multiple(() =>
        {
            Assert.That(provider.IsLoaded, Is.False);
            Assert.That(provider.CachedConfiguration, Is.Null);
        });
    }

    [Test]
    public void TryLoadConfiguration_ValidJson_ReturnsTrue()
    {
        var provider = new GlobalWikiConfigurationProvider(
            _ => ValidConfiguration);

        bool result = provider.TryLoadConfiguration(
            out JsonObject? configuration);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(configuration, Is.Not.Null);
            Assert.That(provider.IsLoaded, Is.True);
            Assert.That(
                provider.CachedConfiguration,
                Is.EqualTo(ValidConfiguration));
        });
    }

    [Test]
    public void TryLoadConfiguration_UsesExpectedConfigurationUrl()
    {
        string? requestedUrl = null;

        var provider = new GlobalWikiConfigurationProvider(
            url =>
            {
                requestedUrl = url;
                return ValidConfiguration;
            });

        provider.TryLoadConfiguration(out _);

        Assert.That(
            requestedUrl,
            Is.EqualTo(
                "https://en.wikipedia.org/w/index.php?" +
                "title=Wikipedia:AutoWikiBrowser/CheckPage/VersionJSON" +
                "&action=raw"));
    }

    [Test]
    public void TryLoadConfiguration_PreservesPolicyData()
    {
        var provider = new GlobalWikiConfigurationProvider(
            _ => ValidConfiguration);

        bool result = provider.TryLoadConfiguration(
            out JsonObject? configuration);

        Assert.That(result, Is.True);
        Assert.That(configuration, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                configuration!["globalusers"]![0]!.GetValue<string>(),
                Is.EqualTo("ExampleUser"));

            Assert.That(
                configuration["badnames"]![0]!.GetValue<string>(),
                Is.EqualTo("Blocked.*"));

            Assert.That(
                configuration["messages"]![0]!["text"]!.GetValue<string>(),
                Is.EqualTo("Example message"));

            Assert.That(
                configuration["enabledversions"]![0]!["version"]!
                    .GetValue<string>(),
                Is.EqualTo("6.5.0.0"));
        });
    }

    [Test]
    public void TryLoadConfiguration_PreservesUnknownProperties()
    {
        const string json = """
            {
                "futureproperty": {
                    "enabled": true
                }
            }
            """;

        var provider = new GlobalWikiConfigurationProvider(
            _ => json);

        bool result = provider.TryLoadConfiguration(
            out JsonObject? configuration);

        Assert.That(result, Is.True);
        Assert.That(
            configuration!["futureproperty"]!["enabled"]!
                .GetValue<bool>(),
            Is.True);
    }

    [Test]
    public void TryLoadConfiguration_EmptyJsonObject_IsAccepted()
    {
        var provider = new GlobalWikiConfigurationProvider(
            _ => "{}");

        bool result = provider.TryLoadConfiguration(
            out JsonObject? configuration);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(configuration, Is.Not.Null);
            Assert.That(provider.IsLoaded, Is.True);
        });
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\r\n\t")]
    [TestCase("{")]
    [TestCase("invalid json")]
    [TestCase("[]")]
    [TestCase("null")]
    [TestCase("true")]
    [TestCase("123")]
    [TestCase("\"text\"")]
    public void TryLoadConfiguration_InvalidContent_ReturnsFalse(
        string content)
    {
        var provider = new GlobalWikiConfigurationProvider(
            _ => content);

        bool result = provider.TryLoadConfiguration(
            out JsonObject? configuration);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(configuration, Is.Null);
            Assert.That(provider.IsLoaded, Is.False);
            Assert.That(provider.CachedConfiguration, Is.Null);
        });
    }

    [Test]
    public void TryLoadConfiguration_ExcessiveJsonDepth_ReturnsFalse()
    {
        string json =
            string.Concat(Enumerable.Repeat("{\"nested\":", 40)) +
            "true" +
            new string('}', 40);

        var provider = new GlobalWikiConfigurationProvider(
            _ => json);

        bool result = provider.TryLoadConfiguration(
            out JsonObject? configuration);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(configuration, Is.Null);
            Assert.That(provider.IsLoaded, Is.False);
        });
    }

    [Test]
    public void TryLoadConfiguration_RepeatedRequests_UsesCache()
    {
        int downloadCount = 0;

        var provider = new GlobalWikiConfigurationProvider(
            _ =>
            {
                downloadCount++;
                return ValidConfiguration;
            });

        bool firstResult = provider.TryLoadConfiguration(out _);
        bool secondResult = provider.TryLoadConfiguration(out _);
        bool thirdResult = provider.TryLoadConfiguration(out _);

        Assert.Multiple(() =>
        {
            Assert.That(firstResult, Is.True);
            Assert.That(secondResult, Is.True);
            Assert.That(thirdResult, Is.True);
            Assert.That(downloadCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void TryLoadConfiguration_ReturnsIndependentJsonObjects()
    {
        var provider = new GlobalWikiConfigurationProvider(
            _ => ValidConfiguration);

        Assert.That(
            provider.TryLoadConfiguration(out JsonObject? first),
            Is.True);

        first!["globalusers"] = new JsonArray();
        first["additionalproperty"] = true;

        Assert.That(
            provider.TryLoadConfiguration(out JsonObject? second),
            Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(
                second!["globalusers"]![0]!.GetValue<string>(),
                Is.EqualTo("ExampleUser"));

            Assert.That(
                second.ContainsKey("additionalproperty"),
                Is.False);

            Assert.That(
                provider.CachedConfiguration,
                Is.EqualTo(ValidConfiguration));
        });
    }

    [Test]
    public void TryLoadConfiguration_FailedRetrieval_CanRetry()
    {
        int downloadCount = 0;

        var provider = new GlobalWikiConfigurationProvider(
            _ =>
            {
                downloadCount++;

                return downloadCount == 1
                    ? "invalid json"
                    : ValidConfiguration;
            });

        Assert.That(
            provider.TryLoadConfiguration(out _),
            Is.False);

        Assert.That(provider.IsLoaded, Is.False);

        Assert.That(
            provider.TryLoadConfiguration(out JsonObject? configuration),
            Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(configuration, Is.Not.Null);
            Assert.That(provider.IsLoaded, Is.True);
            Assert.That(downloadCount, Is.EqualTo(2));
        });
    }

    [TestCase(typeof(HttpRequestException))]
    [TestCase(typeof(WebException))]
    [TestCase(typeof(IOException))]
    [TestCase(typeof(UnauthorizedAccessException))]
    public void TryLoadConfiguration_ExpectedException_ReturnsFalse(
        Type exceptionType)
    {
        var provider = new GlobalWikiConfigurationProvider(
            _ => throw (Exception)Activator.CreateInstance(exceptionType)!);

        bool result = provider.TryLoadConfiguration(
            out JsonObject? configuration);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(configuration, Is.Null);
            Assert.That(provider.IsLoaded, Is.False);
            Assert.That(provider.CachedConfiguration, Is.Null);
        });
    }

    [Test]
    public void TryLoadConfiguration_UnexpectedException_Propagates()
    {
        var provider = new GlobalWikiConfigurationProvider(
            _ => throw new InvalidOperationException(
                "Unexpected failure."));

        Assert.Throws<InvalidOperationException>(() =>
            provider.TryLoadConfiguration(out _));

        Assert.That(provider.IsLoaded, Is.False);
    }

    [Test]
    public void ClearCache_RemovesCachedConfiguration()
    {
        var provider = new GlobalWikiConfigurationProvider(
            _ => ValidConfiguration);

        provider.TryLoadConfiguration(out _);

        provider.ClearCache();

        Assert.Multiple(() =>
        {
            Assert.That(provider.IsLoaded, Is.False);
            Assert.That(provider.CachedConfiguration, Is.Null);
        });
    }

    [Test]
    public void ClearCache_NextRequestDownloadsFreshConfiguration()
    {
        int downloadCount = 0;

        var provider = new GlobalWikiConfigurationProvider(
            _ =>
            {
                downloadCount++;

                return downloadCount == 1
                    ? """{"revision": 1}"""
                    : """{"revision": 2}""";
            });

        Assert.That(
            provider.TryLoadConfiguration(out JsonObject? first),
            Is.True);

        provider.ClearCache();

        Assert.That(
            provider.TryLoadConfiguration(out JsonObject? second),
            Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(
                first!["revision"]!.GetValue<int>(),
                Is.EqualTo(1));

            Assert.That(
                second!["revision"]!.GetValue<int>(),
                Is.EqualTo(2));

            Assert.That(downloadCount, Is.EqualTo(2));
        });
    }

    [Test]
    public void ClearCache_BeforeLoading_DoesNotThrow()
    {
        var provider = new GlobalWikiConfigurationProvider(
            _ => ValidConfiguration);

        Assert.DoesNotThrow(() => provider.ClearCache());

        Assert.That(provider.IsLoaded, Is.False);
    }

    [Test]
    public async Task TryLoadConfiguration_ConcurrentRequests_DownloadOnce()
    {
        int downloadCount = 0;

        var provider = new GlobalWikiConfigurationProvider(
            _ =>
            {
                Interlocked.Increment(ref downloadCount);
                return ValidConfiguration;
            });

        Task<bool>[] requests = Enumerable.Range(0, 20)
            .Select(_ => Task.Run(() =>
                provider.TryLoadConfiguration(out JsonObject? _)))
            .ToArray();

        bool[] results = await Task.WhenAll(requests);

        Assert.Multiple(() =>
        {
            Assert.That(results, Is.All.True);
            Assert.That(downloadCount, Is.EqualTo(1));
            Assert.That(provider.IsLoaded, Is.True);
        });
    }
}