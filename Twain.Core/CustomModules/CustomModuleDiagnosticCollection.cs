using System.Collections;

namespace Twain.Core.CustomModules;

/// <summary>
/// Represents a collection of diagnostics produced during
/// custom-module or expression compilation.
/// </summary>
public sealed class CustomModuleDiagnosticCollection
    : IReadOnlyList<CustomModuleDiagnostic>
{
    private readonly List<CustomModuleDiagnostic> _diagnostics =
        new();

    /// <summary>
    /// Gets the total number of diagnostics in the collection.
    /// </summary>
    public int Count =>
        _diagnostics.Count;

    /// <summary>
    /// Gets a value indicating whether the collection contains
    /// at least one compilation error.
    /// </summary>
    public bool HasErrors =>
        _diagnostics.Any(diagnostic => diagnostic.IsError);

    /// <summary>
    /// Gets a value indicating whether the collection contains
    /// at least one compilation warning.
    /// </summary>
    public bool HasWarnings =>
        _diagnostics.Any(diagnostic => diagnostic.IsWarning);

    /// <summary>
    /// Gets the diagnostic at the specified index.
    /// </summary>
    public CustomModuleDiagnostic this[int index] =>
        _diagnostics[index];

    /// <summary>
    /// Adds a diagnostic to the collection.
    /// </summary>
    public void Add(CustomModuleDiagnostic diagnostic)
    {
        ArgumentNullException.ThrowIfNull(diagnostic);

        _diagnostics.Add(diagnostic);
    }

    /// <summary>
    /// Returns an enumerator for the diagnostics.
    /// </summary>
    public IEnumerator<CustomModuleDiagnostic> GetEnumerator()
    {
        return _diagnostics.GetEnumerator();
    }

    /// <summary>
    /// Returns a non-generic enumerator for the diagnostics.
    /// </summary>
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}