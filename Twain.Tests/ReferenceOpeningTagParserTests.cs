using NUnit.Framework;
using Twain.Core.Parse;

namespace Twain.Tests;

[TestFixture]
public class ReferenceOpeningTagParserTests
{
    [TestCase("<ref>", false, 0)]
    [TestCase("<ref name=Smith>", false, 1)]
    [TestCase("<ref name=\"Smith\"/>", true, 1)]
    [TestCase("<ref name='Smith' />", true, 1)]
    [TestCase("<ref details=\"p. 25\" name=\"Smith\"/>", true, 2)]
    public void Parse_RecognizesReferenceTags(
        string input,
        bool selfClosing,
        int attributeCount)
    {
        var result = ReferenceOpeningTagParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.IsSelfClosing, Is.EqualTo(selfClosing));
        Assert.That(result.Attributes.Count, Is.EqualTo(attributeCount));
        Assert.That(result.RawText, Is.EqualTo(input));
        Assert.That(result.Length, Is.EqualTo(input.Length));
    }

    [Test]
    public void Parse_PreservesAttributesAndPositions()
    {
        const string input =
            "Before<ref details=\"p. 25\" name='Smith' custom=value/>After";

        int start = input.IndexOf("<ref", StringComparison.Ordinal);

        var result = ReferenceOpeningTagParser.Parse(input, start);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Start, Is.EqualTo(start));

        Assert.That(result.Attributes[0].Name, Is.EqualTo("details"));
        Assert.That(result.Attributes[0].Value, Is.EqualTo("p. 25"));
        Assert.That(result.Attributes[0].Quote, Is.EqualTo('"'));

        Assert.That(result.Attributes[1].Name, Is.EqualTo("name"));
        Assert.That(result.Attributes[1].Value, Is.EqualTo("Smith"));
        Assert.That(result.Attributes[1].Quote, Is.EqualTo('\''));

        Assert.That(result.Attributes[2].Name, Is.EqualTo("custom"));
        Assert.That(result.Attributes[2].Value, Is.EqualTo("value"));
        Assert.That(result.Attributes[2].Quote, Is.Null);

        foreach (var attribute in result.Attributes)
        {
            Assert.That(
                input.Substring(
                    attribute.ValueStart,
                    attribute.ValueLength),
                Is.EqualTo(attribute.Value));
        }
    }

    [TestCase("<references/>")]
    [TestCase("</ref>")]
    [TestCase("<refname=\"Smith\">")]
    [TestCase("<ref name=\"Smith>")]
    [TestCase("<ref name=>")]
    public void Parse_RejectsUnsupportedOrMalformedTags(string input)
    {
        Assert.That(
            ReferenceOpeningTagParser.Parse(input),
            Is.Null);
    }
}