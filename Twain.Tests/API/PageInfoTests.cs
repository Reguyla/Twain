using NUnit.Framework;
using Twain.Core.API;

namespace Twain.Tests.API;

/// <summary>
/// Tests the parsing and initialization of MediaWiki page information.
/// </summary>
[TestFixture]
[Category("PageInfo")]
public sealed class PageInfoTests
{
    #region Test helpers

    private static PageInfo CreatePage(
        string pageIdAttribute)
    {
        string xml = $"""
            <api curtimestamp="2026-12-10T12:00:00Z">
              <query>
                <tokens csrftoken="test-token" />
                <pages>
                  <page {pageIdAttribute}
                        ns="0"
                        title="Sandbox"
                        lastrevid="456">
                    <protection />
                    <revisions>
                      <rev revid="456"
                           timestamp="2026-12-10T11:00:00Z">Original article text.</rev>
                    </revisions>
                  </page>
                </pages>
              </query>
            </api>
            """;

        return new PageInfo(xml);
    }

    #endregion

    #region Page identity

    [TestCase("12345", 12345L)]
    [TestCase("1", 1L)]
    [TestCase("3000000000", 3000000000L)]
    [TestCase("9223372036854775807", long.MaxValue)]
    public void PageID_WhenValid_ReturnsIdentifier(
        string value,
        long expected)
    {
        PageInfo page =
            CreatePage($"pageid=\"{value}\"");

        Assert.That(
            page.PageID,
            Is.EqualTo(expected));
    }

    [TestCase("")]
    [TestCase("invalid")]
    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("-12345")]
    [TestCase("9223372036854775808")]
    public void PageID_WhenInvalid_ReturnsUnavailable(
        string value)
    {
        PageInfo page =
            CreatePage($"pageid=\"{value}\"");

        Assert.That(
            page.PageID,
            Is.EqualTo(-1L));
    }

    [Test]
    public void PageID_WhenAttributeIsMissing_ReturnsUnavailable()
    {
        PageInfo page =
            CreatePage(string.Empty);

        Assert.That(
            page.PageID,
            Is.EqualTo(-1L));
    }

    [Test]
    public void PageID_WhenPageIsNewlyInitialized_ReturnsUnavailable()
    {
        PageInfo page = new();

        Assert.That(
            page.PageID,
            Is.EqualTo(-1L));
    }

    [Test]
    public void PageID_WhenPageDoesNotExist_ReturnsUnavailable()
    {
        PageInfo page =
            CreatePage("missing=\"\"");

        Assert.Multiple(() =>
        {
            Assert.That(
                page.Exists,
                Is.False);

            Assert.That(
                page.PageID,
                Is.EqualTo(-1L));
        });
    }

    #endregion

    #region Metadata preservation

    [Test]
    public void PageID_ParsingPreservesExistingPageMetadata()
    {
        PageInfo page =
            CreatePage("pageid=\"12345\"");

        Assert.Multiple(() =>
        {
            Assert.That(
                page.PageID,
                Is.EqualTo(12345L));

            Assert.That(
                page.RevisionID,
                Is.EqualTo(456L));

            Assert.That(
                page.Title,
                Is.EqualTo("Sandbox"));

            Assert.That(
                page.NamespaceID,
                Is.EqualTo(0));

            Assert.That(
                page.Exists,
                Is.True);

            Assert.That(
                page.Timestamp,
                Is.EqualTo("2026-12-10T11:00:00Z"));

            Assert.That(
                page.TokenTimestamp,
                Is.EqualTo("2026-12-10T12:00:00Z"));

            Assert.That(
                page.Text,
                Is.EqualTo("Original article text."));

            Assert.That(
                page.EditToken,
                Is.EqualTo("test-token"));
        });
    }

    [Test]
    public void PageID_WhenUnavailable_PreservesRevisionMetadata()
    {
        PageInfo page =
            CreatePage(string.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(
                page.PageID,
                Is.EqualTo(-1L));

            Assert.That(
                page.RevisionID,
                Is.EqualTo(456L));

            Assert.That(
                page.Title,
                Is.EqualTo("Sandbox"));

            Assert.That(
                page.Timestamp,
                Is.EqualTo("2026-12-10T11:00:00Z"));

            Assert.That(
                page.TokenTimestamp,
                Is.EqualTo("2026-12-10T12:00:00Z"));
        });
    }

    #endregion
}