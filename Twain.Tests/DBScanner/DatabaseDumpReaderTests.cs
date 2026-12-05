#nullable enable

using NUnit.Framework;
using System.Xml;
using Twain.Core.DBScanner;

namespace Twain.Tests.DBScanner;

[TestFixture]
public class DatabaseDumpReaderTests
{
    private const string Timestamp = "2026-01-01T12:00:00Z";

    private static XmlReader CreateReader(string pages)
    {
        string xml = $"""
            <mediawiki xmlns="http://www.mediawiki.org/xml/export-0.11/">
                {pages}
            </mediawiki>
            """;

        MemoryStream stream = new(
            Encoding.UTF8.GetBytes(xml));

        return DatabaseDumpReader.CreateReader(stream);
    }

    private static string CreatePage(
        string title,
        string text,
        int namespaceId = 0)
    {
        return $"""
            <page>
                <title>{title}</title>
                <ns>{namespaceId}</ns>
                <id>1</id>
                <revision>
                    <id>100</id>
                    <timestamp>{Timestamp}</timestamp>
                    <text xml:space="preserve">{text}</text>
                </revision>
            </page>
            """;
    }

    [Test]
    public void ReadArticle_CompletePage_ReturnsArticle()
    {
        using XmlReader reader = CreateReader(
            CreatePage("Example", "Example article text."));

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(article!.Title, Is.EqualTo("Example"));
            Assert.That(article.Text,
                Is.EqualTo("Example article text."));
            Assert.That(article.Timestamp, Is.EqualTo(Timestamp));
            Assert.That(article.NamespaceId, Is.EqualTo(0));
            Assert.That(article.IsFullyRead, Is.True);
        });
    }

    [Test]
    public void ReadArticle_MultiplePages_ReturnsAllPages()
    {
        using XmlReader reader = CreateReader(
            CreatePage("Alpha", "First article.") +
            CreatePage("Bravo", "Second article.") +
            CreatePage("Charlie", "Third article."));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader)?.Title,
            Is.EqualTo("Alpha"));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader)?.Title,
            Is.EqualTo("Bravo"));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader)?.Title,
            Is.EqualTo("Charlie"));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader),
            Is.Null);
    }

    [Test]
    public void ReadArticle_EmptyDump_ReturnsNull()
    {
        using XmlReader reader = CreateReader(string.Empty);

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader),
            Is.Null);
    }

    [Test]
    public void ReadArticle_EmptyText_ReturnsValidArticle()
    {
        using XmlReader reader = CreateReader(
            CreatePage("Empty article", string.Empty));

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(article!.Text, Is.Empty);
            Assert.That(article.IsFullyRead, Is.True);
        });
    }

    [Test]
    public void ReadArticle_MissingTitle_SkipsPage()
    {
        const string incompletePage = """
            <page>
                <ns>0</ns>
                <revision>
                    <timestamp>2026-01-01T12:00:00Z</timestamp>
                    <text>Incomplete article.</text>
                </revision>
            </page>
            """;

        using XmlReader reader = CreateReader(
            incompletePage +
            CreatePage("Valid article", "Valid text."));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader)?.Title,
            Is.EqualTo("Valid article"));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader),
            Is.Null);
    }

    [Test]
    public void ReadArticle_MissingTimestamp_SkipsPage()
    {
        const string incompletePage = """
            <page>
                <title>Incomplete article</title>
                <ns>0</ns>
                <revision>
                    <text>Incomplete article text.</text>
                </revision>
            </page>
            """;

        using XmlReader reader = CreateReader(
            incompletePage +
            CreatePage("Valid article", "Valid text."));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader)?.Title,
            Is.EqualTo("Valid article"));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader),
            Is.Null);
    }

    [Test]
    public void ReadArticle_MissingText_SkipsPage()
    {
        const string incompletePage = """
            <page>
                <title>Incomplete article</title>
                <ns>0</ns>
                <revision>
                    <timestamp>2026-01-01T12:00:00Z</timestamp>
                </revision>
            </page>
            """;

        using XmlReader reader = CreateReader(
            incompletePage +
            CreatePage("Valid article", "Valid text."));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader)?.Title,
            Is.EqualTo("Valid article"));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader),
            Is.Null);
    }

    [Test]
    public void ReadArticle_IncompletePageBetweenValidPages_ContinuesReading()
    {
        const string incompletePage = """
            <page>
                <title>Incomplete article</title>
                <ns>0</ns>
            </page>
            """;

        using XmlReader reader = CreateReader(
            CreatePage("Alpha", "First article.") +
            incompletePage +
            CreatePage("Charlie", "Third article."));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader)?.Title,
            Is.EqualTo("Alpha"));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader)?.Title,
            Is.EqualTo("Charlie"));

        Assert.That(
            DatabaseDumpReader.ReadArticle(reader),
            Is.Null);
    }

    [Test]
    public void ReadArticle_EncodedCharacters_DecodesContent()
    {
        using XmlReader reader = CreateReader(
            CreatePage(
                "Tom &amp; Jerry",
                "A &lt; B &amp; C &gt; D"));

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(article!.Title,
                Is.EqualTo("Tom & Jerry"));

            Assert.That(article.Text,
                Is.EqualTo("A < B & C > D"));
        });
    }

    [Test]
    public void ReadArticle_Restrictions_ExtractsRestrictions()
    {
        const string page = """
            <page>
                <title>Protected article</title>
                <ns>0</ns>
                <restrictions>edit=sysop:move=sysop</restrictions>
                <revision>
                    <timestamp>2026-01-01T12:00:00Z</timestamp>
                    <text>Protected article text.</text>
                </revision>
            </page>
            """;

        using XmlReader reader = CreateReader(page);

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);

        Assert.That(article!.Restrictions,
            Is.EqualTo("edit=sysop:move=sysop"));
    }

    [Test]
    public void ReadArticle_CancellationRequested_ReturnsNull()
    {
        using XmlReader reader = CreateReader(
            CreatePage("Example", "Article text."));

        Assert.That(
            DatabaseDumpReader.ReadArticle(
                reader,
                () => false),
            Is.Null);
    }

    [Test]
    public void ReadArticle_MalformedXml_ThrowsXmlException()
    {
        using XmlReader reader = CreateReader(
            "<page><title>Broken article</page>");

        Assert.Throws<XmlException>(() =>
        {
            DatabaseDumpReader.ReadArticle(reader);
        });
    }

    [TestCase("Example", 0)]
    [TestCase("Talk:Example", 1)]
    [TestCase("User:Example", 2)]
    [TestCase("Wikipedia:Example", 4)]
    [TestCase("File:Example", 6)]
    [TestCase("Template:Example", 10)]
    [TestCase("Category:Example", 14)]
    [TestCase("Custom:Example", 3000)]
    public void ReadArticle_NamespaceId_ExtractsCorrectValue(
    string title,
    int namespaceId)
    {
        using XmlReader reader = CreateReader(
            CreatePage(title, "Article text.", namespaceId));

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);
        Assert.That(article!.NamespaceId, Is.EqualTo(namespaceId));
    }

    [Test]
    public void ReadArticle_MissingNamespace_ReturnsNullNamespace()
    {
        const string page = """
        <page>
            <title>Example</title>
            <revision>
                <timestamp>2026-01-01T12:00:00Z</timestamp>
                <text>Article text.</text>
            </revision>
        </page>
        """;

        using XmlReader reader = CreateReader(page);

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);
        Assert.That(article!.NamespaceId, Is.Null);
        Assert.That(article.IsFullyRead, Is.True);
    }

    [TestCase("")]
    [TestCase("invalid")]
    [TestCase("2147483648")]
    public void ReadArticle_InvalidNamespace_ReturnsNullNamespace(
        string namespaceValue)
    {
        string page = $"""
        <page>
            <title>Example</title>
            <ns>{namespaceValue}</ns>
            <revision>
                <timestamp>{Timestamp}</timestamp>
                <text>Article text.</text>
            </revision>
        </page>
        """;

        using XmlReader reader = CreateReader(page);

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);
        Assert.That(article!.NamespaceId, Is.Null);
        Assert.That(article.IsFullyRead, Is.True);
    }

    [Test]
    public void ReadArticle_NamespaceId_DoesNotCarryOverBetweenPages()
    {
        string firstPage =
            CreatePage("Custom:Example", "First article.", 3000);

        const string secondPage = """
        <page>
            <title>Example</title>
            <revision>
                <timestamp>2026-01-01T12:00:00Z</timestamp>
                <text>Second article.</text>
            </revision>
        </page>
        """;

        using XmlReader reader = CreateReader(
            firstPage + secondPage);

        ArticleInfo? first =
            DatabaseDumpReader.ReadArticle(reader);

        ArticleInfo? second =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(first, Is.Not.Null);
        Assert.That(second, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(first!.NamespaceId, Is.EqualTo(3000));
            Assert.That(second!.NamespaceId, Is.Null);
        });
    }

    [TestCase(" ")]
    [TestCase("    ")]
    [TestCase("\t")]
    [TestCase("\n")]
    [TestCase("\n\n")]
    [TestCase(" \t\n  ")]
    public void ReadArticle_WhitespaceOnlyText_PreservesContent(
    string text)
    {
        using XmlReader reader = CreateReader(
            CreatePage("Example", text));

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);
        Assert.That(article!.Text, Is.EqualTo(text));
        Assert.That(article.IsFullyRead, Is.True);
    }

    [TestCase("  Article text.")]
    [TestCase("Article text.  ")]
    [TestCase("\nArticle text.\n")]
    [TestCase("  Article text.  ")]
    [TestCase("First paragraph.\n\nSecond paragraph.")]
    [TestCase("First line.\n    Indented line.")]
    [TestCase("First column\tSecond column")]
    public void ReadArticle_FormattedText_PreservesWhitespace(
        string text)
    {
        using XmlReader reader = CreateReader(
            CreatePage("Example", text));

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);
        Assert.That(article!.Text, Is.EqualTo(text));
    }

    [TestCase(" ")]
    [TestCase("    ")]
    [TestCase("\n\n")]
    [TestCase("\t")]
    public void ReadArticle_WithoutXmlSpaceAttribute_PreservesWhitespace(
        string text)
    {
        string page = $"""
        <page>
            <title>Example</title>
            <ns>0</ns>
            <revision>
                <timestamp>{Timestamp}</timestamp>
                <text>{text}</text>
            </revision>
        </page>
        """;

        using XmlReader reader = CreateReader(page);

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);
        Assert.That(article!.Text, Is.EqualTo(text));
        Assert.That(article.IsFullyRead, Is.True);
    }

    [Test]
    public void ReadArticle_PreformattedWikitext_PreservesFormatting()
    {
        const string text =
            "Introduction\n\n" +
            "== Example ==\n" +
            " First preformatted line\n" +
            " Second preformatted line\n\n" +
            "* First item\n" +
            "* Second item\n";

        using XmlReader reader = CreateReader(
            CreatePage("Example", text));

        ArticleInfo? article =
            DatabaseDumpReader.ReadArticle(reader);

        Assert.That(article, Is.Not.Null);
        Assert.That(article!.Text, Is.EqualTo(text));
    }
}