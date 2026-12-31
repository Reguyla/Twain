namespace Twain.Core.CustomModules;

/// <summary>
/// Represents a warning or error produced during custom-module
/// or expression compilation.
/// </summary>
public sealed class CustomModuleDiagnostic
{
    /// <summary>
    /// Gets the source file associated with the diagnostic.
    /// </summary>
    public string FileName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the one-based source line number, or zero
    /// when no source location is available.
    /// </summary>
    public int Line { get; init; }

    /// <summary>
    /// Gets the one-based source column number, or zero
    /// when no source location is available.
    /// </summary>
    public int Column { get; init; }

    /// <summary>
    /// Gets the compiler-assigned diagnostic identifier.
    /// </summary>
    public string ErrorNumber { get; init; } = string.Empty;

    /// <summary>
    /// Gets the diagnostic message.
    /// </summary>
    public string ErrorText { get; init; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the diagnostic is a
    /// warning rather than an error.
    /// </summary>
    public bool IsWarning { get; init; }

    /// <summary>
    /// Gets a value indicating whether the diagnostic
    /// represents a compilation error.
    /// </summary>
    public bool IsError => !IsWarning;
}