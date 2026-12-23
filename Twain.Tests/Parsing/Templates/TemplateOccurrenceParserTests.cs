using NUnit.Framework;
using Twain.Core.Parse.Templates;

namespace Twain.Tests.Parsing.Templates;

[TestFixture]
public class TemplateOccurrenceParserTests
{
    [TestCase("{{Reflist}}", "Reflist")]
    [TestCase("{{Infobox}}", "Infobox")]
    [TestCase("{{cite book}}", "cite book")]
    [TestCase("{{ Reflist }}", "Reflist")]
    [TestCase("{{Template:Example}}", "Template:Example")]
    [TestCase("{{reference_list}}", "reference_list")]
    [TestCase("{{DISPLAYTITLE:Example}}", "DISPLAYTITLE:Example")]
    [TestCase("{{}}", "")]
    public void Parse_RecognizesBasicTemplate(
        string input,
        string expectedName)
    {
        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Name, Is.EqualTo(expectedName));
        Assert.That(result.RawText, Is.EqualTo(input));
        Assert.That(result.Start, Is.Zero);
        Assert.That(result.End, Is.EqualTo(input.Length));
        Assert.That(result.NameStart, Is.EqualTo(2));
        Assert.That(result.Parameters, Is.Empty);
        Assert.That(result.HasParameters, Is.False);
    }

    [Test]
    public void Parse_PreservesRawTemplateName()
    {
        const string input = "{{  Example template  }}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(
            result!.RawName,
            Is.EqualTo("  Example template  "));

        Assert.That(
            result.Name,
            Is.EqualTo("Example template"));
    }

    [Test]
    public void Parse_RecognizesNamedParameters()
    {
        const string input =
            "{{Example|name=Smith|year=2020}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        var first = result.Parameters[0];
        var second = result.Parameters[1];

        Assert.That(first.IsNamed, Is.True);
        Assert.That(first.Name, Is.EqualTo("name"));
        Assert.That(first.RawValue, Is.EqualTo("Smith"));
        Assert.That(first.Ordinal, Is.EqualTo(1));

        Assert.That(second.IsNamed, Is.True);
        Assert.That(second.Name, Is.EqualTo("year"));
        Assert.That(second.RawValue, Is.EqualTo("2020"));
        Assert.That(second.Ordinal, Is.EqualTo(2));
    }

    [Test]
    public void Parse_RecognizesPositionalParameters()
    {
        const string input = "{{Example|first|second}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].IsPositional,
            Is.True);

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo("first"));

        Assert.That(
            result.Parameters[1].IsPositional,
            Is.True);

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("second"));
    }

    [Test]
    public void Parse_PreservesMixedParameterOrder()
    {
        const string input =
            "{{Example|first|name=Smith|second|year=2020}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(4));

        Assert.That(result.Parameters[0].IsPositional, Is.True);
        Assert.That(result.Parameters[1].IsNamed, Is.True);
        Assert.That(result.Parameters[2].IsPositional, Is.True);
        Assert.That(result.Parameters[3].IsNamed, Is.True);

        Assert.That(
            result.Parameters.Select(p => p.Ordinal),
            Is.EqualTo(new[] { 1, 2, 3, 4 }));
    }

    [Test]
    public void Parse_PreservesDuplicateNamedParameters()
    {
        const string input =
            "{{Reflist|group=note|group=source}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);

        var groups = result!.GetNamedParameters("group");

        Assert.That(groups.Count, Is.EqualTo(2));
        Assert.That(groups[0].RawValue, Is.EqualTo("note"));
        Assert.That(groups[1].RawValue, Is.EqualTo("source"));
    }

    [Test]
    public void Parse_PreservesParameterWhitespace()
    {
        const string input =
            "{{Example| name = Smith }}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);

        var parameter = result!.Parameters[0];

        Assert.That(parameter.RawName, Is.EqualTo(" name "));
        Assert.That(parameter.Name, Is.EqualTo("name"));
        Assert.That(parameter.RawValue, Is.EqualTo(" Smith "));

        Assert.That(
            parameter.RawText,
            Is.EqualTo("| name = Smith "));
    }

    [Test]
    public void Parse_PreservesMultilineFormatting()
    {
        const string input =
            "{{Example\n" +
            "| name = Smith\n" +
            "| year = 2020\n" +
            "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo(input));
        Assert.That(result.RawName, Is.EqualTo("Example\n"));
        Assert.That(result.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(" Smith\n"));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo(" 2020\n"));
    }

    [Test]
    public void Parse_PreservesEmptyNamedParameter()
    {
        const string input = "{{Example|name=}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);

        var parameter = result!.Parameters[0];

        Assert.That(parameter.IsNamed, Is.True);
        Assert.That(parameter.Name, Is.EqualTo("name"));
        Assert.That(parameter.RawValue, Is.Empty);
        Assert.That(parameter.ValueLength, Is.Zero);
    }

    [Test]
    public void Parse_PreservesEmptyPositionalParameters()
    {
        const string input = "{{Example||second|}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(3));

        Assert.That(result.Parameters[0].RawValue, Is.Empty);
        Assert.That(result.Parameters[0].IsPositional, Is.True);

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("second"));

        Assert.That(result.Parameters[2].RawValue, Is.Empty);
        Assert.That(result.Parameters[2].IsPositional, Is.True);
    }

    [Test]
    public void Parse_PreservesEmptyExplicitParameterName()
    {
        const string input = "{{Example|=value}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);

        var parameter = result!.Parameters[0];

        Assert.That(parameter.IsNamed, Is.True);
        Assert.That(parameter.RawName, Is.Empty);
        Assert.That(parameter.RawValue, Is.EqualTo("value"));
    }

    [Test]
    public void Parse_PreservesAdditionalEqualsSigns()
    {
        const string input =
            "{{Example|url=https://example.org/?a=b&c=d}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);

        var parameter = result!.Parameters[0];

        Assert.That(parameter.Name, Is.EqualTo("url"));

        Assert.That(
            parameter.RawValue,
            Is.EqualTo("https://example.org/?a=b&c=d"));
    }

    [Test]
    public void Parse_PreservesAbsoluteSourcePositions()
    {
        const string input =
            "Before {{Example|name=Smith|year=2020}} After";

        int start = input.IndexOf(
            "{{",
            StringComparison.Ordinal);

        var result = TemplateOccurrenceParser.Parse(
            input,
            start);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Start, Is.EqualTo(start));

        Assert.That(
            input.Substring(result.Start, result.Length),
            Is.EqualTo(result.RawText));

        Assert.That(
            input.Substring(result.NameStart, result.NameLength),
            Is.EqualTo(result.RawName));

        foreach (var parameter in result.Parameters)
        {
            Assert.That(
                input.Substring(
                    parameter.Start,
                    parameter.Length),
                Is.EqualTo(parameter.RawText));

            Assert.That(
                input.Substring(
                    parameter.ValueStart,
                    parameter.ValueLength),
                Is.EqualTo(parameter.RawValue));

            Assert.That(parameter.NameStart, Is.Not.Null);

            Assert.That(
                input.Substring(
                    parameter.NameStart!.Value,
                    parameter.NameLength),
                Is.EqualTo(parameter.RawName));
        }

        Assert.That(
            input.Substring(result.ClosingBraceStart, 2),
            Is.EqualTo("}}"));
    }

    [Test]
    public void Parse_StopsAtEndOfFirstTemplate()
    {
        const string input =
            "{{First}}{{Second}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Name, Is.EqualTo("First"));
        Assert.That(result.RawText, Is.EqualTo("{{First}}"));
        Assert.That(result.End, Is.EqualTo(9));
    }

    [TestCase("")]
    [TestCase("Example")]
    [TestCase("{Example}")]
    [TestCase("{{Example")]
    [TestCase("{{Example|name=value")]
    [TestCase("{{Example|name=value}")]
    [TestCase("{{Example|{{Nested}}}}")]
    [TestCase("{{Example|{{{argument}}}}}")]
    [TestCase("{{{argument}}}")]
    [TestCase("{{Example|[[Page|Label]]}}")]
    [TestCase("{{Example|[https://example.org Label]}}")]
    [TestCase("{{Example|<!-- comment -->}}")]
    [TestCase("{{Example|<nowiki>text</nowiki>}}")]
    [TestCase("{{Example|<ref>Source</ref>}}")]
    public void Parse_RejectsMalformedOrUnsupportedStructures(
        string input)
    {
        Assert.That(
            TemplateOccurrenceParser.Parse(input),
            Is.Null);
    }

    [TestCase(-1)]
    [TestCase(100)]
    public void Parse_RejectsInvalidStartIndex(int startIndex)
    {
        Assert.That(
            TemplateOccurrenceParser.Parse(
                "{{Example}}",
                startIndex),
            Is.Null);
    }
}