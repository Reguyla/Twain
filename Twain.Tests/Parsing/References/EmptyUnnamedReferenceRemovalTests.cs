using NUnit.Framework;
using Twain.Core.Parse;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class EmptyUnnamedReferenceRemovalTests
    : RequiresInitialization
{
    [TestCase("<ref></ref>")]
    [TestCase("<ref> </ref>")]
    [TestCase("<ref>    </ref>")]
    [TestCase("<ref>\t</ref>")]
    [TestCase("<ref>\r\n</ref>")]
    [TestCase("<ref>\n\t </ref>")]
    [TestCase("<REF></REF>")]
    [TestCase("<Ref></Ref>")]
    [TestCase("<ref ></ref>")]
    [TestCase("<ref > </ref >")]
    public void RemoveEmptyUnnamedReferences_RemovesEmptyReferences(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.Empty);
    }

    [TestCase("")]
    [TestCase("Ordinary article text.")]
    [TestCase("<ref>Source</ref>")]
    [TestCase("<ref>0</ref>")]
    [TestCase("<ref>.</ref>")]
    [TestCase("<ref>{{cite book}}</ref>")]
    [TestCase("<ref>[[Article]]</ref>")]
    [TestCase("<ref><br></ref>")]
    [TestCase("<ref><!-- Comment --></ref>")]
    [TestCase("<ref><nowiki /></ref>")]
    [TestCase("<ref />")]
    [TestCase("<ref/>")]
    public void RemoveEmptyUnnamedReferences_PreservesOtherContent(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo(input));
    }

    [TestCase("<ref name=\"Smith\"></ref>")]
    [TestCase("<ref name='Smith'></ref>")]
    [TestCase("<ref name=Smith></ref>")]
    [TestCase("<ref name=\"\"></ref>")]
    [TestCase("<ref name=\"Smith\" />")]
    [TestCase("<ref group=\"notes\"></ref>")]
    [TestCase("<ref details=\"Page 12\"></ref>")]
    [TestCase("<ref follow=\"Smith\"></ref>")]
    [TestCase("<ref dir=\"rtl\"></ref>")]
    [TestCase("<ref custom=\"value\"></ref>")]
    [TestCase("<ref name=\"Smith\" details=\"Page 12\"></ref>")]
    [TestCase("<ref name=\"Smith\" group=\"notes\"></ref>")]
    [TestCase("<ref name=\"Smith\" name=\"Jones\"></ref>")]
    public void RemoveEmptyUnnamedReferences_PreservesAttributes(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo(input));
    }

    [TestCase("<!-- <ref></ref> -->")]
    [TestCase("<nowiki><ref></ref></nowiki>")]
    [TestCase("<pre><ref></ref></pre>")]
    [TestCase("<source><ref></ref></source>")]
    [TestCase("<syntaxhighlight><ref></ref></syntaxhighlight>")]
    [TestCase("<NOWIKI><ref></ref></NOWIKI>")]
    public void RemoveEmptyUnnamedReferences_PreservesProtectedRegions(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo(input));
    }

    [TestCase("<references><ref></ref></references>")]
    [TestCase("<references><ref> </ref></references>")]
    [TestCase("<references group=\"notes\"><ref></ref></references>")]
    public void RemoveEmptyUnnamedReferences_PreservesReferenceLists(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo(input));
    }

    [TestCase("<ref>Unclosed")]
    [TestCase("<ref name=\"Unclosed>")]
    [TestCase("<ref><ref>Nested</ref></ref>")]
    [TestCase("<!-- Unclosed")]
    [TestCase("<nowiki>Unclosed")]
    [TestCase("<references>Unclosed")]
    public void RemoveEmptyUnnamedReferences_IncompleteScanPreventsChanges(
        string incompleteMarkup)
    {
        string input =
            "<ref></ref>" + incompleteMarkup;

        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo(input));
    }

    [Test]
    public void RemoveEmptyUnnamedReferences_RemovesMultipleOccurrences()
    {
        const string input =
            "First<ref></ref>" +
            "Second<ref> </ref>" +
            "Third<ref></ref>";

        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo("FirstSecondThird"));
    }

    [Test]
    public void RemoveEmptyUnnamedReferences_HandlesAdjacentReferences()
    {
        const string input =
            "<ref></ref>" +
            "<ref> </ref>" +
            "<ref>Source</ref>" +
            "<ref></ref>";

        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo("<ref>Source</ref>"));
    }

    [Test]
    public void RemoveEmptyUnnamedReferences_PreservesMixedReferences()
    {
        const string input =
            "<ref></ref>" +
            "<ref name=\"Smith\" />" +
            "<ref group=\"notes\"></ref>" +
            "<ref>Source</ref>" +
            "<ref></ref>";

        const string expected =
            "<ref name=\"Smith\" />" +
            "<ref group=\"notes\"></ref>" +
            "<ref>Source</ref>";

        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo(expected));
    }

    [Test]
    public void RemoveEmptyUnnamedReferences_PreservesIdenticalProtectedText()
    {
        const string input =
            "<ref></ref>" +
            "<!-- <ref></ref> -->" +
            "<nowiki><ref></ref></nowiki>" +
            "<ref></ref>";

        const string expected =
            "<!-- <ref></ref> -->" +
            "<nowiki><ref></ref></nowiki>";

        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo(expected));
    }

    [Test]
    public void RemoveEmptyUnnamedReferences_PreservesUnicodePositions()
    {
        const string input =
            "漢字😀<ref></ref>Example<ref> </ref>";

        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo("漢字😀Example"));
    }

    [Test]
    public void RemoveEmptyUnnamedReferences_IsIdempotent()
    {
        const string input =
            "<ref></ref>" +
            "<ref>Source</ref>" +
            "<ref name=\"Smith\" />" +
            "<!-- <ref></ref> -->";

        string first =
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input);

        string second =
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                first);

        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void FixReferenceTags_RemovesEmptyUnnamedReferences()
    {
        const string input =
            "<ref></ref>" +
            "<ref>Source</ref>" +
            "<ref> </ref>";

        Assert.That(
            Parsers.FixReferenceTags(input),
            Is.EqualTo("<ref>Source</ref>"));
    }

    [Test]
    public void FixReferenceTags_PreservesProtectedEmptyReferences()
    {
        const string input =
            "<ref></ref>" +
            "<!-- <ref></ref> -->" +
            "<nowiki><ref></ref></nowiki>";

        const string expected =
            "<!-- <ref></ref> -->" +
            "<nowiki><ref></ref></nowiki>";

        Assert.That(
            Parsers.FixReferenceTags(input),
            Is.EqualTo(expected));
    }

    [TestCase("<ref><ref> </ref></ref>")]
    [TestCase("<ref><ref></ref></ref>")]
    [TestCase("<ref> <ref> </ref> </ref>")]
    [TestCase("<ref><ref><ref></ref></ref></ref>")]
    [TestCase("<ref><ref></ref><ref></ref></ref>")]
    [TestCase("<ref>\r\n<ref>\t</ref>\r\n</ref>")]
    public void RemoveEmptyUnnamedReferences_RecoversEmptyNestedReferences(
    string input)
    {
        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.Empty);
    }

    [TestCase("<ref><ref>Source</ref></ref>")]
    [TestCase("<ref>Source<ref></ref></ref>")]
    [TestCase("<ref><ref></ref>Source</ref>")]
    [TestCase("<ref><ref name=\"Smith\"></ref></ref>")]
    [TestCase("<ref><ref group=\"notes\"></ref></ref>")]
    [TestCase("<ref><ref></ref>")]
    [TestCase("<ref><ref><!-- Comment --></ref></ref>")]
    [TestCase("<ref><ref><nowiki /></ref></ref>")]
    [TestCase("<!-- <ref><ref></ref></ref> -->")]
    [TestCase("<nowiki><ref><ref></ref></ref></nowiki>")]
    public void RemoveEmptyUnnamedReferences_PreservesUnsafeNestedReferences(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo(input));
    }

    [TestCase("<!-- Unclosed")]
    [TestCase("<nowiki>Unclosed")]
    [TestCase("<ref>Unclosed")]
    public void RemoveEmptyUnnamedReferences_RejectsIncompleteRecovery(
        string incompleteMarkup)
    {
        string input =
            "<ref><ref></ref></ref>" +
            incompleteMarkup;

        Assert.That(
            ReferenceTagSimplifier.RemoveEmptyUnnamedReferences(
                input),
            Is.EqualTo(input));
    }

    [Test]
    public void FixReferenceTags_RemovesEmptyNestedReferences()
    {
        Assert.That(
            Parsers.FixReferenceTags(
                "<ref><ref> </ref></ref>"),
            Is.Empty);
    }
}