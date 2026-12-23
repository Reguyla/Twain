using NUnit.Framework;
using Twain.Core.Parse.Templates;

namespace Twain.Tests.Parsing.Templates;

[TestFixture]
public class ArticleTemplateScannerTests
{
    [TestCase("")]
    [TestCase("Plain article text.")]
    [TestCase("Text containing {single braces}.")]
    public void Scan_RecognizesTextWithoutTemplates(
        string input)
    {
        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.HasTemplates, Is.False);
        Assert.That(result.Templates, Is.Empty);
        Assert.That(result.StoppedAt, Is.Null);
    }

    [Test]
    public void Scan_DiscoversSingleTemplate()
    {
        const string input =
            "Before {{Example|name=Smith}} After";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.HasTemplates, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(1));

        var template = result.Templates[0];

        Assert.That(template.Name, Is.EqualTo("Example"));

        Assert.That(
            template.RawText,
            Is.EqualTo("{{Example|name=Smith}}"));

        Assert.That(
            template.Parameters[0].RawValue,
            Is.EqualTo("Smith"));
    }

    [Test]
    public void Scan_DiscoversMultipleTemplatesInSourceOrder()
    {
        const string input =
            "{{First}} Text {{Second|value=Smith}} " +
            "{{Third}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(3));

        Assert.That(
            result.Templates.Select(t => t.Name),
            Is.EqualTo(new[]
            {
                "First",
                "Second",
                "Third"
            }));
    }

    [Test]
    public void Scan_PreservesRepeatedIdenticalTemplates()
    {
        const string input =
            "{{Example}} Text {{Example}} {{Example}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(3));

        Assert.That(
            result.Templates.Select(t => t.RawText),
            Is.All.EqualTo("{{Example}}"));

        Assert.That(
            result.Templates.Select(t => t.Start).Distinct().Count(),
            Is.EqualTo(3));
    }

    [Test]
    public void Scan_DiscoversAdjacentTemplates()
    {
        const string input =
            "{{First}}{{Second}}{{Third}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(3));

        Assert.That(
            result.Templates[0].End,
            Is.EqualTo(result.Templates[1].Start));

        Assert.That(
            result.Templates[1].End,
            Is.EqualTo(result.Templates[2].Start));
    }

    [Test]
    public void Scan_PreservesAbsoluteSourcePositions()
    {
        const string input =
            "Introduction\n" +
            "{{First|name=Smith}}\n" +
            "Article text\n" +
            "{{Second|year=2020}}\n";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(2));

        foreach (var template in result.Templates)
        {
            Assert.That(
                input.Substring(
                    template.Start,
                    template.Length),
                Is.EqualTo(template.RawText));

            Assert.That(
                input.Substring(
                    template.NameStart,
                    template.NameLength),
                Is.EqualTo(template.RawName));

            foreach (var parameter in template.Parameters)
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
            }
        }
    }

    [Test]
    public void Scan_IgnoresTemplatesInsideComments()
    {
        const string input =
            "{{First}}" +
            "<!-- {{Hidden|name=Smith}} -->" +
            "{{Second}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(2));

        Assert.That(
            result.Templates.Select(t => t.Name),
            Is.EqualTo(new[] { "First", "Second" }));
    }

    [TestCase("nowiki")]
    [TestCase("pre")]
    [TestCase("source")]
    [TestCase("syntaxhighlight")]
    [TestCase("NOWIKI")]
    public void Scan_IgnoresTemplatesInsideProtectedRegions(
        string tagName)
    {
        string input =
            "{{First}}" +
            $"<{tagName}>" +
            "{{Hidden|name=Smith}}" +
            $"</{tagName}>" +
            "{{Second}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(2));

        Assert.That(
            result.Templates.Select(t => t.Name),
            Is.EqualTo(new[] { "First", "Second" }));
    }

    [Test]
    public void Scan_IgnoresProtectedRegionAttributes()
    {
        const string input =
            "<syntaxhighlight lang=\"csharp\">" +
            "{{Hidden}}" +
            "</syntaxhighlight>" +
            "{{Visible}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(1));

        Assert.That(
            result.Templates[0].Name,
            Is.EqualTo("Visible"));
    }

    [Test]
    public void Scan_ContinuesAfterSelfClosingProtectedTag()
    {
        const string input =
            "{{First}}<nowiki />{{Second}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(2));
    }

    [Test]
    public void Scan_PreservesOuterTemplateWithNestedContent()
    {
        const string outer =
            "{{Outer|source={{Inner|name=Smith}}}}";

        string input =
            outer + " Text {{Second}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(2));

        Assert.That(
            result.Templates[0].Name,
            Is.EqualTo("Outer"));

        Assert.That(
            result.Templates[0].RawText,
            Is.EqualTo(outer));

        Assert.That(
            result.Templates[1].Name,
            Is.EqualTo("Second"));
    }

    [Test]
    public void Scan_DiscoversCitationTemplatesInsideReferences()
    {
        const string input =
            "Article text" +
            "<ref>{{cite book|title=Example}}</ref>" +
            " More text" +
            "<ref>{{cite web|title=Website}}</ref>";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(2));

        Assert.That(
            result.Templates.Select(t => t.Name),
            Is.EqualTo(new[] { "cite book", "cite web" }));
    }

    [Test]
    public void Scan_DiscoversTemplateBasedReferenceList()
    {
        const string input =
            "Article text<ref name=\"Smith\" />\n" +
            "== References ==\n" +
            "{{Reflist|refs=" +
            "<ref name=\"Smith\">" +
            "{{cite book|title=Example}}" +
            "</ref>}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(1));

        var template = result.Templates[0];

        Assert.That(template.Name, Is.EqualTo("Reflist"));
        Assert.That(template.Parameters.Count, Is.EqualTo(1));

        Assert.That(
            template.Parameters[0].Name,
            Is.EqualTo("refs"));

        Assert.That(
            template.Parameters[0].RawValue,
            Is.EqualTo(
                "<ref name=\"Smith\">" +
                "{{cite book|title=Example}}" +
                "</ref>"));
    }

    [Test]
    public void Scan_PreservesGroupedReferenceListTemplate()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(1));

        var template = result.Templates[0];

        Assert.That(template.Parameters.Count, Is.EqualTo(2));

        Assert.That(
            template.GetNamedParameters("group")[0].RawValue,
            Is.EqualTo("note"));

        Assert.That(
            template.GetNamedParameters("refs")[0].RawValue,
            Is.EqualTo(
                "<ref name=\"Smith\">Source</ref>"));
    }

    [TestCase("{{Unclosed")]
    [TestCase("{{Example|value={{Unclosed}}")]
    [TestCase("{{Example|value=<ref>Unclosed}}")]
    [TestCase("{{Example|value=[[Unclosed}}")]
    [TestCase("{{{argument}}}")]
    [TestCase("{{{{Ambiguous}}}}")]
    [TestCase("<!-- Unclosed comment")]
    [TestCase("<nowiki>Unclosed region")]
    [TestCase("<pre>Unclosed region")]
    [TestCase("<source>Unclosed region")]
    [TestCase("<syntaxhighlight>Unclosed region")]
    public void Scan_ReportsIncompleteStructures(
        string malformed)
    {
        const string prefix =
            "{{First}} Article text ";

        string input = prefix + malformed;

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.False);

        Assert.That(
            result.StoppedAt,
            Is.EqualTo(prefix.Length));

        Assert.That(result.Templates.Count, Is.EqualTo(1));

        Assert.That(
            result.Templates[0].Name,
            Is.EqualTo("First"));
    }

    [Test]
    public void Scan_DoesNotContinueBeyondIncompleteStructure()
    {
        const string input =
            "{{First}}" +
            "<nowiki>" +
            "{{Hidden}}" +
            "{{Another}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.Templates.Count, Is.EqualTo(1));

        Assert.That(
            result.Templates[0].Name,
            Is.EqualTo("First"));
    }

    [Test]
    public void Scan_RejectsNullInput()
    {
        Assert.Throws<ArgumentNullException>(
            () => ArticleTemplateScanner.Scan(null!));
    }

    [Test]
    public void Scan_NestedDiscoveryIsOptional()
    {
        const string input =
            "{{Outer|value={{Inner}}}}";

        var result = ArticleTemplateScanner.Scan(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.IncludesNestedTemplates, Is.False);
        Assert.That(result.Templates.Count, Is.EqualTo(1));
        Assert.That(result.Discoveries.Count, Is.EqualTo(1));

        Assert.That(
            result.Discoveries[0].IsTopLevel,
            Is.True);
    }

    [Test]
    public void Scan_DiscoversNestedTemplates()
    {
        const string input =
            "{{Outer|value={{Inner|name=Smith}}}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.IncludesNestedTemplates, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(2));
        Assert.That(result.Discoveries.Count, Is.EqualTo(2));

        var outer = result.Discoveries[0];
        var inner = result.Discoveries[1];

        Assert.That(outer.Occurrence.Name, Is.EqualTo("Outer"));
        Assert.That(outer.Depth, Is.Zero);
        Assert.That(outer.IsTopLevel, Is.True);
        Assert.That(outer.ParentTemplateStart, Is.Null);

        Assert.That(inner.Occurrence.Name, Is.EqualTo("Inner"));
        Assert.That(inner.Depth, Is.EqualTo(1));
        Assert.That(inner.IsNested, Is.True);

        Assert.That(
            inner.ParentTemplateStart,
            Is.EqualTo(outer.Start));
    }

    [Test]
    public void Scan_DiscoversMultipleNestingLevels()
    {
        const string input =
            "{{First|value={{Second|value={{Third}}}}}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Discoveries.Count, Is.EqualTo(3));

        Assert.That(
            result.Discoveries.Select(d => d.Depth),
            Is.EqualTo(new[] { 0, 1, 2 }));

        Assert.That(
            result.Discoveries.Select(d => d.Occurrence.Name),
            Is.EqualTo(new[] { "First", "Second", "Third" }));

        Assert.That(
            result.Discoveries[1].ParentTemplateStart,
            Is.EqualTo(result.Discoveries[0].Start));

        Assert.That(
            result.Discoveries[2].ParentTemplateStart,
            Is.EqualTo(result.Discoveries[1].Start));
    }

    [Test]
    public void Scan_DiscoversSiblingTemplates()
    {
        const string input =
            "{{Outer|first={{First}}|second={{Second}}}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Discoveries.Count, Is.EqualTo(3));

        var outer = result.Templates[0];
        var children = result.GetChildren(outer);

        Assert.That(children.Count, Is.EqualTo(2));

        Assert.That(
            children.Select(d => d.Occurrence.Name),
            Is.EqualTo(new[] { "First", "Second" }));

        Assert.That(
            children.Select(d => d.Depth),
            Is.All.EqualTo(1));
    }

    [Test]
    public void Scan_ReturnsOnlyImmediateChildren()
    {
        const string input =
            "{{Outer|value={{Middle|value={{Inner}}}}}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);

        var outerChildren =
            result.GetChildren(result.Templates[0]);

        var middleChildren =
            result.GetChildren(result.Templates[1]);

        var innerChildren =
            result.GetChildren(result.Templates[2]);

        Assert.That(outerChildren.Count, Is.EqualTo(1));
        Assert.That(middleChildren.Count, Is.EqualTo(1));
        Assert.That(innerChildren, Is.Empty);

        Assert.That(
            outerChildren[0].Occurrence.Name,
            Is.EqualTo("Middle"));

        Assert.That(
            middleChildren[0].Occurrence.Name,
            Is.EqualTo("Inner"));
    }

    [Test]
    public void Scan_PreservesRepeatedNestedTemplates()
    {
        const string input =
            "{{Outer|first={{Example}}|second={{Example}}}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(3));

        var children = result.GetChildren(result.Templates[0]);

        Assert.That(children.Count, Is.EqualTo(2));

        Assert.That(
            children.Select(d => d.Occurrence.RawText),
            Is.All.EqualTo("{{Example}}"));

        Assert.That(
            children[0].Start,
            Is.Not.EqualTo(children[1].Start));
    }

    [TestCase("{{Outer|value={{Inner}}}}")]
    [TestCase("{{Outer|value=[[Page|{{Inner}}]]}}")]
    [TestCase("{{Outer|value=[https://example.org {{Inner}}]}}")]
    [TestCase("{{Outer|value={{{argument|{{Inner}}}}}}}")]
    [TestCase("{{Outer|value=<ref>{{Inner}}</ref>}}")]
    [TestCase("{{Outer|value=<references><ref>{{Inner}}</ref></references>}}")]
    [TestCase("{{Outer|{{Inner}}=value}}")]
    public void Scan_DiscoversTemplatesInNestedStructures(
    string input)
    {
        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Discoveries.Count, Is.EqualTo(2));

        Assert.That(
            result.Discoveries[1].Occurrence.Name,
            Is.EqualTo("Inner"));

        Assert.That(
            result.Discoveries[1].Depth,
            Is.EqualTo(1));

        Assert.That(
            result.Discoveries[1].ParentTemplateStart,
            Is.EqualTo(result.Discoveries[0].Start));
    }

    [Test]
    public void Scan_DiscoversTemplateWithinDynamicName()
    {
        const string input =
            "{{Prefix{{Inner}}|value=Smith}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(2));

        Assert.That(
            result.Templates[0].RawName,
            Is.EqualTo("Prefix{{Inner}}"));

        Assert.That(
            result.Templates[1].Name,
            Is.EqualTo("Inner"));
    }

    [TestCase("<!-- {{Hidden}} -->")]
    [TestCase("<nowiki>{{Hidden}}</nowiki>")]
    [TestCase("<pre>{{Hidden}}</pre>")]
    [TestCase("<source>{{Hidden}}</source>")]
    [TestCase("<syntaxhighlight>{{Hidden}}</syntaxhighlight>")]
    public void Scan_IgnoresProtectedNestedTemplates(
    string protectedText)
    {
        string input =
            "{{Outer|value=" +
            protectedText +
            "|next={{Visible}}}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(2));

        Assert.That(
            result.Templates.Select(t => t.Name),
            Is.EqualTo(new[] { "Outer", "Visible" }));
    }

    [Test]
    public void Scan_DiscoversCitationTemplatesInReferenceList()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">" +
            "{{cite book|title=Example}}" +
            "</ref>" +
            "<ref name=\"Jones\">" +
            "{{cite web|title=Website}}" +
            "</ref>}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(3));

        Assert.That(
            result.Templates.Select(t => t.Name),
            Is.EqualTo(new[]
            {
            "Reflist",
            "cite book",
            "cite web"
            }));

        var children = result.GetChildren(result.Templates[0]);

        Assert.That(children.Count, Is.EqualTo(2));

        Assert.That(
            children.Select(d => d.Depth),
            Is.All.EqualTo(1));
    }

    [Test]
    public void Scan_DiscoversDeeplyNestedReferenceTemplates()
    {
        const string input =
            "{{Reflist|refs=" +
            "<ref name=\"Smith\">" +
            "{{cite book|author={{Person|Smith}}}}" +
            "</ref>}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(3));

        Assert.That(
            result.Templates.Select(t => t.Name),
            Is.EqualTo(new[]
            {
            "Reflist",
            "cite book",
            "Person"
            }));

        Assert.That(
            result.Discoveries.Select(d => d.Depth),
            Is.EqualTo(new[] { 0, 1, 2 }));
    }

    [Test]
    public void Scan_PreservesNestedAbsoluteSourcePositions()
    {
        const string input =
            "Introduction\n" +
            "{{Outer|source={{Inner|name=Smith}}}}\n" +
            "{{Another}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(3));

        foreach (var template in result.Templates)
        {
            Assert.That(
                input.Substring(
                    template.Start,
                    template.Length),
                Is.EqualTo(template.RawText));

            Assert.That(
                input.Substring(
                    template.NameStart,
                    template.NameLength),
                Is.EqualTo(template.RawName));

            foreach (var parameter in template.Parameters)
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
            }
        }
    }

    [Test]
    public void Scan_ReturnsNestedTemplatesInSourceOrder()
    {
        const string input =
            "{{First}}" +
            "{{Outer|a={{Second}}|b={{Third}}}}" +
            "{{Fourth}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);

        Assert.That(
            result.Templates.Select(t => t.Name),
            Is.EqualTo(new[]
            {
            "First",
            "Outer",
            "Second",
            "Third",
            "Fourth"
            }));

        Assert.That(
            result.Templates.Select(t => t.Start),
            Is.Ordered.Ascending);

        Assert.That(
            result.Discoveries.Select(d => d.Depth),
            Is.EqualTo(new[] { 0, 0, 1, 1, 0 }));
    }

    [Test]
    public void Scan_ReportsUnsupportedNestedTemplateContent()
    {
        const string input =
            "{{First}}" +
            "{{Outer|value=<ref>" +
            "{{Unsupported|value=<span>Text</span>}}" +
            "</ref>}}";

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.False);

        Assert.That(
            result.StoppedAt,
            Is.EqualTo(
                input.IndexOf(
                    "{{Unsupported",
                    StringComparison.Ordinal)));

        Assert.That(result.Templates.Count, Is.EqualTo(2));

        Assert.That(
            result.Templates.Select(t => t.Name),
            Is.EqualTo(new[] { "First", "Outer" }));
    }

    [Test]
    public void Scan_HandlesDeepTemplateNesting()
    {
        const int levels = 100;

        string input =
            string.Concat(
                Enumerable.Repeat("{{Example|value=", levels)) +
            "Smith" +
            new string('}', levels * 2);

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Templates.Count, Is.EqualTo(levels));

        Assert.That(
            result.Discoveries[^1].Depth,
            Is.EqualTo(levels - 1));
    }

    [Test]
    public void Scan_ReportsExcessiveTemplateNesting()
    {
        const int levels = 150;

        string input =
            string.Concat(
                Enumerable.Repeat("{{Example|value=", levels)) +
            "Smith" +
            new string('}', levels * 2);

        var result = ArticleTemplateScanner.Scan(
            input,
            includeNestedTemplates: true);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.StoppedAt, Is.Not.Null);

        Assert.That(
            result.Templates.Count,
            Is.LessThan(levels));
    }
}