using NUnit.Framework;
using Twain.Core.Parse.Shared;

namespace Twain.Tests.Parsing.Shared;

[TestFixture]
public class TextModificationApplicatorTests
{
    [Test]
    public void TryApply_EmptyModifications()
    {
        const string source = "Original text";

        bool success = TextModificationApplicator.TryApply(
            source,
            Array.Empty<TextModification>(),
            out string result);

        Assert.That(success, Is.True);
        Assert.That(result, Is.EqualTo(source));
    }

    [TestCase("abcdef", 2, "cd", "XY", "abXYef")]
    [TestCase("abcdef", 0, "ab", "XY", "XYcdef")]
    [TestCase("abcdef", 4, "ef", "XY", "abcdXY")]
    [TestCase("abcdef", 2, "cd", "LONG", "abLONGef")]
    [TestCase("abcdef", 2, "cd", "X", "abXef")]
    [TestCase("abcdef", 0, "abcdef", "X", "X")]
    [TestCase("abcdef", 2, "cd", "", "abef")]
    [TestCase("abcdef", 0, "abcdef", "", "")]
    [TestCase("abcdef", 0, "", "X", "Xabcdef")]
    [TestCase("abcdef", 3, "", "X", "abcXdef")]
    [TestCase("abcdef", 6, "", "X", "abcdefX")]
    [TestCase("", 0, "", "X", "X")]
    [TestCase("abcdef", 2, "cd", "cd", "abcdef")]
    [TestCase("abcdef", 2, "", "", "abcdef")]
    public void TryApply_SingleModification(
        string source,
        int start,
        string originalText,
        string replacementText,
        string expected)
    {
        var modifications = new[]
        {
            new TextModification(
                start,
                originalText,
                replacementText)
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.True);
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void TryApply_MultipleModifications()
    {
        const string source = "abc def ghi";

        var modifications = new[]
        {
            new TextModification(0, "abc", "A"),
            new TextModification(4, "def", "LONG"),
            new TextModification(8, "ghi", "Z")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.True);
        Assert.That(result, Is.EqualTo("A LONG Z"));
    }

    [Test]
    public void TryApply_UnorderedModifications()
    {
        const string source = "abc def ghi";

        var modifications = new[]
        {
            new TextModification(8, "ghi", "Z"),
            new TextModification(0, "abc", "A"),
            new TextModification(4, "def", "LONG")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.True);
        Assert.That(result, Is.EqualTo("A LONG Z"));
    }

    [Test]
    public void TryApply_AdjacentModifications()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(0, "ab", "X"),
            new TextModification(2, "cd", "Y"),
            new TextModification(4, "ef", "Z")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.True);
        Assert.That(result, Is.EqualTo("XYZ"));
    }

    [Test]
    public void TryApply_ModifiesOnlySelectedOccurrence()
    {
        const string reference =
            "<ref name=\"Smith\"></ref>";

        const string replacement =
            "<ref name=\"Smith\" />";

        string source =
            reference + " " +
            reference + " " +
            reference;

        var modifications = new[]
        {
            new TextModification(
                reference.Length + 1,
                reference,
                replacement)
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.True);

        Assert.That(
            result,
            Is.EqualTo(
                reference + " " +
                replacement + " " +
                reference));
    }

    [TestCase(-1, "a", "X")]
    [TestCase(7, "", "X")]
    [TestCase(5, "fg", "X")]
    [TestCase(0, "ABC", "X")]
    [TestCase(2, "wrong", "X")]
    [TestCase(int.MaxValue, "a", "X")]
    [TestCase(int.MinValue, "a", "X")]
    [TestCase(6, "a", "X")]
    public void TryApply_InvalidModification(
        int start,
        string originalText,
        string replacementText)
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(
                start,
                originalText,
                replacementText)
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.False);
        Assert.That(result, Is.EqualTo(source));
    }

    [Test]
    public void TryApply_OverlappingModifications()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(1, "bcd", "X"),
            new TextModification(3, "de", "Y")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.False);
        Assert.That(result, Is.EqualTo(source));
    }

    [Test]
    public void TryApply_ContainedModification()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(1, "bcde", "X"),
            new TextModification(2, "cd", "Y")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.False);
        Assert.That(result, Is.EqualTo(source));
    }

    [Test]
    public void TryApply_DuplicateModifications()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(2, "cd", "X"),
            new TextModification(2, "cd", "X")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.False);
        Assert.That(result, Is.EqualTo(source));
    }

    [Test]
    public void TryApply_MultipleInsertionsAtSamePosition()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(2, "", "X"),
            new TextModification(2, "", "Y")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.False);
        Assert.That(result, Is.EqualTo(source));
    }

    [Test]
    public void TryApply_InsertionInsideReplacement()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(1, "bcd", "X"),
            new TextModification(2, "", "Y")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.False);
        Assert.That(result, Is.EqualTo(source));
    }

    [Test]
    public void TryApply_InsertionAtReplacementStart()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(1, "bc", "X"),
            new TextModification(1, "", "Y")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.False);
        Assert.That(result, Is.EqualTo(source));
    }

    [Test]
    public void TryApply_InsertionAtReplacementEnd()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(1, "bc", "X"),
            new TextModification(3, "", "Y")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.True);
        Assert.That(result, Is.EqualTo("aXYdef"));
    }

    [Test]
    public void TryApply_InvalidModificationPreventsAllChanges()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(0, "ab", "X"),
            new TextModification(4, "XX", "Y")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.False);
        Assert.That(result, Is.EqualTo(source));
    }

    [Test]
    public void TryApply_NoOpDoesNotConflict()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(1, "bcd", "bcd"),
            new TextModification(2, "cd", "X")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.True);
        Assert.That(result, Is.EqualTo("abXef"));
    }

    [Test]
    public void TryApply_InvalidNoOpIsRejected()
    {
        const string source = "abcdef";

        var modifications = new[]
        {
            new TextModification(0, "wrong", "wrong")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.False);
        Assert.That(result, Is.EqualTo(source));
    }

    [Test]
    public void TryApply_PreservesUnicode()
    {
        const string source = "A😀B漢字C";

        var modifications = new[]
        {
            new TextModification(1, "😀", "🙂"),
            new TextModification(4, "漢字", "文字")
        };

        bool success = TextModificationApplicator.TryApply(
            source,
            modifications,
            out string result);

        Assert.That(success, Is.True);
        Assert.That(result, Is.EqualTo("A🙂B文字C"));
    }

    [TestCase("", "X", true, false, false, false)]
    [TestCase("X", "", false, true, false, false)]
    [TestCase("X", "Y", false, false, true, false)]
    [TestCase("X", "X", false, false, false, true)]
    [TestCase("", "", false, false, false, true)]
    public void TextModification_ClassifiesModification(
        string originalText,
        string replacementText,
        bool insertion,
        bool removal,
        bool replacement,
        bool noOp)
    {
        var modification = new TextModification(
            10,
            originalText,
            replacementText);

        Assert.Multiple(() =>
        {
            Assert.That(
                modification.IsInsertion,
                Is.EqualTo(insertion));

            Assert.That(
                modification.IsRemoval,
                Is.EqualTo(removal));

            Assert.That(
                modification.IsReplacement,
                Is.EqualTo(replacement));

            Assert.That(
                modification.IsNoOp,
                Is.EqualTo(noOp));

            Assert.That(
                modification.Length,
                Is.EqualTo(originalText.Length));

            Assert.That(
                modification.End,
                Is.EqualTo(10 + originalText.Length));
        });
    }
}