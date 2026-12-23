using NUnit.Framework;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ReferenceOccurrenceParserTests
{
    [Test]
    public void Parse_PreservesCompleteReference()
    {
        const string content = "{{cite book|title=Example}}<br>p. 25";

        const string reference =
            "<ref name=\"Smith\">" + content + "</ref>";

        const string input = "Before" + reference + "After";

        var result = ReferenceOccurrenceParser.Parse(input, 6);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Start, Is.EqualTo(6));
        Assert.That(result.RawText, Is.EqualTo(reference));
        Assert.That(result.Content, Is.EqualTo(content));
        Assert.That(result.ContentLength, Is.EqualTo(content.Length));
        Assert.That(result.Length, Is.EqualTo(reference.Length));
        Assert.That(result.ClosingTagLength, Is.EqualTo(6));
        Assert.That(result.IsSelfClosing, Is.False);
    }

    [Test]
    public void Parse_PreservesSelfClosingReference()
    {
        const string input =
            @"<ref name=""Smith"" details=""p. 25""/>";

        var result = ReferenceOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.IsSelfClosing, Is.True);
        Assert.That(result.RawText, Is.EqualTo(input));
        Assert.That(result.Content, Is.Empty);
        Assert.That(result.ContentStart, Is.Null);
        Assert.That(result.ClosingTagStart, Is.Null);
    }

    [Test]
    public void Parse_IgnoresClosingTagInsideComment()
    {
        const string content = "Source<!-- </ref> --> continued";
        const string input = "<ref>" + content + "</ref>";

        var result = ReferenceOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo(input));
        Assert.That(result.Content, Is.EqualTo(content));
    }

    [TestCase("<ref>Missing closing tag")]
    [TestCase("<ref>Outer<ref>Nested</ref></ref>")]
    public void Parse_RejectsAmbiguousReferences(string input)
    {
        Assert.That(
            ReferenceOccurrenceParser.Parse(input),
            Is.Null);
    }

    [Test]
    public void Parse_PreservesProtectedContent()
    {
        const string content =
            "Source <nowiki></ref></nowiki> continued";

        const string input = "<ref>" + content + "</ref>";

        var result = ReferenceOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo(input));
        Assert.That(result.Content, Is.EqualTo(content));
    }
}