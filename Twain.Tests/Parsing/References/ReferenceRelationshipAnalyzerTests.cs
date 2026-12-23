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
}