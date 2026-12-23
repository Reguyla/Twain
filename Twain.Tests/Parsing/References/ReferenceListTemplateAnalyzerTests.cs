using NUnit.Framework;
using Twain.Core.Parse.References;
using Twain.Core.Parse.Templates;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ReferenceListTemplateAnalyzerTests
{
    [TestCase("{{Reflist}}")]
    [TestCase("{{reflist}}")]
    [TestCase("{{Template:Reflist}}")]
    [TestCase("{{template:reflist}}")]
    [TestCase("{{ Reflist }}")]
    [TestCase("{{Ref<!-- comment -->list}}")]
    public void Analyze_RecognizesReferenceListTemplates(
        string input)
    {
        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.HasReferenceLists, Is.True);
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.NameResolution.NormalizedName,
            Is.EqualTo("Reflist"));

        Assert.That(
            referenceList.Occurrence.RawText,
            Is.EqualTo(input));
    }

    [TestCase("")]
    [TestCase("Article text")]
    [TestCase("{{Stub}}")]
    [TestCase("{{cite book|title=Example}}")]
    [TestCase("{{REFLIST}}")]
    [TestCase("{{References}}")]
    [TestCase("{{Reflist example}}")]
    public void Analyze_IgnoresUnrecognizedTemplates(
        string input)
    {
        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.HasReferenceLists, Is.False);
        Assert.That(result.ReferenceLists, Is.Empty);
    }

    [Test]
    public void Analyze_RecognizesEmptyReferenceList()
    {
        var result =
            ReferenceListTemplateAnalyzer.Analyze(
                "{{Reflist}}");

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.HasReferencesParameter,
            Is.False);

        Assert.That(
            referenceList.HasGroupParameter,
            Is.False);

        Assert.That(
            referenceList.HasReferenceContent,
            Is.False);

        Assert.That(referenceList.RawGroup, Is.Null);
        Assert.That(referenceList.RawReferences, Is.Null);
    }

    [Test]
    public void Analyze_PreservesReferenceContent()
    {
        const string references =
            "<ref name=\"Smith\">" +
            "{{cite book|title=Example}}" +
            "</ref>";

        string input =
            "{{Reflist|refs=" + references + "}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.HasReferencesParameter,
            Is.True);

        Assert.That(
            referenceList.HasReferenceContent,
            Is.True);

        Assert.That(
            referenceList.RawReferences,
            Is.EqualTo(references));
    }

    [TestCase("note")]
    [TestCase("lower-alpha")]
    [TestCase("Note")]
    [TestCase(" note ")]
    [TestCase("")]
    public void Analyze_PreservesRawGroup(string group)
    {
        string input =
            "{{Reflist|group=" + group + "}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.HasGroupParameter,
            Is.True);

        Assert.That(
            referenceList.RawGroup,
            Is.EqualTo(group));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\n")]
    public void Analyze_RecognizesEmptyReferenceContent(
        string content)
    {
        string input =
            "{{Reflist|refs=" + content + "}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.HasReferencesParameter,
            Is.True);

        Assert.That(
            referenceList.HasReferenceContent,
            Is.False);

        Assert.That(
            referenceList.RawReferences,
            Is.EqualTo(content));
    }

    [Test]
    public void Analyze_RecognizesGroupedReferenceList()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.RawGroup,
            Is.EqualTo("note"));

        Assert.That(
            referenceList.RawReferences,
            Is.EqualTo(
                "<ref name=\"Smith\">Source</ref>"));

        Assert.That(
            referenceList.HasAmbiguousParameters,
            Is.False);
    }

    [Test]
    public void Analyze_RecognizesDuplicateGroupParameters()
    {
        const string input =
            "{{Reflist|group=note|group=other}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.HasDuplicateGroupParameters,
            Is.True);

        Assert.That(
            referenceList.HasAmbiguousParameters,
            Is.True);

        Assert.That(
            result.HasAmbiguousReferenceLists,
            Is.True);

        Assert.That(
            referenceList.GroupParameters.Count,
            Is.EqualTo(2));

        Assert.That(referenceList.GroupParameter, Is.Null);
        Assert.That(referenceList.RawGroup, Is.Null);
    }

    [Test]
    public void Analyze_RecognizesDuplicateReferencesParameters()
    {
        const string input =
            "{{Reflist|refs=<ref>First</ref>" +
            "|refs=<ref>Second</ref>}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.HasDuplicateReferencesParameters,
            Is.True);

        Assert.That(
            referenceList.HasAmbiguousParameters,
            Is.True);

        Assert.That(
            referenceList.ReferencesParameters.Count,
            Is.EqualTo(2));

        Assert.That(
            referenceList.ReferencesParameter,
            Is.Null);

        Assert.That(
            referenceList.RawReferences,
            Is.Null);
    }

    [Test]
    public void Analyze_UsesCaseSensitiveParameterNames()
    {
        const string input =
            "{{Reflist|GROUP=note|REFS=Source}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.HasGroupParameter,
            Is.False);

        Assert.That(
            referenceList.HasReferencesParameter,
            Is.False);
    }

    [Test]
    public void Analyze_RecognizesParameterNameWhitespace()
    {
        const string input =
            "{{Reflist| group =note| refs =Source}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.RawGroup,
            Is.EqualTo("note"));

        Assert.That(
            referenceList.RawReferences,
            Is.EqualTo("Source"));
    }

    [Test]
    public void Analyze_PreservesMultipleReferenceLists()
    {
        const string input =
            "{{Reflist}}" +
            "{{Reflist|group=note}}" +
            "{{Reflist|group=other}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(3));

        Assert.That(
            result.ReferenceLists.Select(r => r.RawGroup),
            Is.EqualTo(new string?[]
            {
                null,
                "note",
                "other"
            }));
    }

    [Test]
    public void Analyze_PreservesRepeatedIdenticalReferenceLists()
    {
        const string input =
            "{{Reflist}} Text {{Reflist}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        Assert.That(result.ReferenceLists.Count, Is.EqualTo(2));

        Assert.That(
            result.ReferenceLists[0].Start,
            Is.Not.EqualTo(
                result.ReferenceLists[1].Start));
    }

    [Test]
    public void Analyze_RecognizesNestedReferenceLists()
    {
        const string input =
            "{{Wrapper|value={{Reflist|group=note}}}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));

        var referenceList = result.ReferenceLists[0];

        Assert.That(referenceList.IsNested, Is.True);

        Assert.That(
            referenceList.Discovery.Depth,
            Is.EqualTo(1));

        Assert.That(
            referenceList.RawGroup,
            Is.EqualTo("note"));
    }

    [TestCase("<!-- {{Reflist}} -->")]
    [TestCase("<nowiki>{{Reflist}}</nowiki>")]
    [TestCase("<pre>{{Reflist}}</pre>")]
    [TestCase("<source>{{Reflist}}</source>")]
    [TestCase("<syntaxhighlight>{{Reflist}}</syntaxhighlight>")]
    public void Analyze_IgnoresProtectedReferenceLists(
        string input)
    {
        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.ReferenceLists, Is.Empty);
    }

    [Test]
    public void Analyze_SupportsConfiguredAliases()
    {
        var options = new ReferenceListTemplateOptions
        {
            Definitions = new[]
            {
                new ReferenceListTemplateDefinition("Reflist")
                {
                    Aliases = new[] { "References" }
                }
            }
        };

        var result =
            ReferenceListTemplateAnalyzer.Analyze(
                "{{References|group=note}}",
                options);

        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.Definition.TemplateName,
            Is.EqualTo("Reflist"));

        Assert.That(
            referenceList.NameResolution.NormalizedName,
            Is.EqualTo("References"));

        Assert.That(
            referenceList.RawGroup,
            Is.EqualTo("note"));
    }

    [Test]
    public void Analyze_SupportsLocalizedTemplates()
    {
        var options = new ReferenceListTemplateOptions
        {
            NameResolutionOptions =
                new TemplateNameResolutionOptions
                {
                    TemplateNamespaceAliases =
                        new[] { "Template", "Vorlage" }
                },

            Definitions = new[]
            {
                new ReferenceListTemplateDefinition(
                    "Beispiel")
                {
                    ReferencesParameterName = "quellen",
                    GroupParameterName = "gruppe"
                }
            }
        };

        const string input =
            "{{Vorlage:beispiel|gruppe=note|" +
            "quellen=<ref>Source</ref>}}";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(
                input,
                options);

        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.RawGroup,
            Is.EqualTo("note"));

        Assert.That(
            referenceList.RawReferences,
            Is.EqualTo("<ref>Source</ref>"));
    }

    [Test]
    public void Analyze_SupportsDifferentTemplateCapabilities()
    {
        var options = new ReferenceListTemplateOptions
        {
            Definitions = new[]
            {
                new ReferenceListTemplateDefinition(
                    "Simple references")
                {
                    ReferencesParameterName = null,
                    GroupParameterName = null
                }
            }
        };

        var result =
            ReferenceListTemplateAnalyzer.Analyze(
                "{{Simple references|refs=Source|group=note}}",
                options);

        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            referenceList.HasReferencesParameter,
            Is.False);

        Assert.That(
            referenceList.HasGroupParameter,
            Is.False);
    }

    [Test]
    public void Analyze_SupportsEmptyConfiguration()
    {
        var options = new ReferenceListTemplateOptions
        {
            Definitions =
                Array.Empty<ReferenceListTemplateDefinition>()
        };

        var result =
            ReferenceListTemplateAnalyzer.Analyze(
                "{{Reflist}}",
                options);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.ReferenceLists, Is.Empty);
    }

    [Test]
    public void Analyze_RejectsConflictingDefinitions()
    {
        var options = new ReferenceListTemplateOptions
        {
            Definitions = new[]
            {
                new ReferenceListTemplateDefinition("Reflist"),
                new ReferenceListTemplateDefinition("reflist")
            }
        };

        Assert.Throws<ArgumentException>(
            () => ReferenceListTemplateAnalyzer.Analyze(
                "{{Reflist}}",
                options));
    }

    [Test]
    public void Analyze_RejectsConflictingAliases()
    {
        var options = new ReferenceListTemplateOptions
        {
            Definitions = new[]
            {
                new ReferenceListTemplateDefinition("Reflist")
                {
                    Aliases = new[] { "References" }
                },

                new ReferenceListTemplateDefinition("References")
            }
        };

        Assert.Throws<ArgumentException>(
            () => ReferenceListTemplateAnalyzer.Analyze(
                "{{Reflist}}",
                options));
    }

    [Test]
    public void Analyze_AllowsEquivalentAliasesWithinDefinition()
    {
        var options = new ReferenceListTemplateOptions
        {
            Definitions = new[]
            {
                new ReferenceListTemplateDefinition("Reflist")
                {
                    Aliases = new[]
                    {
                        "reflist",
                        "Template:Reflist"
                    }
                }
            }
        };

        var result =
            ReferenceListTemplateAnalyzer.Analyze(
                "{{Reflist}}",
                options);

        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));
    }

    [TestCase("")]
    [TestCase("#if:Example")]
    [TestCase("{{Dynamic}}")]
    public void Analyze_RejectsInvalidConfiguredNames(
        string name)
    {
        var options = new ReferenceListTemplateOptions
        {
            Definitions = new[]
            {
                new ReferenceListTemplateDefinition(name)
            }
        };

        Assert.Throws<ArgumentException>(
            () => ReferenceListTemplateAnalyzer.Analyze(
                "{{Reflist}}",
                options));
    }

    [Test]
    public void Analyze_PreservesAbsoluteSourcePositions()
    {
        const string input =
            "Introduction\n" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}" +
            "\nArticle text";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        var referenceList = result.ReferenceLists[0];

        Assert.That(
            input.Substring(
                referenceList.Start,
                referenceList.Occurrence.Length),
            Is.EqualTo(referenceList.Occurrence.RawText));

        var references = referenceList.ReferencesParameter!;

        Assert.That(
            input.Substring(
                references.ValueStart,
                references.ValueLength),
            Is.EqualTo(referenceList.RawReferences));

        var group = referenceList.GroupParameter!;

        Assert.That(
            input.Substring(
                group.ValueStart,
                group.ValueLength),
            Is.EqualTo(referenceList.RawGroup));
    }

    [Test]
    public void Analyze_PreservesResultsFromIncompleteScan()
    {
        const string input =
            "{{Reflist|group=note}} {{Unclosed";

        var result =
            ReferenceListTemplateAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));

        Assert.That(
            result.ReferenceLists[0].RawGroup,
            Is.EqualTo("note"));
    }

    [Test]
    public void Analyze_SupportsExistingTemplateScan()
    {
        var scan = ArticleTemplateScanner.Scan(
            "{{Reflist|group=note}}",
            includeNestedTemplates: true);

        var result =
            ReferenceListTemplateAnalyzer.Analyze(scan);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.SourceScan, Is.SameAs(scan));
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));
    }

    [Test]
    public void Analyze_DoesNotTreatTopLevelScanAsComplete()
    {
        var scan = ArticleTemplateScanner.Scan(
            "{{Reflist}}");

        var result =
            ReferenceListTemplateAnalyzer.Analyze(scan);

        Assert.That(scan.IsComplete, Is.True);
        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.ReferenceLists.Count, Is.EqualTo(1));
    }

    [Test]
    public void Analyze_RejectsNullText()
    {
        Assert.Throws<ArgumentNullException>(
            () => ReferenceListTemplateAnalyzer.Analyze(
                (string)null!));
    }

    [Test]
    public void Analyze_RejectsNullScan()
    {
        Assert.Throws<ArgumentNullException>(
            () => ReferenceListTemplateAnalyzer.Analyze(
                (ArticleTemplateScanResult)null!));
    }
}