using System;
using System.Collections.Generic;
using System.Xml;
using NUnit.Framework;
using Twain.Core.API;

namespace Twain.Tests.API;

/// <summary>
/// Tests MediaWiki interwiki metadata parsing,
/// validation and snapshot isolation independently
/// of network access and application configuration.
/// </summary>
[TestFixture]
public sealed class SiteInterwikiParserTests
{
    #region Helpers

    /// <summary>
    /// Creates a MediaWiki query element from XML content.
    /// </summary>
    private static XmlElement CreateQuery(string content)
    {
        var document = new XmlDocument();

        document.LoadXml(
            "<query>" + content + "</query>");

        return document.DocumentElement!;
    }

    /// <summary>
    /// Parses interwiki metadata and verifies successful
    /// completion.
    /// </summary>
    private static SiteInterwikiMetadata Parse(
        string content)
    {
        bool success =
            SiteInterwikiParser.TryParse(
                CreateQuery(content),
                out SiteInterwikiMetadata? metadata);

        Assert.That(success, Is.True);
        Assert.That(metadata, Is.Not.Null);

        return metadata!;
    }

    #endregion

    #region Basic parsing

    [Test]
    public void TryParse_InterwikiMap_LoadsPrefixes()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="commons"
                    url="https://commons.wikimedia.org/wiki/$1" />
                <iw prefix="wikt"
                    url="https://en.wiktionary.org/wiki/$1" />
                <iw prefix="fr"
                    url="https://fr.wikipedia.org/wiki/$1" />
            </interwikimap>
            """);

        Assert.Multiple(() =>
        {
            Assert.That(metadata.Count,
                Is.EqualTo(3));

            Assert.That(metadata.Prefixes,
                Is.EquivalentTo(
                    new[] { "commons", "wikt", "fr" }));

            Assert.That(
                metadata.ContainsPrefix("commons"),
                Is.True);

            Assert.That(
                metadata.ContainsPrefix("unknown"),
                Is.False);
        });
    }

    [Test]
    public void TryParse_CompleteEntry_PreservesMetadata()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="fr"
                    url="https://fr.wikipedia.org/wiki/$1"
                    api="https://fr.wikipedia.org/w/api.php"
                    language="français"
                    local=""
                    trans="" />
            </interwikimap>
            """);

        var entry = metadata.Entries["fr"];

        Assert.Multiple(() =>
        {
            Assert.That(entry.Prefix,
                Is.EqualTo("fr"));

            Assert.That(entry.Url,
                Is.EqualTo(
                    "https://fr.wikipedia.org/wiki/$1"));

            Assert.That(entry.ApiUrl,
                Is.EqualTo(
                    "https://fr.wikipedia.org/w/api.php"));

            Assert.That(entry.Language,
                Is.EqualTo("français"));

            Assert.That(entry.IsLocal, Is.True);

            Assert.That(entry.IsTranscludable, Is.True);

            Assert.That(entry.IsProtocolRelative, Is.False);
        });
    }

    [Test]
    public void TryParse_OptionalAttributesMissing_UsesDefaults()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="example" />
            </interwikimap>
            """);

        var entry = metadata.Entries["example"];

        Assert.Multiple(() =>
        {
            Assert.That(entry.Url, Is.Empty);
            Assert.That(entry.ApiUrl, Is.Empty);
            Assert.That(entry.Language, Is.Empty);
            Assert.That(entry.IsLocal, Is.False);
            Assert.That(entry.IsTranscludable, Is.False);
            Assert.That(entry.IsProtocolRelative, Is.False);
        });
    }

    [Test]
    public void TryParse_ProtocolRelativeUrl_IsIdentified()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="example"
                    url="//example.org/wiki/$1" />
            </interwikimap>
            """);

        Assert.That(
            metadata.Entries["example"].IsProtocolRelative,
            Is.True);
    }

    [Test]
    public void TryParse_EncodedUrl_PreservesDecodedValue()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="example"
                    url="https://example.org/?title=$1&amp;lang=en" />
            </interwikimap>
            """);

        Assert.That(
            metadata.Entries["example"].Url,
            Is.EqualTo(
                "https://example.org/?title=$1&lang=en"));
    }

    #endregion

    #region Prefix lookup

    [TestCase("commons")]
    [TestCase("Commons")]
    [TestCase("COMMONS")]
    public void ContainsPrefix_IsCaseInsensitive(
        string prefix)
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="commons" />
            </interwikimap>
            """);

        Assert.That(
            metadata.ContainsPrefix(prefix),
            Is.True);
    }

    [Test]
    public void TryGetEntry_ExistingPrefix_ReturnsEntry()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="commons" />
            </interwikimap>
            """);

        bool found =
            metadata.TryGetEntry(
                "COMMONS",
                out SiteInterwikiEntry? entry);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(entry, Is.Not.Null);

            Assert.That(entry?.Prefix,
                Is.EqualTo("commons"));
        });
    }

    [Test]
    public void TryGetEntry_UnknownPrefix_ReturnsFalse()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="commons" />
            </interwikimap>
            """);

        bool found =
            metadata.TryGetEntry(
                "unknown",
                out SiteInterwikiEntry? entry);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.False);
            Assert.That(entry, Is.Null);
        });
    }

    [Test]
    public void ContainsPrefix_NullPrefix_Throws()
    {
        var metadata = Parse("<interwikimap />");

        Assert.That(
            () => metadata.ContainsPrefix(null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void TryGetEntry_NullPrefix_Throws()
    {
        var metadata = Parse("<interwikimap />");

        Assert.That(
            () => metadata.TryGetEntry(null!, out _),
            Throws.TypeOf<ArgumentNullException>());
    }

    #endregion

    #region Interwiki flags

    [TestCase("", false, false)]
    [TestCase("local=\"\"", true, false)]
    [TestCase("trans=\"\"", false, true)]
    [TestCase("local=\"\" trans=\"\"", true, true)]
    public void TryParse_FlagAttributes_UsesAttributePresence(
        string attributes,
        bool isLocal,
        bool isTranscludable)
    {
        var metadata = Parse(
            $"""
            <interwikimap>
                <iw prefix="example" {attributes} />
            </interwikimap>
            """);

        var entry = metadata.Entries["example"];

        Assert.Multiple(() =>
        {
            Assert.That(entry.IsLocal,
                Is.EqualTo(isLocal));

            Assert.That(entry.IsTranscludable,
                Is.EqualTo(isTranscludable));
        });
    }

    #endregion

    #region Missing and empty metadata

    [Test]
    public void TryParse_MissingInterwikiMap_ReturnsFalse()
    {
        var query = CreateQuery(
            """
            <namespaces>
                <ns id="6">File</ns>
            </namespaces>
            <namespacealiases />
            """);

        bool success =
            SiteInterwikiParser.TryParse(
                query,
                out SiteInterwikiMetadata? metadata);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(metadata, Is.Null);
        });
    }

    [Test]
    public void TryParse_EmptyInterwikiMap_ReturnsEmptyMetadata()
    {
        var metadata = Parse("<interwikimap />");

        Assert.Multiple(() =>
        {
            Assert.That(metadata.Count, Is.Zero);
            Assert.That(metadata.Entries, Is.Empty);
            Assert.That(metadata.Prefixes, Is.Empty);
        });
    }

    [Test]
    public void TryParse_CommentsAndWhitespace_AreIgnored()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <!-- Interwiki definitions -->
                <iw prefix="example" />
            </interwikimap>
            """);

        Assert.That(metadata.Count, Is.EqualTo(1));
    }

    #endregion

    #region Invalid metadata

    [Test]
    public void TryParse_NullQuery_Throws()
    {
        Assert.That(
            () => SiteInterwikiParser.TryParse(
                null!,
                out _),
            Throws.TypeOf<ArgumentNullException>());
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("example:")]
    [TestCase(" example")]
    [TestCase("example ")]
    public void TryParse_InvalidPrefix_Throws(
        string prefix)
    {
        var query = CreateQuery(
            $"""
            <interwikimap>
                <iw prefix="{prefix}" />
            </interwikimap>
            """);

        Assert.That(
            () => SiteInterwikiParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    [Test]
    public void TryParse_MissingPrefix_Throws()
    {
        var query = CreateQuery(
            """
            <interwikimap>
                <iw url="https://example.org/wiki/$1" />
            </interwikimap>
            """);

        Assert.That(
            () => SiteInterwikiParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    [Test]
    public void TryParse_UnexpectedElement_Throws()
    {
        var query = CreateQuery(
            """
            <interwikimap>
                <unexpected prefix="example" />
            </interwikimap>
            """);

        Assert.That(
            () => SiteInterwikiParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    #endregion

    #region Duplicate definitions

    [Test]
    public void TryParse_IdenticalDefinitions_AreAccepted()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="example"
                    url="https://example.org/wiki/$1" />
                <iw prefix="example"
                    url="https://example.org/wiki/$1" />
            </interwikimap>
            """);

        Assert.That(metadata.Count, Is.EqualTo(1));
    }

    [Test]
    public void TryParse_CaseVariantDefinitions_AreCombined()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="example"
                    url="https://example.org/wiki/$1" />
                <iw prefix="EXAMPLE"
                    url="https://example.org/wiki/$1" />
            </interwikimap>
            """);

        Assert.Multiple(() =>
        {
            Assert.That(metadata.Count, Is.EqualTo(1));

            Assert.That(
                metadata.ContainsPrefix("EXAMPLE"),
                Is.True);
        });
    }

    [Test]
    public void TryParse_ConflictingUrls_Throws()
    {
        var query = CreateQuery(
            """
            <interwikimap>
                <iw prefix="example"
                    url="https://example.org/wiki/$1" />
                <iw prefix="example"
                    url="https://other.org/wiki/$1" />
            </interwikimap>
            """);

        Assert.That(
            () => SiteInterwikiParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    [Test]
    public void TryParse_ConflictingFlags_Throws()
    {
        var query = CreateQuery(
            """
            <interwikimap>
                <iw prefix="example" local="" />
                <iw prefix="EXAMPLE" />
            </interwikimap>
            """);

        Assert.That(
            () => SiteInterwikiParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    #endregion

    #region Wiki isolation

    [Test]
    public void TryParse_DifferentWikis_DoNotSharePrefixes()
    {
        var first = Parse(
            """
            <interwikimap>
                <iw prefix="commons" />
                <iw prefix="wikt" />
            </interwikimap>
            """);

        var second = Parse(
            """
            <interwikimap>
                <iw prefix="custom" />
            </interwikimap>
            """);

        Assert.Multiple(() =>
        {
            Assert.That(first.Count, Is.EqualTo(2));
            Assert.That(second.Count, Is.EqualTo(1));

            Assert.That(
                first.ContainsPrefix("commons"),
                Is.True);

            Assert.That(
                second.ContainsPrefix("commons"),
                Is.False);

            Assert.That(
                first.ContainsPrefix("custom"),
                Is.False);

            Assert.That(
                second.ContainsPrefix("custom"),
                Is.True);
        });
    }

    [Test]
    public void TryParse_SamePrefixDifferentWikis_PreservesDestinations()
    {
        var first = Parse(
            """
            <interwikimap>
                <iw prefix="example"
                    url="https://first.org/wiki/$1" />
            </interwikimap>
            """);

        var second = Parse(
            """
            <interwikimap>
                <iw prefix="example"
                    url="https://second.org/wiki/$1" />
            </interwikimap>
            """);

        Assert.Multiple(() =>
        {
            Assert.That(
                first.Entries["example"].Url,
                Is.EqualTo(
                    "https://first.org/wiki/$1"));

            Assert.That(
                second.Entries["example"].Url,
                Is.EqualTo(
                    "https://second.org/wiki/$1"));
        });
    }

    [Test]
    public void TryParse_SubsequentEmptyMap_DoesNotRetainPrefixes()
    {
        var first = Parse(
            """
            <interwikimap>
                <iw prefix="example" />
            </interwikimap>
            """);

        var second = Parse("<interwikimap />");

        Assert.Multiple(() =>
        {
            Assert.That(first.Count, Is.EqualTo(1));
            Assert.That(second.Count, Is.Zero);
        });
    }

    #endregion

    #region Metadata immutability

    [Test]
    public void Metadata_OriginalCollectionChanged_PreservesSnapshot()
    {
        var entries =
            new List<SiteInterwikiEntry>
            {
                new SiteInterwikiEntry
                {
                    Prefix = "example",
                    Url = "https://example.org/wiki/$1"
                }
            };

        var metadata =
            new SiteInterwikiMetadata(entries);

        entries.Clear();

        entries.Add(
            new SiteInterwikiEntry
            {
                Prefix = "changed"
            });

        Assert.Multiple(() =>
        {
            Assert.That(metadata.Count, Is.EqualTo(1));

            Assert.That(
                metadata.ContainsPrefix("example"),
                Is.True);

            Assert.That(
                metadata.ContainsPrefix("changed"),
                Is.False);
        });
    }

    [Test]
    public void Metadata_EntryDictionary_IsReadOnly()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="example" />
            </interwikimap>
            """);

        var entries =
            (IDictionary<string, SiteInterwikiEntry>)
                metadata.Entries;

        Assert.That(
            () => entries.Clear(),
            Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void Metadata_PrefixCollection_IsReadOnly()
    {
        var metadata = Parse(
            """
            <interwikimap>
                <iw prefix="example" />
            </interwikimap>
            """);

        var prefixes =
            (IList<string>)metadata.Prefixes;

        Assert.That(
            () => prefixes.Add("changed"),
            Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void Metadata_NullCollection_Throws()
    {
        Assert.That(
            () => new SiteInterwikiMetadata(null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void Metadata_NullEntry_Throws()
    {
        Assert.That(
            () => new SiteInterwikiMetadata(
                new SiteInterwikiEntry[] { null! }),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void Metadata_EmptyPrefix_Throws()
    {
        Assert.That(
            () => new SiteInterwikiMetadata(
                new[]
                {
                    new SiteInterwikiEntry()
                }),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Metadata_DuplicatePrefix_Throws()
    {
        Assert.That(
            () => new SiteInterwikiMetadata(
                new[]
                {
                    new SiteInterwikiEntry
                    {
                        Prefix = "example"
                    },
                    new SiteInterwikiEntry
                    {
                        Prefix = "EXAMPLE"
                    }
                }),
            Throws.TypeOf<ArgumentException>());
    }

    #endregion
}