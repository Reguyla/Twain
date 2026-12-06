using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.Parse;

namespace Twain.Tests.Editing;

/// <summary>
/// Verifies read-only wikilink extraction, classification and original
/// UTF-16 source positions independently of a live wiki session.
/// </summary>
[TestFixture]
public sealed class WikilinkExtractorTests
{
    /// <summary>
    /// Creates an extractor using deterministic example wiki metadata.
    /// </summary>
    private static WikilinkExtractor CreateExtractor(bool complete = false) => new(
        namespacePrefixes: new Dictionary<string, int>
        {
            ["File"] = Namespace.File,
            ["Image"] = Namespace.File,
            ["Datei:"] = Namespace.File,
            ["Category"] = Namespace.Category,
            ["Kategorie"] = Namespace.Category,
            ["Template"] = Namespace.Template,
            ["User talk"] = Namespace.UserTalk,
            ["Special"] = Namespace.Special,
            ["Media"] = Namespace.Media,
            ["Portal"] = 100
        },
        interwikiPrefixes: new[] { "fr", "commons", "wikt" },
        hasCompletePrefixInformation: complete);

    /// <summary>
    /// Verifies both source ranges against the unchanged input text.
    /// </summary>
    private static void AssertSourceRanges(string text, WikilinkOccurrence link)
    {
        Assert.Multiple(() =>
        {
            Assert.That(link.StartIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(link.EndIndex, Is.LessThanOrEqualTo(text.Length));
            Assert.That(link.Length, Is.EqualTo(link.OriginalText.Length));
            Assert.That(link.EndIndex, Is.EqualTo(link.StartIndex + link.Length));
            Assert.That(text.Substring(link.StartIndex, link.Length), Is.EqualTo(link.OriginalText));
            Assert.That(link.TargetStartIndex, Is.EqualTo(link.StartIndex + 2));
            Assert.That(link.TargetLength, Is.EqualTo(link.OriginalTarget.Length));
            Assert.That(link.TargetEndIndex, Is.EqualTo(link.TargetStartIndex + link.TargetLength));
            Assert.That(link.TargetEndIndex, Is.LessThanOrEqualTo(link.EndIndex - 2));
            Assert.That(text.Substring(link.TargetStartIndex, link.TargetLength), Is.EqualTo(link.OriginalTarget));
        });
    }

    /// <summary>
    /// Extracts one occurrence and verifies its original source ranges.
    /// </summary>
    private static WikilinkOccurrence ExtractSingle(string text, WikilinkExtractor? extractor = null)
    {
        var links = (extractor ?? CreateExtractor()).Extract(text);
        Assert.That(links, Has.Count.EqualTo(1));
        AssertSourceRanges(text, links[0]);
        return links[0];
    }

    #region Basic extraction

    [TestCase("")]
    [TestCase("Plain article text")]
    [TestCase("[https://example.org external link]")]
    [TestCase("{{Example|value}}")]
    public void Extract_NoWikilinks_ReturnsEmptyCollection(string text)
    {
        Assert.That(CreateExtractor().Extract(text), Is.Empty);
    }

    [Test]
    public void Extract_UnpipedLink_PreservesMarkupAndClassification()
    {
        var link = ExtractSingle("Visit [[London]] today.");
        Assert.Multiple(() =>
        {
            Assert.That(link.OriginalText, Is.EqualTo("[[London]]"));
            Assert.That(link.OriginalTarget, Is.EqualTo("London"));
            Assert.That(link.TargetTitle, Is.EqualTo("London"));
            Assert.That(link.DisplayText, Is.Empty);
            Assert.That(link.StartIndex, Is.EqualTo(6));
            Assert.That(link.IsPiped, Is.False);
            Assert.That(link.HasEmptyPipe, Is.False);
            Assert.That(link.HasLeadingColon, Is.False);
            Assert.That(link.HasSectionFragment, Is.False);
            Assert.That(link.SectionFragment, Is.Empty);
            Assert.That(link.IsNested, Is.False);
            Assert.That(link.HasNestedLinks, Is.False);
            Assert.That(link.NestingDepth, Is.Zero);
            Assert.That(link.LinkKind, Is.EqualTo(WikilinkKind.Local));
            Assert.That(link.NamespaceId, Is.EqualTo(Namespace.Mainspace));
            Assert.That(link.IsLocal, Is.True);
        });
    }

    [TestCase("[[USA|United States]]", "USA", "United States", false)]
    [TestCase("[[London (England)|]]", "London (England)", "", true)]
    [TestCase("[[London| London ]]", "London", " London ", false)]
    [TestCase("[[London|{{lang|en|London}}]]", "London", "{{lang|en|London}}", false)]
    [TestCase("[[London| ]]", "London", " ", false)]
    public void Extract_PipedLink_PreservesExplicitDisplayMarkup(string text, string target, string display, bool emptyPipe)
    {
        var link = ExtractSingle(text);
        Assert.Multiple(() =>
        {
            Assert.That(link.OriginalTarget, Is.EqualTo(target));
            Assert.That(link.TargetTitle, Is.EqualTo(target));
            Assert.That(link.DisplayText, Is.EqualTo(display));
            Assert.That(link.IsPiped, Is.True);
            Assert.That(link.HasEmptyPipe, Is.EqualTo(emptyPipe));
        });
    }

    [Test]
    public void Extract_RepeatedLinks_RetainsEveryOccurrenceInSourceOrder()
    {
        const string text = "[[USA]] and [[London]] and [[USA]]";
        var links = CreateExtractor().Extract(text);
        Assert.That(links.Select(x => x.TargetTitle), Is.EqualTo(new[] { "USA", "London", "USA" }));
        Assert.That(links.Select(x => x.StartIndex), Is.EqualTo(new[] { 0, text.IndexOf("[[London]]", StringComparison.Ordinal), text.LastIndexOf("[[USA]]", StringComparison.Ordinal) }));
        foreach (var link in links)
            AssertSourceRanges(text, link);
    }

    [Test]
    public void Extract_TitleWhitespaceAndUnderscores_PreservesOriginalTarget()
    {
        var link = ExtractSingle("[[  united_states  |USA]]");
        Assert.That(link.OriginalTarget, Is.EqualTo("  united_states  "));
        Assert.That(link.TargetTitle, Is.EqualTo("united_states"));
    }

    [Test]
    public void Extract_LinkTrail_DoesNotIncludeFollowingText()
    {
        var link = ExtractSingle("[[Dog]]s");
        Assert.That(link.OriginalText, Is.EqualTo("[[Dog]]"));
        Assert.That(link.EndIndex, Is.EqualTo(7));
    }

    #endregion

    #region Sections and relative targets

    [TestCase("[[London#History]]", "London", "History", false, false)]
    [TestCase("[[London# History ]]", "London", " History ", false, false)]
    [TestCase("[[London#]]", "London", "", false, false)]
    [TestCase("[[#History]]", "", "History", true, false)]
    [TestCase("[[#]]", "", "", true, false)]
    [TestCase("[[:London#History|city]]", "London", "History", false, true)]
    [TestCase("[[London#A#B]]", "London", "A#B", false, false)]
    public void Extract_SectionLink_PreservesFragment(string text, string title, string fragment, bool localSection, bool leadingColon)
    {
        var link = ExtractSingle(text);
        Assert.Multiple(() =>
        {
            Assert.That(link.TargetTitle, Is.EqualTo(title));
            Assert.That(link.SectionFragment, Is.EqualTo(fragment));
            Assert.That(link.HasSectionFragment, Is.True);
            Assert.That(link.IsSectionLink, Is.True);
            Assert.That(link.IsLocalSectionLink, Is.EqualTo(localSection));
            Assert.That(link.HasLeadingColon, Is.EqualTo(leadingColon));
            Assert.That(link.LinkKind, Is.EqualTo(localSection ? WikilinkKind.LocalSection : WikilinkKind.Local));
            Assert.That(link.NamespaceId, Is.EqualTo(localSection ? (int?)null : Namespace.Mainspace));
        });
    }

    [TestCase("/Archive")]
    [TestCase("../Archive")]
    public void Extract_RelativeTarget_RequiresArticleContext(string target)
    {
        var link = ExtractSingle($"[[{target}]]");
        Assert.That(link.TargetTitle, Is.EqualTo(target));
        Assert.That(link.LinkKind, Is.EqualTo(WikilinkKind.Relative));
        Assert.That(link.IsRelative, Is.True);
        Assert.That(link.NamespaceId, Is.Null);
        Assert.That(link.IsLocal, Is.False);
    }

    #endregion

    #region Wiki classification

    [TestCase("File:Example.jpg", 6)]
    [TestCase("image:Example.jpg", 6)]
    [TestCase("Datei:Example.jpg", 6)]
    [TestCase("CATEGORY:History", 14)]
    [TestCase("Kategorie:Geschichte", 14)]
    [TestCase("Template:Example", 10)]
    [TestCase("User_talk:Example", 3)]
    [TestCase("Portal:History", 100)]
    [TestCase("Special:RecentChanges", -1)]
    [TestCase("Media:Example.jpg", -2)]
    public void Extract_KnownNamespace_ClassifiesUsingSuppliedMetadata(string target, int namespaceId)
    {
        var link = ExtractSingle($"[[{target}]]");
        Assert.That(link.TargetTitle, Is.EqualTo(target));
        Assert.That(link.LinkKind, Is.EqualTo(WikilinkKind.Local));
        Assert.That(link.NamespaceId, Is.EqualTo(namespaceId));
        Assert.That(link.IsLocal, Is.True);
        Assert.That(link.IsInterwiki, Is.False);
        Assert.That(link.IsSpecialPage, Is.EqualTo(namespaceId == Namespace.Special));
        Assert.That(link.IsMediaLink, Is.EqualTo(namespaceId == Namespace.Media));
    }

    [TestCase("[[Category:History| Sort key]]", true, false, false, " Sort key")]
    [TestCase("[[:Category:History|History]]", false, false, true, "History")]
    [TestCase("[[File:Example.jpg|thumb|Caption]]", false, true, false, "thumb|Caption")]
    [TestCase("[[:File:Example.jpg|Photo]]", false, false, true, "Photo")]
    public void Extract_CategoryAndFileLinks_DistinguishesNavigationFromSpecialBehavior(string text, bool category, bool file, bool colon, string display)
    {
        var link = ExtractSingle(text);
        Assert.Multiple(() =>
        {
            Assert.That(link.IsCategoryMembership, Is.EqualTo(category));
            Assert.That(link.IsFileEmbedding, Is.EqualTo(file));
            Assert.That(link.HasLeadingColon, Is.EqualTo(colon));
            Assert.That(link.DisplayText, Is.EqualTo(display));
            Assert.That(link.IsLocal, Is.True);
        });
    }

    [TestCase("fr:Londres")]
    [TestCase("COMMONS:London")]
    [TestCase("wikt:example")]
    public void Extract_KnownInterwiki_DoesNotAssignLocalNamespace(string target)
    {
        var link = ExtractSingle($"[[{target}]]");
        Assert.That(link.LinkKind, Is.EqualTo(WikilinkKind.Interwiki));
        Assert.That(link.IsInterwiki, Is.True);
        Assert.That(link.IsLocal, Is.False);
        Assert.That(link.NamespaceId, Is.Null);
        Assert.That(link.TargetTitle, Is.EqualTo(target));
    }

    [TestCase(false, WikilinkKind.Unknown, null)]
    [TestCase(true, WikilinkKind.Local, 0)]
    public void Extract_UnrecognizedPrefix_RespectsMetadataCompleteness(bool complete, WikilinkKind kind, int? namespaceId)
    {
        var link = ExtractSingle("[[Star Trek: Voyager]]", CreateExtractor(complete));
        Assert.That(link.LinkKind, Is.EqualTo(kind));
        Assert.That(link.NamespaceId, Is.EqualTo(namespaceId));
    }

    [Test]
    public void Extract_NoMetadata_DoesNotGuessNamespaceOrInterwiki()
    {
        var link = ExtractSingle("[[File:Example.jpg]]", new WikilinkExtractor());
        Assert.That(link.LinkKind, Is.EqualTo(WikilinkKind.Unknown));
        Assert.That(link.NamespaceId, Is.Null);
        Assert.That(link.IsFileEmbedding, Is.False);
    }

    [Test]
    public void Extract_OverlappingPrefixes_PrefersLocalNamespace()
    {
        var extractor = new WikilinkExtractor(new Dictionary<string, int> { ["File"] = 6 }, new[] { "file" });
        var link = ExtractSingle("[[File:Example.jpg]]", extractor);
        Assert.That(link.LinkKind, Is.EqualTo(WikilinkKind.Local));
        Assert.That(link.NamespaceId, Is.EqualTo(6));
    }

    [Test]
    public void Constructor_ConflictingNamespaceMappings_Throws()
    {
        Assert.Throws<ArgumentException>(() => new WikilinkExtractor(new Dictionary<string, int> { ["File"] = 6, ["file:"] = 14 }));
    }

    [Test]
    public void Constructor_CopiesSuppliedClassificationCollections()
    {
        var namespaces = new Dictionary<string, int> { ["File"] = 6 };
        var interwikis = new List<string> { "fr" };
        var extractor = new WikilinkExtractor(namespaces, interwikis);
        namespaces.Clear();
        interwikis.Clear();
        Assert.That(ExtractSingle("[[File:Example.jpg]]", extractor).NamespaceId, Is.EqualTo(6));
        Assert.That(ExtractSingle("[[fr:Paris]]", extractor).IsInterwiki, Is.True);
    }

    #endregion

    #region Combined wikilink metadata

    /// <summary>
    /// Creates a deterministic wiki-specific metadata
    /// snapshot for extractor integration tests.
    /// </summary>
    private static WikilinkMetadata CreateCombinedMetadata()
    {
        var namespaces = new SiteNamespaceMetadata(
            new Dictionary<int, string>
            {
                [-2] = "Media:",
                [-1] = "Special:",
                [3] = "User talk:",
                [4] = "Wikipedia:",
                [6] = "Datei:",
                [10] = "Template:",
                [14] = "Kategorie:",
                [126] = "MOS:"
            },
            new Dictionary<int, string>
            {
                [4] = "Project:",
                [6] = "File:",
                [14] = "Category:"
            },
            new Dictionary<int, List<string>>
            {
                [4] = new() { "WP" },
                [6] = new() { "Image" },
                [14] = new() { "Cat" }
            });

        var interwikis = new SiteInterwikiMetadata(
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

        return new WikilinkMetadata(
            "https://example.org/w/",
            namespaces,
            interwikis);
    }

    [Test]
    public void Constructor_NullCombinedMetadata_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new WikilinkExtractor(
                (WikilinkMetadata)null!));
    }

    [TestCase("Datei:Example.jpg", 6)]
    [TestCase("File:Example.jpg", 6)]
    [TestCase("Image:Example.jpg", 6)]
    [TestCase("Wikipedia:Example", 4)]
    [TestCase("Project:Example", 4)]
    [TestCase("WP:Example", 4)]
    [TestCase("Kategorie:History", 14)]
    [TestCase("Category:History", 14)]
    [TestCase("Cat:History", 14)]
    [TestCase("MOS:Example", 126)]
    [TestCase("Template:Example", 10)]
    [TestCase("Special:RecentChanges", -1)]
    [TestCase("Media:Example.jpg", -2)]
    [TestCase("User talk:Example", 3)]
    public void Extract_CombinedMetadata_RecognizesNamespace(
        string target,
        int expectedNamespace)
    {
        var extractor = new WikilinkExtractor(
            CreateCombinedMetadata());

        var link = ExtractSingle(
            $"[[{target}]]",
            extractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                link.TargetTitle,
                Is.EqualTo(target));

            Assert.That(
                link.LinkKind,
                Is.EqualTo(WikilinkKind.Local));

            Assert.That(
                link.NamespaceId,
                Is.EqualTo(expectedNamespace));

            Assert.That(link.IsLocal, Is.True);

            Assert.That(link.IsInterwiki, Is.False);
        });
    }

    [TestCase("file:Example.jpg", 6)]
    [TestCase("FILE:Example.jpg", 6)]
    [TestCase("User_talk:Example", 3)]
    [TestCase("USER_TALK:Example", 3)]
    [TestCase("wp:Example", 4)]
    public void Extract_CombinedMetadata_NormalizesNamespace(
        string target,
        int expectedNamespace)
    {
        var extractor = new WikilinkExtractor(
            CreateCombinedMetadata());

        var link = ExtractSingle(
            $"[[{target}]]",
            extractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                link.LinkKind,
                Is.EqualTo(WikilinkKind.Local));

            Assert.That(
                link.NamespaceId,
                Is.EqualTo(expectedNamespace));

            Assert.That(
                link.TargetTitle,
                Is.EqualTo(target));
        });
    }

    [TestCase("commons:Example.jpg")]
    [TestCase("COMMONS:Example.jpg")]
    [TestCase("fr:Paris")]
    [TestCase("FR:Paris")]
    [TestCase("wikt:example")]
    public void Extract_CombinedMetadata_RecognizesInterwiki(
        string target)
    {
        var extractor = new WikilinkExtractor(
            CreateCombinedMetadata());

        var link = ExtractSingle(
            $"[[{target}]]",
            extractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                link.LinkKind,
                Is.EqualTo(WikilinkKind.Interwiki));

            Assert.That(link.IsInterwiki, Is.True);

            Assert.That(link.IsLocal, Is.False);

            Assert.That(link.NamespaceId, Is.Null);

            Assert.That(
                link.TargetTitle,
                Is.EqualTo(target));
        });
    }

    [TestCase("Star Trek: Voyager")]
    [TestCase("Unknown:Example")]
    [TestCase("H:EDIT")]
    public void Extract_CombinedMetadata_UnknownPrefix_RemainsUnconfirmed(
        string target)
    {
        var metadata = CreateCombinedMetadata();

        var extractor = new WikilinkExtractor(metadata);

        var link = ExtractSingle(
            $"[[{target}]]",
            extractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.HasCompletePrefixInformation,
                Is.False);

            Assert.That(
                link.LinkKind,
                Is.EqualTo(WikilinkKind.Unknown));

            Assert.That(link.NamespaceId, Is.Null);

            Assert.That(link.IsLocal, Is.False);

            Assert.That(link.IsInterwiki, Is.False);
        });
    }

    [Test]
    public void Extract_CombinedMetadata_UnprefixedTitle_IsMainspace()
    {
        var extractor = new WikilinkExtractor(
            CreateCombinedMetadata());

        var link = ExtractSingle(
            "[[London]]",
            extractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                link.LinkKind,
                Is.EqualTo(WikilinkKind.Local));

            Assert.That(
                link.NamespaceId,
                Is.EqualTo(Namespace.Mainspace));
        });
    }

    [Test]
    public void Extract_CombinedMetadata_NamespaceCollision_PrefersNamespace()
    {
        var source = CreateCombinedMetadata();

        var interwikis = new SiteInterwikiMetadata(
            new[]
            {
            new SiteInterwikiEntry
            {
                Prefix = "file"
            }
            });

        var metadata = new WikilinkMetadata(
            source.WikiUrl,
            source.NamespaceMetadata,
            interwikis);

        var extractor = new WikilinkExtractor(metadata);

        var link = ExtractSingle(
            "[[File:Example.jpg]]",
            extractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.HasPrefixCollision("File"),
                Is.True);

            Assert.That(
                link.LinkKind,
                Is.EqualTo(WikilinkKind.Local));

            Assert.That(
                link.NamespaceId,
                Is.EqualTo(Namespace.File));

            Assert.That(link.IsFileEmbedding, Is.True);

            Assert.That(link.IsInterwiki, Is.False);
        });
    }

    [Test]
    public void Extract_CombinedMetadata_MissingInterwikiInformation()
    {
        var source = CreateCombinedMetadata();

        var metadata = new WikilinkMetadata(
            source.WikiUrl,
            source.NamespaceMetadata,
            null);

        var extractor = new WikilinkExtractor(metadata);

        var local = ExtractSingle(
            "[[File:Example.jpg]]",
            extractor);

        var unknown = ExtractSingle(
            "[[commons:Example.jpg]]",
            extractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                local.NamespaceId,
                Is.EqualTo(Namespace.File));

            Assert.That(
                local.LinkKind,
                Is.EqualTo(WikilinkKind.Local));

            Assert.That(
                unknown.LinkKind,
                Is.EqualTo(WikilinkKind.Unknown));

            Assert.That(unknown.NamespaceId, Is.Null);
        });
    }

    [Test]
    public void Extract_CombinedMetadata_MissingNamespaceInformation()
    {
        var source = CreateCombinedMetadata();

        var metadata = new WikilinkMetadata(
            source.WikiUrl,
            null,
            source.InterwikiMetadata);

        var extractor = new WikilinkExtractor(metadata);

        var unknown = ExtractSingle(
            "[[File:Example.jpg]]",
            extractor);

        var interwiki = ExtractSingle(
            "[[commons:Example.jpg]]",
            extractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                unknown.LinkKind,
                Is.EqualTo(WikilinkKind.Unknown));

            Assert.That(unknown.NamespaceId, Is.Null);

            Assert.That(
                interwiki.LinkKind,
                Is.EqualTo(WikilinkKind.Interwiki));

            Assert.That(interwiki.NamespaceId, Is.Null);
        });
    }

    [Test]
    public void Extract_CombinedMetadata_MissingAllInformation()
    {
        var metadata = new WikilinkMetadata(
            "https://example.org/w/",
            null,
            null);

        var extractor = new WikilinkExtractor(metadata);

        var local = ExtractSingle(
            "[[London]]",
            extractor);

        var unknown = ExtractSingle(
            "[[File:Example.jpg]]",
            extractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                local.LinkKind,
                Is.EqualTo(WikilinkKind.Local));

            Assert.That(
                local.NamespaceId,
                Is.EqualTo(Namespace.Mainspace));

            Assert.That(
                unknown.LinkKind,
                Is.EqualTo(WikilinkKind.Unknown));

            Assert.That(unknown.NamespaceId, Is.Null);
        });
    }

    [Test]
    public void Extract_CombinedMetadata_DifferentWikiNamespaces_AreIsolated()
    {
        var firstMetadata = CreateCombinedMetadata();

        var secondNamespaces = new SiteNamespaceMetadata(
            new Dictionary<int, string>
            {
                [100] = "Custom:"
            },
            new Dictionary<int, string>(),
            new Dictionary<int, List<string>>());

        var secondMetadata = new WikilinkMetadata(
            "https://other.example.org/w/",
            secondNamespaces,
            null);

        var firstExtractor =
            new WikilinkExtractor(firstMetadata);

        var secondExtractor =
            new WikilinkExtractor(secondMetadata);

        var firstFile = ExtractSingle(
            "[[File:Example.jpg]]",
            firstExtractor);

        var secondFile = ExtractSingle(
            "[[File:Example.jpg]]",
            secondExtractor);

        var firstCustom = ExtractSingle(
            "[[Custom:Example]]",
            firstExtractor);

        var secondCustom = ExtractSingle(
            "[[Custom:Example]]",
            secondExtractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                firstFile.NamespaceId,
                Is.EqualTo(Namespace.File));

            Assert.That(
                secondFile.LinkKind,
                Is.EqualTo(WikilinkKind.Unknown));

            Assert.That(
                firstCustom.LinkKind,
                Is.EqualTo(WikilinkKind.Unknown));

            Assert.That(
                secondCustom.NamespaceId,
                Is.EqualTo(100));

            Assert.That(
                secondCustom.LinkKind,
                Is.EqualTo(WikilinkKind.Local));
        });
    }

    [Test]
    public void Extract_CombinedMetadata_DifferentWikiInterwikis_AreIsolated()
    {
        var firstMetadata = CreateCombinedMetadata();

        var secondInterwikis = new SiteInterwikiMetadata(
            new[]
            {
            new SiteInterwikiEntry
            {
                Prefix = "custom"
            }
            });

        var secondMetadata = new WikilinkMetadata(
            "https://other.example.org/w/",
            null,
            secondInterwikis);

        var firstExtractor =
            new WikilinkExtractor(firstMetadata);

        var secondExtractor =
            new WikilinkExtractor(secondMetadata);

        Assert.Multiple(() =>
        {
            Assert.That(
                ExtractSingle(
                    "[[commons:Example]]",
                    firstExtractor).IsInterwiki,
                Is.True);

            Assert.That(
                ExtractSingle(
                    "[[commons:Example]]",
                    secondExtractor).LinkKind,
                Is.EqualTo(WikilinkKind.Unknown));

            Assert.That(
                ExtractSingle(
                    "[[custom:Example]]",
                    firstExtractor).LinkKind,
                Is.EqualTo(WikilinkKind.Unknown));

            Assert.That(
                ExtractSingle(
                    "[[custom:Example]]",
                    secondExtractor).IsInterwiki,
                Is.True);
        });
    }

    [TestCase("[[Datei:Example.jpg|thumb|Caption]]", true, false)]
    [TestCase("[[:Image:Example.jpg|Photo]]", false, false)]
    [TestCase("[[Kategorie:History]]", false, true)]
    [TestCase("[[:Cat:History|History]]", false, false)]
    public void Extract_CombinedMetadata_PreservesSpecialLinkBehavior(
        string text,
        bool expectedFileEmbedding,
        bool expectedCategoryMembership)
    {
        var extractor = new WikilinkExtractor(
            CreateCombinedMetadata());

        var link = ExtractSingle(text, extractor);

        Assert.Multiple(() =>
        {
            Assert.That(
                link.IsFileEmbedding,
                Is.EqualTo(expectedFileEmbedding));

            Assert.That(
                link.IsCategoryMembership,
                Is.EqualTo(expectedCategoryMembership));

            Assert.That(
                link.LinkKind,
                Is.EqualTo(WikilinkKind.Local));
        });
    }

    [Test]
    public void Extract_CombinedMetadata_PreservesNestedSourceRanges()
    {
        const string text =
            "Before [[Datei:Example.jpg|thumb|" +
            "A view of [[London]]]] and " +
            "[[commons:Example.jpg]] after.";

        var extractor = new WikilinkExtractor(
            CreateCombinedMetadata());

        var links = extractor.Extract(text);

        Assert.That(links, Has.Count.EqualTo(3));

        Assert.Multiple(() =>
        {
            Assert.That(links[0].IsFileEmbedding, Is.True);

            Assert.That(links[0].HasNestedLinks, Is.True);

            Assert.That(
                links[1].TargetTitle,
                Is.EqualTo("London"));

            Assert.That(links[1].IsNested, Is.True);

            Assert.That(links[2].IsInterwiki, Is.True);
        });

        foreach (var link in links)
        {
            AssertSourceRanges(text, link);
        }
    }

    [Test]
    public void Extract_CombinedMetadata_MatchesExistingConstructor()
    {
        var metadata = CreateCombinedMetadata();

        var combinedExtractor =
            new WikilinkExtractor(metadata);

        var existingExtractor = new WikilinkExtractor(
            metadata.NamespacePrefixes,
            metadata.InterwikiPrefixes,
            metadata.HasCompletePrefixInformation);

        const string text =
            "[[London]] [[WP:Example]] " +
            "[[Datei:Example.jpg|thumb|[[Paris]]]] " +
            "[[commons:Example]] [[Unknown:Example]]";

        var combined = combinedExtractor.Extract(text);

        var existing = existingExtractor.Extract(text);

        Assert.That(
            combined.Count,
            Is.EqualTo(existing.Count));

        for (int index = 0;
             index < combined.Count;
             index++)
        {
            var actual = combined[index];
            var expected = existing[index];

            Assert.Multiple(() =>
            {
                Assert.That(
                    actual.OriginalText,
                    Is.EqualTo(expected.OriginalText));

                Assert.That(
                    actual.OriginalTarget,
                    Is.EqualTo(expected.OriginalTarget));

                Assert.That(
                    actual.TargetTitle,
                    Is.EqualTo(expected.TargetTitle));

                Assert.That(
                    actual.DisplayText,
                    Is.EqualTo(expected.DisplayText));

                Assert.That(
                    actual.SectionFragment,
                    Is.EqualTo(expected.SectionFragment));

                Assert.That(
                    actual.LinkKind,
                    Is.EqualTo(expected.LinkKind));

                Assert.That(
                    actual.NamespaceId,
                    Is.EqualTo(expected.NamespaceId));

                Assert.That(
                    actual.StartIndex,
                    Is.EqualTo(expected.StartIndex));

                Assert.That(
                    actual.Length,
                    Is.EqualTo(expected.Length));

                Assert.That(
                    actual.TargetStartIndex,
                    Is.EqualTo(expected.TargetStartIndex));

                Assert.That(
                    actual.TargetLength,
                    Is.EqualTo(expected.TargetLength));

                Assert.That(
                    actual.NestingDepth,
                    Is.EqualTo(expected.NestingDepth));

                Assert.That(
                    actual.HasNestedLinks,
                    Is.EqualTo(expected.HasNestedLinks));

                Assert.That(
                    actual.IsPiped,
                    Is.EqualTo(expected.IsPiped));

                Assert.That(
                    actual.HasLeadingColon,
                    Is.EqualTo(expected.HasLeadingColon));

                Assert.That(
                    actual.HasSectionFragment,
                    Is.EqualTo(expected.HasSectionFragment));
            });

            AssertSourceRanges(text, actual);
        }
    }

    #endregion

    #region Nested links and source positions

    [Test]
    public void Extract_FileCaption_RetainsOuterAndInnerRanges()
    {
        const string text = "Before [[File:Example.jpg|thumb|A view of [[London]]]] after";
        var links = CreateExtractor().Extract(text);
        Assert.That(links, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(links[0].IsFileEmbedding, Is.True);
            Assert.That(links[0].HasNestedLinks, Is.True);
            Assert.That(links[0].NestingDepth, Is.Zero);
            Assert.That(links[0].DisplayText, Is.EqualTo("thumb|A view of [[London]]"));
            Assert.That(links[1].TargetTitle, Is.EqualTo("London"));
            Assert.That(links[1].IsNested, Is.True);
            Assert.That(links[1].HasNestedLinks, Is.False);
            Assert.That(links[1].NestingDepth, Is.EqualTo(1));
            Assert.That(links[1].StartIndex, Is.EqualTo(text.IndexOf("[[London]]", StringComparison.Ordinal)));
            Assert.That(links[1].EndIndex, Is.LessThan(links[0].EndIndex));
        });
        foreach (var link in links)
            AssertSourceRanges(text, link);
    }

    [Test]
    public void Extract_MultipleNestingLevels_PreservesDepthAndOrder()
    {
        const string text = "[[File:A.jpg|[[File:B.jpg|[[London]]]]]] [[Rome]]";
        var links = CreateExtractor().Extract(text);
        Assert.That(links.Select(x => x.TargetTitle), Is.EqualTo(new[] { "File:A.jpg", "File:B.jpg", "London", "Rome" }));
        Assert.That(links.Select(x => x.NestingDepth), Is.EqualTo(new[] { 0, 1, 2, 0 }));
        Assert.That(links.Select(x => x.HasNestedLinks), Is.EqualTo(new[] { true, true, false, false }));
        foreach (var link in links)
            AssertSourceRanges(text, link);
    }

    [TestCase("\n")]
    [TestCase("\r\n")]
    public void Extract_UnicodeAndLineEndings_UsesOriginalUtf16Offsets(string newline)
    {
        string text = "😀 café" + newline + "[[東京]]" + newline + "[[München]]";
        var links = CreateExtractor().Extract(text);
        Assert.That(links.Select(x => x.TargetTitle), Is.EqualTo(new[] { "東京", "München" }));
        Assert.That(links[0].StartIndex, Is.EqualTo(text.IndexOf("[[東京]]", StringComparison.Ordinal)));
        Assert.That(links[1].StartIndex, Is.EqualTo(text.IndexOf("[[München]]", StringComparison.Ordinal)));
        foreach (var link in links)
            AssertSourceRanges(text, link);
    }

    #endregion

    #region Protected content

    [TestCase("<!-- [[Hidden]] -->")]
    [TestCase("<nowiki>[[Hidden]]</nowiki>")]
    [TestCase("<pre>[[Hidden]]</pre>")]
    [TestCase("<math>[[Hidden]]</math>")]
    [TestCase("<chem>[[Hidden]]</chem>")]
    [TestCase("<timeline>[[Hidden]]</timeline>")]
    [TestCase("<source lang=\"csharp\">[[Hidden]]</source>")]
    [TestCase("<syntaxhighlight lang=\"csharp\">[[Hidden]]</syntaxhighlight>")]
    [TestCase("<imagemap>[[Hidden]]</imagemap>")]
    [TestCase("<SOURCE>[[Hidden]]</SOURCE>")]
    public void Extract_ProtectedRegion_IgnoresInternalLinksAndPreservesSurroundingOffsets(string protectedText)
    {
        string text = "[[Before]] " + protectedText + " [[After]]";
        var links = CreateExtractor().Extract(text);
        Assert.That(links.Select(x => x.TargetTitle), Is.EqualTo(new[] { "Before", "After" }));
        Assert.That(links[1].StartIndex, Is.EqualTo(text.IndexOf("[[After]]", StringComparison.Ordinal)));
        foreach (var link in links)
            AssertSourceRanges(text, link);
    }

    [TestCase("ref")]
    [TestCase("blockquote")]
    [TestCase("poem")]
    [TestCase("code")]
    public void Extract_NonProtectedTag_RetainsWikilinks(string tag)
    {
        var link = ExtractSingle($"<{tag}>[[London]]</{tag}>");
        Assert.That(link.TargetTitle, Is.EqualTo("London"));
    }

    [Test]
    public void Extract_UnclosedSourceBlock_ProtectsRemainingText()
    {
        var link = ExtractSingle("[[Before]] <source>[[Hidden]]");
        Assert.That(link.TargetTitle, Is.EqualTo("Before"));
    }

    [Test]
    public void Extract_SourceOpeningInsideComment_DoesNotHideFollowingLinks()
    {
        var link = ExtractSingle("<!-- <source> --> [[London]]");
        Assert.That(link.TargetTitle, Is.EqualTo("London"));
    }

    [Test]
    public void Extract_SelfClosingSourceTag_DoesNotHideFollowingLinks()
    {
        var link = ExtractSingle("<source /> [[London]]");
        Assert.That(link.TargetTitle, Is.EqualTo("London"));
    }

    #endregion

    #region Unsupported syntax and cancellation

    [TestCase("[[Unclosed")]
    [TestCase("Unopened]]")]
    public void Extract_UnmatchedBrackets_DoesNotCreateOccurrence(string text)
    {
        Assert.That(CreateExtractor().Extract(text), Is.Empty);
    }

    [TestCase("[[|label]]")]
    [TestCase("[[{{Example|value}}|label]]")]
    [TestCase("[[File:]]")]
    public void Extract_UnsupportedTarget_IsNotClassifiedAsLocal(string text)
    {
        var link = ExtractSingle(text);
        Assert.That(link.LinkKind, Is.EqualTo(WikilinkKind.Unsupported));
        Assert.That(link.NamespaceId, Is.Null);
        Assert.That(link.IsLocal, Is.False);
    }

    [Test]
    public void Extract_NullInput_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CreateExtractor().Extract(null!));
    }

    [TestCase("")]
    [TestCase("[[London]]")]
    public void Extract_PreCancelledToken_ThrowsOperationCanceledException(string text)
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => CreateExtractor().Extract(text, cancellation.Token));
    }

    #endregion
}
