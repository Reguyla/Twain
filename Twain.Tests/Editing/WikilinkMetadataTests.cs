using System;
using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.Parse;

namespace Twain.Tests.Editing;

/// <summary>
/// Tests the construction, normalization, isolation
/// and lookup behavior of combined wikilink metadata.
/// </summary>
[TestFixture]
public sealed class WikilinkMetadataTests
{
    private const string WikiUrl =
        "https://example.org/w/";

    #region Helpers

    private static SiteNamespaceMetadata
        CreateNamespaceMetadata()
    {
        return new SiteNamespaceMetadata(
            new Dictionary<int, string>
            {
                [-2] = "Media:",
                [-1] = "Special:",
                [2] = "User:",
                [3] = "User talk:",
                [4] = "Wikipedia:",
                [6] = "File:",
                [10] = "Template:",
                [14] = "Category:",
                [126] = "MOS:"
            },
            new Dictionary<int, string>
            {
                [4] = "Project:",
                [6] = "File:",
                [10] = "Template:"
            },
            new Dictionary<int, List<string>>
            {
                [4] = new() { "WP" },
                [6] = new() { "Image", "Datei" },
                [14] = new() { "Kategorie" }
            });
    }

    private static SiteInterwikiMetadata
        CreateInterwikiMetadata()
    {
        return new SiteInterwikiMetadata(
            new[]
            {
                new SiteInterwikiEntry
                {
                    Prefix = "commons"
                },
                new SiteInterwikiEntry
                {
                    Prefix = "fr"
                },
                new SiteInterwikiEntry
                {
                    Prefix = "wikt"
                }
            });
    }

    private static WikilinkMetadata CreateMetadata()
    {
        return new WikilinkMetadata(
            WikiUrl,
            CreateNamespaceMetadata(),
            CreateInterwikiMetadata());
    }

    #endregion

    #region Metadata construction

    [Test]
    public void Constructor_CombinesSourceMetadata()
    {
        var namespaces =
            CreateNamespaceMetadata();

        var interwikis =
            CreateInterwikiMetadata();

        var metadata = new WikilinkMetadata(
            WikiUrl,
            namespaces,
            interwikis);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.NamespaceMetadata,
                Is.SameAs(namespaces));

            Assert.That(
                metadata.InterwikiMetadata,
                Is.SameAs(interwikis));

            Assert.That(
                metadata.HasNamespaceMetadata,
                Is.True);

            Assert.That(
                metadata.HasInterwikiMetadata,
                Is.True);

            Assert.That(
                metadata.HasCompleteMetadata,
                Is.True);

            Assert.That(
                metadata.HasNamespacePrefixes,
                Is.True);

            Assert.That(
                metadata.HasInterwikiPrefixes,
                Is.True);
        });
    }

    [Test]
    public void Constructor_MissingNamespaceMetadata()
    {
        var metadata = new WikilinkMetadata(
            WikiUrl,
            null,
            CreateInterwikiMetadata());

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.HasNamespaceMetadata,
                Is.False);

            Assert.That(
                metadata.HasInterwikiMetadata,
                Is.True);

            Assert.That(
                metadata.HasCompleteMetadata,
                Is.False);

            Assert.That(
                metadata.NamespacePrefixes,
                Is.Empty);

            Assert.That(
                metadata.IsInterwikiPrefix("commons"),
                Is.True);
        });
    }

    [Test]
    public void Constructor_MissingInterwikiMetadata()
    {
        var metadata = new WikilinkMetadata(
            WikiUrl,
            CreateNamespaceMetadata(),
            null);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.HasNamespaceMetadata,
                Is.True);

            Assert.That(
                metadata.HasInterwikiMetadata,
                Is.False);

            Assert.That(
                metadata.HasCompleteMetadata,
                Is.False);

            Assert.That(
                metadata.InterwikiPrefixes,
                Is.Empty);

            Assert.That(
                metadata.IsNamespacePrefix("File"),
                Is.True);
        });
    }

    [Test]
    public void Constructor_MissingAllMetadata()
    {
        var metadata = new WikilinkMetadata(
            WikiUrl,
            null,
            null);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.HasCompleteMetadata,
                Is.False);

            Assert.That(
                metadata.NamespacePrefixCount,
                Is.Zero);

            Assert.That(
                metadata.InterwikiPrefixCount,
                Is.Zero);

            Assert.That(
                metadata.HasNamespacePrefixes,
                Is.False);

            Assert.That(
                metadata.HasInterwikiPrefixes,
                Is.False);
        });
    }

    [Test]
    public void Constructor_EmptyInterwikiMap_IsAvailable()
    {
        var metadata = new WikilinkMetadata(
            WikiUrl,
            CreateNamespaceMetadata(),
            new SiteInterwikiMetadata(
                Array.Empty<SiteInterwikiEntry>()));

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.HasInterwikiMetadata,
                Is.True);

            Assert.That(
                metadata.HasCompleteMetadata,
                Is.True);

            Assert.That(
                metadata.HasInterwikiPrefixes,
                Is.False);

            Assert.That(
                metadata.InterwikiPrefixCount,
                Is.Zero);
        });
    }

    [Test]
    public void Constructor_PrefixCompleteness_RemainsConservative()
    {
        var metadata = CreateMetadata();

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.HasCompleteMetadata,
                Is.True);

            Assert.That(
                metadata.HasCompletePrefixInformation,
                Is.False);
        });
    }

    #endregion

    #region Namespace lookup

    [TestCase("Media", -2)]
    [TestCase("Special", -1)]
    [TestCase("User", 2)]
    [TestCase("User talk", 3)]
    [TestCase("Wikipedia", 4)]
    [TestCase("Project", 4)]
    [TestCase("WP", 4)]
    [TestCase("File", 6)]
    [TestCase("Image", 6)]
    [TestCase("Datei", 6)]
    [TestCase("Template", 10)]
    [TestCase("Category", 14)]
    [TestCase("Kategorie", 14)]
    [TestCase("MOS", 126)]
    public void TryGetNamespace_KnownPrefix_ReturnsNamespace(
        string prefix,
        int expectedNamespace)
    {
        var metadata = CreateMetadata();

        bool found = metadata.TryGetNamespace(
            prefix,
            out int namespaceId);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);

            Assert.That(
                namespaceId,
                Is.EqualTo(expectedNamespace));
        });
    }

    [TestCase("file")]
    [TestCase("FILE")]
    [TestCase("File:")]
    [TestCase(" File ")]
    [TestCase(" File: ")]
    public void TryGetNamespace_NormalizesPrefix(
        string prefix)
    {
        var metadata = CreateMetadata();

        bool found = metadata.TryGetNamespace(
            prefix,
            out int namespaceId);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(namespaceId, Is.EqualTo(6));
        });
    }

    [TestCase("User_talk")]
    [TestCase("user_talk:")]
    [TestCase("USER TALK")]
    public void TryGetNamespace_NormalizesSpaces(
        string prefix)
    {
        var metadata = CreateMetadata();

        bool found = metadata.TryGetNamespace(
            prefix,
            out int namespaceId);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(namespaceId, Is.EqualTo(3));
        });
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("unknown")]
    [TestCase("commons")]
    public void TryGetNamespace_UnknownPrefix_ReturnsFalse(
        string prefix)
    {
        var metadata = CreateMetadata();

        Assert.That(
            metadata.TryGetNamespace(prefix, out _),
            Is.False);
    }

    [Test]
    public void TryGetNamespace_NullPrefix_Throws()
    {
        var metadata = CreateMetadata();

        Assert.That(
            () => metadata.TryGetNamespace(null!, out _),
            Throws.TypeOf<ArgumentNullException>());
    }

    #endregion

    #region Interwiki lookup

    [TestCase("commons")]
    [TestCase("COMMONS")]
    [TestCase("Commons:")]
    [TestCase(" commons ")]
    [TestCase("fr")]
    [TestCase("wikt")]
    public void IsInterwikiPrefix_KnownPrefix_ReturnsTrue(
        string prefix)
    {
        var metadata = CreateMetadata();

        Assert.That(
            metadata.IsInterwikiPrefix(prefix),
            Is.True);
    }

    [TestCase("")]
    [TestCase("unknown")]
    [TestCase("File")]
    [TestCase("Wikipedia")]
    public void IsInterwikiPrefix_UnknownPrefix_ReturnsFalse(
        string prefix)
    {
        var metadata = CreateMetadata();

        Assert.That(
            metadata.IsInterwikiPrefix(prefix),
            Is.False);
    }

    [Test]
    public void IsInterwikiPrefix_NullPrefix_Throws()
    {
        var metadata = CreateMetadata();

        Assert.That(
            () => metadata.IsInterwikiPrefix(null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    #endregion

    #region Duplicate and conflicting prefixes

    [Test]
    public void Constructor_EquivalentNamespaceNames_AreCombined()
    {
        var namespaces = new SiteNamespaceMetadata(
            new Dictionary<int, string>
            {
                [6] = "File:"
            },
            new Dictionary<int, string>
            {
                [6] = "FILE:"
            },
            new Dictionary<int, List<string>>
            {
                [6] = new() { "file", "Image" }
            });

        var metadata = new WikilinkMetadata(
            WikiUrl,
            namespaces,
            null);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.NamespacePrefixCount,
                Is.EqualTo(2));

            Assert.That(
                metadata.NamespacePrefixes["File"],
                Is.EqualTo(6));

            Assert.That(
                metadata.NamespacePrefixes["Image"],
                Is.EqualTo(6));
        });
    }

    [Test]
    public void Constructor_ConflictingNamespaceNames_Throws()
    {
        var namespaces = new SiteNamespaceMetadata(
            new Dictionary<int, string>
            {
                [6] = "Example:",
                [14] = "EXAMPLE:"
            },
            new Dictionary<int, string>(),
            new Dictionary<int, List<string>>());

        Assert.That(
            () => new WikilinkMetadata(
                WikiUrl,
                namespaces,
                null),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Constructor_ConflictingNamespaceAlias_Throws()
    {
        var namespaces = new SiteNamespaceMetadata(
            new Dictionary<int, string>
            {
                [6] = "File:",
                [14] = "Category:"
            },
            new Dictionary<int, string>(),
            new Dictionary<int, List<string>>
            {
                [14] = new() { "File" }
            });

        Assert.That(
            () => new WikilinkMetadata(
                WikiUrl,
                namespaces,
                null),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Constructor_ConflictingCanonicalName_Throws()
    {
        var namespaces = new SiteNamespaceMetadata(
            new Dictionary<int, string>
            {
                [6] = "File:",
                [14] = "Category:"
            },
            new Dictionary<int, string>
            {
                [14] = "File:"
            },
            new Dictionary<int, List<string>>());

        Assert.That(
            () => new WikilinkMetadata(
                WikiUrl,
                namespaces,
                null),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Constructor_NormalizedInterwikiDuplicates_AreCombined()
    {
        var interwikis = new SiteInterwikiMetadata(
            new[]
            {
                new SiteInterwikiEntry
                {
                    Prefix = "example_link"
                },
                new SiteInterwikiEntry
                {
                    Prefix = "example link"
                }
            });

        var metadata = new WikilinkMetadata(
            WikiUrl,
            null,
            interwikis);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.InterwikiPrefixCount,
                Is.EqualTo(1));

            Assert.That(
                metadata.IsInterwikiPrefix("example_link"),
                Is.True);
        });
    }

    [Test]
    public void HasPrefixCollision_SharedPrefix_ReturnsTrue()
    {
        var interwikis = new SiteInterwikiMetadata(
            new[]
            {
                new SiteInterwikiEntry
                {
                    Prefix = "file"
                }
            });

        var metadata = new WikilinkMetadata(
            WikiUrl,
            CreateNamespaceMetadata(),
            interwikis);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.IsNamespacePrefix("File"),
                Is.True);

            Assert.That(
                metadata.IsInterwikiPrefix("File"),
                Is.True);

            Assert.That(
                metadata.HasPrefixCollision("File"),
                Is.True);
        });
    }

    [TestCase("File")]
    [TestCase("commons")]
    [TestCase("unknown")]
    public void HasPrefixCollision_NoCollision_ReturnsFalse(
        string prefix)
    {
        var metadata = CreateMetadata();

        Assert.That(
            metadata.HasPrefixCollision(prefix),
            Is.False);
    }

    #endregion

    #region Wiki identity

    [TestCase("https://example.org/w")]
    [TestCase("https://example.org/w/")]
    [TestCase("https://EXAMPLE.ORG/w/")]
    [TestCase("https://example.org:443/w/")]
    public void MatchesWiki_EquivalentUrl_ReturnsTrue(
        string url)
    {
        var metadata = CreateMetadata();

        Assert.That(
            metadata.MatchesWiki(url),
            Is.True);
    }

    [TestCase("https://other.org/w/")]
    [TestCase("https://example.org/wiki/")]
    [TestCase("https://example.org/W/")]
    [TestCase("http://example.org/w/")]
    [TestCase("https://example.org:8443/w/")]
    public void MatchesWiki_DifferentUrl_ReturnsFalse(
        string url)
    {
        var metadata = CreateMetadata();

        Assert.That(
            metadata.MatchesWiki(url),
            Is.False);
    }

    [Test]
    public void Constructor_NormalizesTrailingSlash()
    {
        var metadata = new WikilinkMetadata(
            "https://example.org/w",
            null,
            null);

        Assert.That(
            metadata.WikiUrl,
            Is.EqualTo(WikiUrl));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("example.org")]
    [TestCase("/w/")]
    [TestCase("ftp://example.org/w/")]
    [TestCase("https://example.org/w/?action=query")]
    [TestCase("https://example.org/w/#section")]
    [TestCase("https://user@example.org/w/")]
    public void Constructor_InvalidWikiUrl_Throws(
        string url)
    {
        Assert.That(
            () => new WikilinkMetadata(
                url,
                null,
                null),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Constructor_NullWikiUrl_Throws()
    {
        Assert.That(
            () => new WikilinkMetadata(
                null!,
                null,
                null),
            Throws.TypeOf<ArgumentNullException>());
    }

    #endregion

    #region Wiki isolation

    [Test]
    public void Metadata_DifferentWikis_PreserveOwnNamespaces()
    {
        var first = CreateMetadata();

        var secondNamespaces =
            new SiteNamespaceMetadata(
                new Dictionary<int, string>
                {
                    [100] = "Custom:"
                },
                new Dictionary<int, string>(),
                new Dictionary<int, List<string>>());

        var second = new WikilinkMetadata(
            "https://other.org/w/",
            secondNamespaces,
            null);

        Assert.Multiple(() =>
        {
            Assert.That(
                first.IsNamespacePrefix("File"),
                Is.True);

            Assert.That(
                second.IsNamespacePrefix("File"),
                Is.False);

            Assert.That(
                first.IsNamespacePrefix("Custom"),
                Is.False);

            Assert.That(
                second.IsNamespacePrefix("Custom"),
                Is.True);
        });
    }

    [Test]
    public void Metadata_DifferentWikis_PreserveOwnInterwikis()
    {
        var first = CreateMetadata();

        var second = new WikilinkMetadata(
            "https://other.org/w/",
            null,
            new SiteInterwikiMetadata(
                new[]
                {
                    new SiteInterwikiEntry
                    {
                        Prefix = "custom"
                    }
                }));

        Assert.Multiple(() =>
        {
            Assert.That(
                first.IsInterwikiPrefix("commons"),
                Is.True);

            Assert.That(
                second.IsInterwikiPrefix("commons"),
                Is.False);

            Assert.That(
                first.IsInterwikiPrefix("custom"),
                Is.False);

            Assert.That(
                second.IsInterwikiPrefix("custom"),
                Is.True);
        });
    }

    #endregion

    #region Collection immutability

    [Test]
    public void NamespacePrefixes_IsReadOnly()
    {
        var metadata = CreateMetadata();

        var prefixes =
            (IDictionary<string, int>)
                metadata.NamespacePrefixes;

        Assert.That(
            () => prefixes.Add("changed", 100),
            Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void InterwikiPrefixes_IsReadOnly()
    {
        var metadata = CreateMetadata();

        var prefixes =
            (IList<string>)metadata.InterwikiPrefixes;

        Assert.That(
            () => prefixes.Add("changed"),
            Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void PrefixCounts_MatchCollections()
    {
        var metadata = CreateMetadata();

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.NamespacePrefixCount,
                Is.EqualTo(
                    metadata.NamespacePrefixes.Count));

            Assert.That(
                metadata.InterwikiPrefixCount,
                Is.EqualTo(
                    metadata.InterwikiPrefixes.Count));
        });
    }

    #endregion
}