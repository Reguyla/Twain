#nullable enable
using NUnit.Framework;
using System.Xml;
using Twain.Core;
using Twain.Core.DBScanner;

namespace Twain.Tests.DBScanner;

[TestFixture]
public class DatabaseScannerProcessorTests
{
    [Test]
    public void DisabledInvalidRegexesAreIgnored()
    {
        var options = new DatabaseScannerOptions
        {
            IgnoreRedirects = false,
            TitleRegex = true,
            ArticleRegex = true,
            TitleContains = "[",
            TitleDoesNotContain = "[",
            ArticleContains = "[",
            ArticleDoesNotContain = "["
        };
        Assert.That(DatabaseScannerProcessor.CreateScanners(options), Is.Empty);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void EnabledInvalidRegexIsRejected(bool title)
    {
        var options = new DatabaseScannerOptions
        {
            IgnoreRedirects = false,
            TitleRegex = true,
            ArticleRegex = true,
            TitleContainsEnabled = title,
            ArticleContainsEnabled = !title,
            TitleContains = "[",
            ArticleContains = "["
        };
        Assert.That(() => DatabaseScannerProcessor.CreateScanners(options),
            Throws.InstanceOf<ArgumentException>());
    }

    [TestCase("A.B", true)]
    [TestCase("AxB", false)]
    [TestCase("a.b", true)]
    public void LiteralTitleSearchEscapesRegexCharacters(string title, bool expected)
    {
        var options = new DatabaseScannerOptions
        {
            IgnoreRedirects = false,
            TitleContainsEnabled = true,
            TitleContains = "A.B",
            TitleRegex = false,
            TitleCaseSensitive = false
        };
        var scanners = DatabaseScannerProcessor.CreateScanners(options);
        Assert.That(scanners.Single().Check(new ArticleInfo { Title = title }), Is.EqualTo(expected));
    }

    [TestCase("one\r\ntwo")]
    [TestCase("one\rtwo")]
    [TestCase("one\ntwo")]
    public void ArticlePatternLineEndingsAreNormalized(string pattern)
    {
        var options = new DatabaseScannerOptions
        {
            IgnoreRedirects = false,
            ArticleContainsEnabled = true,
            ArticleContains = pattern,
            ArticleRegex = false
        };
        Assert.That(DatabaseScannerProcessor.CreateScanners(options).Single()
            .Check(new ArticleInfo { Text = "one\ntwo" }), Is.True);
    }

    [TestCase(0, 100, 0.0, 0.0)]
    [TestCase(50, 100, 0.2, 0.5)]
    [TestCase(10, 100, 0.8, 0.8)]
    [TestCase(120, 100, 0.2, 1.0)]
    [TestCase(-10, 100, -0.5, 0.0)]
    [TestCase(0, 0, 0.4, 0.4)]
    [TestCase(0, 100, 1.5, 1.0)]
    [TestCase(25, 100, double.NaN, 0.25)]
    public void ProgressIsBounded(int matches, int limit, double fraction, double expected)
    {
        Assert.That(DatabaseScannerProcessor.CalculateProgress(matches, limit, fraction),
            Is.EqualTo(expected).Within(0.000001));
    }

    [Test]
    public void EmptyNumberedListHasNoHeading()
    {
        Assert.That(DatabaseScannerProcessor.CreateWikiList(Array.Empty<Article>(),
            true, true, 25, false), Is.Empty);
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void InvalidNumberedSectionSizeIsRejected(int size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DatabaseScannerProcessor.CreateWikiList(Array.Empty<Article>(), true, true, size, false));
    }

    [Test]
    public void MetadataReadsHeaderRegardlessOfElementOrder()
    {
        WithDump("""
            <mediawiki xmlns="http://www.mediawiki.org/xml/export-0.11/">
              <siteinfo><case>first-letter</case><sitename>Example</sitename><base>https://example.org/wiki/Main_Page</base><generator>MediaWiki</generator></siteinfo>
              <page><title>Alpha</title></page>
            </mediawiki>
            """, path =>
        {
            var metadata = DatabaseScannerProcessor.ReadDumpMetadata(path);
            Assert.Multiple(() =>
            {
                Assert.That(metadata.SiteName, Is.EqualTo("Example"));
                Assert.That(metadata.BaseUrl, Is.EqualTo("https://example.org/wiki/Main_Page"));
                Assert.That(metadata.Generator, Is.EqualTo("MediaWiki"));
                Assert.That(metadata.Case, Is.EqualTo("first-letter"));
            });
        });
    }

    [Test]
    public void MetadataIgnoresArticleElements()
    {
        WithDump("<mediawiki><page><sitename>Not metadata</sitename></page></mediawiki>",
            path => Assert.That(DatabaseScannerProcessor.ReadDumpMetadata(path).SiteName, Is.Empty));
    }

    [TestCase("<other/>")]
    [TestCase("<!DOCTYPE mediawiki [<!ENTITY test 'value'>]><mediawiki/>")]
    public void InvalidDumpHeaderIsRejected(string xml)
    {
        WithDump(xml, path => Assert.Throws<XmlException>(() => DatabaseScannerProcessor.ReadDumpMetadata(path)));
    }

    private static void WithDump(string xml, Action<string> action)
    {
        string path = Path.Combine(Path.GetTempPath(), $"TwainProcessor-{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(path, xml);
            action(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
