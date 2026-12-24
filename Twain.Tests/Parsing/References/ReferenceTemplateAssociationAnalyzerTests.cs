using NUnit.Framework;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ReferenceTemplateAssociationAnalyzerTests
{
    [TestCase("")]
    [TestCase("Article text")]
    [TestCase("{{Reflist}}")]
    [TestCase("<references />")]
    public void Analyze_RecognizesNoAssociations(
        string input)
    {
        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.HasAssociations, Is.False);
        Assert.That(result.Associations, Is.Empty);
    }

    [Test]
    public void Analyze_DoesNotAssociateInlineReferences()
    {
        const string input =
            "<ref name=\"Smith\">Source</ref>" +
            "{{Reflist}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);

        Assert.That(
            result.ReferenceScan.References.Count,
            Is.EqualTo(1));

        Assert.That(result.Associations, Is.Empty);

        Assert.That(
            result.GetUnambiguousAssociation(
                result.ReferenceScan.References[0]),
            Is.Null);
    }

    [Test]
    public void Analyze_AssociatesListDefinedReference()
    {
        const string input =
            "{{Reflist|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.HasAssociations, Is.True);
        Assert.That(result.Associations.Count, Is.EqualTo(1));

        var association = result.Associations[0];

        Assert.That(
            association.Reference.RawText,
            Is.EqualTo(
                "<ref name=\"Smith\">Source</ref>"));

        Assert.That(
            association.ReferenceList.Occurrence.Name,
            Is.EqualTo("Reflist"));

        Assert.That(
            association.Parameter.Name,
            Is.EqualTo("refs"));

        Assert.That(
            association.HasAmbiguousParameters,
            Is.False);
    }

    [Test]
    public void Analyze_PreservesOriginalReferenceOccurrence()
    {
        const string input =
            "{{Reflist|refs=<ref>Source</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(
            result.ReferenceScan.References.Count,
            Is.EqualTo(1));

        Assert.That(
            result.Associations[0].Reference,
            Is.SameAs(
                result.ReferenceScan.References[0]));
    }

    [Test]
    public void Analyze_AssociatesMultipleReferences()
    {
        const string input =
            "{{Reflist|refs=" +
            "<ref name=\"Smith\">First</ref>" +
            "<ref name=\"Jones\">Second</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);

        Assert.That(
            result.ReferenceScan.References.Count,
            Is.EqualTo(2));

        Assert.That(
            result.Associations.Count,
            Is.EqualTo(2));

        Assert.That(
            result.Associations[0].ReferenceList,
            Is.SameAs(
                result.Associations[1].ReferenceList));
    }

    [Test]
    public void Analyze_DistinguishesInlineAndListReferences()
    {
        const string input =
            "<ref name=\"Smith\" />" +
            "{{Reflist|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);

        Assert.That(
            result.ReferenceScan.References.Count,
            Is.EqualTo(2));

        Assert.That(result.Associations.Count, Is.EqualTo(1));

        Assert.That(
            result.GetAssociations(
                result.ReferenceScan.References[0]),
            Is.Empty);

        Assert.That(
            result.GetAssociations(
                result.ReferenceScan.References[1]).Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_DistinguishesMultipleReferenceLists()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">First</ref>}}" +
            "{{Reflist|group=other|refs=" +
            "<ref name=\"Smith\">Second</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Associations.Count, Is.EqualTo(2));

        Assert.That(
            result.Associations[0].ReferenceList.RawGroup,
            Is.EqualTo("note"));

        Assert.That(
            result.Associations[1].ReferenceList.RawGroup,
            Is.EqualTo("other"));
    }

    [Test]
    public void Analyze_IgnoresUnrelatedTemplateParameters()
    {
        const string input =
            "{{Reflist|other=<ref>Source</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);

        Assert.That(
            result.ReferenceScan.References.Count,
            Is.EqualTo(1));

        Assert.That(result.Associations, Is.Empty);
    }

    [Test]
    public void Analyze_IgnoresUnrecognizedTemplates()
    {
        const string input =
            "{{Example|refs=<ref>Source</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Associations, Is.Empty);
    }

    [Test]
    public void Analyze_RecognizesSelfClosingReferences()
    {
        const string input =
            "{{Reflist|refs=<ref name=\"Smith\" />}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Associations.Count, Is.EqualTo(1));

        Assert.That(
            result.Associations[0].Reference.IsSelfClosing,
            Is.True);
    }

    [Test]
    public void Analyze_PreservesSubReferenceAttributes()
    {
        const string input =
            "{{Reflist|refs=" +
            "<ref name=\"Smith\" details=\"p. 25\" />}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Associations.Count, Is.EqualTo(1));

        var reference =
            result.Associations[0].Reference;

        Assert.That(
            reference.OpeningTag.Attributes
                .Single(a => a.Name == "details")
                .Value,
            Is.EqualTo("p. 25"));
    }

    [Test]
    public void Analyze_PreservesDuplicateReferencesParameters()
    {
        const string input =
            "{{Reflist|refs=<ref>First</ref>" +
            "|refs=<ref>Second</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Associations.Count, Is.EqualTo(2));

        Assert.That(
            result.Associations.All(
                a => a.HasAmbiguousParameters),
            Is.True);

        foreach (var reference in
                 result.ReferenceScan.References)
        {
            Assert.That(
                result.GetUnambiguousAssociation(reference),
                Is.Null);
        }
    }

    [Test]
    public void Analyze_RecognizesDuplicateGroupAmbiguity()
    {
        const string input =
            "{{Reflist|group=note|group=other|" +
            "refs=<ref>Source</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Associations.Count, Is.EqualTo(1));

        Assert.That(
            result.Associations[0].HasAmbiguousParameters,
            Is.True);

        Assert.That(
            result.GetUnambiguousAssociation(
                result.ReferenceScan.References[0]),
            Is.Null);
    }

    [Test]
    public void Analyze_RecognizesOverlappingTemplateContainers()
    {
        const string input =
            "{{Reflist|refs=" +
            "{{Reflist|refs=<ref>Source</ref>}}}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);

        Assert.That(
            result.ReferenceScan.References.Count,
            Is.EqualTo(1));

        Assert.That(result.Associations.Count, Is.EqualTo(2));

        var reference =
            result.ReferenceScan.References[0];

        Assert.That(
            result.GetAssociations(reference).Count,
            Is.EqualTo(2));

        Assert.That(
            result.GetUnambiguousAssociation(reference),
            Is.Null);
    }

    [Test]
    public void Analyze_RecognizesNativeAndTemplateOverlap()
    {
        const string input =
            "{{Reflist|refs=" +
            "<references>" +
            "<ref>Source</ref>" +
            "</references>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Associations.Count, Is.EqualTo(1));

        var reference =
            result.ReferenceScan.References[0];

        Assert.That(
            result.ReferenceScan.GetContainingReferenceList(
                reference),
            Is.Not.Null);

        Assert.That(
            result.GetUnambiguousAssociation(reference),
            Is.Null);
    }

    [Test]
    public void Analyze_DoesNotAssociateNativeReferenceListAlone()
    {
        const string input =
            "<references>" +
            "<ref name=\"Smith\">Source</ref>" +
            "</references>";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);

        Assert.That(
            result.ReferenceScan.References.Count,
            Is.EqualTo(1));

        Assert.That(result.Associations, Is.Empty);
    }

    [TestCase("<!-- <ref>Hidden</ref> -->")]
    [TestCase("<nowiki><ref>Hidden</ref></nowiki>")]
    [TestCase("<pre><ref>Hidden</ref></pre>")]
    [TestCase("<source><ref>Hidden</ref></source>")]
    [TestCase("<syntaxhighlight><ref>Hidden</ref></syntaxhighlight>")]
    public void Analyze_IgnoresProtectedReferences(
        string protectedText)
    {
        string input =
            "{{Reflist|refs=" +
            protectedText +
            "<ref>Visible</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.True);

        Assert.That(
            result.ReferenceScan.References.Count,
            Is.EqualTo(1));

        Assert.That(result.Associations.Count, Is.EqualTo(1));

        Assert.That(
            result.Associations[0].Reference.Content,
            Is.EqualTo("Visible"));
    }

    [Test]
    public void Analyze_SupportsConfiguredReferenceParameters()
    {
        var options = new ReferenceListTemplateOptions
        {
            Definitions = new[]
            {
                new ReferenceListTemplateDefinition(
                    "Example")
                {
                    ReferencesParameterName = "sources",
                    GroupParameterName = "notes"
                }
            }
        };

        const string input =
            "{{Example|notes=note|" +
            "sources=<ref>Source</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input,
                options);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Associations.Count, Is.EqualTo(1));

        Assert.That(
            result.Associations[0].Parameter.Name,
            Is.EqualTo("sources"));
    }

    [Test]
    public void Analyze_PreservesAbsoluteSourcePositions()
    {
        const string input =
            "Introduction\n" +
            "{{Reflist|refs=" +
            "<ref name=\"Smith\">Source</ref>}}" +
            "\nArticle text";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        var association = result.Associations[0];

        Assert.That(
            input.Substring(
                association.Start,
                association.Reference.Length),
            Is.EqualTo(
                association.Reference.RawText));

        Assert.That(
            association.Start,
            Is.GreaterThanOrEqualTo(
                association.Parameter.ValueStart));

        Assert.That(
            association.End,
            Is.LessThanOrEqualTo(
                association.Parameter.ValueEnd));
    }

    [Test]
    public void Analyze_ReturnsUnambiguousAssociation()
    {
        const string input =
            "{{Reflist|refs=<ref>Source</ref>}}";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        var association =
            result.GetUnambiguousAssociation(
                result.ReferenceScan.References[0]);

        Assert.That(association, Is.Not.Null);

        Assert.That(
            association,
            Is.SameAs(result.Associations[0]));
    }

    [Test]
    public void Analyze_PreservesAssociationsFromIncompleteTemplateScan()
    {
        const string input =
            "{{Reflist|refs=<ref>Source</ref>}}" +
            "{{Unclosed";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.ReferenceScan.IsComplete, Is.True);
        Assert.That(result.TemplateAnalysis.IsComplete, Is.False);

        Assert.That(result.Associations.Count, Is.EqualTo(1));

        Assert.That(
            result.GetUnambiguousAssociation(
                result.ReferenceScan.References[0]),
            Is.Null);
    }

    [Test]
    public void Analyze_PreservesAssociationsFromIncompleteReferenceScan()
    {
        const string input =
            "{{Reflist|refs=<ref>Source</ref>}}" +
            "<ref>Unclosed";

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.ReferenceScan.IsComplete, Is.False);

        Assert.That(result.Associations.Count, Is.EqualTo(1));

        Assert.That(
            result.GetUnambiguousAssociation(
                result.ReferenceScan.References[0]),
            Is.Null);
    }

    [Test]
    public void Analyze_SupportsExistingScanResults()
    {
        const string input =
            "{{Reflist|refs=<ref>Source</ref>}}";

        var referenceScan =
            ArticleReferenceScanner.Scan(input);

        var templateAnalysis =
            ReferenceListTemplateAnalyzer.Analyze(input);

        var result =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                referenceScan,
                templateAnalysis);

        Assert.That(result.IsComplete, Is.True);

        Assert.That(
            result.ReferenceScan,
            Is.SameAs(referenceScan));

        Assert.That(
            result.TemplateAnalysis,
            Is.SameAs(templateAnalysis));

        Assert.That(result.Associations.Count, Is.EqualTo(1));
    }

    [Test]
    public void Analyze_RejectsNullText()
    {
        Assert.Throws<ArgumentNullException>(
            () => ReferenceTemplateAssociationAnalyzer.Analyze(
                (string)null!));
    }

    [Test]
    public void Analyze_RejectsNullReferenceScan()
    {
        var templateAnalysis =
            ReferenceListTemplateAnalyzer.Analyze("");

        Assert.Throws<ArgumentNullException>(
            () => ReferenceTemplateAssociationAnalyzer.Analyze(
                null!,
                templateAnalysis));
    }

    [Test]
    public void Analyze_RejectsNullTemplateAnalysis()
    {
        var referenceScan =
            ArticleReferenceScanner.Scan("");

        Assert.Throws<ArgumentNullException>(
            () => ReferenceTemplateAssociationAnalyzer.Analyze(
                referenceScan,
                null!));
    }
}