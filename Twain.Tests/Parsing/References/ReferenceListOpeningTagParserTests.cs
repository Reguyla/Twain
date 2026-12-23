using NUnit.Framework;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ReferenceListOpeningTagParserTests
{
    [TestCase("<references>", false, 0)]
    [TestCase("<references/>", true, 0)]
    [TestCase("<references />", true, 0)]
    [TestCase("<REFERENCES/>", true, 0)]
    [TestCase("<references group=note>", false, 1)]
    [TestCase("<references group=\"note\"/>", true, 1)]
    [TestCase("<references group='note' />", true, 1)]
    [TestCase(
        "<references responsive=\"1\" group=\"note\"/>",
        true, 2)]
    public void Parse_RecognizesReferenceListTags(
        string input,
        bool selfClosing,
        int attributeCount)
    {
        var result = ReferenceListOpeningTagParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.IsSelfClosing, Is.EqualTo(selfClosing));
        Assert.That(result.Attributes.Count, Is.EqualTo(attributeCount));
        Assert.That(result.RawText, Is.EqualTo(input));
        Assert.That(result.Length, Is.EqualTo(input.Length));
        Assert.That(result.Start, Is.Zero);
        Assert.That(result.End, Is.EqualTo(input.Length));
    }

    [Test]
    public void Parse_PreservesAttributesAndPositions()
    {
        const string input =
            "Before<references responsive=\"1\" " +
            "group='note' custom=value/>After";

        int start = input.IndexOf(
            "<references",
            StringComparison.Ordinal);

        var result = ReferenceListOpeningTagParser.Parse(
            input, start);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Start, Is.EqualTo(start));
        Assert.That(result.Attributes.Count, Is.EqualTo(3));

        Assert.That(
            result.Attributes[0].Name,
            Is.EqualTo("responsive"));

        Assert.That(
            result.Attributes[0].Value,
            Is.EqualTo("1"));

        Assert.That(
            result.Attributes[0].Quote,
            Is.EqualTo('"'));

        Assert.That(
            result.Attributes[1].Name,
            Is.EqualTo("group"));

        Assert.That(
            result.Attributes[1].Value,
            Is.EqualTo("note"));

        Assert.That(
            result.Attributes[1].Quote,
            Is.EqualTo('\''));

        Assert.That(
            result.Attributes[2].Name,
            Is.EqualTo("custom"));

        Assert.That(
            result.Attributes[2].Value,
            Is.EqualTo("value"));

        Assert.That(result.Attributes[2].Quote, Is.Null);

        foreach (var attribute in result.Attributes)
        {
            Assert.That(
                input.Substring(
                    attribute.ValueStart,
                    attribute.ValueLength),
                Is.EqualTo(attribute.Value));
        }

        Assert.That(
            input.Substring(result.Start, result.Length),
            Is.EqualTo(result.RawText));
    }

    [TestCase("<ref>")]
    [TestCase("<ref name=\"Smith\"/>")]
    [TestCase("</references>")]
    [TestCase("<referencesExtra/>")]
    [TestCase("<references group=\"note>")]
    [TestCase("<references group=>")]
    [TestCase("<references group=\"note\"")]
    [TestCase("<references responsive>")]
    public void Parse_RejectsUnsupportedOrMalformedTags(
        string input)
    {
        Assert.That(
            ReferenceListOpeningTagParser.Parse(input),
            Is.Null);
    }

    [TestCase(
        @"<references group=""note > example""/>",
        "group", "note > example")]
    [TestCase(
        @"<references custom=""{{example|value}}""/>",
        "custom", "{{example|value}}")]
    [TestCase(
        @"<references custom=""a=b""/>",
        "custom", "a=b")]
    public void Parse_PreservesComplexAttributeValues(
        string input,
        string attributeName,
        string attributeValue)
    {
        var result = ReferenceListOpeningTagParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo(input));

        Assert.That(
            result.Attributes[0].Name,
            Is.EqualTo(attributeName));

        Assert.That(
            result.Attributes[0].Value,
            Is.EqualTo(attributeValue));
    }

    [Test]
    public void Parse_PreservesDuplicateAttributes()
    {
        const string input =
            @"<references group=""note"" group=""other""/>";

        var result = ReferenceListOpeningTagParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Attributes.Count, Is.EqualTo(2));

        Assert.That(
            result.Attributes[0].Value,
            Is.EqualTo("note"));

        Assert.That(
            result.Attributes[1].Value,
            Is.EqualTo("other"));
    }

    [TestCase(-1)]
    [TestCase(100)]
    public void Parse_RejectsInvalidStartIndex(int startIndex)
    {
        Assert.That(
            ReferenceListOpeningTagParser.Parse(
                "<references/>", startIndex),
            Is.Null);
    }

    [Test]
    public void Parse_PreservesOpeningTagBoundary()
    {
        const string input =
            "<references><ref>Example</ref></references>";

        var result = ReferenceListOpeningTagParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo("<references>"));
        Assert.That(result.IsSelfClosing, Is.False);

        Assert.That(
            input.Substring(result.End),
            Is.EqualTo("<ref>Example</ref></references>"));
    }
}