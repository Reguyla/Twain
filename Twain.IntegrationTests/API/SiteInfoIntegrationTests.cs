using NUnit.Framework;
using System;
using System.Linq;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.Parse;

namespace Twain.IntegrationTests.API;

/// <summary>
/// Verifies site-information retrieval and metadata
/// initialization against a live MediaWiki API.
/// </summary>
/// <remarks>
/// These tests use public, read-only API requests.
/// Authentication and editing permissions are not required.
///
/// Expected namespace and interwiki definitions are
/// specific to English Wikipedia.
/// </remarks>
[TestFixture]
[Category("Integration")]
[Category("LiveAPI")]
[Explicit("Requires access to a live MediaWiki API.")]
[NonParallelizable]
public sealed class SiteInfoIntegrationTests
{
    private const string WikiUrl =
        "https://en.wikipedia.org/w/";

    private SiteInfo _site = null!;

    #region Setup

    /// <summary>
    /// Loads site information once for the test fixture
    /// to avoid unnecessary repeated network requests.
    /// </summary>
    [OneTimeSetUp]
    public void InitializeSiteInformation()
    {
        Assert.That(
            Globals.UnitTestMode,
            Is.False,
            "Live integration tests require network access.");

        var editor = new ApiEdit(WikiUrl);

        _site = new SiteInfo(editor);
    }

    #endregion

    #region General site information

    [Test]
    public void SiteInfo_PublicApi_LoadsWithoutAuthentication()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                _site.ScriptPath,
                Is.EqualTo(WikiUrl));

            Assert.That(
                _site.Host,
                Is.EqualTo("https://en.wikipedia.org"));

            Assert.That(
                _site.Language,
                Is.EqualTo("en"));

            Assert.That(
                _site.MediaWikiVersion,
                Is.Not.Empty);

            Assert.That(
                _site.ArticleUrl,
                Does.Contain("$1"));
        });
    }

    #endregion

    #region Namespace metadata

    [Test]
    public void SiteInfo_NamespaceMetadata_IsAvailable()
    {
        Assert.That(
            _site.NamespaceMetadata,
            Is.Not.Null);

        Assert.That(
            _site.NamespaceMetadata!.NamespaceCount,
            Is.GreaterThan(0));
    }

    [TestCase(-2, "Media:")]
    [TestCase(-1, "Special:")]
    [TestCase(1, "Talk:")]
    [TestCase(2, "User:")]
    [TestCase(4, "Wikipedia:")]
    [TestCase(6, "File:")]
    [TestCase(10, "Template:")]
    [TestCase(12, "Help:")]
    [TestCase(14, "Category:")]
    public void SiteInfo_StandardNamespace_IsRecognized(
        int namespaceId,
        string expectedName)
    {
        var metadata = _site.NamespaceMetadata!;

        Assert.That(
            metadata.Namespaces.ContainsKey(namespaceId),
            Is.True);

        Assert.That(
            metadata.Namespaces[namespaceId],
            Is.EqualTo(expectedName));
    }

    [TestCase(118, "Draft:")]
    [TestCase(126, "MOS:")]
    [TestCase(828, "Module:")]
    public void SiteInfo_CustomNamespace_IsRecognized(
        int namespaceId,
        string expectedName)
    {
        var metadata = _site.NamespaceMetadata!;

        Assert.That(
            metadata.Namespaces.ContainsKey(namespaceId),
            Is.True);

        Assert.That(
            metadata.Namespaces[namespaceId],
            Is.EqualTo(expectedName));
    }

    [TestCase(4, "Project:")]
    [TestCase(6, "File:")]
    [TestCase(10, "Template:")]
    [TestCase(14, "Category:")]
    public void SiteInfo_CanonicalNamespace_IsRecognized(
        int namespaceId,
        string expectedName)
    {
        var metadata = _site.NamespaceMetadata!;

        Assert.That(
            metadata.CanonicalNamespaces.ContainsKey(
                namespaceId),
            Is.True);

        Assert.That(
            metadata.CanonicalNamespaces[namespaceId],
            Is.EqualTo(expectedName));
    }

    [TestCase(4, "WP")]
    [TestCase(6, "Image")]
    [TestCase(7, "Image talk")]
    public void SiteInfo_NamespaceAlias_IsRecognized(
        int namespaceId,
        string expectedAlias)
    {
        var metadata = _site.NamespaceMetadata!;

        Assert.That(
            metadata.NamespaceAliases.ContainsKey(
                namespaceId),
            Is.True);

        Assert.That(
            metadata.NamespaceAliases[namespaceId],
            Does.Contain(expectedAlias));
    }

    [Test]
    public void SiteInfo_MainNamespace_PreservesLegacyBehavior()
    {
        var metadata = _site.NamespaceMetadata!;

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.Namespaces.ContainsKey(0),
                Is.False);

            Assert.That(
                _site.Namespaces.ContainsKey(0),
                Is.False);
        });
    }

    #endregion

    #region Legacy namespace compatibility

    [Test]
    public void SiteInfo_LegacyNamespaces_MatchMetadata()
    {
        var metadata = _site.NamespaceMetadata!;

        Assert.That(
            _site.Namespaces,
            Is.EquivalentTo(metadata.Namespaces));
    }

    [Test]
    public void SiteInfo_LegacyAliases_MatchMetadata()
    {
        var metadata = _site.NamespaceMetadata!;

        Assert.That(
            _site.NamespaceAliases.Keys,
            Is.EquivalentTo(
                metadata.NamespaceAliases.Keys));

        foreach (var entry in metadata.NamespaceAliases)
        {
            Assert.That(
                _site.NamespaceAliases[entry.Key],
                Is.EquivalentTo(entry.Value),
                $"Namespace aliases differ for ID {entry.Key}.");
        }
    }

    #endregion

    #region Interwiki metadata

    [Test]
    public void SiteInfo_InterwikiMetadata_IsAvailable()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                _site.HasInterwikiMetadata,
                Is.True);

            Assert.That(
                _site.InterwikiMetadata,
                Is.Not.Null);
        });

        Assert.That(
            _site.InterwikiMetadata!.Count,
            Is.GreaterThan(0));
    }

    [TestCase("commons")]
    [TestCase("wikt")]
    [TestCase("fr")]
    [TestCase("de")]
    [TestCase("meta")]
    public void SiteInfo_InterwikiPrefix_IsRecognized(
        string prefix)
    {
        var metadata = _site.InterwikiMetadata!;

        Assert.That(
            metadata.ContainsPrefix(prefix),
            Is.True);
    }

    [TestCase("commons")]
    [TestCase("Commons")]
    [TestCase("COMMONS")]
    public void SiteInfo_InterwikiLookup_IsCaseInsensitive(
        string prefix)
    {
        var metadata = _site.InterwikiMetadata!;

        Assert.That(
            metadata.ContainsPrefix(prefix),
            Is.True);
    }

    [Test]
    public void SiteInfo_UnknownInterwikiPrefix_IsNotRecognized()
    {
        var metadata = _site.InterwikiMetadata!;

        Assert.That(
            metadata.ContainsPrefix(
                "twainnonexistentprefix123456789"),
            Is.False);
    }

    [Test]
    public void SiteInfo_InterwikiDestination_IsAvailable()
    {
        var metadata = _site.InterwikiMetadata!;

        bool found =
            metadata.TryGetEntry(
                "commons",
                out SiteInterwikiEntry? entry);

        Assert.That(found, Is.True);
        Assert.That(entry, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                entry!.Url,
                Does.Contain("commons.wikimedia.org"));

            Assert.That(
                entry.Url,
                Does.Contain("$1"));
        });
    }

    [Test]
    public void SiteInfo_InterwikiCollections_AreConsistent()
    {
        var metadata = _site.InterwikiMetadata!;

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.Count,
                Is.EqualTo(metadata.Entries.Count));

            Assert.That(
                metadata.Count,
                Is.EqualTo(metadata.Prefixes.Count));

            Assert.That(
                metadata.Prefixes,
                Is.EquivalentTo(metadata.Entries.Keys));

            Assert.That(
                metadata.Prefixes
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count(),
                Is.EqualTo(metadata.Count));
        });
    }

    #endregion

    #region Combined wikilink metadata

    [Test]
    public void SiteInfo_CreateWikilinkMetadata_UsesCurrentWiki()
    {
        WikilinkMetadata metadata =
            _site.CreateWikilinkMetadata();

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.WikiUrl,
                Is.EqualTo(WikiUrl));

            Assert.That(
                metadata.MatchesWiki(_site.ScriptPath),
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

    [TestCase("Wikipedia", 4)]
    [TestCase("Project", 4)]
    [TestCase("WP", 4)]
    [TestCase("File", 6)]
    [TestCase("Image", 6)]
    [TestCase("MOS", 126)]
    [TestCase("Category", 14)]
    public void SiteInfo_CreateWikilinkMetadata_RecognizesNamespace(
        string prefix,
        int expectedNamespace)
    {
        WikilinkMetadata metadata =
            _site.CreateWikilinkMetadata();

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

    [TestCase("commons")]
    [TestCase("fr")]
    [TestCase("wikt")]
    public void SiteInfo_CreateWikilinkMetadata_RecognizesInterwiki(
        string prefix)
    {
        WikilinkMetadata metadata =
            _site.CreateWikilinkMetadata();

        Assert.That(
            metadata.IsInterwikiPrefix(prefix),
            Is.True);
    }

    [Test]
    public void SiteInfo_CreateWikilinkMetadata_RejectsDifferentWiki()
    {
        WikilinkMetadata metadata =
            _site.CreateWikilinkMetadata();

        Assert.That(
            metadata.MatchesWiki(
                "https://commons.wikimedia.org/w/"),
            Is.False);
    }

    [Test]
    public void SiteInfo_CreateWikilinkMetadata_PreservesPrefixUncertainty()
    {
        WikilinkMetadata metadata =
            _site.CreateWikilinkMetadata();

        Assert.That(
            metadata.HasCompletePrefixInformation,
            Is.False);
    }

    [Test]
    public void SiteInfo_CreateWikilinkMetadata_RepeatedSnapshotsAreEquivalent()
    {
        WikilinkMetadata first =
            _site.CreateWikilinkMetadata();

        WikilinkMetadata second =
            _site.CreateWikilinkMetadata();

        Assert.Multiple(() =>
        {
            Assert.That(
                second,
                Is.Not.SameAs(first));

            Assert.That(
                second.WikiUrl,
                Is.EqualTo(first.WikiUrl));

            Assert.That(
                second.NamespacePrefixes,
                Is.EquivalentTo(
                    first.NamespacePrefixes));

            Assert.That(
                second.InterwikiPrefixes,
                Is.EquivalentTo(
                    first.InterwikiPrefixes));

            Assert.That(
                second.HasCompletePrefixInformation,
                Is.EqualTo(
                    first.HasCompletePrefixInformation));
        });
    }

    [TestCase("[[London]]", 0)]
    [TestCase("[[WP:ABOUT]]", 4)]
    [TestCase("[[Image:Example.jpg]]", 6)]
    [TestCase("[[MOS:CAPS]]", 126)]
    [TestCase("[[Category:History]]", 14)]
    public void SiteInfo_WikilinkExtractor_RecognizesLiveNamespace(
        string articleText,
        int expectedNamespace)
    {
        var extractor = new WikilinkExtractor(
            _site.CreateWikilinkMetadata());

        var links = extractor.Extract(articleText);

        Assert.That(links, Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                links[0].LinkKind,
                Is.EqualTo(WikilinkKind.Local));

            Assert.That(
                links[0].NamespaceId,
                Is.EqualTo(expectedNamespace));
        });
    }

    [TestCase("[[commons:Main Page]]")]
    [TestCase("[[fr:Paris]]")]
    [TestCase("[[wikt:example]]")]
    public void SiteInfo_WikilinkExtractor_RecognizesLiveInterwiki(
        string articleText)
    {
        var extractor = new WikilinkExtractor(
            _site.CreateWikilinkMetadata());

        var links = extractor.Extract(articleText);

        Assert.That(links, Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                links[0].LinkKind,
                Is.EqualTo(WikilinkKind.Interwiki));

            Assert.That(
                links[0].IsInterwiki,
                Is.True);

            Assert.That(
                links[0].NamespaceId,
                Is.Null);
        });
    }

    [Test]
    public void SiteInfo_WikilinkExtractor_UnknownPrefixRemainsUnconfirmed()
    {
        var extractor = new WikilinkExtractor(
            _site.CreateWikilinkMetadata());

        var links = extractor.Extract(
            "[[TwainUnknownPrefix:Example]]");

        Assert.That(links, Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                links[0].LinkKind,
                Is.EqualTo(WikilinkKind.Unknown));

            Assert.That(
                links[0].NamespaceId,
                Is.Null);
        });
    }

    #endregion

    #region Cache compatibility

    [Test]
    public void SiteInfo_RepeatedInitialization_PreservesMetadata()
    {
        var editor = new ApiEdit(WikiUrl);

        var secondSite = new SiteInfo(editor);

        AssertEquivalentMetadata(_site, secondSite);
    }

    [Test]
    public void SiteInfo_CreateOrLoad_PreservesMetadata()
    {
        var editor = new ApiEdit(WikiUrl);

        SiteInfo first =
            SiteInfo.CreateOrLoad(editor);

        SiteInfo second =
            SiteInfo.CreateOrLoad(editor);

        AssertEquivalentMetadata(_site, first);
        AssertEquivalentMetadata(first, second);
    }

    /// <summary>
    /// Verifies that independently loaded site-information
    /// instances contain equivalent metadata snapshots.
    /// </summary>
    private static void AssertEquivalentMetadata(
        SiteInfo expected,
        SiteInfo actual)
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                actual.ScriptPath,
                Is.EqualTo(expected.ScriptPath));

            Assert.That(
                actual.NamespaceMetadata,
                Is.Not.Null);

            Assert.That(
                actual.InterwikiMetadata,
                Is.Not.Null);
        });

        var expectedNamespaces =
            expected.NamespaceMetadata!;

        var actualNamespaces =
            actual.NamespaceMetadata!;

        var expectedInterwikis =
            expected.InterwikiMetadata!;

        var actualInterwikis =
            actual.InterwikiMetadata!;

        Assert.Multiple(() =>
        {
            Assert.That(
                actualNamespaces.Namespaces,
                Is.EquivalentTo(
                    expectedNamespaces.Namespaces));

            Assert.That(
                actualNamespaces.CanonicalNamespaces,
                Is.EquivalentTo(
                    expectedNamespaces.CanonicalNamespaces));

            Assert.That(
                actualNamespaces.NamespaceAliases.Keys,
                Is.EquivalentTo(
                    expectedNamespaces.NamespaceAliases.Keys));

            Assert.That(
                actualInterwikis.Prefixes,
                Is.EquivalentTo(
                    expectedInterwikis.Prefixes));

            Assert.That(
                actualInterwikis.Count,
                Is.EqualTo(expectedInterwikis.Count));
        });

        foreach (var entry in
                 expectedNamespaces.NamespaceAliases)
        {
            Assert.That(
                actualNamespaces.NamespaceAliases[entry.Key],
                Is.EquivalentTo(entry.Value));
        }

        foreach (var entry in expectedInterwikis.Entries)
        {
            var actualEntry =
                actualInterwikis.Entries[entry.Key];

            Assert.Multiple(() =>
            {
                Assert.That(
                    actualEntry.Prefix,
                    Is.EqualTo(entry.Value.Prefix));

                Assert.That(
                    actualEntry.Url,
                    Is.EqualTo(entry.Value.Url));

                Assert.That(
                    actualEntry.ApiUrl,
                    Is.EqualTo(entry.Value.ApiUrl));

                Assert.That(
                    actualEntry.Language,
                    Is.EqualTo(entry.Value.Language));

                Assert.That(
                    actualEntry.IsLocal,
                    Is.EqualTo(entry.Value.IsLocal));

                Assert.That(
                    actualEntry.IsTranscludable,
                    Is.EqualTo(entry.Value.IsTranscludable));

                Assert.That(
                    actualEntry.IsProtocolRelative,
                    Is.EqualTo(entry.Value.IsProtocolRelative));
            });
        }
    }

    #endregion
}