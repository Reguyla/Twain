#nullable enable
using NUnit.Framework;
using Twain.Core.DBScanner;

namespace Twain.Tests.DBScanner;

[TestFixture]
public class DatabaseScannerLifecycleTests
{
    private sealed class GatedScan : Scan
    {
        public readonly ManualResetEventSlim Entered = new(false);
        public readonly ManualResetEventSlim Release = new(false);
        public override bool Check(ArticleInfo article)
        {
            Entered.Set();
            if (!Release.Wait(TimeSpan.FromSeconds(10)))
                throw new TimeoutException("Test gate was not released.");
            return true;
        }
    }

    private static string CreateDump(int count = 100)
    {
        string path = Path.Combine(Path.GetTempPath(), $"TwainLifecycle-{Guid.NewGuid():N}.xml");
        File.WriteAllText(path, "<mediawiki>" + string.Concat(Enumerable.Range(1, count).Select(i =>
            $"<page><title>Article {i}</title><ns>0</ns><revision><timestamp>2026-01-01T12:00:00Z</timestamp><text>Example</text></revision></page>")) + "</mediawiki>");
        return path;
    }

    private static MainProcess CreateScanner(string path, params Scan[] scans) =>
        new(new List<Scan>(scans), path, ThreadPriority.Normal, false) { Message = false };

    private static void Start(MainProcess scanner)
    {
        SynchronizationContext? previous = SynchronizationContext.Current;
        try { SynchronizationContext.SetSynchronizationContext(null); scanner.Start(); }
        finally { SynchronizationContext.SetSynchronizationContext(previous); }
    }

    private static void WaitForCompletion(MainProcess scanner) =>
        Assert.That(SpinWait.SpinUntil(() => scanner.IsCompleted, TimeSpan.FromSeconds(15)), Is.True);

    [TestCase(1)]
    [TestCase(5)]
    [TestCase(25)]
    [TestCase(100)]
    [TestCase(101)]
    public void ResultLimit_IsEnforcedByEngine(int limit)
    {
        string path = CreateDump();
        try
        {
            using MainProcess scanner = CreateScanner(path);
            scanner.ResultLimit = limit;
            Start(scanner);
            WaitForCompletion(scanner);
            int expected = Math.Min(limit, 100);
            Assert.That(scanner.CompletionResult!.Reason, Is.EqualTo(limit <= 100
                ? DatabaseScanCompletionReason.ResultLimitReached : DatabaseScanCompletionReason.Completed));
            Assert.That(scanner.MatchesFound, Is.EqualTo(expected));
            Assert.That(scanner.OutputQueue.Count, Is.EqualTo(expected));
            Assert.That(scanner.IsCancellationRequested, Is.False);
            Assert.That(scanner.CompletionResult.IsSuccessful, Is.True);
            scanner.RequestStop();
            Assert.That(scanner.IsCancellationRequested, Is.False);
        }
        finally { File.Delete(path); }
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void ResultLimit_RejectsNonpositiveValues(int limit)
    {
        string path = CreateDump();
        try
        {
            using MainProcess scanner = CreateScanner(path);
            Assert.Throws<ArgumentOutOfRangeException>(() => scanner.ResultLimit = limit);
        }
        finally { File.Delete(path); }
    }

    [Test]
    public void DisposeBeforeStart_ReleasesFileAndPreventsStart()
    {
        string path = CreateDump();
        try
        {
            using MainProcess scanner = CreateScanner(path);
            scanner.Dispose();
            scanner.Dispose();
            Assert.That(scanner.HasStarted, Is.False);
            Assert.That(scanner.IsCompleted, Is.True);
            Assert.That(scanner.CompletionResult!.Reason, Is.EqualTo(DatabaseScanCompletionReason.Cancelled));
            Assert.Throws<ObjectDisposedException>(() => scanner.Start());
            using FileStream exclusive = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        finally { File.Delete(path); }
    }

    [Test]
    public void CancellationBeforeStart_ProducesNoMatches()
    {
        string path = CreateDump();
        try
        {
            using MainProcess scanner = CreateScanner(path);
            scanner.RequestStop();
            Start(scanner);
            WaitForCompletion(scanner);
            Assert.That(scanner.CompletionResult!.Reason, Is.EqualTo(DatabaseScanCompletionReason.Cancelled));
            Assert.That(scanner.ArticlesScanned, Is.Zero);
            Assert.That(scanner.MatchesFound, Is.Zero);
        }
        finally { File.Delete(path); }
    }

    [Test]
    public void ActiveScan_RejectsRestartAndLimitChange_AndCancelsWithoutPublishing()
    {
        string path = CreateDump(1);
        GatedScan gate = new();
        try
        {
            using MainProcess scanner = CreateScanner(path, gate);
            try
            {
                Start(scanner);
                Assert.That(gate.Entered.Wait(TimeSpan.FromSeconds(10)), Is.True);
                Assert.Throws<InvalidOperationException>(() => scanner.Start());
                Assert.Throws<InvalidOperationException>(() => scanner.ResultLimit = 2);
                Assert.That(scanner.Run, Is.True);
                scanner.RequestStop();
                scanner.RequestStop();
                Assert.That(scanner.IsCancellationRequested, Is.True);
                gate.Release.Set();
                WaitForCompletion(scanner);
                Assert.That(scanner.CompletionResult!.Reason, Is.EqualTo(DatabaseScanCompletionReason.Cancelled));
                Assert.That(scanner.MatchesFound, Is.Zero);
                Assert.That(scanner.OutputQueue.IsEmpty, Is.True);
            }
            finally { gate.Release.Set(); scanner.Stop(); }
        }
        finally { gate.Entered.Dispose(); gate.Release.Dispose(); File.Delete(path); }
    }

    [Test]
    public void CompletedScan_IgnoresLateCancellationAndCannotRestart()
    {
        string path = CreateDump(1);
        try
        {
            using MainProcess scanner = CreateScanner(path);
            Start(scanner);
            WaitForCompletion(scanner);
            DatabaseScanResult? result = scanner.CompletionResult;
            scanner.Stop();
            scanner.RequestStop();
            scanner.Run = true;
            Assert.That(scanner.Run, Is.False);
            Assert.That(scanner.IsCancellationRequested, Is.False);
            Assert.That(scanner.CompletionResult, Is.SameAs(result));
            Assert.That(result!.Reason, Is.EqualTo(DatabaseScanCompletionReason.Completed));
            Assert.Throws<InvalidOperationException>(() => scanner.Start());
            using FileStream exclusive = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        finally { File.Delete(path); }
    }
}
