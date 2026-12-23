namespace Twain.Core.Parse.Shared;

/// <summary>
/// Represents the result of attempting to skip
/// a protected region within wikitext.
/// </summary>
internal enum ProtectedRegionScanStatus
{
    NotProtected,
    Skipped,
    Incomplete
}