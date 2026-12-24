using NUnit.Framework;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ReferenceTemplateGroupResolverTests
{
    private static ReferenceTemplateGroupResolution Resolve(
        string input,
        int referenceIndex = 0,
        ReferenceListTemplateOptions? options = null)
    {
        var analysis =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                input,
                options);

        return ReferenceTemplateGroupResolver.Resolve(
            analysis.ReferenceScan.References[referenceIndex],
            analysis);
    }

    [Test]
    public void Resolve_IgnoresInlineReferences()
    {
        var result = Resolve(
            "<ref name=\"Smith\">Source</ref>");

        Assert.That(
            result.Status,
            Is.EqualTo(
                ReferenceTemplateGroupStatus.NotApplicable));

        Assert.That(result.IsApplicable, Is.False);
        Assert.That(result.IsResolved, Is.False);
        Assert.That(result.Association, Is.Null);
    }

    [Test]
    public void Resolve_IgnoresNativeReferenceLists()
    {
        var result = Resolve(
            "<references group=\"note\">" +
            "<ref name=\"Smith\">Source</ref>" +
            "</references>");

        Assert.That(
            result.Status,
            Is.EqualTo(
                ReferenceTemplateGroupStatus.NotApplicable));
    }

    [Test]
    public void Resolve_RecognizesDefaultGroup()
    {
        var result = Resolve(
            "{{Reflist|refs=" +
            "<ref name=\"Smith\">Source</ref>}}");

        Assert.That(result.IsResolved, Is.True);
        Assert.That(result.IsDefaultGroup, Is.True);
        Assert.That(result.ExplicitGroup, Is.Null);
        Assert.That(result.InheritedGroup, Is.Null);
        Assert.That(result.EffectiveGroup, Is.Null);
        Assert.That(result.IsGroupInherited, Is.False);
    }

    [TestCase("note")]
    [TestCase("lower-alpha")]
    [TestCase("Note")]
    [TestCase("Example group")]
    [TestCase("注")]
    public void Resolve_InheritsTemplateGroup(
        string group)
    {
        var result = Resolve(
            "{{Reflist|group=" + group + "|refs=" +
            "<ref name=\"Smith\">Source</ref>}}");

        Assert.That(result.IsResolved, Is.True);
        Assert.That(result.IsGroupInherited, Is.True);
        Assert.That(result.IsDefaultGroup, Is.False);
        Assert.That(result.ExplicitGroup, Is.Null);

        Assert.That(
            result.RawInheritedGroup,
            Is.EqualTo(group));

        Assert.That(
            result.InheritedGroup,
            Is.EqualTo(group));

        Assert.That(
            result.EffectiveGroup,
            Is.EqualTo(group));
    }

    [TestCase(" note ")]
    [TestCase("  note")]
    [TestCase("note  ")]
    public void Resolve_TrimsInheritedGroup(
        string rawGroup)
    {
        var result = Resolve(
            "{{Reflist|group=" + rawGroup + "|refs=" +
            "<ref name=\"Smith\">Source</ref>}}");

        Assert.That(result.IsResolved, Is.True);

        Assert.That(
            result.RawInheritedGroup,
            Is.EqualTo(rawGroup));

        Assert.That(
            result.InheritedGroup,
            Is.EqualTo("note"));

        Assert.That(
            result.EffectiveGroup,
            Is.EqualTo("note"));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("   ")]
    public void Resolve_RecognizesEmptyTemplateGroup(
        string rawGroup)
    {
        var result = Resolve(
            "{{Reflist|group=" + rawGroup + "|refs=" +
            "<ref name=\"Smith\">Source</ref>}}");

        Assert.That(result.IsResolved, Is.True);
        Assert.That(result.IsDefaultGroup, Is.True);

        Assert.That(
            result.RawInheritedGroup,
            Is.EqualTo(rawGroup));

        Assert.That(
            result.InheritedGroup,
            Is.EqualTo(string.Empty));
    }

    [Test]
    public void Resolve_AcceptsMatchingExplicitGroup()
    {
        var result = Resolve(
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\" group=\"note\">" +
            "Source</ref>}}");

        Assert.That(result.IsResolved, Is.True);
        Assert.That(result.IsGroupInherited, Is.False);

        Assert.That(
            result.ExplicitGroup,
            Is.EqualTo("note"));

        Assert.That(
            result.InheritedGroup,
            Is.EqualTo("note"));

        Assert.That(
            result.EffectiveGroup,
            Is.EqualTo("note"));
    }

    [Test]
    public void Resolve_AcceptsExplicitDefaultGroup()
    {
        var result = Resolve(
            "{{Reflist|refs=" +
            "<ref name=\"Smith\" group=\"\">" +
            "Source</ref>}}");

        Assert.That(result.IsResolved, Is.True);
        Assert.That(result.IsDefaultGroup, Is.True);

        Assert.That(
            result.ExplicitGroup,
            Is.EqualTo(string.Empty));
    }

    [TestCase("note", "other")]
    [TestCase("note", "Note")]
    [TestCase("note", "")]
    [TestCase("", "note")]
    public void Resolve_RecognizesConflictingGroups(
        string inheritedGroup,
        string explicitGroup)
    {
        var result = Resolve(
            "{{Reflist|group=" + inheritedGroup +
            "|refs=<ref name=\"Smith\" group=\"" +
            explicitGroup + "\">Source</ref>}}");

        Assert.That(result.IsAmbiguous, Is.True);
        Assert.That(result.IsResolved, Is.False);
        Assert.That(result.EffectiveGroup, Is.Null);
        Assert.That(result.IsDefaultGroup, Is.False);
    }

    [Test]
    public void Resolve_RecognizesConflictWithDefaultList()
    {
        var result = Resolve(
            "{{Reflist|refs=" +
            "<ref name=\"Smith\" group=\"note\">" +
            "Source</ref>}}");

        Assert.That(result.IsAmbiguous, Is.True);
        Assert.That(result.EffectiveGroup, Is.Null);
    }

    [Test]
    public void Resolve_RecognizesDuplicateExplicitGroups()
    {
        var result = Resolve(
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\" group=\"note\" " +
            "GROUP=\"other\">Source</ref>}}");

        Assert.That(result.IsAmbiguous, Is.True);
        Assert.That(result.IsResolved, Is.False);
        Assert.That(result.EffectiveGroup, Is.Null);
    }

    [Test]
    public void Resolve_RecognizesDuplicateTemplateGroups()
    {
        var result = Resolve(
            "{{Reflist|group=note|group=other|refs=" +
            "<ref name=\"Smith\">Source</ref>}}");

        Assert.That(result.IsAmbiguous, Is.True);
        Assert.That(result.EffectiveGroup, Is.Null);
    }

    [Test]
    public void Resolve_RecognizesDuplicateRefsParameters()
    {
        var result = Resolve(
            "{{Reflist|group=note|" +
            "refs=<ref>First</ref>|" +
            "refs=<ref>Second</ref>}}");

        Assert.That(result.IsAmbiguous, Is.True);
        Assert.That(result.EffectiveGroup, Is.Null);
    }

    [TestCase("{{Example}}")]
    [TestCase("{{{group}}}")]
    [TestCase("note<!-- comment -->")]
    [TestCase("note&amp;other")]
    [TestCase("<nowiki>note</nowiki>")]
    [TestCase("[[Example]]")]
    public void Resolve_DoesNotInferDynamicGroupValues(
        string group)
    {
        var result = Resolve(
            "{{Reflist|group=" + group + "|refs=" +
            "<ref name=\"Smith\">Source</ref>}}");

        Assert.That(
            result.Status,
            Is.EqualTo(
                ReferenceTemplateGroupStatus.Unresolved));

        Assert.That(result.IsResolved, Is.False);
        Assert.That(result.EffectiveGroup, Is.Null);

        Assert.That(
            result.RawInheritedGroup,
            Is.EqualTo(group));
    }

    [Test]
    public void Resolve_DoesNotInferEncodedExplicitGroup()
    {
        var result = Resolve(
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\" group=\"n&#111;te\">" +
            "Source</ref>}}");

        Assert.That(
            result.Status,
            Is.EqualTo(
                ReferenceTemplateGroupStatus.Unresolved));

        Assert.That(result.EffectiveGroup, Is.Null);
    }

    [Test]
    public void Resolve_RecognizesOverlappingTemplateLists()
    {
        var result = Resolve(
            "{{Reflist|group=note|refs=" +
            "{{Reflist|group=other|refs=" +
            "<ref name=\"Smith\">Source</ref>}}}}");

        Assert.That(result.IsAmbiguous, Is.True);
        Assert.That(result.EffectiveGroup, Is.Null);
    }

    [Test]
    public void Resolve_RecognizesNativeAndTemplateOverlap()
    {
        var result = Resolve(
            "{{Reflist|group=note|refs=" +
            "<references group=\"other\">" +
            "<ref name=\"Smith\">Source</ref>" +
            "</references>}}");

        Assert.That(result.IsAmbiguous, Is.True);
        Assert.That(result.EffectiveGroup, Is.Null);
    }

    [Test]
    public void Resolve_DoesNotInferNestedTemplateExpansion()
    {
        var result = Resolve(
            "{{Wrapper|value=" +
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}}}");

        Assert.That(
            result.Status,
            Is.EqualTo(
                ReferenceTemplateGroupStatus.Unresolved));

        Assert.That(result.EffectiveGroup, Is.Null);
    }

    [Test]
    public void Resolve_DoesNotInferGroupFromIncompleteTemplateScan()
    {
        var result = Resolve(
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}" +
            "{{Unclosed");

        Assert.That(
            result.Status,
            Is.EqualTo(
                ReferenceTemplateGroupStatus.Unresolved));

        Assert.That(result.EffectiveGroup, Is.Null);
    }

    [Test]
    public void Resolve_DoesNotInferGroupFromIncompleteReferenceScan()
    {
        var result = Resolve(
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">Source</ref>}}" +
            "<ref>Unclosed");

        Assert.That(
            result.Status,
            Is.EqualTo(
                ReferenceTemplateGroupStatus.Unresolved));

        Assert.That(result.EffectiveGroup, Is.Null);
    }

    [Test]
    public void Resolve_DistinguishesSeparateReferenceLists()
    {
        const string input =
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\">First</ref>}}" +
            "{{Reflist|group=other|refs=" +
            "<ref name=\"Smith\">Second</ref>}}";

        var first = Resolve(input, 0);
        var second = Resolve(input, 1);

        Assert.That(first.IsResolved, Is.True);
        Assert.That(second.IsResolved, Is.True);

        Assert.That(
            first.EffectiveGroup,
            Is.EqualTo("note"));

        Assert.That(
            second.EffectiveGroup,
            Is.EqualTo("other"));
    }

    [Test]
    public void Resolve_SupportsConfiguredGroupParameter()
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

        var result = Resolve(
            "{{Example|notes=note|sources=" +
            "<ref name=\"Smith\">Source</ref>}}",
            options: options);

        Assert.That(result.IsResolved, Is.True);

        Assert.That(
            result.EffectiveGroup,
            Is.EqualTo("note"));
    }

    [Test]
    public void Resolve_DoesNotInferUnsupportedGroupParameter()
    {
        var options = new ReferenceListTemplateOptions
        {
            Definitions = new[]
            {
                new ReferenceListTemplateDefinition(
                    "Example")
                {
                    GroupParameterName = null
                }
            }
        };

        var result = Resolve(
            "{{Example|refs=" +
            "<ref name=\"Smith\">Source</ref>}}",
            options: options);

        Assert.That(
            result.Status,
            Is.EqualTo(
                ReferenceTemplateGroupStatus.Unresolved));
    }

    [Test]
    public void Resolve_PreservesSubReferenceInformation()
    {
        var result = Resolve(
            "{{Reflist|group=note|refs=" +
            "<ref name=\"Smith\" details=\"p. 25\" />}}");

        Assert.That(result.IsResolved, Is.True);

        Assert.That(
            result.EffectiveGroup,
            Is.EqualTo("note"));

        Assert.That(
            result.Reference.IsSelfClosing,
            Is.True);

        Assert.That(
            result.Reference.OpeningTag.Attributes
                .Single(attribute =>
                    attribute.Name == "details")
                .Value,
            Is.EqualTo("p. 25"));
    }

    [Test]
    public void Resolve_PreservesOriginalReferenceOccurrence()
    {
        var analysis =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                "{{Reflist|group=note|refs=" +
                "<ref name=\"Smith\">Source</ref>}}");

        var reference =
            analysis.ReferenceScan.References[0];

        var result =
            ReferenceTemplateGroupResolver.Resolve(
                reference,
                analysis);

        Assert.That(result.Reference, Is.SameAs(reference));

        Assert.That(
            result.Association,
            Is.SameAs(analysis.Associations[0]));
    }

    [Test]
    public void Resolve_RejectsNullReference()
    {
        var analysis =
            ReferenceTemplateAssociationAnalyzer.Analyze("");

        Assert.Throws<ArgumentNullException>(
            () => ReferenceTemplateGroupResolver.Resolve(
                null!,
                analysis));
    }

    [Test]
    public void Resolve_RejectsNullAnalysis()
    {
        var scan =
            ArticleReferenceScanner.Scan(
                "<ref>Source</ref>");

        Assert.Throws<ArgumentNullException>(
            () => ReferenceTemplateGroupResolver.Resolve(
                scan.References[0],
                null!));
    }
}