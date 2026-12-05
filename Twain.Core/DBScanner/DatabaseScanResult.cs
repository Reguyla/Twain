namespace Twain.Core.DBScanner;

/// <summary>
/// Describes the outcome of a completed database scan.
/// </summary>
public sealed class DatabaseScanResult
{
    public DatabaseScanCompletionReason Reason { get; init; }

    public int ArticlesScanned { get; init; }

    public int MatchesFound { get; init; }

    public string LastArticleTitle { get; init; } = string.Empty;

    public TimeSpan ElapsedTime { get; init; }

    public Exception? Error { get; init; }

    public bool IsSuccessful =>
        Reason == DatabaseScanCompletionReason.Completed ||
        Reason == DatabaseScanCompletionReason.ResultLimitReached;
}