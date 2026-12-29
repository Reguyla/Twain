using System.Text.RegularExpressions;
using NUnit.Framework;
using Twain.Core.Parse.Shared;

namespace Twain.Tests.Parsing.Shared;

[TestFixture]
public class ProtectedRegexReplacementTests
{
    [Test]
    public void Replace_ProcessesUnprotectedText()
    {
        Assert.That(
            ProtectedRegexReplacement.Replace(
                "old old old",
                "old",
                "new"),
            Is.EqualTo("new new new"));
    }

    [TestCase("<!-- old -->")]
    [TestCase("<nowiki>old</nowiki>")]
    [TestCase("<pre>old</pre>")]
    [TestCase("<source>old</source>")]
    [TestCase("<syntaxhighlight>old</syntaxhighlight>")]
    [TestCase("<NOWIKI>old</NOWIKI>")]
    public void Replace_PreservesProtectedRegions(
        string protectedText)
    {
        string input = "old " + protectedText + " old";
        string expected = "new " + protectedText + " new";

        Assert.That(
            ProtectedRegexReplacement.Replace(
                input,
                "old",
                "new"),
            Is.EqualTo(expected));
    }

    [TestCase("<!-- old")]
    [TestCase("<nowiki>old")]
    [TestCase("<pre>old")]
    [TestCase("<source>old")]
    [TestCase("<syntaxhighlight>old")]
    public void Replace_IncompleteRegionPreventsChanges(
        string incompleteRegion)
    {
        string input = "old " + incompleteRegion;

        Assert.That(
            ProtectedRegexReplacement.Replace(
                input,
                "old",
                "new"),
            Is.EqualTo(input));
    }

    [Test]
    public void Replace_SupportsNumberedCaptureGroups()
    {
        Assert.That(
            ProtectedRegexReplacement.Replace(
                "abc123 <!-- abc123 -->",
                @"([a-z]+)(\d+)",
                "$2$1"),
            Is.EqualTo("123abc <!-- abc123 -->"));
    }

    [Test]
    public void Replace_SupportsNamedCaptureGroups()
    {
        Assert.That(
            ProtectedRegexReplacement.Replace(
                "abc123 <!-- abc123 -->",
                @"(?<letters>[a-z]+)(?<numbers>\d+)",
                "${numbers}${letters}"),
            Is.EqualTo("123abc <!-- abc123 -->"));
    }

    [Test]
    public void Replace_SupportsMatchEvaluators()
    {
        Assert.That(
            ProtectedRegexReplacement.Replace(
                "old <!-- old --> old",
                new Regex("old"),
                match => match.Value.ToUpperInvariant()),
            Is.EqualTo("OLD <!-- old --> OLD"));
    }

    [Test]
    public void Replace_DoesNotEvaluateProtectedMatches()
    {
        int evaluations = 0;

        string result = ProtectedRegexReplacement.Replace(
            "old <!-- old --> old",
            new Regex("old"),
            match =>
            {
                evaluations++;
                return "new";
            });

        Assert.That(
            result,
            Is.EqualTo("new <!-- old --> new"));

        Assert.That(evaluations, Is.EqualTo(2));
    }

    [TestCase(@"before.*?inside")]
    [TestCase(@"inside.*?after")]
    [TestCase(@"before.*?after")]
    public void Replace_RejectsOverlappingMatches(
        string pattern)
    {
        const string input =
            "before <!-- inside --> after";

        Assert.That(
            ProtectedRegexReplacement.Replace(
                input,
                pattern,
                "replacement"),
            Is.EqualTo(input));
    }

    [Test]
    public void Replace_DoesNotCreateArtificialAdjacency()
    {
        const string input =
            "before<!-- comment -->after";

        Assert.That(
            ProtectedRegexReplacement.Replace(
                input,
                "beforeafter",
                "replacement"),
            Is.EqualTo(input));
    }

    [Test]
    public void Replace_RecalculatesPositionsAfterChanges()
    {
        const string input =
            "a <!-- a b --> b";

        string first = ProtectedRegexReplacement.Replace(
            input,
            "a",
            "long replacement");

        string second = ProtectedRegexReplacement.Replace(
            first,
            "b",
            "updated");

        Assert.That(
            second,
            Is.EqualTo(
                "long replacement <!-- a b --> updated"));
    }

    [Test]
    public void Replace_SupportsRemoval()
    {
        Assert.That(
            ProtectedRegexReplacement.Replace(
                "old<!-- old -->old",
                "old",
                string.Empty),
            Is.EqualTo("<!-- old -->"));
    }

    [Test]
    public void Replace_PreservesRegexOptions()
    {
        Assert.That(
            ProtectedRegexReplacement.Replace(
                "OLD <!-- OLD --> Old",
                new Regex(
                    "old",
                    RegexOptions.IgnoreCase),
                "new"),
            Is.EqualTo("new <!-- OLD --> new"));
    }

    [Test]
    public void Replace_PreservesOriginalMatchContext()
    {
        Assert.That(
            ProtectedRegexReplacement.Replace(
                "before<!-- comment -->after",
                @"(?<=-->)after",
                "updated"),
            Is.EqualTo(
                "before<!-- comment -->updated"));
    }

    [Test]
    public void Replace_PreservesAdjacentProtectedRegions()
    {
        const string input =
            "old<!-- old --><nowiki>old</nowiki>old";

        const string expected =
            "new<!-- old --><nowiki>old</nowiki>new";

        Assert.That(
            ProtectedRegexReplacement.Replace(
                input,
                "old",
                "new"),
            Is.EqualTo(expected));
    }

    [Test]
    public void Replace_PreservesUnicodeSourcePositions()
    {
        Assert.That(
            ProtectedRegexReplacement.Replace(
                "😀 old <!-- 漢字 old --> old",
                "old",
                "new"),
            Is.EqualTo(
                "😀 new <!-- 漢字 old --> new"));
    }

    [Test]
    public void Replace_NoMatchesPreservesInput()
    {
        const string input = "Article text.";

        Assert.That(
            ProtectedRegexReplacement.Replace(
                input,
                "missing",
                "replacement"),
            Is.EqualTo(input));
    }
}