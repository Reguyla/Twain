using NUnit.Framework;
using Twain.Core.Parse;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class FixReferenceTagsProtectionTests
    : RequiresInitialization
{
    [TestCase("<!-- {0} -->")]
    [TestCase("<nowiki>{0}</nowiki>")]
    [TestCase("<pre>{0}</pre>")]
    [TestCase("<source>{0}</source>")]
    [TestCase("<syntaxhighlight>{0}</syntaxhighlight>")]
    [TestCase("<NOWIKI>{0}</NOWIKI>")]
    public void FixReferenceTags_PreservesProtectedMarkup(
        string format)
    {
        const string markup =
            "<REF>Source</REF>" +
            "<ref></ref>" +
            "<ref name=\"Smith\" //>" +
            "<ref name=\"\"Smith\"/>";

        string input = string.Format(format, markup);

        Assert.That(
            Parsers.FixReferenceTags(input),
            Is.EqualTo(input));
    }

    [TestCase("<!-- <ref></ref> -->")]
    [TestCase("<nowiki><ref></ref></nowiki>")]
    [TestCase("<pre><ref></ref></pre>")]
    [TestCase("<source><ref></ref></source>")]
    [TestCase(
        "<syntaxhighlight><ref></ref></syntaxhighlight>")]
    public void FixReferenceTags_ProtectedEmptyReferencesTerminate(
        string input)
    {
        Assert.That(
            Parsers.FixReferenceTags(input),
            Is.EqualTo(input));
    }

    [Test]
    public void FixReferenceTags_RemovesOnlyActiveEmptyReferences()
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
            Parsers.FixReferenceTags(input),
            Is.EqualTo(expected));
    }

    [Test]
    public void FixReferenceTags_CorrectsOnlyActiveCapitalization()
    {
        const string input =
            "<REF>Source</REF> " +
            "<!-- <REF>Source</REF> --> " +
            "<nowiki><REF>Source</REF></nowiki>";

        const string expected =
            "<ref>Source</ref> " +
            "<!-- <REF>Source</REF> --> " +
            "<nowiki><REF>Source</REF></nowiki>";

        Assert.That(
            Parsers.FixReferenceTags(input),
            Is.EqualTo(expected));
    }

    [Test]
    public void FixReferenceTags_CorrectsOnlyActiveMalformedTags()
    {
        const string input =
            "<ref name=\"Smith\" //>" +
            "<!-- <ref name=\"Smith\" //> -->" +
            "<nowiki><ref name=\"Smith\" //></nowiki>";

        const string expected =
            "<ref name=\"Smith\"/>" +
            "<!-- <ref name=\"Smith\" //> -->" +
            "<nowiki><ref name=\"Smith\" //></nowiki>";

        Assert.That(
            Parsers.FixReferenceTags(input),
            Is.EqualTo(expected));
    }

    [Test]
    public void FixReferenceTags_PreservesProtectedClosingTags()
    {
        const string input =
            "<ref>Source</ ref>" +
            "<!-- </ ref> -->" +
            "<nowiki></ ref></nowiki>";

        const string expected =
            "<ref>Source</ref>" +
            "<!-- </ ref> -->" +
            "<nowiki></ ref></nowiki>";

        Assert.That(
            Parsers.FixReferenceTags(input),
            Is.EqualTo(expected));
    }

    [TestCase("<!-- Unclosed comment")]
    [TestCase("<nowiki>Unclosed region")]
    [TestCase("<pre>Unclosed region")]
    [TestCase("<source>Unclosed region")]
    [TestCase("<syntaxhighlight>Unclosed region")]
    public void FixReferenceTags_IncompleteProtectionPreventsChanges(
        string incompleteRegion)
    {
        string input =
            "<REF>Source</REF><ref></ref>" +
            incompleteRegion;

        Assert.That(
            Parsers.FixReferenceTags(input),
            Is.EqualTo(input));
    }

    [Test]
    public void FixReferenceTags_PreservesProtectedReferenceContent()
    {
        const string input =
            "<ref>Source " +
            "<nowiki><ref></ref></nowiki>" +
            "</ref>";

        Assert.That(
            Parsers.FixReferenceTags(input),
            Is.EqualTo(input));
    }

    [Test]
    public void FixReferenceTags_ProtectedProcessingIsIdempotent()
    {
        const string input =
            "<REF>Source</REF>" +
            "<ref></ref>" +
            "<!-- <ref></ref> -->" +
            "<nowiki><REF>Source</REF></nowiki>";

        string first = Parsers.FixReferenceTags(input);
        string second = Parsers.FixReferenceTags(first);

        Assert.That(second, Is.EqualTo(first));
    }
}