using NUnit.Framework;
using Twain.Core.Parse.Shared;

namespace Twain.Tests.Parsing.Shared;

[TestFixture]
public class WikitextCommentScannerTests
{
    [TestCase("<!---->", 0)]
    [TestCase("<!-- comment -->", 0)]
    [TestCase("Text<!-- comment -->", 4)]
    [TestCase("<!--", 0)]
    [TestCase("<!--\r\nComment\r\n-->", 0)]
    public void IsCommentAt_RecognizesOpeningDelimiter(
        string text,
        int start)
    {
        Assert.That(
            WikitextCommentScanner.IsCommentAt(text, start),
            Is.True);
    }

    [TestCase("", 0)]
    [TestCase("Text", 0)]
    [TestCase("<ref>", 0)]
    [TestCase("<!-", 0)]
    [TestCase("<! -- comment -->", 0)]
    [TestCase("<!-- comment -->", 1)]
    [TestCase("<!-- comment -->", -1)]
    [TestCase("Text", 4)]
    [TestCase("Text", 100)]
    [TestCase("Text", int.MaxValue)]
    [TestCase("Text", int.MinValue)]
    public void IsCommentAt_RejectsInvalidPositionsOrMarkup(
        string text,
        int start)
    {
        Assert.That(
            WikitextCommentScanner.IsCommentAt(text, start),
            Is.False);
    }

    [TestCase("<!---->", 0, 7)]
    [TestCase("<!--abc-->", 0, 10)]
    [TestCase("A<!--abc-->B", 1, 11)]
    [TestCase("<!--a--><!--b-->", 0, 8)]
    [TestCase("<!--a--><!--b-->", 8, 16)]
    [TestCase("<!--\r\n-->", 0, 9)]
    public void TrySkip_ReturnsExclusiveEndPosition(
        string text,
        int start,
        int expectedEnd)
    {
        bool success = WikitextCommentScanner.TrySkip(
            text,
            start,
            out int end);

        Assert.That(success, Is.True);
        Assert.That(end, Is.EqualTo(expectedEnd));
    }

    [TestCase("")]
    [TestCase("Text")]
    [TestCase("<!--")]
    [TestCase("<!-- incomplete")]
    [TestCase("<!-- incomplete --")]
    [TestCase("<!-- incomplete ->")]
    [TestCase("<ref>Source</ref>")]
    public void TrySkip_RejectsIncompleteOrInvalidComments(
        string text)
    {
        bool success = WikitextCommentScanner.TrySkip(
            text,
            0,
            out int end);

        Assert.That(success, Is.False);
        Assert.That(end, Is.EqualTo(0));
    }

    [TestCase(-1)]
    [TestCase(100)]
    [TestCase(int.MaxValue)]
    [TestCase(int.MinValue)]
    public void TrySkip_RejectsInvalidPositions(int start)
    {
        const string text = "<!-- comment -->";

        bool success = WikitextCommentScanner.TrySkip(
            text,
            start,
            out int end);

        Assert.That(success, Is.False);
        Assert.That(end, Is.EqualTo(start));
    }

    [TestCase("<ref name=\"Smith\"></ref>")]
    [TestCase("</ref>")]
    [TestCase("<references></references>")]
    [TestCase("</references>")]
    [TestCase("{{Reflist}}")]
    [TestCase("{{cite book|title=Example}}")]
    [TestCase("[[Article]]")]
    [TestCase("<nowiki>Example</nowiki>")]
    [TestCase("漢字 😀")]
    public void TrySkip_IgnoresEmbeddedMarkup(string content)
    {
        string comment = "<!--" + content + "-->";
        string text = comment + "Remaining article";

        bool success = WikitextCommentScanner.TrySkip(
            text,
            0,
            out int end);

        Assert.That(success, Is.True);
        Assert.That(end, Is.EqualTo(comment.Length));

        Assert.That(
            text.Substring(end),
            Is.EqualTo("Remaining article"));
    }

    [Test]
    public void TrySkip_PreservesPositionForIncompleteComment()
    {
        const string text = "Text <!-- incomplete";

        bool success = WikitextCommentScanner.TrySkip(
            text,
            5,
            out int end);

        Assert.That(success, Is.False);
        Assert.That(end, Is.EqualTo(5));
    }

    [Test]
    public void TrySkip_StopsAtFirstClosingDelimiter()
    {
        const string text =
            "<!-- outer <!-- inner --> remaining -->";

        int expectedEnd =
            text.IndexOf("-->", StringComparison.Ordinal) + 3;

        bool success = WikitextCommentScanner.TrySkip(
            text,
            0,
            out int end);

        Assert.That(success, Is.True);
        Assert.That(end, Is.EqualTo(expectedEnd));
    }
}