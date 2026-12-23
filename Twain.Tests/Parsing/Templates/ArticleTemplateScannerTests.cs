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
}