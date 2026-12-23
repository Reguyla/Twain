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
    [TestCase("{{{argument}}}")]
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

    [Test]
    public void Parse_PreservesNestedTemplate()
    {
        const string input =
            "{{Example|source={{cite book|title=Book|year=2020}}}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Name, Is.EqualTo("Example"));
        Assert.That(result.RawText, Is.EqualTo(input));
        Assert.That(result.Parameters.Count, Is.EqualTo(1));

        var parameter = result.Parameters[0];

        Assert.That(parameter.Name, Is.EqualTo("source"));

        Assert.That(
            parameter.RawValue,
            Is.EqualTo("{{cite book|title=Book|year=2020}}"));
    }

    [Test]
    public void Parse_PreservesNestedPositionalTemplate()
    {
        const string input =
            "{{Example|{{Nested|name=Smith}}}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        var parameter = result.Parameters[0];

        Assert.That(parameter.IsPositional, Is.True);

        Assert.That(
            parameter.RawValue,
            Is.EqualTo("{{Nested|name=Smith}}"));
    }

    [Test]
    public void Parse_PreservesMultipleNestedTemplates()
    {
        const string input =
            "{{Example|first={{One|a=b}}|second={{Two|c=d}}}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo("{{One|a=b}}"));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("{{Two|c=d}}"));
    }

    [Test]
    public void Parse_PreservesMultipleNestingLevels()
    {
        const string input =
            "{{Outer|value={{Middle|value={{Inner|a=b}}}}}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo("{{Middle|value={{Inner|a=b}}}}"));
    }

    [TestCase("{{{argument}}}")]
    [TestCase("{{{argument|default}}}")]
    [TestCase("{{{argument|}}}")]
    [TestCase("{{{argument|a=b}}}")]
    public void Parse_PreservesTemplateArguments(string argument)
    {
        string input =
            "{{Example|value=" + argument + "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(argument));
    }

    [Test]
    public void Parse_PreservesPositionalTemplateArgument()
    {
        const string input =
            "{{Example|{{{argument|a=b}}}}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        var parameter = result.Parameters[0];

        Assert.That(parameter.IsPositional, Is.True);

        Assert.That(
            parameter.RawValue,
            Is.EqualTo("{{{argument|a=b}}}"));
    }

    [Test]
    public void Parse_PreservesNestedTemplateArgument()
    {
        const string input =
            "{{Example|value={{{first|{{{second|default}}}}}}}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo("{{{first|{{{second|default}}}}}}"));
    }

    [Test]
    public void Parse_PreservesTemplateInsideArgument()
    {
        const string input =
            "{{Example|value={{{source|{{Fallback|a=b}}}}}}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo("{{{source|{{Fallback|a=b}}}}}"));
    }

    [Test]
    public void Parse_PreservesArgumentInsideTemplate()
    {
        const string input =
            "{{Example|value={{Nested|name={{{name|Smith}}}}}}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo("{{Nested|name={{{name|Smith}}}}}"));
    }

    [Test]
    public void Parse_RecognizesParametersAfterNestedStructures()
    {
        const string input =
            "{{Example|first={{Nested|a=b}}|" +
            "second={{{argument|default}}}|third=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(3));

        Assert.That(
            result.Parameters[0].Name,
            Is.EqualTo("first"));

        Assert.That(
            result.Parameters[1].Name,
            Is.EqualTo("second"));

        Assert.That(
            result.Parameters[2].Name,
            Is.EqualTo("third"));

        Assert.That(
            result.Parameters[2].RawValue,
            Is.EqualTo("Smith"));
    }

    [Test]
    public void Parse_PreservesDynamicTemplateName()
    {
        const string input =
            "{{Prefix{{Suffix}}|value=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);

        Assert.That(
            result!.RawName,
            Is.EqualTo("Prefix{{Suffix}}"));

        Assert.That(result.Parameters.Count, Is.EqualTo(1));
    }

    [Test]
    public void Parse_PreservesDynamicParameterName()
    {
        const string input =
            "{{Example|{{ParameterName|a=b}}=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        var parameter = result.Parameters[0];

        Assert.That(parameter.IsNamed, Is.True);

        Assert.That(
            parameter.RawName,
            Is.EqualTo("{{ParameterName|a=b}}"));

        Assert.That(parameter.RawValue, Is.EqualTo("Smith"));
    }

    [Test]
    public void Parse_PreservesNestedStructureSourcePositions()
    {
        const string input =
            "Before {{Example|source={{cite book|title=Book}}" +
            "|display={{{display|Default}}}}} After";

        int start = input.IndexOf(
            "{{",
            StringComparison.Ordinal);

        var result = TemplateOccurrenceParser.Parse(
            input,
            start);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Start, Is.EqualTo(start));
        Assert.That(result.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            input.Substring(result.Start, result.Length),
            Is.EqualTo(result.RawText));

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
    }

    [Test]
    public void Parse_StopsAfterCompleteNestedTemplate()
    {
        const string input =
            "{{Outer|{{Inner}}}}{{Next}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);

        Assert.That(
            result!.RawText,
            Is.EqualTo("{{Outer|{{Inner}}}}"));
    }

    [TestCase("{{Outer|{{Inner}}")]
    [TestCase("{{Outer|{{Inner}")]
    [TestCase("{{Outer|{{{argument}}")]
    [TestCase("{{Outer|{{{argument}}}}")]
    [TestCase("{{Outer|{{Inner|{{Deep}}}}")]
    [TestCase("{{Outer|{{{{Dynamic}}}}}}")]
    public void Parse_RejectsMalformedOrUnsupportedNestedStructures(
    string input)
    {
        Assert.That(
            TemplateOccurrenceParser.Parse(input),
            Is.Null);
    }

    [Test]
    public void Parse_SupportsDeeplyNestedTemplates()
    {
        string nested = "value";

        for (int i = 0; i < 100; i++)
        {
            nested = "{{Nested|" + nested + "}}";
        }

        string input =
            "{{Outer|value=" + nested + "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(nested));

        Assert.That(result.RawText, Is.EqualTo(input));
    }

    [TestCase("<!-- comment -->")]
    [TestCase("<!-- |hidden=value -->")]
    [TestCase("<!-- {{Nested|a=b}} -->")]
    [TestCase("<!-- {{{argument|default}}} -->")]
    [TestCase("<!-- }} -->")]
    [TestCase("<!-- [[Page|Label]] -->")]
    [TestCase("<!-- <ref>Source</ref> -->")]
    [TestCase("<!---->")]
    public void Parse_PreservesCommentsInParameterValues(
    string comment)
    {
        string input =
            "{{Example|value=Before" +
            comment +
            "After|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo(input));
        Assert.That(result.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo("Before" + comment + "After"));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("Smith"));
    }

    [Test]
    public void Parse_PreservesCommentInTemplateName()
    {
        const string input =
            "{{Example<!-- comment -->|value=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);

        Assert.That(
            result!.RawName,
            Is.EqualTo("Example<!-- comment -->"));

        Assert.That(result.Parameters.Count, Is.EqualTo(1));
    }

    [Test]
    public void Parse_PreservesCommentInParameterName()
    {
        const string input =
            "{{Example|name<!-- |hidden=value -->=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        var parameter = result.Parameters[0];

        Assert.That(parameter.IsNamed, Is.True);

        Assert.That(
            parameter.RawName,
            Is.EqualTo("name<!-- |hidden=value -->"));

        Assert.That(parameter.RawValue, Is.EqualTo("Smith"));
    }

    [TestCase("nowiki")]
    [TestCase("pre")]
    [TestCase("source")]
    [TestCase("syntaxhighlight")]
    [TestCase("NOWIKI")]
    public void Parse_PreservesProtectedRegions(
    string tagName)
    {
        string protectedText =
            $"<{tagName}>" +
            "{{Hidden|name=value}}|extra=value" +
            $"</{tagName}>";

        string input =
            "{{Example|value=" +
            protectedText +
            "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo(input));
        Assert.That(result.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(protectedText));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("Smith"));
    }

    [TestCase("<syntaxhighlight lang=\"csharp\">a|b=c</syntaxhighlight>")]
    [TestCase("<source lang='xml'>{{Hidden}}</source>")]
    [TestCase("<nowiki data-value=\"a>b|c=d\">}}</nowiki>")]
    public void Parse_PreservesProtectedTagsWithAttributes(
    string protectedText)
    {
        string input =
            "{{Example|value=" +
            protectedText +
            "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(protectedText));

        Assert.That(
            result.Parameters[1].Name,
            Is.EqualTo("next"));
    }

    [TestCase("<nowiki/>")]
    [TestCase("<nowiki />")]
    [TestCase("<NOWIKI />")]
    public void Parse_PreservesSelfClosingProtectedTags(
    string protectedText)
    {
        string input =
            "{{Example|value=Before" +
            protectedText +
            "After}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo("Before" + protectedText + "After"));
    }

    [TestCase("<!-- name=value|hidden -->")]
    [TestCase("<nowiki>name=value|hidden</nowiki>")]
    public void Parse_DoesNotInterpretProtectedEqualsSigns(
    string protectedText)
    {
        string input =
            "{{Example|" + protectedText + "|second}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        var first = result.Parameters[0];

        Assert.That(first.IsPositional, Is.True);
        Assert.That(first.RawName, Is.Null);
        Assert.That(first.RawValue, Is.EqualTo(protectedText));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("second"));
    }

    [Test]
    public void Parse_PreservesCommentsInsideNestedTemplates()
    {
        const string nested =
            "{{Nested|value=<!-- }}|a=b -->Smith}}";

        string input =
            "{{Outer|source=" + nested + "|next=2020}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(nested));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("2020"));
    }

    [Test]
    public void Parse_PreservesProtectedRegionsInsideArguments()
    {
        const string argument =
            "{{{name|<nowiki>}}|a=b</nowiki>}}}";

        string input =
            "{{Outer|value=" + argument + "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(argument));
    }

    [Test]
    public void Parse_PreservesProtectedMarkupSourcePositions()
    {
        const string input =
            "Before {{Example" +
            "|first=<!-- |a=b -->Smith" +
            "|second=<nowiki>{{Hidden}}</nowiki>" +
            "|third=2020}} After";

        int start = input.IndexOf(
            "{{",
            StringComparison.Ordinal);

        var result = TemplateOccurrenceParser.Parse(
            input,
            start);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Start, Is.EqualTo(start));
        Assert.That(result.Parameters.Count, Is.EqualTo(3));

        Assert.That(
            input.Substring(result.Start, result.Length),
            Is.EqualTo(result.RawText));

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
    }

    [TestCase("{{Example|value=<!-- unclosed}}")]
    [TestCase("{{Example|value=<nowiki>unclosed}}")]
    [TestCase("{{Example|value=<pre>unclosed}}")]
    [TestCase("{{Example|value=<source>unclosed}}")]
    [TestCase("{{Example|value=<syntaxhighlight>unclosed}}")]
    [TestCase("{{Example|value=<nowiki attr=\"unclosed>text}}")]
    [TestCase("{{Example|value=<nowiki>text</nowikix>}}")]
    [TestCase("{{Example|value=<nowikix>text</nowikix>}}")]
    [TestCase("{{Example|value=<span>Text</span>}}")]
    public void Parse_RejectsIncompleteOrUnsupportedTagMarkup(
    string input)
    {
        Assert.That(
            TemplateOccurrenceParser.Parse(input),
            Is.Null);
    }

    [TestCase("[[Article]]")]
    [TestCase("[[Article|Display text]]")]
    [TestCase("[[Article#Section|Display text]]")]
    [TestCase("[[Category:Example]]")]
    [TestCase("[[:Category:Example|Category]]")]
    [TestCase("[[de:Beispiel|Example]]")]
    [TestCase("[[Article|a=b]]")]
    [TestCase("[[Article|]]")]
    public void Parse_PreservesWikilinks(string link)
    {
        string input =
            "{{Example|value=" + link + "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo(input));
        Assert.That(result.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(link));

        Assert.That(
            result.Parameters[1].Name,
            Is.EqualTo("next"));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("Smith"));
    }

    [Test]
    public void Parse_PreservesPositionalWikilink()
    {
        const string input =
            "{{Example|[[Article|a=b]]|second}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        var parameter = result.Parameters[0];

        Assert.That(parameter.IsPositional, Is.True);
        Assert.That(parameter.RawName, Is.Null);

        Assert.That(
            parameter.RawValue,
            Is.EqualTo("[[Article|a=b]]"));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("second"));
    }

    [Test]
    public void Parse_PreservesMultipleWikilinks()
    {
        const string value =
            "[[First|One]] and [[Second|Two]]";

        string input =
            "{{Example|value=" + value + "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(value));
    }

    [TestCase("[[File:Example.jpg|thumb|Caption]]")]
    [TestCase("[[File:Example.jpg|200px|alt=Example|Caption]]")]
    [TestCase("[[File:Example.jpg|thumb|A [[Page|link]]]]")]
    public void Parse_PreservesComplexFileLinks(string link)
    {
        string input =
            "{{Example|image=" + link + "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(link));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("Smith"));
    }

    [Test]
    public void Parse_PreservesWikilinkInsideNestedTemplate()
    {
        const string nested =
            "{{Nested|value=[[Article|Display text]]}}";

        string input =
            "{{Outer|source=" + nested + "|next=2020}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(nested));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("2020"));
    }

    [Test]
    public void Parse_PreservesTemplateInsideWikilink()
    {
        const string link =
            "[[Article|{{Display|name=Smith}}]]";

        string input =
            "{{Example|value=" + link + "|next=2020}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(link));
    }

    [Test]
    public void Parse_PreservesArgumentInsideWikilink()
    {
        const string link =
            "[[Article|{{{display|Default}}}]]";

        string input =
            "{{Example|value=" + link + "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(link));
    }

    [Test]
    public void Parse_PreservesWikilinkInsideArgument()
    {
        const string argument =
            "{{{value|[[Article|Default]]}}}";

        string input =
            "{{Example|value=" + argument + "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(argument));
    }

    [TestCase("[https://example.org Website]")]
    [TestCase("[http://example.org Website]")]
    [TestCase("[ftp://example.org File]")]
    [TestCase("[mailto:user@example.org Email]")]
    [TestCase("[//example.org Website]")]
    [TestCase("[HTTPS://example.org Website]")]
    [TestCase("[https://example.org]")]
    public void Parse_PreservesExternalLinks(string link)
    {
        string input =
            "{{Example|value=" + link + "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo(input));
        Assert.That(result.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(link));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("Smith"));
    }

    [Test]
    public void Parse_PreservesPositionalExternalLink()
    {
        const string input =
            "{{Example|[https://example.org Website]|second}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].IsPositional,
            Is.True);

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo("[https://example.org Website]"));
    }

    [Test]
    public void Parse_PreservesTemplateInsideExternalLink()
    {
        const string link =
            "[https://example.org {{Label|name=Smith}}]";

        string input =
            "{{Example|value=" + link + "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(link));
    }

    [TestCase("[[Article|<!-- ]]|a=b -->Display]]")]
    [TestCase("[[Article|<nowiki>]]|a=b</nowiki>]]")]
    [TestCase("[https://example.org <!-- ] -->Website]")]
    public void Parse_PreservesProtectedMarkupInsideLinks(
    string link)
    {
        string input =
            "{{Example|value=" + link + "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(link));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("Smith"));
    }

    [Test]
    public void Parse_PreservesLinkSourcePositions()
    {
        const string input =
            "Before {{Example" +
            "|first=[[Article|Display text]]" +
            "|second=[https://example.org Website]" +
            "|third=Smith}} After";

        int start = input.IndexOf(
            "{{",
            StringComparison.Ordinal);

        var result = TemplateOccurrenceParser.Parse(
            input,
            start);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Start, Is.EqualTo(start));
        Assert.That(result.Parameters.Count, Is.EqualTo(3));

        Assert.That(
            input.Substring(result.Start, result.Length),
            Is.EqualTo(result.RawText));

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
    }

    [TestCase("{{Example|[[Article}}")]
    [TestCase("{{Example|[[Article]}}")]
    [TestCase("{{Example|Article]]}}")]
    [TestCase("{{Example|[https://example.org Website}}")]
    [TestCase("{{Example|[ordinary text]}}")]
    [TestCase("{{Example|[[[Article]]]}}")]
    [TestCase("{{Example|[[Article|{{Nested]]}}}}")]
    [TestCase("{{Example|[[Article|<!-- unclosed]]}}")]
    [TestCase("{{Example|[https://example.org?a=b Website]}}")]
    [TestCase("{{Example|[https://example.org A|B]}}")]
    [TestCase("{{Example|value=[https://example.org?a=b Website]}}")]
    public void Parse_RejectsMalformedOrAmbiguousLinks(
    string input)
    {
        Assert.That(
            TemplateOccurrenceParser.Parse(input),
            Is.Null);
    }

    [TestCase("<ref>Source</ref>")]
    [TestCase("<ref name=\"Smith\">Source</ref>")]
    [TestCase("<ref name='Smith'/>")]
    [TestCase("<ref name=Smith />")]
    [TestCase("<REF>Source</REF>")]
    [TestCase("<ref group=\"note\" name=\"Smith\">Source</ref>")]
    [TestCase("<ref name=\"Smith\" details=\"p. 25\" />")]
    [TestCase("<ref follow=\"Smith\">Additional text</ref>")]
    [TestCase("<ref dir=\"rtl\">Source</ref>")]
    [TestCase("<ref custom=\"a|b=c\">Source</ref>")]
    public void Parse_PreservesEmbeddedReferences(
    string reference)
    {
        string input =
            "{{Example|value=" +
            reference +
            "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo(input));
        Assert.That(result.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(reference));

        Assert.That(
            result.Parameters[1].Name,
            Is.EqualTo("next"));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("Smith"));
    }

    [TestCase("<ref>name=value|additional text</ref>")]
    [TestCase("<ref>{{cite book|title=Book|year=2020}}</ref>")]
    [TestCase("<ref>[[Article|Display text]]</ref>")]
    [TestCase("<ref>[https://example.org?a=b Source]</ref>")]
    [TestCase("<ref>Literal }} and | characters</ref>")]
    [TestCase("<ref>Text <!-- </ref> --> More text</ref>")]
    [TestCase("<ref><nowiki></ref>|a=b</nowiki></ref>")]
    public void Parse_PreservesDelimitersInsideReferences(
    string reference)
    {
        string input =
            "{{Example|" + reference + "|second}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        var parameter = result.Parameters[0];

        Assert.That(parameter.IsPositional, Is.True);
        Assert.That(parameter.RawName, Is.Null);

        Assert.That(
            parameter.RawValue,
            Is.EqualTo(reference));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("second"));
    }

    [Test]
    public void Parse_PreservesMultipleEmbeddedReferences()
    {
        const string references =
            "<ref name=\"Smith\">First source</ref>" +
            "<ref name=\"Jones\">Second source</ref>" +
            "<ref name=\"Smith\" details=\"p. 25\" />";

        string input =
            "{{Example|refs=" + references + "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(references));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("Smith"));
    }

    [Test]
    public void Parse_PreservesReferenceInsideNestedTemplate()
    {
        const string nested =
            "{{Nested|value=<ref>Source</ref>}}";

        string input =
            "{{Outer|value=" + nested + "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(nested));
    }

    [Test]
    public void Parse_PreservesReferenceInsideTemplateArgument()
    {
        const string argument =
            "{{{source|<ref>Default source</ref>}}}";

        string input =
            "{{Example|value=" + argument + "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(argument));
    }

    [Test]
    public void Parse_PreservesReferenceInsideFileCaption()
    {
        const string link =
            "[[File:Example.jpg|thumb|" +
            "Caption<ref>Source</ref>]]";

        string input =
            "{{Example|image=" + link + "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(link));
    }

    [TestCase("<references/>")]
    [TestCase("<references />")]
    [TestCase("<references group=\"note\" />")]
    [TestCase("<references></references>")]
    [TestCase("<references><ref name=\"Smith\">Source</ref></references>")]
    [TestCase("<references group=\"note\"><ref name=\"Smith\">Source</ref></references>")]
    public void Parse_PreservesEmbeddedReferenceLists(
    string referenceList)
    {
        string input =
            "{{Example|value=" +
            referenceList +
            "|next=Smith}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.RawText, Is.EqualTo(input));
        Assert.That(result.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(referenceList));

        Assert.That(
            result.Parameters[1].RawValue,
            Is.EqualTo("Smith"));
    }

    [Test]
    public void Parse_PreservesTemplateBasedReferenceList()
    {
        const string references =
            "\n" +
            "<ref name=\"Smith\">" +
            "{{cite book|title=Example Book|year=2020}}" +
            "</ref>\n" +
            "<ref name=\"Jones\">" +
            "{{cite web|title=Example Website|" +
            "url=https://example.org?a=b}}" +
            "</ref>\n";

        string input =
            "{{Reflist\n" +
            "|group=note\n" +
            "|refs=" + references +
            "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Name, Is.EqualTo("Reflist"));
        Assert.That(result.RawText, Is.EqualTo(input));
        Assert.That(result.Parameters.Count, Is.EqualTo(2));

        var group = result.Parameters[0];
        var refs = result.Parameters[1];

        Assert.That(group.Name, Is.EqualTo("group"));
        Assert.That(group.RawValue, Is.EqualTo("note\n"));

        Assert.That(refs.Name, Is.EqualTo("refs"));
        Assert.That(refs.RawValue, Is.EqualTo(references));
    }

    [Test]
    public void Parse_PreservesSubReferenceMarkup()
    {
        const string references =
            "<ref name=\"Smith\">Main source</ref>" +
            "<ref name=\"Smith\" details=\"p. 25\" />" +
            "<ref name=\"Smith\" details=\"p. 42\" />";

        string input =
            "{{Reflist|refs=" + references + "}}";

        var result = TemplateOccurrenceParser.Parse(input);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            result.Parameters[0].Name,
            Is.EqualTo("refs"));

        Assert.That(
            result.Parameters[0].RawValue,
            Is.EqualTo(references));
    }

    [Test]
    public void Parse_PreservesEmbeddedReferenceSourcePositions()
    {
        const string input =
            "Before {{Reflist" +
            "|group=note" +
            "|refs=<ref name=\"Smith\">" +
            "{{cite book|title=Book}}" +
            "</ref>" +
            "|colwidth=30em}} After";

        int start = input.IndexOf(
            "{{",
            StringComparison.Ordinal);

        var result = TemplateOccurrenceParser.Parse(
            input,
            start);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Start, Is.EqualTo(start));
        Assert.That(result.Parameters.Count, Is.EqualTo(3));

        Assert.That(
            input.Substring(result.Start, result.Length),
            Is.EqualTo(result.RawText));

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
    }

    [TestCase("{{Example|<ref>Unclosed}}")]
    [TestCase("{{Example|<ref name=\"Smith>Source</ref>}}")]
    [TestCase("{{Example|<ref name=>Source</ref>}}")]
    [TestCase("{{Example|</ref>}}")]
    [TestCase("{{Example|<ref><ref>Nested</ref></ref>}}")]
    [TestCase("{{Example|<references>Unclosed}}")]
    [TestCase("{{Example|</references>}}")]
    [TestCase("{{Example|<references><ref>Unclosed</references>}}")]
    [TestCase("{{Example|<references><references/></references>}}")]
    [TestCase("{{Example|<refexample>Source</refexample>}}")]
    [TestCase("{{Example|<span>Source</span>}}")]
    [TestCase("{{Example|<math>x=y</math>}}")]
    public void Parse_RejectsMalformedOrUnsupportedReferences(
    string input)
    {
        Assert.That(
            TemplateOccurrenceParser.Parse(input),
            Is.Null);
    }
}