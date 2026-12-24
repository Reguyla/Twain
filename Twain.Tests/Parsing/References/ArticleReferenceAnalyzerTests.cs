using NUnit.Framework;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ArticleReferenceAnalyzerTests
{
    [Test]
    public void Analyze_IdentifiesKnownAttributes()
    {
        const string input =
            @"<ref details=""p. 25"" group=""note"" " +
            @"name=""Smith"" dir=""rtl"" custom=""value""/>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.References.Count, Is.EqualTo(1));

        var reference = result.References[0];

        Assert.That(reference.Name, Is.EqualTo("Smith"));
        Assert.That(reference.ExplicitGroup, Is.EqualTo("note"));
        Assert.That(reference.Details, Is.EqualTo("p. 25"));
        Assert.That(reference.Direction, Is.EqualTo("rtl"));
        Assert.That(reference.IsSelfClosing, Is.True);

        Assert.That(reference.HasUnknownAttributes, Is.True);
        Assert.That(reference.UnknownAttributes.Count, Is.EqualTo(1));
        Assert.That(reference.UnknownAttributes[0].Name, Is.EqualTo("custom"));
    }

    [Test]
    public void Analyze_IdentifiesReferenceContinuation()
    {
        const string input =
            @"<ref follow=""Smith"">Continued source</ref>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(result.References.Count, Is.EqualTo(1));
        Assert.That(result.References[0].Follow, Is.EqualTo("Smith"));
        Assert.That(result.References[0].Name, Is.Null);
    }

    [Test]
    public void Analyze_IdentifiesDuplicateAttributes()
    {
        const string input =
            @"<ref name=""First"" name=""Second""/>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        var reference = result.References[0];

        Assert.That(reference.HasDuplicateAttributes, Is.True);
        Assert.That(reference.DuplicateAttributeNames, Does.Contain("name"));
        Assert.That(reference.Name, Is.Null);
        Assert.That(reference.Occurrence.OpeningTag.Attributes.Count,
            Is.EqualTo(2));
    }

    [Test]
    public void Analyze_PreservesIncompleteScanStatus()
    {
        const string input =
            "<ref>Valid source</ref><ref>Unclosed reference";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.References.Count, Is.EqualTo(1));
    }

    [Test]
    public void TryGetReservedReferenceNames_IncludesComplexReferences()
    {
        const string input =
            @"<ref details=""p. 25"" name=""Smith 2020""/>" +
            @"<ref custom=""value"" name=""CustomSource""/>" +
            @"<ref name=""First"" name=""Second""/>" +
            @"<ref follow=""ContinuedSource"">Continued text</ref>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        bool success = result.TryGetReservedReferenceNames(out var names);

        Assert.That(success, Is.True);
        Assert.That(names, Is.Not.Null);

        Assert.That(names!.Contains("Smith 2020"), Is.True);
        Assert.That(names.Contains("CustomSource"), Is.True);
        Assert.That(names.Contains("First"), Is.True);
        Assert.That(names.Contains("Second"), Is.True);
        Assert.That(names.Contains("ContinuedSource"), Is.True);
    }

    [Test]
    public void TryGetReservedReferenceNames_IsCaseInsensitive()
    {
        const string input = @"<ref name=""Smith""/>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(
            result.TryGetReservedReferenceNames(out var names),
            Is.True);

        Assert.That(names!.Contains("smith"), Is.True);
        Assert.That(names.Contains("SMITH"), Is.True);
    }

    [Test]
    public void TryGetReservedReferenceNames_RejectsIncompleteScan()
    {
        const string input =
            @"<ref name=""Smith""/>" +
            "<ref>Unclosed reference";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        bool success = result.TryGetReservedReferenceNames(out var names);

        Assert.That(success, Is.False);
        Assert.That(names, Is.Null);
    }

    [TestCase("<ref>Source</ref>", null)]
    [TestCase("<ref group=\"note\">Source</ref>", "note")]
    [TestCase("<ref GROUP=\"note\">Source</ref>", "note")]
    [TestCase("<ref group=\"Note\">Source</ref>", "Note")]
    public void Analyze_ResolvesInlineReferenceGroups(
    string input,
    string? expectedGroup)
    {
        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);

        var reference = result.References[0];

        Assert.That(reference.ExplicitGroup, Is.EqualTo(expectedGroup));
        Assert.That(reference.EffectiveGroup, Is.EqualTo(expectedGroup));
        Assert.That(reference.InheritedGroup, Is.Null);
        Assert.That(reference.IsListContained, Is.False);
        Assert.That(reference.IsGroupInherited, Is.False);
        Assert.That(reference.HasAmbiguousGroup, Is.False);
        Assert.That(reference.ContainingReferenceList, Is.Null);
    }

    [TestCase("group")]
    [TestCase("GROUP")]
    [TestCase("Group")]
    public void Analyze_InheritsReferenceListGroup(
    string attributeName)
    {
        string input =
            $"<references {attributeName}=\"note\">" +
            @"<ref name=""Smith"">Example Note</ref>" +
            "</references>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);

        var reference = result.References[0];

        Assert.That(reference.ExplicitGroup, Is.Null);
        Assert.That(reference.InheritedGroup, Is.EqualTo("note"));
        Assert.That(reference.EffectiveGroup, Is.EqualTo("note"));
        Assert.That(reference.IsListContained, Is.True);
        Assert.That(reference.IsGroupInherited, Is.True);
        Assert.That(reference.HasAmbiguousGroup, Is.False);

        Assert.That(
            reference.ContainingReferenceList,
            Is.SameAs(result.ScanResult.ReferenceLists[0]));
    }

    [Test]
    public void Analyze_RecognizesDefaultReferenceListGroup()
    {
        const string input =
            "<references>" +
            @"<ref name=""Smith"">Example Book</ref>" +
            "</references>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        var reference = result.References[0];

        Assert.That(reference.IsListContained, Is.True);
        Assert.That(reference.ExplicitGroup, Is.Null);
        Assert.That(reference.InheritedGroup, Is.Null);
        Assert.That(reference.EffectiveGroup, Is.Null);
        Assert.That(reference.IsGroupInherited, Is.False);
        Assert.That(reference.HasAmbiguousGroup, Is.False);
    }

    [Test]
    public void Analyze_RecognizesMatchingReferenceGroups()
    {
        const string input =
            @"<references group=""note"">" +
            @"<ref name=""Smith"" group=""note"">Example Note</ref>" +
            "</references>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        var reference = result.References[0];

        Assert.That(reference.ExplicitGroup, Is.EqualTo("note"));
        Assert.That(reference.InheritedGroup, Is.EqualTo("note"));
        Assert.That(reference.EffectiveGroup, Is.EqualTo("note"));
        Assert.That(reference.IsListContained, Is.True);
        Assert.That(reference.IsGroupInherited, Is.False);
        Assert.That(reference.HasAmbiguousGroup, Is.False);
    }

    [TestCase("note", "other")]
    [TestCase("note", "Note")]
    [TestCase("note", "")]
    public void Analyze_IdentifiesConflictingReferenceGroups(
    string inheritedGroup,
    string explicitGroup)
    {
        string input =
            $"<references group=\"{inheritedGroup}\">" +
            $"<ref name=\"Smith\" group=\"{explicitGroup}\">" +
            "Example Note</ref></references>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        var reference = result.References[0];

        Assert.That(reference.ExplicitGroup, Is.EqualTo(explicitGroup));
        Assert.That(reference.InheritedGroup, Is.EqualTo(inheritedGroup));
        Assert.That(reference.EffectiveGroup, Is.Null);
        Assert.That(reference.HasAmbiguousGroup, Is.True);
        Assert.That(reference.IsGroupInherited, Is.False);
        Assert.That(reference.IsListContained, Is.True);
    }

    [Test]
    public void Analyze_IdentifiesGroupConflictWithDefaultList()
    {
        const string input =
            "<references>" +
            @"<ref name=""Smith"" group=""note"">Example Note</ref>" +
            "</references>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        var reference = result.References[0];

        Assert.That(reference.ExplicitGroup, Is.EqualTo("note"));
        Assert.That(reference.InheritedGroup, Is.Null);
        Assert.That(reference.EffectiveGroup, Is.Null);
        Assert.That(reference.HasAmbiguousGroup, Is.True);
        Assert.That(reference.IsListContained, Is.True);
    }

    [TestCase("note", "other")]
    [TestCase("note", "note")]
    public void Analyze_IdentifiesDuplicateExplicitGroups(
    string firstGroup,
    string secondGroup)
    {
        string input =
            $"<ref name=\"Smith\" group=\"{firstGroup}\" " +
            $"GROUP=\"{secondGroup}\"/>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        var reference = result.References[0];

        Assert.That(reference.HasDuplicateAttributes, Is.True);
        Assert.That(reference.HasAmbiguousGroup, Is.True);
        Assert.That(reference.ExplicitGroup, Is.Null);
        Assert.That(reference.EffectiveGroup, Is.Null);
        Assert.That(reference.IsGroupInherited, Is.False);
    }

    [TestCase("note", "other")]
    [TestCase("note", "note")]
    public void Analyze_IdentifiesDuplicateInheritedGroups(
    string firstGroup,
    string secondGroup)
    {
        string input =
            $"<references group=\"{firstGroup}\" " +
            $"GROUP=\"{secondGroup}\">" +
            @"<ref name=""Smith"">Example Note</ref>" +
            "</references>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        var reference = result.References[0];

        Assert.That(result.IsComplete, Is.True);
        Assert.That(reference.IsListContained, Is.True);
        Assert.That(reference.HasAmbiguousGroup, Is.True);
        Assert.That(reference.InheritedGroup, Is.Null);
        Assert.That(reference.EffectiveGroup, Is.Null);
        Assert.That(reference.IsGroupInherited, Is.False);
    }

    [Test]
    public void Analyze_DoesNotInheritUnrelatedReferenceListGroups()
    {
        const string input =
            @"<ref name=""Smith""/>" +
            @"<references group=""note"">" +
            @"<ref name=""Smith"">Example Note</ref>" +
            "</references>" +
            @"<ref name=""Jones""/>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.References.Count, Is.EqualTo(3));

        Assert.That(result.References[0].EffectiveGroup, Is.Null);
        Assert.That(result.References[0].IsListContained, Is.False);

        Assert.That(
            result.References[1].EffectiveGroup,
            Is.EqualTo("note"));

        Assert.That(result.References[1].IsGroupInherited, Is.True);

        Assert.That(result.References[2].EffectiveGroup, Is.Null);
        Assert.That(result.References[2].IsListContained, Is.False);
    }

    [Test]
    public void Analyze_InheritsGroupForSubReferences()
    {
        const string input =
            @"<references group=""note"">" +
            @"<ref name=""Smith"" details=""p. 25"">Example Book</ref>" +
            "</references>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        var reference = result.References[0];

        Assert.That(reference.Name, Is.EqualTo("Smith"));
        Assert.That(reference.Details, Is.EqualTo("p. 25"));
        Assert.That(reference.EffectiveGroup, Is.EqualTo("note"));
        Assert.That(reference.IsGroupInherited, Is.True);
        Assert.That(reference.HasAmbiguousGroup, Is.False);
    }

    [Test]
    public void TryGetReservedReferenceNames_IncludesInheritedGroups()
    {
        const string input =
            @"<references group=""note"">" +
            @"<ref name=""Smith"">Example Note</ref>" +
            "</references>";

        var result = ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(
            result.TryGetReservedReferenceNames(out var names),
            Is.True);

        Assert.That(names!.Contains("Smith"), Is.True);
    }

    [Test]
    public void Analyze_DoesNotEnableTemplateAnalysis()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result =
            ArticleReferenceAnalyzer.Analyze(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.IncludesTemplateAnalysis, Is.False);
        Assert.That(result.IsUnifiedAnalysisComplete, Is.False);
        Assert.That(result.TemplateAssociationAnalysis, Is.Null);

        var reference = result.References[0];

        Assert.That(reference.TemplateGroupResolution, Is.Null);
        Assert.That(reference.IsTemplateListContained, Is.False);
        Assert.That(reference.EffectiveGroup, Is.Null);
    }

    [TestCase("")]
    [TestCase("Article text")]
    [TestCase("{{Reflist}}")]
    public void AnalyzeUnified_SupportsArticlesWithoutReferences(
        string input)
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.IncludesTemplateAnalysis, Is.True);
        Assert.That(result.IsUnifiedAnalysisComplete, Is.True);
        Assert.That(result.References, Is.Empty);
        Assert.That(result.HasUnresolvedGroups, Is.False);
    }

    [Test]
    public void AnalyzeUnified_PreservesInlineReferences()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "<ref name=\"Smith\" group=\"note\">" +
                "Source</ref>");

        var reference = result.References[0];

        Assert.That(result.IsUnifiedAnalysisComplete, Is.True);
        Assert.That(reference.Name, Is.EqualTo("Smith"));
        Assert.That(reference.ExplicitGroup, Is.EqualTo("note"));
        Assert.That(reference.EffectiveGroup, Is.EqualTo("note"));
        Assert.That(reference.IsListContained, Is.False);
        Assert.That(reference.HasUnresolvedGroup, Is.False);

        Assert.That(
            reference.TemplateGroupResolution!.Status,
            Is.EqualTo(
                ReferenceTemplateGroupStatus.NotApplicable));
    }

    [Test]
    public void AnalyzeUnified_PreservesNativeGroupInheritance()
    {
        const string input =
            "<references group=\"note\">" +
            "<ref name=\"Smith\">Source</ref>" +
            "</references>";

        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(input);

        var reference = result.References[0];

        Assert.That(reference.IsNativeListContained, Is.True);
        Assert.That(reference.IsTemplateListContained, Is.False);
        Assert.That(reference.IsListContained, Is.True);
        Assert.That(reference.IsGroupInherited, Is.True);
        Assert.That(reference.HasUnresolvedGroup, Is.False);

        Assert.That(
            reference.InheritedGroup,
            Is.EqualTo("note"));

        Assert.That(
            reference.EffectiveInheritedGroup,
            Is.EqualTo("note"));

        Assert.That(
            reference.EffectiveGroup,
            Is.EqualTo("note"));
    }

    [TestCase("note")]
    [TestCase("lower-alpha")]
    [TestCase("注")]
    public void AnalyzeUnified_InheritsTemplateReferenceGroup(
        string group)
    {
        string input =
            "{{Reflist|group=" + group + "|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(input);

        var reference = result.References[0];

        Assert.That(result.IsUnifiedAnalysisComplete, Is.True);
        Assert.That(result.HasTemplateReferenceAssociations, Is.True);

        Assert.That(reference.IsNativeListContained, Is.False);
        Assert.That(reference.IsTemplateListContained, Is.True);
        Assert.That(reference.IsListContained, Is.True);
        Assert.That(reference.IsGroupInherited, Is.True);
        Assert.That(reference.HasUnresolvedGroup, Is.False);

        Assert.That(reference.ExplicitGroup, Is.Null);
        Assert.That(reference.InheritedGroup, Is.Null);

        Assert.That(
            reference.EffectiveInheritedGroup,
            Is.EqualTo(group));

        Assert.That(
            reference.EffectiveGroup,
            Is.EqualTo(group));
    }

    [Test]
    public void AnalyzeUnified_RecognizesDefaultTemplateGroup()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|refs=" +
                "<ref name=\"Smith\">Source</ref>}}");

        var reference = result.References[0];

        Assert.That(reference.IsTemplateListContained, Is.True);
        Assert.That(reference.HasUnresolvedGroup, Is.False);
        Assert.That(reference.EffectiveGroup, Is.Null);

        Assert.That(
            reference.TemplateGroupResolution!.IsDefaultGroup,
            Is.True);
    }

    [Test]
    public void AnalyzeUnified_RecognizesMatchingExplicitGroup()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|group=note|refs=" +
                "<ref name=\"Smith\" group=\"note\">" +
                "Source</ref>}}");

        var reference = result.References[0];

        Assert.That(reference.HasUnresolvedGroup, Is.False);
        Assert.That(reference.IsGroupInherited, Is.False);

        Assert.That(
            reference.ExplicitGroup,
            Is.EqualTo("note"));

        Assert.That(
            reference.EffectiveGroup,
            Is.EqualTo("note"));
    }

    [Test]
    public void AnalyzeUnified_RecognizesConflictingTemplateGroup()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|group=note|refs=" +
                "<ref name=\"Smith\" group=\"other\">" +
                "Source</ref>}}");

        var reference = result.References[0];

        Assert.That(result.HasUnresolvedGroups, Is.True);
        Assert.That(reference.HasAmbiguousTemplateGroup, Is.True);
        Assert.That(reference.HasUnresolvedGroup, Is.True);
        Assert.That(reference.EffectiveGroup, Is.Null);
    }

    [Test]
    public void AnalyzeUnified_RecognizesConflictingNativeGroup()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "<references group=\"note\">" +
                "<ref name=\"Smith\" group=\"other\">" +
                "Source</ref></references>");

        var reference = result.References[0];

        Assert.That(reference.HasAmbiguousGroup, Is.True);
        Assert.That(reference.HasUnresolvedGroup, Is.True);
        Assert.That(reference.EffectiveGroup, Is.Null);
    }

    [Test]
    public void AnalyzeUnified_RecognizesDynamicTemplateGroup()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|group={{Example}}|refs=" +
                "<ref name=\"Smith\">Source</ref>}}");

        var reference = result.References[0];

        Assert.That(result.IsUnifiedAnalysisComplete, Is.True);
        Assert.That(result.HasUnresolvedGroups, Is.True);
        Assert.That(reference.HasUnresolvedTemplateGroup, Is.True);
        Assert.That(reference.HasUnresolvedGroup, Is.True);
        Assert.That(reference.EffectiveGroup, Is.Null);
    }

    [Test]
    public void AnalyzeUnified_RecognizesDuplicateTemplateGroups()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|group=note|group=other|refs=" +
                "<ref name=\"Smith\">Source</ref>}}");

        var reference = result.References[0];

        Assert.That(reference.HasAmbiguousTemplateGroup, Is.True);
        Assert.That(reference.HasUnresolvedGroup, Is.True);
        Assert.That(reference.EffectiveGroup, Is.Null);
    }

    [Test]
    public void AnalyzeUnified_RecognizesDuplicateRefsParameters()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|refs=<ref>First</ref>" +
                "|refs=<ref>Second</ref>}}");

        Assert.That(result.References.Count, Is.EqualTo(2));
        Assert.That(result.HasUnresolvedGroups, Is.True);

        Assert.That(
            result.References.All(
                reference => reference.HasUnresolvedGroup),
            Is.True);
    }

    [Test]
    public void AnalyzeUnified_RecognizesOverlappingContainers()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|group=note|refs=" +
                "<references group=\"other\">" +
                "<ref name=\"Smith\">Source</ref>" +
                "</references>}}");

        var reference = result.References[0];

        Assert.That(reference.IsNativeListContained, Is.True);
        Assert.That(reference.IsTemplateListContained, Is.True);
        Assert.That(reference.HasUnresolvedGroup, Is.True);
        Assert.That(reference.EffectiveGroup, Is.Null);
    }

    [Test]
    public void AnalyzeUnified_DoesNotInferNestedTemplateGroups()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Wrapper|value=" +
                "{{Reflist|group=note|refs=" +
                "<ref name=\"Smith\">Source</ref>}}}}");

        var reference = result.References[0];

        Assert.That(reference.HasUnresolvedTemplateGroup, Is.True);
        Assert.That(reference.HasUnresolvedGroup, Is.True);
        Assert.That(reference.EffectiveGroup, Is.Null);
    }

    [Test]
    public void AnalyzeUnified_DistinguishesSeparateGroups()
    {
        const string input =
            "<ref name=\"Smith\" group=\"note\" />" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">First</ref>}}" +
            "<references group=\"other\">" +
            "<ref name=\"Smith\">Second</ref>" +
            "</references>";

        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(input);

        Assert.That(result.IsUnifiedAnalysisComplete, Is.True);
        Assert.That(result.References.Count, Is.EqualTo(3));
        Assert.That(result.HasUnresolvedGroups, Is.False);

        Assert.That(
            result.References.Select(
                reference => reference.EffectiveGroup),
            Is.EqualTo(new[] { "note", "note", "other" }));
    }

    [Test]
    public void AnalyzeUnified_PreservesSubReferenceInformation()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|group=note|refs=" +
                "<ref name=\"Smith\" details=\"p. 25\" />}}");

        var reference = result.References[0];

        Assert.That(reference.Name, Is.EqualTo("Smith"));
        Assert.That(reference.Details, Is.EqualTo("p. 25"));
        Assert.That(reference.IsSelfClosing, Is.True);
        Assert.That(reference.EffectiveGroup, Is.EqualTo("note"));
    }

    [Test]
    public void AnalyzeUnified_PreservesUnknownAttributes()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|group=note|refs=" +
                "<ref name=\"Smith\" custom=\"value\">" +
                "Source</ref>}}");

        var reference = result.References[0];

        Assert.That(reference.HasUnknownAttributes, Is.True);

        Assert.That(
            reference.UnknownAttributes.Single().Name,
            Is.EqualTo("custom"));

        Assert.That(
            reference.UnknownAttributes.Single().Value,
            Is.EqualTo("value"));
    }

    [Test]
    public void AnalyzeUnified_DoesNotDuplicateReferenceOccurrences()
    {
        const string input =
            "<ref name=\"Smith\" />" +
            "{{Reflist|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(input);

        Assert.That(result.References.Count, Is.EqualTo(2));
        Assert.That(result.ScanResult.References.Count, Is.EqualTo(2));

        for (int index = 0;
             index < result.References.Count;
             index++)
        {
            Assert.That(
                result.References[index].Occurrence,
                Is.SameAs(
                    result.ScanResult.References[index]));
        }
    }

    [Test]
    public void AnalyzeUnified_ReusesOriginalReferenceScan()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|refs=<ref>Source</ref>}}");

        Assert.That(
            result.ScanResult,
            Is.SameAs(
                result.TemplateAssociationAnalysis!.ReferenceScan));
    }

    [Test]
    public void AnalyzeUnified_RecognizesIncompleteTemplateAnalysis()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|group=note|refs=" +
                "<ref name=\"Smith\">Source</ref>}}" +
                "{{Unclosed");

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.IncludesTemplateAnalysis, Is.True);
        Assert.That(result.IsUnifiedAnalysisComplete, Is.False);
        Assert.That(result.References.Count, Is.EqualTo(1));
        Assert.That(result.HasUnresolvedGroups, Is.True);

        Assert.That(
            result.References[0].EffectiveGroup,
            Is.Null);
    }

    [Test]
    public void AnalyzeUnified_RecognizesIncompleteReferenceAnalysis()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Reflist|refs=" +
                "<ref name=\"Smith\">Source</ref>}}" +
                "<ref>Unclosed");

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.IsUnifiedAnalysisComplete, Is.False);
        Assert.That(result.References.Count, Is.EqualTo(1));
        Assert.That(result.HasUnresolvedGroups, Is.True);
    }

    [Test]
    public void AnalyzeUnified_PreservesReservedReferenceNames()
    {
        const string input =
            "<ref name=\"Smith\" />" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Jones\">Source</ref>}}";

        var original =
            ArticleReferenceAnalyzer.Analyze(input);

        var unified =
            ArticleReferenceAnalyzer.AnalyzeUnified(input);

        Assert.That(
            original.TryGetReservedReferenceNames(
                out var originalNames),
            Is.True);

        Assert.That(
            unified.TryGetReservedReferenceNames(
                out var unifiedNames),
            Is.True);

        Assert.That(
            unifiedNames,
            Is.EquivalentTo(originalNames));
    }

    [Test]
    public void AnalyzeUnified_PreservesNameReservationWhenTemplateScanIncomplete()
    {
        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "<ref name=\"Smith\">Source</ref>" +
                "{{Unclosed");

        Assert.That(result.IsUnifiedAnalysisComplete, Is.False);

        Assert.That(
            result.TryGetReservedReferenceNames(out var names),
            Is.True);

        Assert.That(names!.Contains("Smith"), Is.True);
    }

    [Test]
    public void AnalyzeUnified_SupportsConfiguredReferenceLists()
    {
        var options = new ReferenceListTemplateOptions
        {
            Definitions = new[]
            {
            new ReferenceListTemplateDefinition("Example")
            {
                ReferencesParameterName = "sources",
                GroupParameterName = "notes"
            }
        }
        };

        var result =
            ArticleReferenceAnalyzer.AnalyzeUnified(
                "{{Example|notes=note|sources=" +
                "<ref name=\"Smith\">Source</ref>}}",
                options);

        Assert.That(result.IsUnifiedAnalysisComplete, Is.True);

        Assert.That(
            result.References[0].EffectiveGroup,
            Is.EqualTo("note"));
    }

    [Test]
    public void AnalyzeUnified_RejectsNullText()
    {
        Assert.Throws<ArgumentNullException>(
            () => ArticleReferenceAnalyzer.AnalyzeUnified(null!));
    }
}