using System.Threading;
using NUnit.Framework;
using Twain.Core;
using Twain.Core.Lists.Providers;
using Twain.Core.Parse;

namespace Twain.Tests.Wikilinks;

/// <summary>
/// Regression tests for underscore-title metadata loading
/// and non-blocking title normalization.
/// </summary>
[TestFixture]
[NonParallelizable]
public class UnderscoreMetadataTests : RequiresParser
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

                return new List<Article>();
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
}