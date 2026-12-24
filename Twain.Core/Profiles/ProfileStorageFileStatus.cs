namespace Twain.Core.Profiles;

/// <summary>
/// Describes the condition of a profile metadata storage file.
/// </summary>
public enum ProfileStorageFileStatus
{
    /// <summary>
    /// The storage file does not exist.
    /// </summary>
    Missing,

    /// <summary>
    /// The storage file exists and passes validation.
    /// </summary>
    Valid,

    /// <summary>
    /// The storage file contains invalid JSON or metadata.
    /// </summary>
    Invalid,

    /// <summary>
    /// The storage file could not be accessed.
    /// </summary>
    Inaccessible,

    /// <summary>
    /// The storage file uses a schema version that this
    /// version of Twain does not support.
    /// </summary>
    UnsupportedSchema
}