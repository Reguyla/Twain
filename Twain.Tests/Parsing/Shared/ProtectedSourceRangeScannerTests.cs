using NUnit.Framework;
using Twain.Core.Parse.Shared;

namespace Twain.Tests.Parsing.Shared;

[TestFixture]
public class ProtectedSourceRangeScannerTests
{
    [TestCase("")]
    [TestCase("Ordinary article text.")]
    [TestCase("<ref>Source</ref>")]
    [TestCase("<ref name=\"Smith\" />")]
    [TestCase("<references />")]
    [TestCase("{{cite book|title=Example}}")]
    [TestCase("[[Article]]")]
    [TestCase("<div>Text</div>")]
    public void TryScan_NoProtectedRegions(string input)
    {
        bool success = ProtectedSourceRangeScanner.TryScan(
            input,
            out var ranges);

        Assert.That(success, Is.True);
        Assert.That(ranges, Is.Empty);
    }

    [TestCase("<!---->")]
    [TestCase("<!-- Comment -->")]
    [TestCase("<nowiki>Example</nowiki>")]
    [TestCase("<pre>Example</pre>")]
    [TestCase("<source>Example</source>")]
    [TestCase("<syntaxhighlight>Example</syntaxhighlight>")]
    [TestCase("<syntaxhighlight lang=\"xml\">Example</syntaxhighlight>")]
    [TestCase("<NOWIKI>Example</NOWIKI>")]
    [TestCase("<nowiki />")]
    [TestCase("<nowiki/>")]
    [TestCase("<pre />")]
    [TestCase("<source />")]
    [TestCase("<syntaxhighlight />")]
    [TestCase("<nowiki>Example</nowiki >")]
    [TestCase("<!--\r\nExample\r\n-->")]
    public void TryScan_IdentifiesCompleteProtectedRegion(
        string input)
    {
        bool success = ProtectedSourceRangeScanner.TryScan(
            input,
            out var ranges);

        Assert.That(success, Is.True);
        Assert.That(ranges, Has.Count.EqualTo(1));

        Assert.That(ranges[0].Start, Is.EqualTo(0));
        Assert.That(ranges[0].Length, Is.EqualTo(input.Length));
        Assert.That(ranges[0].End, Is.EqualTo(input.Length));
    }

    [TestCase("<!-- Comment -->")]
    [TestCase("<nowiki>Example</nowiki>")]
    [TestCase("<pre>Example</pre>")]
    [TestCase("<syntaxhighlight lang=\"xml\">Example</syntaxhighlight>")]
    public void TryScan_PreservesAbsoluteSourcePositions(
        string protectedText)
    {
        const string prefix = "Article text.\r\n";
        const string suffix = "\r\nRemaining text.";

        string input = prefix + protectedText + suffix;

        bool success = ProtectedSourceRangeScanner.TryScan(
            input,
            out var ranges);

        Assert.That(success, Is.True);
        Assert.That(ranges, Has.Count.EqualTo(1));

        var range = ranges[0];

        Assert.That(range.Start, Is.EqualTo(prefix.Length));
        Assert.That(range.Length, Is.EqualTo(protectedText.Length));

        Assert.That(
            input.Substring(range.Start, range.Length),
            Is.EqualTo(protectedText));
    }

    [TestCase("<!-- <nowiki>Example</nowiki> -->")]
    [TestCase("<nowiki><!-- Comment --></nowiki>")]
    [TestCase("<pre><ref>Source</ref></pre>")]
    [TestCase("<source><REF>Source</REF></source>")]
    [TestCase("<nowiki><references /></nowiki>")]
    [TestCase("<!-- <nowiki>Unclosed -->")]
    [TestCase("<nowiki><!-- Unclosed</nowiki>")]
    public void TryScan_DoesNotInterpretProtectedContent(
        string input)
    {
        bool success = ProtectedSourceRangeScanner.TryScan(
            input,
            out var ranges);

        Assert.That(success, Is.True);
        Assert.That(ranges, Has.Count.EqualTo(1));
        Assert.That(ranges[0].Length, Is.EqualTo(input.Length));
    }

    [Test]
    public void TryScan_DiscoversMultipleRegionsInSourceOrder()
    {
        string[] protectedRegions =
        [
            "<!-- First -->",
            "<nowiki>Second</nowiki>",
            "<pre>Third</pre>",
            "<source>Fourth</source>",
            "<syntaxhighlight>Fifth</syntaxhighlight>"
        ];

        string input = string.Join(
            "<ref>Source</ref>",
            protectedRegions);

        bool success = ProtectedSourceRangeScanner.TryScan(
            input,
            out var ranges);

        Assert.That(success, Is.True);
        Assert.That(
            ranges,
            Has.Count.EqualTo(protectedRegions.Length));

        for (int i = 0; i < ranges.Count; i++)
        {
            Assert.That(
                input.Substring(
                    ranges[i].Start,
                    ranges[i].Length),
                Is.EqualTo(protectedRegions[i]));

            if (i > 0)
            {
                Assert.That(
                    ranges[i].Start,
                    Is.GreaterThanOrEqualTo(
                        ranges[i - 1].End));
            }
        }
    }

    [Test]
    public void TryScan_HandlesAdjacentProtectedRegions()
    {
        const string first = "<!-- First -->";
        const string second = "<nowiki>Second</nowiki>";

        string input = first + second;

        bool success = ProtectedSourceRangeScanner.TryScan(
            input,
            out var ranges);

        Assert.That(success, Is.True);
        Assert.That(ranges, Has.Count.EqualTo(2));

        Assert.That(
            ranges[0].End,
            Is.EqualTo(ranges[1].Start));

        Assert.That(
            ranges[1].End,
            Is.EqualTo(input.Length));
    }

    [TestCase("<!--")]
    [TestCase("<!-- Unclosed comment")]
    [TestCase("<nowiki>")]
    [TestCase("<nowiki>Unclosed region")]
    [TestCase("<pre>Unclosed region")]
    [TestCase("<source>Unclosed region")]
    [TestCase("<syntaxhighlight>Unclosed region")]
    [TestCase("<syntaxhighlight lang=\"xml")]
    [TestCase("<nowiki")]
    public void TryScan_RejectsIncompleteProtectedRegions(
        string input)
    {
        bool success = ProtectedSourceRangeScanner.TryScan(
            input,
            out var ranges);

        Assert.That(success, Is.False);
        Assert.That(ranges, Is.Empty);
    }

    [TestCase("<!-- Unclosed")]
    [TestCase("<nowiki>Unclosed")]
    [TestCase("<pre>Unclosed")]
    public void TryScan_DoesNotReturnPartialInventory(
        string incompleteRegion)
    {
        string input =
            "<!-- Complete comment -->" +
            "<nowiki>Complete region</nowiki>" +
            incompleteRegion;

        bool success = ProtectedSourceRangeScanner.TryScan(
            input,
            out var ranges);

        Assert.That(success, Is.False);
        Assert.That(ranges, Is.Empty);
    }

    [Test]
    public void TryScan_DistinguishesActiveAndProtectedReferences()
    {
        const string active = "<ref>Source</ref>";
        const string comment = "<!-- <ref>Source</ref> -->";
        const string nowiki = "<nowiki><ref>Source</ref></nowiki>";

        string input = active + comment + nowiki;

        bool success = ProtectedSourceRangeScanner.TryScan(
            input,
            out var ranges);

        Assert.That(success, Is.True);
        Assert.That(ranges, Has.Count.EqualTo(2));

        Assert.That(
            ranges.Any(r => r.Overlaps(0, active.Length)),
            Is.False);

        Assert.That(
            ranges[0].Overlaps(active.Length, comment.Length),
            Is.True);

        Assert.That(
            ranges[1].Overlaps(
                active.Length + comment.Length,
                nowiki.Length),
            Is.True);
    }

    [Test]
    public void TryScan_RejectsNullInput()
    {
        Assert.Throws<ArgumentNullException>(() =>
            ProtectedSourceRangeScanner.TryScan(
                null!,
                out _));
    }
}