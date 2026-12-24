using NUnit.Framework;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ReferenceRelationshipAnalyzerTests
{
    [Test]
    public void Analyze_GroupsNamedReferenceOccurrences()
    {
        const string input =
            @"<ref name=""Smith"">Example Book</ref>" +
            @"<ref name=""Smith""/>" +
            @"<ref details=""p. 25"" name=""Smith""/>" +
            @"<ref name=""Smith"" details=""p. 42""/>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Families.Count, Is.EqualTo(1));

        var family = result.Families[0];

        Assert.That(family.Name, Is.EqualTo("Smith"));
        Assert.That(family.Occurrences.Count, Is.EqualTo(4));
        Assert.That(family.DefinitionCandidates.Count, Is.EqualTo(1));
        Assert.That(family.ReuseCandidates.Count, Is.EqualTo(3));
        Assert.That(family.SubReferences.Count, Is.EqualTo(2));
        Assert.That(family.HasLocalDefinitionCandidate, Is.True);
    }

    [Test]
    public void Analyze_SeparatesReferenceGroups()
    {
        const string input =
            @"<ref name=""Smith"">Source A</ref>" +
            @"<ref group=""note"" name=""Smith"">Source B</ref>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        Assert.That(result.Families.Count, Is.EqualTo(2));

        Assert.That(result.Families[0].ExplicitGroup, Is.Null);

        Assert.That(
            result.Families[1].ExplicitGroup,
            Is.EqualTo("note"));
    }

    [Test]
    public void Analyze_RecognizesDefinitionWithDetails()
    {
        const string input =
            @"<ref name=""Smith"" details=""p. 25"">Example Book</ref>" +
            @"<ref name=""Smith"" details=""p. 42""/>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        var family = result.Families[0];

        Assert.That(family.DefinitionCandidates.Count, Is.EqualTo(1));
        Assert.That(family.ReuseCandidates.Count, Is.EqualTo(1));
        Assert.That(family.SubReferences.Count, Is.EqualTo(2));
    }

    [Test]
    public void Analyze_PreservesUnresolvedReferences()
    {
        const string input =
            @"<ref name=""Smith"" custom=""value""/>" +
            @"<ref follow=""Smith"">Continued source</ref>" +
            @"<ref name=""First"" name=""Second""/>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        Assert.That(result.Families, Is.Empty);
        Assert.That(result.UnresolvedReferences.Count, Is.EqualTo(3));
    }

    [Test]
    public void Analyze_RecognizesReuseWithoutLocalDefinition()
    {
        const string input = @"<ref name=""Smith""/>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        var family = result.Families[0];

        Assert.That(family.HasLocalDefinitionCandidate, Is.False);
        Assert.That(family.ReuseCandidates.Count, Is.EqualTo(1));
    }

    [Test]
    public void Analyze_RecognizesIdenticalDefinitions()
    {
        const string input =
            @"<ref name=""Smith"">Example Book</ref>" +
            @"<ref name=""Smith"">Example Book</ref>" +
            @"<ref name=""Smith""/>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        var family = result.Families[0];

        Assert.That(family.HasLocalDefinitionCandidate, Is.True);
        Assert.That(family.HasMultipleDefinitionCandidates, Is.True);
        Assert.That(family.HasIdenticalDefinitionCandidates, Is.True);
        Assert.That(family.HasPotentiallyConflictingDefinitions, Is.False);
        Assert.That(family.HasReuseWithoutLocalDefinition, Is.False);
    }

    [Test]
    public void Analyze_RecognizesPotentiallyConflictingDefinitions()
    {
        const string input =
            @"<ref name=""Smith"">Example Book A</ref>" +
            @"<ref name=""Smith"">Example Book B</ref>" +
            @"<ref name=""Smith""/>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        var family = result.Families[0];

        Assert.That(family.HasMultipleDefinitionCandidates, Is.True);
        Assert.That(family.HasIdenticalDefinitionCandidates, Is.False);
        Assert.That(family.HasPotentiallyConflictingDefinitions, Is.True);
    }

    [Test]
    public void Analyze_RecognizesMixedDefinitionCandidates()
    {
        const string input =
            @"<ref name=""Smith"">Example Book A</ref>" +
            @"<ref name=""Smith"">Example Book A</ref>" +
            @"<ref name=""Smith"">Example Book B</ref>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        var family = result.Families[0];

        Assert.That(family.DefinitionCandidates.Count, Is.EqualTo(3));
        Assert.That(family.HasMultipleDefinitionCandidates, Is.True);
        Assert.That(family.HasIdenticalDefinitionCandidates, Is.False);
        Assert.That(family.HasPotentiallyConflictingDefinitions, Is.True);
    }

    [Test]
    public void Analyze_SingleDefinitionIsNotDuplicateOrConflicting()
    {
        const string input =
            @"<ref name=""Smith"">Example Book</ref>" +
            @"<ref name=""Smith""/>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        var family = result.Families[0];

        Assert.That(family.HasLocalDefinitionCandidate, Is.True);
        Assert.That(family.HasMultipleDefinitionCandidates, Is.False);
        Assert.That(family.HasIdenticalDefinitionCandidates, Is.False);
        Assert.That(family.HasPotentiallyConflictingDefinitions, Is.False);
        Assert.That(family.HasReuseWithoutLocalDefinition, Is.False);
        Assert.That(family.HasSubReferences, Is.False);
    }

    [Test]
    public void Analyze_PreservesDefinitionContentDifferences()
    {
        const string input =
            @"<ref name=""Smith"">Example Book</ref>" +
            @"<ref name=""Smith""> Example Book </ref>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        var family = result.Families[0];

        Assert.That(family.HasIdenticalDefinitionCandidates, Is.False);
        Assert.That(family.HasPotentiallyConflictingDefinitions, Is.True);
    }

    [Test]
    public void Analyze_IdentifiesFamiliesWithSubReferences()
    {
        const string input =
            @"<ref name=""Smith"">Example Book</ref>" +
            @"<ref name=""Smith"" details=""p. 25""/>" +
            @"<ref name=""Smith"" details=""p. 42""/>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        var family = result.Families[0];

        Assert.That(family.HasSubReferences, Is.True);
        Assert.That(family.SubReferences.Count, Is.EqualTo(2));
        Assert.That(family.HasPotentiallyConflictingDefinitions, Is.False);
    }

    [Test]
    public void Analyze_IdentifiesReuseWithoutLocalDefinition()
    {
        const string input =
            @"<ref name=""Smith""/>" +
            @"<ref name=""Smith""/>";

        var result = ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.Analyze(input));

        var family = result.Families[0];

        Assert.That(family.HasReuseWithoutLocalDefinition, Is.True);
        Assert.That(family.HasLocalDefinitionCandidate, Is.False);
        Assert.That(family.HasMultipleDefinitionCandidates, Is.False);
        Assert.That(family.HasIdenticalDefinitionCandidates, Is.False);
        Assert.That(family.HasPotentiallyConflictingDefinitions, Is.False);
    }

    private static ReferenceRelationshipAnalysis AnalyzeUnified(
    string input)
    {
        return ReferenceRelationshipAnalyzer.Analyze(
            ArticleReferenceAnalyzer.AnalyzeUnified(input));
    }

    [Test]
    public void Analyze_GroupsInlineAndNativeListReferences()
    {
        const string input =
            "<ref name=\"Smith\" group=\"note\" />" +
            "<references group=\"note\">" +
            "<ref name=\"Smith\">Source</ref>" +
            "</references>";

        var result = AnalyzeUnified(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Families.Count, Is.EqualTo(1));
        Assert.That(result.UnresolvedReferences, Is.Empty);

        var family = result.Families[0];

        Assert.That(family.Name, Is.EqualTo("Smith"));
        Assert.That(family.EffectiveGroup, Is.EqualTo("note"));
        Assert.That(family.Occurrences.Count, Is.EqualTo(2));

        Assert.That(
            family.DefinitionCandidates.Count,
            Is.EqualTo(1));

        Assert.That(
            family.ReuseCandidates.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_GroupsInlineAndTemplateListReferences()
    {
        const string input =
            "<ref name=\"Smith\" group=\"note\" />" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.IncludesTemplateAnalysis, Is.True);
        Assert.That(result.Families.Count, Is.EqualTo(1));

        var family = result.Families[0];

        Assert.That(family.EffectiveGroup, Is.EqualTo("note"));
        Assert.That(family.Occurrences.Count, Is.EqualTo(2));
        Assert.That(family.HasLocalDefinitionCandidate, Is.True);
        Assert.That(family.HasReuseWithoutLocalDefinition, Is.False);

        Assert.That(
            family.DefinitionCandidates.Count,
            Is.EqualTo(1));

        Assert.That(
            family.ReuseCandidates.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_GroupsNativeAndTemplateListReferences()
    {
        const string input =
            "<references group=\"note\">" +
            "<ref name=\"Smith\">Source</ref>" +
            "</references>" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\" />}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Families.Count, Is.EqualTo(1));

        var family = result.Families[0];

        Assert.That(family.EffectiveGroup, Is.EqualTo("note"));
        Assert.That(family.Occurrences.Count, Is.EqualTo(2));
    }

    [Test]
    public void Analyze_SeparatesDifferentInheritedGroups()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">First</ref>}}" +
            "<references group=\"other\">" +
            "<ref name=\"Smith\">Second</ref>" +
            "</references>";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families.Count, Is.EqualTo(2));

        Assert.That(
            result.Families.Select(family =>
                family.EffectiveGroup),
            Is.EquivalentTo(new[] { "note", "other" }));
    }

    [Test]
    public void Analyze_SeparatesDefaultAndNamedGroups()
    {
        const string input =
            "<ref name=\"Smith\">First</ref>" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Second</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families.Count, Is.EqualTo(2));

        Assert.That(
            result.Families.Count(family =>
                family.IsDefaultGroup),
            Is.EqualTo(1));

        Assert.That(
            result.Families.Count(family =>
                family.EffectiveGroup == "note"),
            Is.EqualTo(1));
    }

    [TestCase("")]
    [TestCase("group=\"\"")]
    public void Analyze_GroupsDefaultReferenceCandidates(
        string groupAttribute)
    {
        string input =
            "<ref name=\"Smith\" " + groupAttribute + " />" +
            "{{Reflist|group=|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families.Count, Is.EqualTo(1));

        var family = result.Families[0];

        Assert.That(family.IsDefaultGroup, Is.True);
        Assert.That(family.EffectiveGroup, Is.Null);
        Assert.That(family.Occurrences.Count, Is.EqualTo(2));
    }

    [Test]
    public void Analyze_PreservesCaseSensitiveGroups()
    {
        const string input =
            "<ref name=\"Smith\" group=\"Note\" />" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families.Count, Is.EqualTo(2));
    }

    [Test]
    public void Analyze_PreservesCaseSensitiveNames()
    {
        const string input =
            "<ref name=\"Smith\" group=\"note\" />" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"smith\">Source</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families.Count, Is.EqualTo(2));
    }

    [Test]
    public void Analyze_ExcludesConflictingNativeGroups()
    {
        const string input =
            "<references group=\"note\">" +
            "<ref name=\"Smith\" group=\"other\">" +
            "Source</ref></references>";

        var result = AnalyzeUnified(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Families, Is.Empty);
        Assert.That(result.HasUnresolvedReferences, Is.True);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_ExcludesConflictingTemplateGroups()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\" group=\"other\">" +
            "Source</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_ExcludesDynamicTemplateGroups()
    {
        const string input =
            "{{Reflist|group={{Example}}|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_ExcludesDuplicateTemplateGroups()
    {
        const string input =
            "{{Reflist|group=note|group=other|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_ExcludesDuplicateReferencesParameters()
    {
        const string input =
            "{{Reflist|refs=" +
            "<ref name=\"Smith\">First</ref>|" +
            "refs=<ref name=\"Smith\">Second</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(2));
    }

    [Test]
    public void Analyze_ExcludesOverlappingTemplateContainers()
    {
        const string input =
            "{{Reflist|refs=" +
            "{{Reflist|refs=" +
            "<ref name=\"Smith\">Source</ref>}}}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_ExcludesNativeAndTemplateOverlap()
    {
        const string input =
            "{{Reflist|refs=<references>" +
            "<ref name=\"Smith\">Source</ref>" +
            "</references>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_ExcludesNestedReferenceListTemplates()
    {
        const string input =
            "{{Wrapper|value=" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_GroupsSubReferencesWithInheritedDefinitions()
    {
        const string input =
            "<ref name=\"Smith\" group=\"note\" " +
            "details=\"p. 25\" />" +
            "<ref name=\"Smith\" group=\"note\" " +
            "details=\"p. 42\" />" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families.Count, Is.EqualTo(1));

        var family = result.Families[0];

        Assert.That(family.Occurrences.Count, Is.EqualTo(3));
        Assert.That(family.HasSubReferences, Is.True);
        Assert.That(family.SubReferences.Count, Is.EqualTo(2));

        Assert.That(
            family.DefinitionCandidates.Count,
            Is.EqualTo(1));

        Assert.That(
            family.ReuseCandidates.Count,
            Is.EqualTo(2));
    }

    [Test]
    public void Analyze_DetectsIdenticalInheritedDefinitions()
    {
        const string input =
            "<ref name=\"Smith\" group=\"note\">Source</ref>" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families.Count, Is.EqualTo(1));

        var family = result.Families[0];

        Assert.That(family.HasMultipleDefinitionCandidates, Is.True);
        Assert.That(family.HasIdenticalDefinitionCandidates, Is.True);
        Assert.That(family.HasPotentiallyConflictingDefinitions, Is.False);
    }

    [Test]
    public void Analyze_DetectsConflictingInheritedDefinitions()
    {
        const string input =
            "<ref name=\"Smith\" group=\"note\">First</ref>" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Second</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families.Count, Is.EqualTo(1));

        var family = result.Families[0];

        Assert.That(family.HasMultipleDefinitionCandidates, Is.True);
        Assert.That(family.HasIdenticalDefinitionCandidates, Is.False);
        Assert.That(family.HasPotentiallyConflictingDefinitions, Is.True);
    }

    [Test]
    public void Analyze_PreservesUnknownAttributeRestrictions()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\" custom=\"value\">" +
            "Source</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_PreservesContinuationRestrictions()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref follow=\"Smith\">Continuation</ref>}}";

        var result = AnalyzeUnified(input);

        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_RecognizesIncompleteUnifiedAnalysis()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}" +
            "{{Unclosed";

        var result = AnalyzeUnified(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.IncludesTemplateAnalysis, Is.True);
        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_RecognizesIncompleteReferenceScan()
    {
        const string input =
            "<ref name=\"Smith\">Source</ref>" +
            "<ref>Unclosed";

        var result = AnalyzeUnified(input);

        Assert.That(result.IsComplete, Is.False);
        Assert.That(result.Families, Is.Empty);

        Assert.That(
            result.UnresolvedReferences.Count,
            Is.EqualTo(1));
    }

    [Test]
    public void Analyze_SupportsExistingNonUnifiedAnalysis()
    {
        const string input =
            "<ref name=\"Smith\">Source</ref>" +
            "<ref name=\"Smith\" />";

        var sourceAnalysis =
            ArticleReferenceAnalyzer.Analyze(input);

        var result =
            ReferenceRelationshipAnalyzer.Analyze(
                sourceAnalysis);

        Assert.That(result.IsComplete, Is.True);
        Assert.That(result.IncludesTemplateAnalysis, Is.False);
        Assert.That(result.HasFamilies, Is.True);
        Assert.That(result.Families.Count, Is.EqualTo(1));
        Assert.That(result.Families[0].Occurrences.Count, Is.EqualTo(2));
    }

    [Test]
    public void Analyze_PreservesOriginalReferenceOccurrences()
    {
        const string input =
            "<ref name=\"Smith\" group=\"note\" />" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}";

        var sourceAnalysis =
            ArticleReferenceAnalyzer.AnalyzeUnified(input);

        var result =
            ReferenceRelationshipAnalyzer.Analyze(
                sourceAnalysis);

        Assert.That(result.SourceAnalysis, Is.SameAs(sourceAnalysis));

        Assert.That(
            result.Families[0].Occurrences[0],
            Is.SameAs(sourceAnalysis.References[0]));

        Assert.That(
            result.Families[0].Occurrences[1],
            Is.SameAs(sourceAnalysis.References[1]));
    }
}