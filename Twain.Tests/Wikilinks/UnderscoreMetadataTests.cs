using NUnit.Framework;
using Twain.Core;
using Twain.Core.Background;
using Twain.Core.Lists.Providers;
using Twain.Core.Parse;

namespace Twain.Tests.Wikilinks;

/// <summary>
/// Regression tests for underscore-title metadata loading
/// and non-blocking title normalization.
/// </summary>
[TestFixture]
[NonParallelizable]
public class UnderscoreMetadataTests : GenfixesTestsBase
{
    [Test]
    public async Task CanonicalizeTitle_MetadataPending_PreservesOriginalTitle()
    {
        using ControlledListProvider provider = new();

        try
        {
            Variables.LoadUnderscores(
                provider,
                "Test category");

            Assert.That(
                provider.Started.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The background metadata request did not start.");

            string result = await Task.Run(
                () => Parsers.CanonicalizeTitle("Example_title"))
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(
                result,
                Is.EqualTo("Example_title"),
                "Original titles must be preserved while metadata is pending.");
        }
        finally
        {
            provider.Release.Set();

            Assert.That(
                SpinWait.SpinUntil(
                    () => Variables.TryGetUnderscoredTitle(
                        "Example title",
                        out _),
                    TimeSpan.FromSeconds(5)),
                Is.True,
                "The metadata request did not complete.");
        }
    }

    /// <summary>
    /// Provides controlled metadata retrieval without
    /// requiring a live wiki connection.
    /// </summary>
    private sealed class ControlledListProvider :
        IListProvider,
        IDisposable
    {
        public ManualResetEventSlim Started { get; } = new(false);

        public ManualResetEventSlim Release { get; } = new(false);

        public ManualResetEventSlim Finished { get; } = new(false);

        public Exception? Failure { get; init; }

        public List<Article> Articles { get; init; } = new();

        public string DisplayText => "Test provider";

        public string UserInputTextBoxText => string.Empty;

        public bool UserInputTextBoxEnabled => false;

        public bool RunOnSeparateThread => true;

        public bool StripUrl => false;

        public void Selected()
        {
        }

        public List<Article> MakeList(
            params string[] searchCriteria)
        {
            try
            {
                Started.Set();

                if (!Release.Wait(TimeSpan.FromSeconds(15)))
                {
                    throw new TimeoutException(
                        "The test metadata provider was not released.");
                }

                if (Failure is not null)
                {
                    throw Failure;
                }

                return Articles;
            }
            finally
            {
                Finished.Set();
            }
        }

        public void Dispose()
        {
            Release.Set();

            if (Started.IsSet &&
                !Finished.Wait(TimeSpan.FromSeconds(5)))
            {
                throw new TimeoutException(
                    "The test metadata provider did not finish.");
            }

            Started.Dispose();
            Release.Dispose();
            Finished.Dispose();
        }
    }

    private List<string> _originalUnderscoredTitles = new();

    [SetUp]
    public void SetUpUnderscoreMetadata()
    {
        _originalUnderscoredTitles =
            new List<string>(Variables.UnderscoredTitles);

        Variables.ResetUnderscoreMetadata();
    }

    [TearDown]
    public void TearDownUnderscoreMetadata()
    {
        Variables.ResetUnderscoreMetadata();

        Variables.UnderscoredTitles.AddRange(
            _originalUnderscoredTitles);
    }

    [Test]
    public async Task CanonicalizeTitle_MetadataFailed_PreservesOriginalTitle()
    {
        using ControlledListProvider provider = new()
        {
            Failure = new InvalidOperationException(
                "Simulated metadata retrieval failure.")
        };

        const string failureMessage =
            "Underscore metadata loading failed.";

        int initialFailureCount = DiagnosticSession
            .GetRecentEvents(out _)
            .Count(e => e.Contains(failureMessage));

        try
        {
            Variables.LoadUnderscores(
                provider,
                "Test category");

            Assert.That(
                provider.Started.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The background metadata request did not start.");

            provider.Release.Set();

            Assert.That(
                SpinWait.SpinUntil(
                    () => DiagnosticSession
                        .GetRecentEvents(out _)
                        .Count(e => e.Contains(failureMessage))
                        > initialFailureCount,
                    TimeSpan.FromSeconds(5)),
                Is.True,
                "The metadata failure was not recorded.");

            Assert.That(
                Variables.TryGetUnderscoredTitle(
                    "Example title",
                    out _),
                Is.False,
                "Failed metadata must remain unavailable.");

            string result = await Task.Run(
                () => Parsers.CanonicalizeTitle("Example_title"))
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(
                result,
                Is.EqualTo("Example_title"),
                "Original titles must be preserved after metadata retrieval fails.");
        }
        finally
        {
            provider.Release.Set();
        }
    }

    [Test]
    public void CanonicalizeTitle_MetadataRecovers_RestoresNormalization()
    {
        using ControlledListProvider failedProvider = new()
        {
            Failure = new InvalidOperationException(
                "Simulated metadata retrieval failure.")
        };

        using ControlledListProvider successfulProvider = new();

        const string failureMessage =
            "Underscore metadata loading failed.";

        int initialFailureCount = DiagnosticSession
            .GetRecentEvents(out _)
            .Count(e => e.Contains(failureMessage));

        try
        {
            Variables.LoadUnderscores(
                failedProvider,
                "Test category");

            Assert.That(
                failedProvider.Started.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The initial metadata request did not start.");

            failedProvider.Release.Set();

            Assert.That(
                SpinWait.SpinUntil(
                    () => DiagnosticSession
                        .GetRecentEvents(out _)
                        .Count(e => e.Contains(failureMessage))
                        > initialFailureCount,
                    TimeSpan.FromSeconds(5)),
                Is.True,
                "The initial metadata failure was not recorded.");

            Assert.That(
                Variables.TryGetUnderscoredTitle(
                    "Example title",
                    out _),
                Is.False);

            Assert.That(
                Parsers.CanonicalizeTitle("Example_title"),
                Is.EqualTo("Example_title"),
                "Original titles must be preserved after failure.");

            Variables.LoadUnderscores(
                successfulProvider,
                "Test category");

            Assert.That(
                successfulProvider.Started.Wait(
                    TimeSpan.FromSeconds(5)),
                Is.True,
                "The recovery metadata request did not start.");

            successfulProvider.Release.Set();

            Assert.That(
                SpinWait.SpinUntil(
                    () => Variables.TryGetUnderscoredTitle(
                        "Example title",
                        out _),
                    TimeSpan.FromSeconds(5)),
                Is.True,
                "Metadata availability was not restored.");

            Assert.That(
                Parsers.CanonicalizeTitle("Example_title"),
                Is.EqualTo("Example title"),
                "Normal title normalization must resume after recovery.");
        }
        finally
        {
            failedProvider.Release.Set();
            successfulProvider.Release.Set();
        }
    }

    [Test]
    public void ResetUnderscoreMetadata_PendingRequest_RestoresAvailability()
    {
        using ControlledListProvider provider = new();

        try
        {
            Variables.LoadUnderscores(
                provider,
                "Test category");

            Assert.That(
                provider.Started.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The background metadata request did not start.");

            Assert.That(
                Variables.TryGetUnderscoredTitle(
                    "Example title",
                    out _),
                Is.False,
                "Metadata must be unavailable while loading.");

            Variables.ResetUnderscoreMetadata();

            Assert.That(
                Variables.TryGetUnderscoredTitle(
                    "Example title",
                    out bool containsUnderscores),
                Is.True,
                "Resetting metadata must restore availability.");

            Assert.That(
                containsUnderscores,
                Is.False);

            Assert.That(
                Parsers.CanonicalizeTitle("Example_title"),
                Is.EqualTo("Example title"),
                "Cancelled requests must not prevent normalization.");
        }
        finally
        {
            provider.Release.Set();

            Assert.That(
                provider.Finished.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The cancelled metadata provider did not finish.");
        }
    }

    [Test]
    public void ResetUnderscoreMetadata_ClearsPreviouslyLoadedTitles()
    {
        Variables.UnderscoredTitles.Add("Example title");

        Assert.That(
            Variables.TryGetUnderscoredTitle(
                "Example title",
                out bool beforeReset),
            Is.True);

        Assert.That(beforeReset, Is.True);

        Variables.ResetUnderscoreMetadata();

        Assert.That(
            Variables.UnderscoredTitles,
            Is.Empty);

        Assert.That(
            Variables.TryGetUnderscoredTitle(
                "Example title",
                out bool afterReset),
            Is.True);

        Assert.That(afterReset, Is.False);

        Assert.That(
            Parsers.CanonicalizeTitle("Example_title"),
            Is.EqualTo("Example title"));
    }

    [Test]
    public void ResetUnderscoreMetadata_CancelledRequest_DiscardsLateResults()
    {
        using ControlledListProvider provider = new()
        {
            Articles = new List<Article>
        {
            new Article("Example title")
        }
        };

        BackgroundRequest? request = null;

        try
        {
            request = Variables.LoadUnderscores(
                provider,
                "Test category");

            Assert.That(request, Is.Not.Null);

            Assert.That(
                provider.Started.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The background metadata request did not start.");

            Variables.ResetUnderscoreMetadata();

            provider.Release.Set();

            Assert.That(
                SpinWait.SpinUntil(
                    () => request!.Done,
                    TimeSpan.FromSeconds(5)),
                Is.True,
                "The cancelled background worker did not terminate.");

            Assert.That(
                request!.ErrorException,
                Is.Null,
                "The background worker encountered an unexpected error.");

            Assert.That(
                Variables.UnderscoredTitles,
                Is.Empty,
                "Cancelled metadata results must not be applied.");

            Assert.That(
                Variables.TryGetUnderscoredTitle(
                    "Example title",
                    out bool containsUnderscores),
                Is.True,
                "Metadata availability must remain restored.");

            Assert.That(
                containsUnderscores,
                Is.False);

            Assert.That(
                Parsers.CanonicalizeTitle("Example_title"),
                Is.EqualTo("Example title"),
                "Stale metadata must not affect title normalization.");
        }
        finally
        {
            provider.Release.Set();

            if (request is not null)
            {
                Assert.That(
                    SpinWait.SpinUntil(
                        () => request.Done,
                        TimeSpan.FromSeconds(5)),
                    Is.True,
                    "The background worker did not terminate during cleanup.");
            }
        }
    }

    [Test]
    public void ResetUnderscoreMetadata_CancelledRequest_IgnoresLateFailure()
    {
        using ControlledListProvider provider = new()
        {
            Failure = new InvalidOperationException(
                "Simulated failure after metadata cancellation.")
        };

        const string failureMessage =
            "Underscore metadata loading failed.";

        int initialFailureCount = DiagnosticSession
            .GetRecentEvents(out _)
            .Count(e => e.Contains(failureMessage));

        BackgroundRequest? request = null;

        try
        {
            request = Variables.LoadUnderscores(
                provider,
                "Test category");

            Assert.That(request, Is.Not.Null);

            Assert.That(
                provider.Started.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The background metadata request did not start.");

            Variables.ResetUnderscoreMetadata();

            provider.Release.Set();

            Assert.That(
                SpinWait.SpinUntil(
                    () => request!.Done,
                    TimeSpan.FromSeconds(5)),
                Is.True,
                "The cancelled background worker did not terminate.");

            Assert.That(
                request!.ErrorException,
                Is.TypeOf<InvalidOperationException>(),
                "The simulated provider failure was not captured.");

            Assert.That(
                DiagnosticSession
                    .GetRecentEvents(out _)
                    .Count(e => e.Contains(failureMessage)),
                Is.EqualTo(initialFailureCount),
                "Cancelled requests must not generate metadata failure notifications.");

            Assert.That(
                Variables.TryGetUnderscoredTitle(
                    "Example title",
                    out bool containsUnderscores),
                Is.True,
                "A stale failure must not invalidate active metadata.");

            Assert.That(
                containsUnderscores,
                Is.False);

            Assert.That(
                Parsers.CanonicalizeTitle("Example_title"),
                Is.EqualTo("Example title"));
        }
        finally
        {
            provider.Release.Set();

            if (request is not null)
            {
                Assert.That(
                    SpinWait.SpinUntil(
                        () => request.Done,
                        TimeSpan.FromSeconds(5)),
                    Is.True,
                    "The background worker did not terminate during cleanup.");
            }
        }
    }

    [Test]
    public async Task GeneralFixes_MetadataPending_CompletesProcessing()
    {
        using ControlledListProvider provider = new();

        BackgroundRequest? request = null;
        Task? processingTask = null;

        try
        {
            request = Variables.LoadUnderscores(
                provider,
                "Test category");

            Assert.That(request, Is.Not.Null);

            Assert.That(
                provider.Started.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The background metadata request did not start.");

            Assert.That(
                Variables.TryGetUnderscoredTitle(
                    "Example title",
                    out _),
                Is.False,
                "Metadata must be unavailable during processing.");

            ArticleText =
                "{{Infobox_settlement|name=Example}}\r\n" +
                "Example is located near [[Example_title]].\r\n" +
                "First paragraph.<br><br>Second paragraph.";

            processingTask = Task.Run(() => GenFixes());

            await processingTask.WaitAsync(
                TimeSpan.FromSeconds(5));

            Assert.Multiple(() =>
            {
                Assert.That(
                    ArticleText,
                    Does.Contain("{{Infobox_settlement"),
                    "Infobox titles must be preserved while metadata is unavailable.");

                Assert.That(
                    ArticleText,
                    Does.Contain("Second paragraph."),
                    "Article content must be preserved.");

                Assert.That(
                    ArticleText,
                    Does.Not.Contain("<br><br>"),
                    "Unrelated General Fixes must continue to execute.");

                Assert.That(
                    request!.Done,
                    Is.False,
                    "Processing must complete without waiting for metadata.");
            });
        }
        finally
        {
            provider.Release.Set();

            if (request is not null)
            {
                Assert.That(
                    SpinWait.SpinUntil(
                        () => request.Done,
                        TimeSpan.FromSeconds(5)),
                    Is.True,
                    "The background worker did not terminate during cleanup.");
            }

            if (processingTask is not null)
            {
                await processingTask.WaitAsync(
                    TimeSpan.FromSeconds(5));
            }
        }
    }
}