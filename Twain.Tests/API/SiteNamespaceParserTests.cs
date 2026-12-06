using System;
using System.Collections.Generic;
using System.Xml;
using NUnit.Framework;
using Twain.Core.API;

namespace Twain.Tests.API;

/// <summary>
/// Tests MediaWiki namespace metadata parsing independently
/// of network access and global application configuration.
/// </summary>
[TestFixture]
public sealed class SiteNamespaceParserTests
{
    #region Helpers

    /// <summary>
    /// Creates a query element from supplied XML content.
    /// </summary>
    private static XmlElement CreateQuery(string content)
    {
        var document = new XmlDocument();

        document.LoadXml(
            "<query>" + content + "</query>");

        return document.DocumentElement!;
    }

    /// <summary>
    /// Parses namespace metadata and verifies that
    /// parsing completed successfully.
    /// </summary>
    private static SiteNamespaceMetadata Parse(
        string content)
    {
        bool success =
            SiteNamespaceParser.TryParse(
                CreateQuery(content),
                out SiteNamespaceMetadata? metadata);

        Assert.That(success, Is.True);
        Assert.That(metadata, Is.Not.Null);

        return metadata!;
    }

    #endregion

    #region Standard namespaces

    [Test]
    public void TryParse_StandardNamespaces_LoadsNames()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="0" />
                <ns id="1">Talk</ns>
                <ns id="2">User</ns>
                <ns id="6">File</ns>
                <ns id="14">Category</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.Multiple(() =>
        {
            Assert.That(metadata.NamespaceCount,
                Is.EqualTo(4));

            Assert.That(metadata.Namespaces[1],
                Is.EqualTo("Talk:"));

            Assert.That(metadata.Namespaces[2],
                Is.EqualTo("User:"));

            Assert.That(metadata.Namespaces[6],
                Is.EqualTo("File:"));

            Assert.That(metadata.Namespaces[14],
                Is.EqualTo("Category:"));

            Assert.That(metadata.ContainsNamespace(0),
                Is.False);
        });
    }

    [Test]
    public void TryParse_NegativeNamespaces_LoadsNames()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="-2">Media</ns>
                <ns id="-1">Special</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.Multiple(() =>
        {
            Assert.That(metadata.Namespaces[-2],
                Is.EqualTo("Media:"));

            Assert.That(metadata.Namespaces[-1],
                Is.EqualTo("Special:"));
        });
    }

    #endregion

    #region Localized and canonical namespaces

    [Test]
    public void TryParse_LocalizedNames_PreservesNames()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6" canonical="File">Datei</ns>
                <ns id="14" canonical="Category">Kategorie</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.Multiple(() =>
        {
            Assert.That(metadata.Namespaces[6],
                Is.EqualTo("Datei:"));

            Assert.That(metadata.Namespaces[14],
                Is.EqualTo("Kategorie:"));

            Assert.That(metadata.CanonicalNamespaces[6],
                Is.EqualTo("File:"));

            Assert.That(metadata.CanonicalNamespaces[14],
                Is.EqualTo("Category:"));

            Assert.That(metadata.CanonicalNamespaceCount,
                Is.EqualTo(2));
        });
    }

    [Test]
    public void TryParse_UnicodeNamespace_PreservesName()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="14" canonical="Category">分類</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.That(metadata.Namespaces[14],
            Is.EqualTo("分類:"));
    }

    [Test]
    public void TryParse_MissingCanonicalName_DoesNotInferName()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6">Datei</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.That(
            metadata.CanonicalNamespaces.ContainsKey(6),
            Is.False);
    }

    [Test]
    public void TryParse_EmptyCanonicalName_IsIgnored()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6" canonical="">Datei</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.That(metadata.CanonicalNamespaceCount,
            Is.Zero);
    }

    #endregion

    #region Custom namespaces

    [Test]
    public void TryParse_CustomNamespaces_LoadsDefinitions()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="100" canonical="Portal">Portal</ns>
                <ns id="126" canonical="Guide">Guide</ns>
                <ns id="3000" canonical="Custom">Custom</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.Multiple(() =>
        {
            Assert.That(metadata.Namespaces[100],
                Is.EqualTo("Portal:"));

            Assert.That(metadata.Namespaces[126],
                Is.EqualTo("Guide:"));

            Assert.That(metadata.CanonicalNamespaces[126],
                Is.EqualTo("Guide:"));

            Assert.That(metadata.Namespaces[3000],
                Is.EqualTo("Custom:"));
        });
    }

    #endregion

    #region Namespace aliases

    [Test]
    public void TryParse_NamespaceAliases_LoadsAliases()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="4">Wikipedia</ns>
                <ns id="6">File</ns>
            </namespaces>
            <namespacealiases>
                <ns id="4">WP</ns>
                <ns id="6">Image</ns>
                <ns id="6">IMG</ns>
            </namespacealiases>
            """);

        Assert.Multiple(() =>
        {
            Assert.That(metadata.NamespaceAliases[4],
                Is.EqualTo(new[] { "WP" }));

            Assert.That(metadata.NamespaceAliases[6],
                Is.EqualTo(new[] { "Image", "IMG" }));

            Assert.That(metadata.NamespaceAliasCount,
                Is.EqualTo(3));
        });
    }

    [Test]
    public void TryParse_CustomNamespaceAlias_LoadsAlias()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="3000">Custom</ns>
            </namespaces>
            <namespacealiases>
                <ns id="3000">CUST</ns>
            </namespacealiases>
            """);

        Assert.That(metadata.NamespaceAliases[3000],
            Is.EqualTo(new[] { "CUST" }));
    }

    [Test]
    public void TryParse_UnknownAliasNamespace_IgnoresAlias()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6">File</ns>
            </namespaces>
            <namespacealiases>
                <ns id="126">MOS</ns>
                <ns id="6">Image</ns>
            </namespacealiases>
            """);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.NamespaceAliases.ContainsKey(126),
                Is.False);

            Assert.That(metadata.NamespaceAliases[6],
                Is.EqualTo(new[] { "Image" }));
        });
    }

    [Test]
    public void TryParse_MainspaceAlias_IsIgnored()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="0" />
                <ns id="6">File</ns>
            </namespaces>
            <namespacealiases>
                <ns id="0">Main</ns>
            </namespacealiases>
            """);

        Assert.That(
            metadata.NamespaceAliases.ContainsKey(0),
            Is.False);
    }

    [Test]
    public void TryParse_EmptyAliasCollection_IsAccepted()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6">File</ns>
                <ns id="14">Category</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.Multiple(() =>
        {
            Assert.That(metadata.NamespaceAliases[6],
                Is.Empty);

            Assert.That(metadata.NamespaceAliases[14],
                Is.Empty);

            Assert.That(metadata.NamespaceAliasCount,
                Is.Zero);
        });
    }

    [Test]
    public void TryParse_EmptyAliasNames_AreIgnored()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6">File</ns>
            </namespaces>
            <namespacealiases>
                <ns id="6" />
                <ns id="6">   </ns>
                <ns id="6">Image</ns>
            </namespacealiases>
            """);

        Assert.That(metadata.NamespaceAliases[6],
            Is.EqualTo(new[] { "Image" }));
    }

    #endregion

    #region Incomplete metadata

    [TestCase("<namespacealiases />")]
    [TestCase("<namespaces />")]
    [TestCase("")]
    public void TryParse_MissingElements_ReturnsFalse(
        string content)
    {
        bool success =
            SiteNamespaceParser.TryParse(
                CreateQuery(content),
                out SiteNamespaceMetadata? metadata);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(metadata, Is.Null);
        });
    }

    [Test]
    public void TryParse_EmptyCollections_ReturnsEmptyMetadata()
    {
        var metadata = Parse(
            """
            <namespaces />
            <namespacealiases />
            """);

        Assert.Multiple(() =>
        {
            Assert.That(metadata.Namespaces, Is.Empty);
            Assert.That(metadata.CanonicalNamespaces, Is.Empty);
            Assert.That(metadata.NamespaceAliases, Is.Empty);
        });
    }

    #endregion

    #region Invalid metadata

    [TestCase("abc")]
    [TestCase("")]
    [TestCase("1.5")]
    [TestCase("2147483648")]
    public void TryParse_InvalidNamespaceId_Throws(
        string identifier)
    {
        var query = CreateQuery(
            $"""
            <namespaces>
                <ns id="{identifier}">File</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.That(
            () => SiteNamespaceParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    [Test]
    public void TryParse_MissingNamespaceId_Throws()
    {
        var query = CreateQuery(
            """
            <namespaces>
                <ns>File</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.That(
            () => SiteNamespaceParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    [Test]
    public void TryParse_InvalidAliasId_Throws()
    {
        var query = CreateQuery(
            """
            <namespaces>
                <ns id="6">File</ns>
            </namespaces>
            <namespacealiases>
                <ns id="invalid">Image</ns>
            </namespacealiases>
            """);

        Assert.That(
            () => SiteNamespaceParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    [Test]
    public void TryParse_EmptyNamespaceName_Throws()
    {
        var query = CreateQuery(
            """
            <namespaces>
                <ns id="6" />
            </namespaces>
            <namespacealiases />
            """);

        Assert.That(
            () => SiteNamespaceParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    [Test]
    public void TryParse_NullQuery_Throws()
    {
        Assert.That(
            () => SiteNamespaceParser.TryParse(
                null!,
                out _),
            Throws.TypeOf<ArgumentNullException>());
    }

    #endregion

    #region Duplicate definitions

    [Test]
    public void TryParse_IdenticalNamespaceDefinitions_AreAccepted()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6" canonical="File">File</ns>
                <ns id="6" canonical="File">File</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.Multiple(() =>
        {
            Assert.That(metadata.NamespaceCount,
                Is.EqualTo(1));

            Assert.That(metadata.CanonicalNamespaceCount,
                Is.EqualTo(1));
        });
    }

    [Test]
    public void TryParse_ConflictingNamespaceDefinitions_Throws()
    {
        var query = CreateQuery(
            """
            <namespaces>
                <ns id="6">File</ns>
                <ns id="6">Other</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.That(
            () => SiteNamespaceParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    [Test]
    public void TryParse_ConflictingCanonicalNames_Throws()
    {
        var query = CreateQuery(
            """
            <namespaces>
                <ns id="6" canonical="File">Datei</ns>
                <ns id="6" canonical="Other">Datei</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.That(
            () => SiteNamespaceParser.TryParse(
                query,
                out _),
            Throws.TypeOf<FormatException>());
    }

    #endregion

    #region Wiki isolation

    [Test]
    public void TryParse_DifferentWikis_DoNotShareMetadata()
    {
        var first = Parse(
            """
            <namespaces>
                <ns id="6" canonical="File">File</ns>
                <ns id="126" canonical="MOS">MOS</ns>
            </namespaces>
            <namespacealiases>
                <ns id="6">Image</ns>
                <ns id="126">Style</ns>
            </namespacealiases>
            """);

        var second = Parse(
            """
            <namespaces>
                <ns id="6" canonical="File">Datei</ns>
                <ns id="126" canonical="Guide">Guide</ns>
            </namespaces>
            <namespacealiases>
                <ns id="6">Bild</ns>
                <ns id="126">Manual</ns>
            </namespacealiases>
            """);

        Assert.Multiple(() =>
        {
            Assert.That(first.Namespaces[6],
                Is.EqualTo("File:"));

            Assert.That(second.Namespaces[6],
                Is.EqualTo("Datei:"));

            Assert.That(first.CanonicalNamespaces[126],
                Is.EqualTo("MOS:"));

            Assert.That(second.CanonicalNamespaces[126],
                Is.EqualTo("Guide:"));

            Assert.That(first.NamespaceAliases[126],
                Is.EqualTo(new[] { "Style" }));

            Assert.That(second.NamespaceAliases[126],
                Is.EqualTo(new[] { "Manual" }));
        });
    }

    [Test]
    public void TryParse_SubsequentWiki_DoesNotRetainOldNamespaces()
    {
        var first = Parse(
            """
            <namespaces>
                <ns id="6">File</ns>
                <ns id="3000">Custom</ns>
            </namespaces>
            <namespacealiases>
                <ns id="3000">CUST</ns>
            </namespacealiases>
            """);

        var second = Parse(
            """
            <namespaces>
                <ns id="6">File</ns>
            </namespaces>
            <namespacealiases />
            """);

        Assert.Multiple(() =>
        {
            Assert.That(first.ContainsNamespace(3000),
                Is.True);

            Assert.That(second.ContainsNamespace(3000),
                Is.False);

            Assert.That(
                second.NamespaceAliases.ContainsKey(3000),
                Is.False);
        });
    }

    #endregion

    #region Metadata immutability

    [Test]
    public void Metadata_OriginalCollectionsChanged_PreservesSnapshot()
    {
        var namespaces =
            new Dictionary<int, string>
            {
                [6] = "Datei:"
            };

        var canonicalNamespaces =
            new Dictionary<int, string>
            {
                [6] = "File:"
            };

        var aliases =
            new Dictionary<int, List<string>>
            {
                [6] = new List<string> { "Bild" }
            };

        var metadata = new SiteNamespaceMetadata(
            namespaces,
            canonicalNamespaces,
            aliases);

        namespaces[6] = "Changed:";
        canonicalNamespaces.Clear();
        aliases[6].Add("Changed");
        aliases.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(metadata.Namespaces[6],
                Is.EqualTo("Datei:"));

            Assert.That(metadata.CanonicalNamespaces[6],
                Is.EqualTo("File:"));

            Assert.That(metadata.NamespaceAliases[6],
                Is.EqualTo(new[] { "Bild" }));
        });
    }

    [Test]
    public void Metadata_NamespaceCollection_IsReadOnly()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6">File</ns>
            </namespaces>
            <namespacealiases />
            """);

        var namespaces =
            (IDictionary<int, string>)metadata.Namespaces;

        Assert.That(
            () => namespaces.Add(14, "Category:"),
            Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void Metadata_CanonicalNamespaceCollection_IsReadOnly()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6" canonical="File">Datei</ns>
            </namespaces>
            <namespacealiases />
            """);

        var namespaces =
            (IDictionary<int, string>)
                metadata.CanonicalNamespaces;

        Assert.That(
            () => namespaces.Clear(),
            Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void Metadata_AliasCollection_IsReadOnly()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6">File</ns>
            </namespaces>
            <namespacealiases>
                <ns id="6">Image</ns>
            </namespacealiases>
            """);

        var aliases =
            (IList<string>)metadata.NamespaceAliases[6];

        Assert.That(
            () => aliases.Add("Changed"),
            Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void Metadata_AliasDictionary_IsReadOnly()
    {
        var metadata = Parse(
            """
            <namespaces>
                <ns id="6">File</ns>
            </namespaces>
            <namespacealiases />
            """);

        var aliases =
            (IDictionary<int, IReadOnlyList<string>>)
                metadata.NamespaceAliases;

        Assert.That(
            () => aliases.Clear(),
            Throws.TypeOf<NotSupportedException>());
    }

    #endregion
}