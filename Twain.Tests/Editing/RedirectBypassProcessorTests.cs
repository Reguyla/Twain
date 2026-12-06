using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.Editing;
using Twain.Core.Parse;

namespace Twain.Tests.Editing;

/// <summary>
/// Verifies redirect bypass processing and structured result validation.
/// </summary>
[TestFixture]
public sealed class RedirectBypassProcessorTests
{
    private static readonly WikilinkExtractor Extractor = new(
        new Dictionary<string, int>
        {
            ["Category"] = 14,
            ["File"] = 6,
            ["Template"] = 10
        }, new[] { "fr" }, true);

    private static RedirectResolution Resolve(
        string source, string target = "Destination",
        int? sourceNamespace = 0, int? targetNamespace = 0,
        string fragment = "",
        RedirectDestinationStatus status = RedirectDestinationStatus.Exists,
        bool circular = false, bool incomplete = false,
        bool ambiguous = false, bool multiple = false)
    {
        return new RedirectResolution
        {
            OriginalTitle = source,
            NormalizedTitle = source,
            ConvertedTitle = source,
            TargetTitle = target,
            TargetFragment = fragment,
            SourceNamespace = sourceNamespace,
            TargetNamespace = targetNamespace,
            DestinationStatus = status,
            IsCircular = circular,
            IsIncomplete = incomplete,
            HasAmbiguousFragment = ambiguous,
            RedirectChain = multiple
                ? new[] { new RedirectStep(source, "Intermediate", ""),
                    new RedirectStep("Intermediate", target, fragment) }
                : new[] { new RedirectStep(source, target, fragment) }
        };
    }

    private static ArticleWikilinkAnalysis Analyze(
        string text, Func<WikilinkOccurrence, RedirectResolution?> resolve)
    {
        return new ArticleWikilinkAnalysis(text, Extractor.Extract(text)
            .Select(link =>
            {
                RedirectResolution? resolution = resolve(link);
                return new WikilinkAnalysisResult(link,
                    resolution?.IsResolved == true
                        ? WikilinkAnalysisStatus.Resolved
                        : WikilinkAnalysisStatus.Unconfirmed,
                    resolution);
            }));
    }

    private static RedirectBypassResult Process(string text,
        Func<WikilinkOccurrence, RedirectResolution?>? resolve = null)
    {
        return new RedirectBypassProcessor().Process(text,
            Analyze(text, resolve ?? (link => Resolve(link.TargetTitle))));
    }

    private static void AssertSkipped(RedirectBypassResult result,
        RedirectBypassSkipReason reason)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.ModifiedText, Is.EqualTo(result.OriginalText));
            Assert.That(result.HasChanges, Is.False);
            Assert.That(result.Changes, Is.Empty);
            Assert.That(result.SkippedOccurrenceCount, Is.EqualTo(1));
            Assert.That(result.Skipped.Single().Reason, Is.EqualTo(reason));
            Assert.That(result.GetSkippedCount(reason), Is.EqualTo(1));
        });
    }

    #region Successful replacements

    [TestCase("[[A]]", "[[Destination|A]]")]
    [TestCase("[[a]]", "[[Destination|a]]")]
    [TestCase("[[A|label]]", "[[Destination|label]]")]
    [TestCase("[[A| label ]]", "[[Destination| label ]]")]
    [TestCase("[[A|''label'']]", "[[Destination|''label'']]")]
    [TestCase("[[A|Destination]]", "[[Destination|Destination]]")]
    [TestCase("[[A]]s", "[[Destination|A]]s")]
    [TestCase("[[A#History|History]]", "[[Destination#History|History]]")]
    [TestCase("[[:A]]", "[[:Destination|A]]")]
    public void Process_EligibleLink_PreservesLabel(string text, string expected)
    {
        var result = Process(text);
        Assert.Multiple(() =>
        {
            Assert.That(result.ModifiedText, Is.EqualTo(expected));
            Assert.That(result.ChangedOccurrenceCount, Is.EqualTo(1));
            Assert.That(result.Skipped, Is.Empty);
            Assert.That(result.HasChanges, Is.True);
            Assert.That(result.LengthDifference, Is.EqualTo(expected.Length - text.Length));
        });
    }

    [Test]
    public void Process_MultipleLevelRedirect_RecordsChain()
    {
        var result = Process("[[A]]", link => Resolve(link.TargetTitle, multiple: true));
        Assert.That(result.Changes.Single().RedirectCount, Is.EqualTo(2));
        Assert.That(result.MultipleLevelRedirectChangeCount, Is.EqualTo(1));
    }

    [Test]
    public void Process_SectionRedirect_InheritsFragment()
    {
        var result = Process("[[A]]", link => Resolve(link.TargetTitle, fragment: "History"));
        Assert.Multiple(() =>
        {
            Assert.That(result.ModifiedText, Is.EqualTo("[[Destination#History|A]]"));
            Assert.That(result.SectionRedirectChangeCount, Is.EqualTo(1));
            Assert.That(result.SectionTargetChangeCount, Is.EqualTo(1));
            Assert.That(result.Changes.Single().ReplacementSectionFragment, Is.EqualTo("History"));
        });
    }

    [Test]
    public void Process_RepeatedLinks_PreservesOriginalPositionsAndProtectedContent()
    {
        const string text = "😀 [[A]] <!-- [[A]] -->\r\n[[B|b]] [[A]]";
        var result = Process(text, link => Resolve(link.TargetTitle,
            link.TargetTitle == "A" ? "Long destination" : "C"));
        Assert.Multiple(() =>
        {
            Assert.That(result.ModifiedText, Is.EqualTo("😀 [[Long destination|A]] <!-- [[A]] -->\r\n[[C|b]] [[Long destination|A]]"));
            Assert.That(result.ChangedOccurrenceCount, Is.EqualTo(3));
            Assert.That(result.UniqueChangedSourceCount, Is.EqualTo(2));
            Assert.That(result.Changes[0].StartIndex, Is.EqualTo(3));
            Assert.That(result.Changes[2].StartIndex, Is.EqualTo(text.LastIndexOf("[[A]]", StringComparison.Ordinal)));
            foreach (var change in result.Changes)
                Assert.That(text.Substring(change.StartIndex, change.OriginalLength), Is.EqualTo(change.OriginalText));
        });
    }

    [TestCase("")]
    [TestCase("Ordinary text")]
    [TestCase("[[A]]")]
    public void Process_NoObservedRedirects_ReturnsUnchangedText(string text)
    {
        var result = Process(text, _ => null);
        Assert.That(result.ModifiedText, Is.EqualTo(text));
        Assert.That(result.HasRedirects, Is.False);
        Assert.That(result.TotalRedirectOccurrenceCount, Is.Zero);
    }

    #endregion

    #region Resolution and namespace exclusions

    [TestCase(RedirectDestinationStatus.Missing, RedirectBypassSkipReason.BrokenRedirect)]
    [TestCase(RedirectDestinationStatus.Invalid, RedirectBypassSkipReason.InvalidDestination)]
    [TestCase(RedirectDestinationStatus.Interwiki, RedirectBypassSkipReason.InterwikiDestination)]
    [TestCase(RedirectDestinationStatus.Unconfirmed, RedirectBypassSkipReason.UnconfirmedResolution)]
    public void Process_DestinationStatus_Skips(RedirectDestinationStatus status, RedirectBypassSkipReason reason)
    {
        AssertSkipped(Process("[[A]]", link => Resolve(link.TargetTitle, status: status)), reason);
    }

    [Test]
    public void Process_CircularRedirect_TakesPriorityOverIncomplete()
    {
        AssertSkipped(Process("[[A]]", link => Resolve(link.TargetTitle, circular: true, incomplete: true)), RedirectBypassSkipReason.CircularRedirect);
    }

    [Test]
    public void Process_IncompleteRedirect_Skips()
    {
        AssertSkipped(Process("[[A]]", link => Resolve(link.TargetTitle, incomplete: true)), RedirectBypassSkipReason.IncompleteResolution);
    }

    [Test]
    public void Process_AmbiguousFragment_Skips()
    {
        AssertSkipped(Process("[[A]]", link => Resolve(link.TargetTitle, ambiguous: true)), RedirectBypassSkipReason.AmbiguousFragment);
    }

    [Test]
    public void Process_ConflictingFragments_Skips()
    {
        AssertSkipped(Process("[[A#Other|label]]", link => Resolve(link.TargetTitle, fragment: "History")), RedirectBypassSkipReason.ConflictingSectionFragments);
    }

    [Test]
    public void Process_NamespaceFallback_AllowsLocalRedirect()
    {
        var result = Process("[[A]]", link => Resolve(link.TargetTitle, sourceNamespace: null));
        Assert.That(result.ChangedOccurrenceCount, Is.EqualTo(1));
        Assert.That(result.Changes.Single().SourceNamespace, Is.EqualTo(0));
    }

    [Test]
    public void Process_UnknownDestinationNamespace_Skips()
    {
        AssertSkipped(Process("[[A]]", link => Resolve(link.TargetTitle, targetNamespace: null)), RedirectBypassSkipReason.UnknownNamespace);
    }

    [Test]
    public void Process_NamespaceConflict_Skips()
    {
        AssertSkipped(Process("[[A]]", link => Resolve(link.TargetTitle, sourceNamespace: 10)), RedirectBypassSkipReason.NamespaceConflict);
    }

    [Test]
    public void Process_CrossNamespaceRedirect_Skips()
    {
        AssertSkipped(Process("[[A]]", link => Resolve(link.TargetTitle, "Template:B", targetNamespace: 10)), RedirectBypassSkipReason.CrossNamespaceRedirect);
    }

    [TestCase("[[Category:A]]", "Category:B", 14, RedirectBypassSkipReason.CategoryMembership)]
    [TestCase("[[File:A]]", "File:B", 6, RedirectBypassSkipReason.FileEmbedding)]
    public void Process_NonNavigationalLink_Skips(string text, string target, int ns, RedirectBypassSkipReason reason)
    {
        AssertSkipped(Process(text, link => Resolve(link.TargetTitle, target, ns, ns)), reason);
    }

    [TestCase("[[:Category:A|label]]", "Category:B", 14, "[[:Category:B|label]]")]
    [TestCase("[[:File:A|label]]", "File:B", 6, "[[:File:B|label]]")]
    public void Process_NavigationalLink_RetainsColon(string text, string target, int ns, string expected)
    {
        Assert.That(Process(text, link => Resolve(link.TargetTitle, target, ns, ns)).ModifiedText, Is.EqualTo(expected));
    }

    #endregion

    #region Markup exclusions

    [TestCase("[[A|]]", RedirectBypassSkipReason.EmptyPipe)]
    [TestCase("[[A| ]]", RedirectBypassSkipReason.EmptyPipe)]
    [TestCase("[[A#History]]", RedirectBypassSkipReason.UnsupportedDisplayText)]
    [TestCase("[[A_B]]", RedirectBypassSkipReason.UnsupportedDisplayText)]
    [TestCase("[[A%20B]]", RedirectBypassSkipReason.UnsupportedDisplayText)]
    [TestCase("[[A&B]]", RedirectBypassSkipReason.UnsupportedDisplayText)]
    [TestCase("[[A's]]", RedirectBypassSkipReason.UnsupportedDisplayText)]
    [TestCase("[[A  B]]", RedirectBypassSkipReason.UnsupportedDisplayText)]
    [TestCase("[[A|x|y]]", RedirectBypassSkipReason.UnsupportedDisplayText)]
    [TestCase("[[A|{{label}}]]", RedirectBypassSkipReason.UnsupportedDisplayText)]
    public void Process_UnsupportedMarkup_Skips(string text, RedirectBypassSkipReason reason)
    {
        AssertSkipped(Process(text), reason);
    }

    [TestCase("Bad|Title")]
    [TestCase("Bad#Title")]
    [TestCase("Bad%20Title")]
    [TestCase(":Destination")]
    [TestCase("/Relative")]
    [TestCase(" Destination")]
    [TestCase("Bad\nTitle")]
    public void Process_UnsafeDestination_Skips(string target)
    {
        AssertSkipped(Process("[[A]]", link => Resolve(link.TargetTitle, target)), RedirectBypassSkipReason.UnsafeReplacementTarget);
    }

    [TestCase("Bad|Fragment")]
    [TestCase("Bad#Fragment")]
    [TestCase(" ")]
    public void Process_UnsafeFragment_Skips(string fragment)
    {
        AssertSkipped(Process("[[A]]", link => Resolve(link.TargetTitle, fragment: fragment)), RedirectBypassSkipReason.UnsafeReplacementTarget);
    }

    [Test]
    public void Process_NestedLinks_RecordsBothSkips()
    {
        const string text = "[[A|[[B]]]]";
        var result = Process(text);
        Assert.That(result.ModifiedText, Is.EqualTo(text));
        Assert.That(result.Skipped.Select(skip => skip.Reason), Is.EqualTo(new[]
        {
            RedirectBypassSkipReason.ContainsNestedWikilinks,
            RedirectBypassSkipReason.NestedWikilink
        }));
    }

    #endregion

    #region Aggregate results and validation

    [Test]
    public void Process_MixedResults_ReportsDistinctSourcesAndTargets()
    {
        var result = Process("[[A]] [[A|label]] [[A#History|H]] [[B]] [[A|]]");
        Assert.Multiple(() =>
        {
            Assert.That(result.ChangedOccurrenceCount, Is.EqualTo(4));
            Assert.That(result.SkippedOccurrenceCount, Is.EqualTo(1));
            Assert.That(result.TotalRedirectOccurrenceCount, Is.EqualTo(5));
            Assert.That(result.UniqueChangedSourceCount, Is.EqualTo(2));
            Assert.That(result.UniqueSkippedSourceCount, Is.EqualTo(1));
            Assert.That(result.UniqueRedirectSourceCount, Is.EqualTo(2));
            Assert.That(result.UniqueDestinationCount, Is.EqualTo(1));
            Assert.That(result.UniqueReplacementTargetCount, Is.EqualTo(2));
            Assert.That(result.SectionTargetChangeCount, Is.EqualTo(1));
            Assert.That(result.HasSkippedRedirects, Is.True);
            Assert.That(result.GetSkippedByReason(RedirectBypassSkipReason.EmptyPipe).Single().SourceTitle, Is.EqualTo("A"));
        });
    }

    [Test]
    public void Result_CopiesAndOrdersChanges()
    {
        var original = Process("[[A]] [[B]]");
        var changes = original.Changes.Reverse().ToList();
        var result = new RedirectBypassResult(original.OriginalText, original.ModifiedText, changes, original.Skipped);
        changes.Clear();
        Assert.That(result.Changes, Is.EqualTo(original.Changes));
    }

    [Test]
    public void Result_RejectsUnrecordedModification()
    {
        Assert.That(() => new RedirectBypassResult("a", "b", Array.Empty<RedirectBypassChange>(), Array.Empty<RedirectBypassSkip>()), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Result_RejectsInconsistentModifiedText()
    {
        var result = Process("[[A]]");
        Assert.That(() => new RedirectBypassResult(result.OriginalText, "wrong", result.Changes, result.Skipped), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Result_RejectsDuplicateChanges()
    {
        var result = Process("[[A]]");
        Assert.That(() => new RedirectBypassResult(result.OriginalText, result.ModifiedText, result.Changes.Concat(result.Changes), result.Skipped), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Result_RejectsDuplicateSkips()
    {
        var result = Process("[[A|]]");
        Assert.That(() => new RedirectBypassResult(result.OriginalText, result.ModifiedText, result.Changes, result.Skipped.Concat(result.Skipped)), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Result_RejectsOccurrenceBothChangedAndSkipped()
    {
        var result = Process("[[A]]");
        var skip = new RedirectBypassSkip(result.Changes.Single().AnalysisResult, RedirectBypassSkipReason.EmptyPipe);
        Assert.That(() => new RedirectBypassResult(result.OriginalText, result.ModifiedText, result.Changes, new[] { skip }), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Result_RejectsMismatchedOriginalRange()
    {
        var result = Process("[[A]]");
        Assert.That(() => new RedirectBypassResult("[[B]]", result.ModifiedText, result.Changes, result.Skipped), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Change_RejectsMismatchedReplacementTarget()
    {
        var change = Process("[[A]]").Changes.Single();
        Assert.That(() => new RedirectBypassChange(change.AnalysisResult, "[[B|A]]", "C"), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Change_RejectsUnchangedMarkup()
    {
        var change = Process("[[A]]").Changes.Single();
        Assert.That(() => new RedirectBypassChange(change.AnalysisResult, "[[A]]", "A"), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Skip_RejectsUndefinedReason()
    {
        var change = Process("[[A]]").Changes.Single();
        Assert.That(() => new RedirectBypassSkip(change.AnalysisResult, (RedirectBypassSkipReason)(-1)), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    #endregion

    #region Processing safety

    [Test]
    public void Process_StaleAnalysis_RejectsOperation()
    {
        var analysis = Analyze("[[A]]", link => Resolve(link.TargetTitle));
        Assert.That(() => new RedirectBypassProcessor().Process("[[B]]", analysis), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Process_PreCancelledToken_RejectsOperation()
    {
        var analysis = Analyze("[[A]]", link => Resolve(link.TargetTitle));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.That(() => new RedirectBypassProcessor().Process(analysis.OriginalText, analysis, cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public void Process_NullArguments_RejectsOperation()
    {
        var processor = new RedirectBypassProcessor();
        var analysis = Analyze("", _ => null);
        Assert.That(() => processor.Process(null!, analysis), Throws.TypeOf<ArgumentNullException>());
        Assert.That(() => processor.Process("", null!), Throws.TypeOf<ArgumentNullException>());
    }

    #endregion
}
