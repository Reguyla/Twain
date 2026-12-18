using NUnit.Framework;
using System.Text.RegularExpressions;
using Twain.Core.Parse;

namespace Twain.Tests.Parsing;

[TestFixture]
public class FindReplaceProcessorTests
{
    private static Replacement CreateReplacement(
        string find = "old",
        string replace = "new",
        bool enabled = true,
        bool minor = false,
        bool after = false)
    {
        return new Replacement(
            find,
            replace,
            false,
            enabled,
            minor,
            after,
            RegexOptions.None,
            string.Empty);
    }

    [Test]
    public void Constructor_UsesExpectedDefaults()
    {
        FindReplaceProcessor processor = new();

        Assert.Multiple(() =>
        {
            Assert.That(processor.IgnoreLinks, Is.False);
            Assert.That(processor.IgnoreMore, Is.False);
            Assert.That(processor.AppendToSummary, Is.True);
            Assert.That(processor.NoOfReplacements, Is.Zero);
            Assert.That(processor.HasReplacements, Is.False);
            Assert.That(
                processor.HasAfterProcessingReplacements,
                Is.False);
        });
    }

    [Test]
    public void IgnoreMore_EnablesIgnoreLinks()
    {
        FindReplaceProcessor processor = new();

        processor.IgnoreMore = true;

        Assert.That(processor.IgnoreLinks, Is.True);
    }

    [Test]
    public void IgnoreLinks_CannotBeDisabledWhileIgnoreMoreIsEnabled()
    {
        FindReplaceProcessor processor = new()
        {
            IgnoreMore = true
        };

        processor.IgnoreLinks = false;

        Assert.That(processor.IgnoreLinks, Is.True);
    }

    [Test]
    public void IgnoreMore_DisablingAllowsIgnoreLinksToBeChanged()
    {
        FindReplaceProcessor processor = new()
        {
            IgnoreMore = true
        };

        processor.IgnoreMore = false;
        processor.IgnoreLinks = false;

        Assert.That(processor.IgnoreLinks, Is.False);
    }

    [Test]
    public void LoadReplacements_LoadsConfiguredRules()
    {
        FindReplaceProcessor processor = new();

        processor.LoadReplacements(
        [
            CreateReplacement("one", "two"),
            CreateReplacement("three", "four")
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfReplacements, Is.EqualTo(2));
            Assert.That(processor.HasReplacements, Is.True);
        });
    }

    [Test]
    public void LoadReplacements_ReplacesExistingRules()
    {
        FindReplaceProcessor processor = new();

        processor.LoadReplacements(
        [
            CreateReplacement("one", "two")
        ]);

        processor.LoadReplacements(
        [
            CreateReplacement("three", "four")
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfReplacements, Is.EqualTo(1));
            Assert.That(
                processor.GetReplacements()[0].Find,
                Is.EqualTo("three"));
        });
    }

    [Test]
    public void LoadReplacements_CopiesSuppliedRules()
    {
        FindReplaceProcessor processor = new();

        Replacement replacement = CreateReplacement();

        processor.LoadReplacements([replacement]);

        replacement.Find = "modified";

        Assert.That(
            processor.GetReplacements()[0].Find,
            Is.EqualTo("old"));
    }

    [Test]
    public void GetReplacements_ReturnsIndependentRules()
    {
        FindReplaceProcessor processor = new();

        processor.LoadReplacements(
        [
            CreateReplacement()
        ]);

        var replacements = processor.GetReplacements();

        replacements[0].Find = "modified";
        replacements.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfReplacements, Is.EqualTo(1));
            Assert.That(
                processor.GetReplacements()[0].Find,
                Is.EqualTo("old"));
        });
    }

    [Test]
    public void Clear_RemovesAllRules()
    {
        FindReplaceProcessor processor = new();

        processor.LoadReplacements(
        [
            CreateReplacement(),
            CreateReplacement(after: true)
        ]);

        processor.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfReplacements, Is.Zero);
            Assert.That(processor.HasReplacements, Is.False);
            Assert.That(
                processor.HasAfterProcessingReplacements,
                Is.False);
        });
    }

    [TestCase(false, false, false)]
    [TestCase(false, true, false)]
    [TestCase(true, false, true)]
    [TestCase(true, true, false)]
    public void HasBeforeProcessingReplacements_RespectsRuleConfiguration(
        bool enabled,
        bool after,
        bool expected)
    {
        FindReplaceProcessor processor = new();

        processor.LoadReplacements(
        [
            CreateReplacement(enabled: enabled, after: after)
        ]);

        Assert.That(
            processor.HasProcessingReplacements(false),
            Is.EqualTo(expected));
    }

    [TestCase(false, false, false)]
    [TestCase(false, true, false)]
    [TestCase(true, false, false)]
    [TestCase(true, true, true)]
    public void HasAfterProcessingReplacements_RespectsRuleConfiguration(
        bool enabled,
        bool after,
        bool expected)
    {
        FindReplaceProcessor processor = new();

        processor.LoadReplacements(
        [
            CreateReplacement(enabled: enabled, after: after)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(
                processor.HasProcessingReplacements(true),
                Is.EqualTo(expected));

            Assert.That(
                processor.HasAfterProcessingReplacements,
                Is.EqualTo(expected));
        });
    }

    [Test]
    public void MultipleFindAndReplace_NoRules_PreservesArticle()
    {
        FindReplaceProcessor processor = new();

        string summary = "Existing summary";

        string result = processor.MultipleFindAndReplace(
            "old text",
            "Example",
            false,
            ref summary,
            out bool majorChangesMade);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("old text"));
            Assert.That(summary, Is.EqualTo("Existing summary"));
            Assert.That(majorChangesMade, Is.False);
        });
    }

    [TestCase(false, false, "new text", true)]
    [TestCase(false, true, "old text", false)]
    [TestCase(true, false, "old text", false)]
    [TestCase(true, true, "new text", true)]
    public void MultipleFindAndReplace_RespectsProcessingStage(
        bool ruleAfter,
        bool processingAfter,
        string expectedText,
        bool expectedMajorChange)
    {
        FindReplaceProcessor processor = new()
        {
            AppendToSummary = false
        };

        processor.LoadReplacements(
        [
            CreateReplacement(after: ruleAfter)
        ]);

        string summary = string.Empty;

        string result = processor.MultipleFindAndReplace(
            "old text",
            "Example",
            processingAfter,
            ref summary,
            out bool majorChangesMade);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(expectedText));
            Assert.That(
                majorChangesMade,
                Is.EqualTo(expectedMajorChange));
        });
    }

    [Test]
    public void MultipleFindAndReplace_DisabledRule_IsNotApplied()
    {
        FindReplaceProcessor processor = new()
        {
            AppendToSummary = false
        };

        processor.LoadReplacements(
        [
            CreateReplacement(enabled: false)
        ]);

        string summary = string.Empty;

        string result = processor.MultipleFindAndReplace(
            "old text",
            "Example",
            false,
            ref summary,
            out bool majorChangesMade);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("old text"));
            Assert.That(majorChangesMade, Is.False);
        });
    }

    [Test]
    public void MultipleFindAndReplace_MinorRule_IsNotMajorChange()
    {
        FindReplaceProcessor processor = new()
        {
            AppendToSummary = false
        };

        processor.LoadReplacements(
        [
            CreateReplacement(minor: true)
        ]);

        string summary = string.Empty;

        string result = processor.MultipleFindAndReplace(
            "old text",
            "Example",
            false,
            ref summary,
            out bool majorChangesMade);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("new text"));
            Assert.That(majorChangesMade, Is.False);
        });
    }

    [Test]
    public void MultipleFindAndReplace_AppendSummaryDisabled_PreservesSummary()
    {
        FindReplaceProcessor processor = new()
        {
            AppendToSummary = false
        };

        processor.LoadReplacements(
        [
            CreateReplacement()
        ]);

        string summary = "Existing summary";

        string result = processor.MultipleFindAndReplace(
            "old text",
            "Example",
            false,
            ref summary,
            out bool majorChangesMade);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("new text"));
            Assert.That(summary, Is.EqualTo("Existing summary"));
            Assert.That(majorChangesMade, Is.True);
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public void HasProcessingReplacements_EmptyFind_ReturnsFalse(
    bool after)
    {
        FindReplaceProcessor processor = new();

        processor.LoadReplacements(
        [
            CreateReplacement(
            find: string.Empty,
            after: after)
        ]);

        Assert.That(
            processor.HasProcessingReplacements(after),
            Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void MultipleFindAndReplace_EmptyFind_PreservesArticle(
    bool after)
    {
        FindReplaceProcessor processor = new();

        processor.LoadReplacements(
        [
            CreateReplacement(
            find: string.Empty,
            replace: "unexpected",
            after: after)
        ]);

        string summary = "Existing summary";

        string result = processor.MultipleFindAndReplace(
            "old text",
            "Example",
            after,
            ref summary,
            out bool majorChangesMade);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("old text"));
            Assert.That(summary, Is.EqualTo("Existing summary"));
            Assert.That(majorChangesMade, Is.False);
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public void MultipleFindAndReplace_MixedRules_ExecutesOnlyValidRules(
    bool after)
    {
        FindReplaceProcessor processor = new()
        {
            AppendToSummary = false
        };

        processor.LoadReplacements(
        [
            CreateReplacement(
            find: string.Empty,
            replace: "unexpected",
            after: after),

        CreateReplacement(
            find: "old",
            replace: "new",
            after: after)
        ]);

        string summary = "Existing summary";

        string result = processor.MultipleFindAndReplace(
            "old text",
            "Example",
            after,
            ref summary,
            out bool majorChangesMade);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("new text"));
            Assert.That(summary, Is.EqualTo("Existing summary"));
            Assert.That(majorChangesMade, Is.True);
        });
    }

    [TestCase("old", " text")]
    [TestCase(" ", "oldtext")]
    public void MultipleFindAndReplace_EmptyReplace_RemovesMatchingText(
    string find,
    string expectedText)
    {
        FindReplaceProcessor processor = new()
        {
            AppendToSummary = false
        };

        processor.LoadReplacements(
        [
            CreateReplacement(
            find: find,
            replace: string.Empty)
        ]);

        string summary = string.Empty;

        string result = processor.MultipleFindAndReplace(
            "old text",
            "Example",
            false,
            ref summary,
            out bool majorChangesMade);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(expectedText));
            Assert.That(majorChangesMade, Is.True);
        });
    }
}