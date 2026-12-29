using NUnit.Framework;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ReferenceTagSimplifierTests
{
    [TestCase(
        "<ref name=\"Smith\"></ref>",
        "<ref name=\"Smith\" />")]
    [TestCase(
        "<ref name='Smith'></ref>",
        "<ref name='Smith' />")]
    [TestCase(
        "<ref name=Smith></ref>",
        "<ref name=Smith />")]
    [TestCase(
        "<ref name = \"Smith\" ></ref>",
        "<ref name = \"Smith\" />")]
    [TestCase(
        "<ref name= \"Smith\"></ref>",
        "<ref name= \"Smith\" />")]
    [TestCase(
        "<REF NAME=\"Smith\"></REF>",
        "<REF NAME=\"Smith\" />")]
    [TestCase(
        "<ref name=\"Smith\">   </ref>",
        "<ref name=\"Smith\" />")]
    [TestCase(
        "<ref name=\"Smith\">\r\n\t</ref>",
        "<ref name=\"Smith\" />")]
    [TestCase(
        "<ref name=\"Smith\" >< / ref >",
        "<ref name=\"Smith\" />")]
    [TestCase(
        "<ref name=\"Smith\" ></ ref>",
        "<ref name=\"Smith\" />")]
    [TestCase(
        "<ref name=\"Smith\" /></ref>",
        "<ref name=\"Smith\" />")]
    [TestCase(
        "<ref name=\"Smith\" /> </ref>",
        "<ref name=\"Smith\" />")]
    [TestCase(
        "<ref name='Smith'/> </ref>",
        "<ref name='Smith' />")]
    [TestCase(
        "<ref name=\"Smith 2025\"></ref>",
        "<ref name=\"Smith 2025\" />")]
    [TestCase(
        "<ref name=\"漢字\"></ref>",
        "<ref name=\"漢字\" />")]
    public void Simplify_TraditionalNamedReference(
        string input,
        string expected)
    {
        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(expected));
    }

    [TestCase("")]
    [TestCase("Article without references.")]
    [TestCase("<ref></ref>")]
    [TestCase("<ref> </ref>")]
    [TestCase("<ref name=\"Smith\" />")]
    [TestCase("<ref name=\"Smith\"/>")]
    [TestCase("<ref name=\"Smith\">Source</ref>")]
    [TestCase("<ref name=\"Smith\"><br></ref>")]
    [TestCase("<ref name=\"Smith\">{{cite book}}</ref>")]
    [TestCase("<ref name=\"Smith\"><!-- note --></ref>")]
    [TestCase("<ref name=\"Smith\"><nowiki> </nowiki></ref>")]
    [TestCase("<ref name=\"\"></ref>")]
    [TestCase("<ref name=\" \"></ref>")]
    [TestCase("<refname=\"Smith\"></ref>")]
    [TestCase("<references />")]
    public void Simplify_PreservesNonEligibleReferences(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(input));
    }

    [TestCase("<ref name=\"Smith\" group=\"notes\"></ref>")]
    [TestCase("<ref group=\"notes\" name=\"Smith\"></ref>")]
    [TestCase("<ref name=\"Smith\" details=\"p. 12\"></ref>")]
    [TestCase("<ref details=\"p. 12\" name=\"Smith\"></ref>")]
    [TestCase("<ref name=\"Smith\" details=\"\"></ref>")]
    [TestCase("<ref name=\"Smith\" dir=\"rtl\"></ref>")]
    [TestCase("<ref name=\"Smith\" follow=\"Jones\"></ref>")]
    [TestCase("<ref follow=\"Smith\"></ref>")]
    [TestCase("<ref name=\"Smith\" custom=\"value\"></ref>")]
    [TestCase("<ref name=\"Smith\" name=\"Jones\"></ref>")]
    [TestCase("<ref name=\"Smith\" NAME=\"Jones\"></ref>")]
    [TestCase("<ref name=\"Smith\" group=\"\" /> </ref>")]
    public void Simplify_PreservesComplexReferences(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(input));
    }

    [TestCase("<!-- <ref name=\"Smith\"></ref> -->")]
    [TestCase("<nowiki><ref name=\"Smith\"></ref></nowiki>")]
    [TestCase("<pre><ref name=\"Smith\"></ref></pre>")]
    [TestCase("<source><ref name=\"Smith\"></ref></source>")]
    [TestCase(
        "<syntaxhighlight lang=\"xml\">" +
        "<ref name=\"Smith\"></ref>" +
        "</syntaxhighlight>")]
    [TestCase(
        "<NOWIKI><ref name=\"Smith\"></ref></NOWIKI>")]
    [TestCase(
        "<!-- <ref name=\"Smith\" >< / ref > -->")]
    [TestCase(
        "<nowiki><ref name=\"Smith\" /> </ref></nowiki>")]
    public void Simplify_PreservesProtectedContent(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(input));
    }

    [Test]
    public void Simplify_ProcessesReferencesIndividually()
    {
        const string input =
            "First<ref name=\"Smith\"></ref> " +
            "Second<ref name=\"Smith\" details=\"p. 12\"></ref> " +
            "Third<ref name=\"Jones\"></ref>";

        const string expected =
            "First<ref name=\"Smith\" /> " +
            "Second<ref name=\"Smith\" details=\"p. 12\"></ref> " +
            "Third<ref name=\"Jones\" />";

        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(expected));
    }

    [Test]
    public void Simplify_PreservesIdenticalProtectedReferences()
    {
        const string input =
            "<ref name=\"Smith\"></ref> " +
            "<!-- <ref name=\"Smith\"></ref> --> " +
            "<nowiki><ref name=\"Smith\"></ref></nowiki> " +
            "<ref name=\"Smith\"></ref>";

        const string expected =
            "<ref name=\"Smith\" /> " +
            "<!-- <ref name=\"Smith\"></ref> --> " +
            "<nowiki><ref name=\"Smith\"></ref></nowiki> " +
            "<ref name=\"Smith\" />";

        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(expected));
    }

    [Test]
    public void Simplify_ProcessesAdjacentReferences()
    {
        const string input =
            "<ref name=\"Smith\"></ref>" +
            "<ref name=\"Jones\"></ref>" +
            "<ref name=\"Brown\"></ref>";

        const string expected =
            "<ref name=\"Smith\" />" +
            "<ref name=\"Jones\" />" +
            "<ref name=\"Brown\" />";

        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(expected));
    }

    [Test]
    public void Simplify_PreservesArticleFormatting()
    {
        const string input =
            "== Heading ==\r\n" +
            "Text <ref name=\"Smith\"></ref> text.\r\n" +
            "\r\n== References ==\r\n" +
            "{{Reflist}}";

        const string expected =
            "== Heading ==\r\n" +
            "Text <ref name=\"Smith\" /> text.\r\n" +
            "\r\n== References ==\r\n" +
            "{{Reflist}}";

        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(expected));
    }

    [Test]
    public void Simplify_ProcessesNativeReferenceLists()
    {
        const string input =
            "<references>" +
            "<ref name=\"Smith\"></ref>" +
            "<ref name=\"Jones\">Source</ref>" +
            "</references>";

        const string expected =
            "<references>" +
            "<ref name=\"Smith\" />" +
            "<ref name=\"Jones\">Source</ref>" +
            "</references>";

        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(expected));
    }

    [Test]
    public void Simplify_PreservesComplexListReferences()
    {
        const string input =
            "<references group=\"notes\">" +
            "<ref name=\"Smith\" details=\"p. 12\"></ref>" +
            "<ref name=\"Jones\">Source</ref>" +
            "</references>";

        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(input));
    }

    [TestCase("<ref name=\"Unclosed\">")]
    [TestCase("<ref name=\"Unclosed></ref>")]
    [TestCase("<ref name=Smith Jones></ref>")]
    [TestCase("<ref>Outer<ref>Inner</ref></ref>")]
    [TestCase("<!-- Unclosed comment")]
    [TestCase("<nowiki>Unclosed region")]
    [TestCase("<pre>Unclosed region")]
    [TestCase("<references>")]
    [TestCase("</references>")]
    public void Simplify_IncompleteStructurePreventsChanges(
        string incompleteContent)
    {
        string input =
            "<ref name=\"Smith\"></ref> " +
            incompleteContent;

        Assert.That(
            ReferenceTagSimplifier.Simplify(input),
            Is.EqualTo(input));
    }

    [Test]
    public void Simplify_IsIdempotent()
    {
        const string input =
            "Text<ref name=\"Smith\"></ref>" +
            "<ref name=\"Jones\" /> </ref>" +
            "<ref name=\"Brown\">Source</ref>";

        string first =
            ReferenceTagSimplifier.Simplify(input);

        string second =
            ReferenceTagSimplifier.Simplify(first);

        Assert.That(second, Is.EqualTo(first));
    }
}