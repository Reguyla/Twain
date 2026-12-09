using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.Parse;
using Twain.Core.Processing;
using Twain.Tests.Infrastructure;

namespace Twain.Tests;

/// <summary>
/// Tests article-processing outcomes and cancellation behavior.
/// </summary>
[TestFixture]
[Apartment(ApartmentState.STA)]
[NonParallelizable]
public class MainProcessTests
{
    private const string OriginalText = "Original article text.";
    private const string ModifiedText = "Modified article text.";

    /// <summary>
    /// Provides isolated article-processing dependencies and tracks
    /// callback execution for each test.
    /// </summary>
    private sealed class ProcessingTestContext : IDisposable
    {
        private readonly FindandReplace _findAndReplace = new();

        private readonly Twain.Core.SubstTemplates _substTemplates = new();

        private readonly Twain.Core.ReplaceSpecial.ReplaceSpecial
            _replaceSpecial = new();

        public Article Article { get; } =
            new("Test article", OriginalText);

        public CancellationTokenSource Cancellation { get; } = new();

        public MainProcess Processor { get; } =
            new(new Parsers());

        public Session Session { get; }

        public MainProcessOptions Options { get; } = new()
        {
            IgnoreNoBots = true
        };

        public MainProcessDependencies Dependencies { get; }

        public MainProcessCallbacks Callbacks { get; }

        public int ExtensionCalls { get; private set; }

        public int TypoCalls { get; private set; }

        public int AbortCalls { get; private set; }

        public int ExceptionCalls { get; private set; }

        public Exception? ReportedException { get; private set; }

        public Func<Article, bool>? ExtensionAction { get; set; }

        public Action<Article>? TypoAction { get; set; }

        /// <summary>
        /// Initializes an isolated processing context without
        /// establishing a live MediaWiki connection.
        /// </summary>
        public ProcessingTestContext()
        {
            AsyncApiEdit editor = new(
                new ApiEdit("https://example.invalid/w/"),
                null,
                new FakeApiEditModernOperations());

            Session = new Session(editor, null);

            Dependencies = new MainProcessDependencies
            {
                Skip = new MockSkipOptions(),
                RemoveText = new HideText(),
                NoParse = new List<string>(),
                FindAndReplace = _findAndReplace,
                SubstTemplates = _substTemplates,
                ReplaceSpecial = _replaceSpecial,
                RegexTypos = null,
                NoRetf = Array.Empty<string>()
            };

            Callbacks = new MainProcessCallbacks
            {
                RunExtensionProcessing = article =>
                {
                    ExtensionCalls++;

                    return ExtensionAction?.Invoke(article)
                        ?? true;
                },

                ApplyRegexTypoProcessing = (article, _, _) =>
                {
                    TypoCalls++;

                    TypoAction?.Invoke(article);
                },

                AbortProcessing = () =>
                {
                    AbortCalls++;
                },

                HandleProcessingException = (_, exception) =>
                {
                    ExceptionCalls++;

                    ReportedException = exception;
                }
            };
        }

        /// <summary>
        /// Executes processing using the context's cancellation token.
        /// </summary>
        public Task<ArticleProcessingResult> ProcessAsync()
        {
            return Processor.ProcessPageWithResultAsync(
                Article,
                true,
                Options,
                Session,
                Dependencies,
                Callbacks,
                Cancellation.Token);
        }

        /// <summary>
        /// Executes processing without supplying a cancellation token.
        /// </summary>
        public Task<ArticleProcessingResult> ProcessWithoutTokenAsync()
        {
            return Processor.ProcessPageWithResultAsync(
                Article,
                true,
                Options,
                Session,
                Dependencies,
                Callbacks);
        }

        /// <summary>
        /// Releases the cancellation source and remaining legacy
        /// Windows Forms processing dependencies.
        /// </summary>
        public void Dispose()
        {
            _replaceSpecial.Dispose();
            _substTemplates.Dispose();
            _findAndReplace.Dispose();

            Cancellation.Dispose();
        }
    }

    /// <summary>
    /// Verifies that processing outcomes correctly reflect completion,
    /// skip state, text changes, and processing failures.
    /// </summary>
    [TestCase(true, false, true, false,
        ArticleProcessingOutcome.ChangesMade)]
    [TestCase(true, false, false, false,
        ArticleProcessingOutcome.NoChanges)]
    [TestCase(false, true, false, false,
        ArticleProcessingOutcome.Skipped)]
    [TestCase(false, false, false, false,
        ArticleProcessingOutcome.Failed)]
    [TestCase(false, false, false, true,
        ArticleProcessingOutcome.Failed)]
    [TestCase(true, true, true, false,
        ArticleProcessingOutcome.Skipped)]
    [TestCase(true, true, true, true,
        ArticleProcessingOutcome.Failed)]
    public void DetermineOutcome_ReturnsExpectedResult(
        bool completed,
        bool wasSkipped,
        bool hasTextChanges,
        bool failed,
        ArticleProcessingOutcome expected)
    {
        ArticleProcessingOutcome actual =
            MainProcess.DetermineOutcome(
                completed,
                wasSkipped,
                hasTextChanges,
                failed);

        Assert.That(actual, Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that a pre-cancelled processing request returns a
    /// cancelled outcome without executing processing callbacks
    /// or modifying the article.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_PreCancelled()
    {
        using ProcessingTestContext context = new();

        context.Cancellation.Cancel();

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertCancelledResult(result);

            Assert.That(result.WasSkipped, Is.False);
            Assert.That(result.HasTextChanges, Is.False);

            Assert.That(
                context.Article.ArticleText,
                Is.EqualTo(OriginalText));

            Assert.That(
                context.Article.OriginalArticleText,
                Is.EqualTo(OriginalText));

            Assert.That(context.ExtensionCalls, Is.Zero);
            Assert.That(context.TypoCalls, Is.Zero);
            Assert.That(context.AbortCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that cancellation requested during extension processing
    /// prevents subsequent processing stages from executing.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_CancelledDuringExtension()
    {
        using ProcessingTestContext context = new();

        context.ExtensionAction = _ =>
        {
            context.Cancellation.Cancel();

            return true;
        };

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertCancelledResult(result);

            Assert.That(result.WasSkipped, Is.False);
            Assert.That(result.HasTextChanges, Is.False);

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.Zero);
            Assert.That(context.AbortCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.Zero);

            Assert.That(
                context.Article.ArticleText,
                Is.EqualTo(OriginalText));
        });
    }

    /// <summary>
    /// Verifies that cancellation takes precedence over an interrupted
    /// extension-processing result.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_CancelledDuringExtensionReturningFalse()
    {
        using ProcessingTestContext context = new();

        context.ExtensionAction = _ =>
        {
            context.Cancellation.Cancel();

            return false;
        };

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertCancelledResult(result);

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.Zero);
            Assert.That(context.AbortCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that cancellation requested during the regex typo
    /// processing callback prevents successful pipeline completion.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_CancelledDuringTypoProcessing()
    {
        using ProcessingTestContext context = new();

        context.TypoAction = _ =>
        {
            context.Cancellation.Cancel();
        };

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertCancelledResult(result);

            Assert.That(result.WasSkipped, Is.False);
            Assert.That(result.HasTextChanges, Is.False);

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.EqualTo(1));
            Assert.That(context.AbortCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that cancellation takes precedence over a skip outcome
    /// while preserving the article's recorded skip state.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_CancellationTakesPrecedenceOverSkip()
    {
        using ProcessingTestContext context = new();

        context.ExtensionAction = article =>
        {
            article.TwainSkip("Test skip reason");

            context.Cancellation.Cancel();

            return false;
        };

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertCancelledResult(result);

            Assert.That(result.WasSkipped, Is.True);
            Assert.That(context.Article.SkipArticle, Is.True);

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that cancellation preserves text changes already made
    /// without altering the original article-text baseline.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_CancellationPreservesExistingChanges()
    {
        using ProcessingTestContext context = new();

        context.ExtensionAction = article =>
        {
            article.PluginChangeArticleText(ModifiedText);

            context.Cancellation.Cancel();

            return true;
        };

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertCancelledResult(result);

            Assert.That(result.HasTextChanges, Is.True);
            Assert.That(result.WasSkipped, Is.False);

            Assert.That(
                context.Article.ArticleText,
                Is.EqualTo(ModifiedText));

            Assert.That(
                context.Article.OriginalArticleText,
                Is.EqualTo(OriginalText));

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that an OperationCanceledException associated with
    /// requested cancellation is not reported as a processing failure.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_RequestedCancellationException()
    {
        using ProcessingTestContext context = new();

        context.ExtensionAction = _ =>
        {
            context.Cancellation.Cancel();

            context.Cancellation.Token.ThrowIfCancellationRequested();

            return true;
        };

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertCancelledResult(result);

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.Zero);
            Assert.That(context.AbortCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.Zero);
            Assert.That(context.ReportedException, Is.Null);
        });
    }

    /// <summary>
    /// Verifies that an unexpected OperationCanceledException is
    /// treated as a processing failure when cancellation has not
    /// been requested.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_UnexpectedCancellationException()
    {
        using ProcessingTestContext context = new();

        OperationCanceledException exception =
            new("Unexpected cancellation.");

        context.ExtensionAction = _ => throw exception;

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertFailedResult(result, exception);

            Assert.That(
                context.Cancellation.IsCancellationRequested,
                Is.False);

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.Zero);
            Assert.That(context.AbortCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.EqualTo(1));

            Assert.That(
                context.ReportedException,
                Is.SameAs(exception));
        });
    }

    /// <summary>
    /// Verifies that ordinary processing exceptions continue to
    /// produce failed outcomes and invoke the exception handler.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_ProcessingException()
    {
        using ProcessingTestContext context = new();

        InvalidOperationException exception =
            new("Test processing failure.");

        context.ExtensionAction = _ => throw exception;

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertFailedResult(result, exception);

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.Zero);
            Assert.That(context.AbortCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.EqualTo(1));

            Assert.That(
                context.ReportedException,
                Is.SameAs(exception));
        });
    }

    /// <summary>
    /// Verifies that processing completes normally when cancellation
    /// has not been requested.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_NonCancelledToken()
    {
        using ProcessingTestContext context = new();

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertCompletedResult(
                result,
                ArticleProcessingOutcome.NoChanges);

            Assert.That(result.HasTextChanges, Is.False);

            Assert.That(
                context.Article.ArticleText,
                Is.EqualTo(OriginalText));

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.EqualTo(1));
            Assert.That(context.AbortCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that callers which omit the optional cancellation
    /// token retain normal article-processing behavior.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_DefaultCancellationToken()
    {
        using ProcessingTestContext context = new();

        ArticleProcessingResult result =
            await context.ProcessWithoutTokenAsync();

        Assert.Multiple(() =>
        {
            AssertCompletedResult(
                result,
                ArticleProcessingOutcome.NoChanges);

            Assert.That(result.HasTextChanges, Is.False);

            Assert.That(
                context.Article.ArticleText,
                Is.EqualTo(OriginalText));

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.EqualTo(1));
            Assert.That(context.AbortCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.Zero);
        });
    }

    /// <summary>
    /// Verifies that successful processing still reports text changes
    /// when a non-cancelled token is supplied.
    /// </summary>
    [Test]
    public async Task ProcessPageWithResultAsync_NonCancelledTokenWithChanges()
    {
        using ProcessingTestContext context = new();

        context.ExtensionAction = article =>
        {
            article.PluginChangeArticleText(ModifiedText);

            return true;
        };

        ArticleProcessingResult result =
            await context.ProcessAsync();

        Assert.Multiple(() =>
        {
            AssertCompletedResult(
                result,
                ArticleProcessingOutcome.ChangesMade);

            Assert.That(result.HasTextChanges, Is.True);

            Assert.That(
                context.Article.ArticleText,
                Is.EqualTo(ModifiedText));

            Assert.That(
                context.Article.OriginalArticleText,
                Is.EqualTo(OriginalText));

            Assert.That(context.ExtensionCalls, Is.EqualTo(1));
            Assert.That(context.TypoCalls, Is.EqualTo(1));
            Assert.That(context.AbortCalls, Is.Zero);
            Assert.That(context.ExceptionCalls, Is.Zero);
        });
    }

    /// <summary>
    /// Verifies the properties common to all cancelled results.
    /// </summary>
    private static void AssertCancelledResult(
        ArticleProcessingResult result)
    {
        Assert.That(
            result.Outcome,
            Is.EqualTo(ArticleProcessingOutcome.Cancelled));

        Assert.That(result.WasCancelled, Is.True);
        Assert.That(result.Completed, Is.False);
        Assert.That(result.Error, Is.Null);
        Assert.That(result.SkipReason, Is.Null);
    }

    /// <summary>
    /// Verifies the properties common to failed processing results.
    /// </summary>
    private static void AssertFailedResult(
        ArticleProcessingResult result,
        Exception expectedException)
    {
        Assert.That(
            result.Outcome,
            Is.EqualTo(ArticleProcessingOutcome.Failed));

        Assert.That(result.WasCancelled, Is.False);
        Assert.That(result.Completed, Is.False);
        Assert.That(result.WasSkipped, Is.False);

        Assert.That(
            result.Error,
            Is.SameAs(expectedException));
    }

    /// <summary>
    /// Verifies the properties common to successfully completed
    /// processing results.
    /// </summary>
    private static void AssertCompletedResult(
        ArticleProcessingResult result,
        ArticleProcessingOutcome expectedOutcome)
    {
        Assert.That(
            result.Outcome,
            Is.EqualTo(expectedOutcome));

        Assert.That(result.WasCancelled, Is.False);
        Assert.That(result.Completed, Is.True);
        Assert.That(result.WasSkipped, Is.False);
        Assert.That(result.Error, Is.Null);
        Assert.That(result.SkipReason, Is.Null);
    }
}