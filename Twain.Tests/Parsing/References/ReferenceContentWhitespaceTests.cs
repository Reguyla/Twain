using NUnit.Framework;
using Twain.Core.Parse;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ReferenceContentWhitespaceTests
    : RequiresInitialization
{
    [TestCase(
        "<ref> Source</ref>",
        "<ref>Source</ref>")]
    [TestCase(
        "<ref>Source </ref>",
        "<ref>Source</ref>")]
    [TestCase(
        "<ref>   Source   </ref>",
        "<ref>Source</ref>")]
    [TestCase(
        "<ref>   Source text   </ref>",
        "<ref>Source text</ref>")]
    [TestCase(
        "<REF> Source </REF>",
        "<REF>Source</REF>")]
    [TestCase(
        "<ref > Source </ref >",
        "<ref >Source</ref >")]
    [TestCase(
        "<ref>   </ref>",
        "<ref></ref>")]
    [TestCase(
        "<ref>  漢字 😀  </ref>",
        "<ref>漢字 😀</ref>")]
    public void TrimReferenceContentWhitespace_TrimsContent(
        string input,
        string expected)
    {
        Assert.That(
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input),
            Is.EqualTo(expected));
    }

    [TestCase(
        "<ref name=\"Smith\"> Source </ref>",
        "<ref name=\"Smith\">Source</ref>")]
    [TestCase(
        "<ref name='Smith'> Source </ref>",
        "<ref name='Smith'>Source</ref>")]
    [TestCase(
        "<ref name=Smith> Source </ref>",
        "<ref name=Smith>Source</ref>")]
    [TestCase(
        "<ref name = \"Smith\"> Source </ref>",
        "<ref name = \"Smith\">Source</ref>")]
    [TestCase(
        "<ref name=\"Smith Jones\"> Source </ref>",
        "<ref name=\"Smith Jones\">Source</ref>")]
    [TestCase(
        "<ref NAME=\"Smith\"> Source </ref>",
        "<ref NAME=\"Smith\">Source</ref>")]
    public void TrimReferenceContentWhitespace_PreservesNamedTagFormatting(
        string input,
        string expected)
    {
        Assert.That(
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input),
            Is.EqualTo(expected));
    }

    [TestCase("")]
    [TestCase("Ordinary article text.")]
    [TestCase("<ref>Source</ref>")]
    [TestCase("<ref>Source   text</ref>")]
    [TestCase("<ref>\tSource\t</ref>")]
    [TestCase("<ref>\r\nSource\r\n</ref>")]
    [TestCase("<ref>\nSource\n</ref>")]
    [TestCase("<ref>\u00A0Source\u00A0</ref>")]
    [TestCase("<ref></ref>")]
    [TestCase("<ref />")]
    [TestCase("<ref/>")]
    [TestCase("<ref name=\"Smith\" />")]
    public void TrimReferenceContentWhitespace_PreservesOtherWhitespace(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input),
            Is.EqualTo(input));
    }

    [TestCase(
        "<ref> \tSource\t </ref>",
        "<ref>\tSource\t</ref>")]
    [TestCase(
        "<ref> \r\nSource\r\n </ref>",
        "<ref>\r\nSource\r\n</ref>")]
    [TestCase(
        "<ref> Source   text </ref>",
        "<ref>Source   text</ref>")]
    [TestCase(
        "<ref> Source\n  text </ref>",
        "<ref>Source\n  text</ref>")]
    public void TrimReferenceContentWhitespace_PreservesInternalWhitespace(
        string input,
        string expected)
    {
        Assert.That(
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input),
            Is.EqualTo(expected));
    }

    [TestCase("<ref group=\"notes\"> Source </ref>")]
    [TestCase("<ref details=\"Page 12\"> Source </ref>")]
    [TestCase("<ref follow=\"Smith\"> Source </ref>")]
    [TestCase("<ref dir=\"rtl\"> Source </ref>")]
    [TestCase("<ref custom=\"value\"> Source </ref>")]
    [TestCase("<ref name=\"\"> Source </ref>")]
    [TestCase(
        "<ref name=\"Smith\" group=\"notes\"> Source </ref>")]
    [TestCase(
        "<ref name=\"Smith\" details=\"Page 12\"> Source </ref>")]
    [TestCase(
        "<ref name=\"Smith\" name=\"Jones\"> Source </ref>")]
    public void TrimReferenceContentWhitespace_PreservesComplexReferences(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input),
            Is.EqualTo(input));
    }

    [TestCase("<!-- <ref> Source </ref> -->")]
    [TestCase("<nowiki><ref> Source </ref></nowiki>")]
    [TestCase("<pre><ref> Source </ref></pre>")]
    [TestCase("<source><ref> Source </ref></source>")]
    [TestCase(
        "<syntaxhighlight><ref> Source </ref></syntaxhighlight>")]
    public void TrimReferenceContentWhitespace_PreservesProtectedRegions(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input),
            Is.EqualTo(input));
    }

    [TestCase(
        "<ref> <!-- Comment --> </ref>",
        "<ref><!-- Comment --></ref>")]
    [TestCase(
        "<ref> <nowiki> Source </nowiki> </ref>",
        "<ref><nowiki> Source </nowiki></ref>")]
    [TestCase(
        "<ref> <pre> Source </pre> </ref>",
        "<ref><pre> Source </pre></ref>")]
    [TestCase(
        "<ref> {{cite book|title= Source }} </ref>",
        "<ref>{{cite book|title= Source }}</ref>")]
    [TestCase(
        "<ref> [[Article| Source ]] </ref>",
        "<ref>[[Article| Source ]]</ref>")]
    public void TrimReferenceContentWhitespace_PreservesEmbeddedContent(
        string input,
        string expected)
    {
        Assert.That(
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input),
            Is.EqualTo(expected));
    }

    [TestCase("<ref>Unclosed")]
    [TestCase("<ref name=\"Unclosed>")]
    [TestCase("<ref><ref>Nested</ref></ref>")]
    [TestCase("<!-- Unclosed")]
    [TestCase("<nowiki>Unclosed")]
    [TestCase("<references>Unclosed")]
    public void TrimReferenceContentWhitespace_IncompleteScanPreventsChanges(
        string incompleteMarkup)
    {
        string input =
            "<ref> Source </ref>" + incompleteMarkup;

        Assert.That(
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input),
            Is.EqualTo(input));
    }

    [Test]
    public void TrimReferenceContentWhitespace_HandlesMultipleReferences()
    {
        const string input =
            "<ref> First </ref>" +
            "<ref name=\"Smith\"> Second </ref>" +
            "<ref> Third </ref>";

        const string expected =
            "<ref>First</ref>" +
            "<ref name=\"Smith\">Second</ref>" +
            "<ref>Third</ref>";

        Assert.That(
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input),
            Is.EqualTo(expected));
    }

    [Test]
    public void TrimReferenceContentWhitespace_PreservesMixedReferences()
    {
        const string input =
            "<ref> First </ref>" +
            "<ref group=\"notes\"> Second </ref>" +
            "<!-- <ref> Third </ref> -->" +
            "<ref> Fourth </ref>";

        const string expected =
            "<ref>First</ref>" +
            "<ref group=\"notes\"> Second </ref>" +
            "<!-- <ref> Third </ref> -->" +
            "<ref>Fourth</ref>";

        Assert.That(
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input),
            Is.EqualTo(expected));
    }

    [Test]
    public void TrimReferenceContentWhitespace_IsIdempotent()
    {
        const string input =
            "<ref> Source </ref>" +
            "<ref name=\"Smith\"> Source </ref>";

        string first =
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                input);

        string second =
            ReferenceTagSimplifier.TrimReferenceContentWhitespace(
                first);

        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void FixReferenceTags_TrimsReferenceContent()
    {
        Assert.That(
            Parsers.FixReferenceTags(
                "<ref> Source </ref>"),
            Is.EqualTo("<ref>Source</ref>"));
    }

    [Test]
    public void FixReferenceTags_TrimsNamedReferenceContent()
    {
        Assert.That(
            Parsers.FixReferenceTags(
                "<ref name=\"Smith\"> Source </ref>"),
            Is.EqualTo("<ref name=\"Smith\">Source</ref>"));
    }

    [Test]
    public void FixReferenceTags_TrimsContentAfterClosingTagRepair()
    {
        Assert.That(
            Parsers.FixReferenceTags(
                "<ref> Source </ ref>"),
            Is.EqualTo("<ref>Source</ref>"));
    }
}