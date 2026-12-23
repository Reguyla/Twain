using NUnit.Framework;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ReferenceListOccurrenceParserTests
{
    [TestCase("<references/>")]
    [TestCase("<references />")]
    [TestCase("<references group=\"note\"/>")]
    [TestCase("<REFERENCES/>")]
    public void Parse_RecognizesSelfClosingReferenceLists(
        string input)
    {
        var result =
            ReferenceListOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.IsSelfClosing, Is.True);
        Assert.That(result.RawText, Is.EqualTo(input));
        Assert.That(result.Content, Is.Empty);
        Assert.That(result.ContentStart, Is.Null);
        Assert.That(result.ContentLength, Is.Zero);
        Assert.That(result.ClosingTagStart, Is.Null);
        Assert.That(result.ClosingTagLength, Is.Zero);
        Assert.That(result.Start, Is.Zero);
        Assert.That(result.End, Is.EqualTo(input.Length));
    }

    [TestCase("<references></references>")]
    [TestCase("<REFERENCES></REFERENCES>")]
    [TestCase("<references></references >")]
    public void Parse_RecognizesEmptyReferenceLists(
        string input)
    {
        var result =
            ReferenceListOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.IsSelfClosing, Is.False);
        Assert.That(result.RawText, Is.EqualTo(input));
        Assert.That(result.Content, Is.Empty);
        Assert.That(result.ContentLength, Is.Zero);
        Assert.That(result.ClosingTagStart, Is.Not.Null);
        Assert.That(result.End, Is.EqualTo(input.Length));
    }

    [Test]
    public void Parse_PreservesEnclosedReferences()
    {
        const string content =
            "\n" +
            @"<ref name=""Smith"">Example Book</ref>" +
            "\n" +
            @"<ref name=""Jones"">Another Book</ref>" +
            "\n";

        string input =
            "<references>" +
            content +
            "</references>";

        var result =
            ReferenceListOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.IsSelfClosing, Is.False);
        Assert.That(result.Content, Is.EqualTo(content));
        Assert.That(result.RawText, Is.EqualTo(input));
        Assert.That(
            result.ContentLength,
            Is.EqualTo(content.Length));
    }

    [Test]
    public void Parse_PreservesGroupedReferenceLists()
    {
        const string input =
            @"<references group=""note"">" +
            @"<ref name=""Smith"">Example note</ref>" +
            "</references>";

        var result =
            ReferenceListOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.OpeningTag.Attributes.Count,
            Is.EqualTo(1));

        var attribute = result.OpeningTag.Attributes[0];

        Assert.That(attribute.Name, Is.EqualTo("group"));
        Assert.That(attribute.Value, Is.EqualTo("note"));

        Assert.That(
            result.Content,
            Is.EqualTo(
                @"<ref name=""Smith"">Example note</ref>"));
    }

    [Test]
    public void Parse_PreservesAbsoluteSourcePositions()
    {
        const string openingTag =
            @"<references group=""note"">";

        const string content =
            @"<ref name=""Smith"">Example note</ref>";

        const string closingTag = "</references>";

        const string prefix = "Before reference list\n";
        const string suffix = "\nAfter reference list";

        string input =
            prefix +
            openingTag +
            content +
            closingTag +
            suffix;

        var result = ReferenceListOccurrenceParser.Parse(
            input,
            prefix.Length);

        Assert.That(result, Is.Not.Null);

        Assert.That(
            result!.Start,
            Is.EqualTo(prefix.Length));

        Assert.That(
            result.ContentStart,
            Is.EqualTo(prefix.Length + openingTag.Length));

        Assert.That(
            result.ClosingTagStart,
            Is.EqualTo(
                prefix.Length +
                openingTag.Length +
                content.Length));

        Assert.That(
            result.ClosingTagLength,
            Is.EqualTo(closingTag.Length));

        Assert.That(
            input.Substring(result.Start, result.Length),
            Is.EqualTo(result.RawText));

        Assert.That(
            input.Substring(
                result.ContentStart!.Value,
                result.ContentLength),
            Is.EqualTo(content));

        Assert.That(
            input.Substring(result.End),
            Is.EqualTo(suffix));
    }

    [Test]
    public void Parse_IgnoresClosingTagsInsideComments()
    {
        const string content =
            "<!-- </references> -->" +
            @"<ref name=""Smith"">Example Book</ref>";

        string input =
            "<references>" +
            content +
            "</references>";

        var result =
            ReferenceListOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Content, Is.EqualTo(content));
        Assert.That(result.RawText, Is.EqualTo(input));
    }

    [TestCase("nowiki")]
    [TestCase("pre")]
    [TestCase("source")]
    [TestCase("syntaxhighlight")]
    public void Parse_IgnoresClosingTagsInsideProtectedRegions(
        string tagName)
    {
        string content =
            $"<{tagName}></references></{tagName}>" +
            @"<ref name=""Smith"">Example Book</ref>";

        string input =
            "<references>" +
            content +
            "</references>";

        var result =
            ReferenceListOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Content, Is.EqualTo(content));
        Assert.That(result.RawText, Is.EqualTo(input));
    }

    [Test]
    public void Parse_IgnoresClosingTagsInsideReferences()
    {
        const string content =
            @"<ref name=""Smith"">" +
            "<nowiki></references></nowiki>" +
            "</ref>";

        string input =
            "<references>" +
            content +
            "</references>";

        var result =
            ReferenceListOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Content, Is.EqualTo(content));
        Assert.That(result.RawText, Is.EqualTo(input));
    }

    [TestCase("<references>")]
    [TestCase("<references>Unclosed content")]
    [TestCase("<references><!-- Unclosed comment")]
    [TestCase("<references><nowiki>Unclosed content")]
    [TestCase("<references><ref>Unclosed reference</references>")]
    [TestCase("<references><references/></references>")]
    [TestCase("<references><references></references></references>")]
    [TestCase("<references></references/>")]
    [TestCase("<references></references invalid>")]
    [TestCase("<references group=>")]
    [TestCase("<ref>Example</ref>")]
    [TestCase("</references>")]
    public void Parse_RejectsMalformedOrAmbiguousReferenceLists(
        string input)
    {
        Assert.That(
            ReferenceListOccurrenceParser.Parse(input),
            Is.Null);
    }

    [TestCase(-1)]
    [TestCase(100)]
    public void Parse_RejectsInvalidStartIndex(int startIndex)
    {
        Assert.That(
            ReferenceListOccurrenceParser.Parse(
                "<references/>",
                startIndex),
            Is.Null);
    }
}