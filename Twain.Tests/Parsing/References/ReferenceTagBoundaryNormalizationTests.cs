using NUnit.Framework;
using Twain.Core.Parse;
using Twain.Core.Parse.References;

namespace Twain.Tests.Parsing.References;

[TestFixture]
public class ReferenceTagBoundaryNormalizationTests
    : RequiresInitialization
{
    [TestCase("<REF>", "<ref>")]
    [TestCase("<Ref>", "<ref>")]
    [TestCase("<rEF>", "<ref>")]
    [TestCase("<rEf>", "<ref>")]
    [TestCase("<reF>", "<ref>")]
    [TestCase("<REf>", "<ref>")]
    [TestCase("<ReF>", "<ref>")]
    [TestCase("<REF/>", "<ref/>")]
    [TestCase("<REF />", "<ref />")]
    [TestCase("<REF >", "<ref >")]
    public void NormalizeReferenceTagBoundaries_NormalizesOpeningTags(
        string input,
        string expected)
    {
        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo(expected));
    }

    [TestCase("</REF>")]
    [TestCase("</Ref>")]
    [TestCase("</rEF>")]
    [TestCase("</rEf>")]
    [TestCase("</reF>")]
    [TestCase("</REf>")]
    [TestCase("</ReF>")]
    [TestCase("</ ref>")]
    [TestCase("< /ref>")]
    [TestCase("< / ref >")]
    [TestCase("</ref >")]
    [TestCase("</ref   >")]
    [TestCase("</\tref>")]
    [TestCase("</ref\t>")]
    [TestCase("</ REF >")]
    [TestCase("< / REF >")]
    public void NormalizeReferenceTagBoundaries_NormalizesClosingTags(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo("</ref>"));
    }

    [TestCase(
        "<REF name=\"Smith\">",
        "<ref name=\"Smith\">")]
    [TestCase(
        "<REF name='Smith'/>",
        "<ref name='Smith'/>")]
    [TestCase(
        "<REF name=Smith />",
        "<ref name=Smith />")]
    [TestCase(
        "<REF name = \"Smith\" />",
        "<ref name = \"Smith\" />")]
    [TestCase(
        "<REF NAME=\"Smith\"/>",
        "<ref NAME=\"Smith\"/>")]
    [TestCase(
        "<REF group=\"Notes\">",
        "<ref group=\"Notes\">")]
    [TestCase(
        "<REF details=\"Page 12\">",
        "<ref details=\"Page 12\">")]
    [TestCase(
        "<REF follow=\"Smith\">",
        "<ref follow=\"Smith\">")]
    [TestCase(
        "<REF dir=\"rtl\">",
        "<ref dir=\"rtl\">")]
    [TestCase(
        "<REF custom=\"Value\">",
        "<ref custom=\"Value\">")]
    [TestCase(
        "<REF name=\"Smith\" group=\"Notes\"/>",
        "<ref name=\"Smith\" group=\"Notes\"/>")]
    [TestCase(
        "<REF details=\"Page 12\" name=\"Smith\"/>",
        "<ref details=\"Page 12\" name=\"Smith\"/>")]
    [TestCase(
        "<REF name=\"Smith\" name=\"Jones\"/>",
        "<ref name=\"Smith\" name=\"Jones\"/>")]
    public void NormalizeReferenceTagBoundaries_PreservesAttributes(
        string input,
        string expected)
    {
        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo(expected));
    }

    [TestCase("")]
    [TestCase("Ordinary article text.")]
    [TestCase("<ref>")]
    [TestCase("</ref>")]
    [TestCase("<ref/>")]
    [TestCase("<ref />")]
    [TestCase("<references/>")]
    [TestCase("<REFERENCES/>")]
    [TestCase("<references></references>")]
    [TestCase("<REFERENCES></REFERENCES>")]
    [TestCase("<refname=\"Smith\">")]
    [TestCase("<reference>")]
    [TestCase("</reference>")]
    [TestCase("<REFNAME=\"Smith\">")]
    [TestCase("<REF name=\"Unclosed>")]
    [TestCase("</ref")]
    [TestCase("</ref extra>")]
    [TestCase("</ref/>")]
    [TestCase("<red>")]
    [TestCase("</red>")]
    public void NormalizeReferenceTagBoundaries_PreservesOtherMarkup(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo(input));
    }

    [TestCase("<!-- <REF>Source</ REF > -->")]
    [TestCase("<nowiki><REF>Source</ REF ></nowiki>")]
    [TestCase("<pre><REF>Source</ REF ></pre>")]
    [TestCase("<source><REF>Source</ REF ></source>")]
    [TestCase(
        "<syntaxhighlight><REF>Source</ REF ></syntaxhighlight>")]
    [TestCase("<NOWIKI><REF>Source</ REF ></NOWIKI>")]
    public void NormalizeReferenceTagBoundaries_PreservesProtectedRegions(
        string input)
    {
        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo(input));
    }

    [TestCase("<!-- Unclosed")]
    [TestCase("<nowiki>Unclosed")]
    [TestCase("<pre>Unclosed")]
    [TestCase("<source>Unclosed")]
    [TestCase("<syntaxhighlight>Unclosed")]
    public void NormalizeReferenceTagBoundaries_IncompleteProtectionPreventsChanges(
        string incompleteRegion)
    {
        string input =
            "<REF>Source</ REF >" + incompleteRegion;

        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo(input));
    }

    [Test]
    public void NormalizeReferenceTagBoundaries_PreservesContent()
    {
        const string input =
            "<REF>  {{cite book|title=Example}}  </ REF >";

        const string expected =
            "<ref>  {{cite book|title=Example}}  </ref>";

        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo(expected));
    }

    [Test]
    public void NormalizeReferenceTagBoundaries_PreservesEmbeddedProtection()
    {
        const string input =
            "<REF>" +
            "<nowiki><REF>Example</ REF ></nowiki>" +
            "<!-- </ REF > -->" +
            "</ REF >";

        const string expected =
            "<ref>" +
            "<nowiki><REF>Example</ REF ></nowiki>" +
            "<!-- </ REF > -->" +
            "</ref>";

        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo(expected));
    }

    [Test]
    public void NormalizeReferenceTagBoundaries_HandlesMultipleReferences()
    {
        const string input =
            "<REF>First</ REF >" +
            "<Ref name=\"Smith\">Second</ref >" +
            "<REF name=\"Smith\"/>";

        const string expected =
            "<ref>First</ref>" +
            "<ref name=\"Smith\">Second</ref>" +
            "<ref name=\"Smith\"/>";

        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo(expected));
    }

    [Test]
    public void NormalizeReferenceTagBoundaries_HandlesNativeReferenceLists()
    {
        const string input =
            "<references>" +
            "<REF name=\"Smith\">Source</ REF >" +
            "</references>";

        const string expected =
            "<references>" +
            "<ref name=\"Smith\">Source</ref>" +
            "</references>";

        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo(expected));
    }

    [Test]
    public void NormalizeReferenceTagBoundaries_PreservesUnicodePositions()
    {
        const string input =
            "漢字😀<REF>Source</ REF >";

        const string expected =
            "漢字😀<ref>Source</ref>";

        Assert.That(
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input),
            Is.EqualTo(expected));
    }

    [Test]
    public void NormalizeReferenceTagBoundaries_IsIdempotent()
    {
        const string input =
            "<REF name=\"Smith\">Source</ REF >" +
            "<!-- <REF>Example</ REF > -->";

        string first =
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                input);

        string second =
            ReferenceTagSimplifier.NormalizeReferenceTagBoundaries(
                first);

        Assert.That(second, Is.EqualTo(first));
    }

    [TestCase("<REF>Source</REF>", "<ref>Source</ref>")]
    [TestCase("<ref>Source</ ref>", "<ref>Source</ref>")]
    [TestCase("<REF> Source </ REF >", "<ref>Source</ref>")]
    [TestCase("<ref> </ ref>", "")]
    [TestCase("<REF> </ REF >", "")]
    [TestCase("<ref><ref> </ ref></ref>", "")]
    public void FixReferenceTags_NormalizesBeforeStructuredProcessing(
        string input,
        string expected)
    {
        Assert.That(
            Parsers.FixReferenceTags(input),
            Is.EqualTo(expected));
    }
}