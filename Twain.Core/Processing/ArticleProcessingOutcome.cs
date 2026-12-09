namespace Twain.Core.Processing;

/// <summary>
/// Describes the outcome of an article-processing operation.
/// </summary>
public enum ArticleProcessingOutcome
{
    /// <summary>
    /// Processing completed and modified the article text.
    /// </summary>
    ChangesMade,

    /// <summary>
    /// Processing completed without modifying the article text.
    /// </summary>
    NoChanges,

    /// <summary>
    /// An existing processing rule requested that the article be skipped.
    /// </summary>
    Skipped,

    /// <summary>
    /// Processing failed or could not complete successfully.
    /// </summary>
    Failed,

    /// <summary>
    /// Processing was cancelled before normal completion.
    /// </summary>
    Cancelled
}