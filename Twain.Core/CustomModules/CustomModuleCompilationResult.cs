using System.Reflection;

namespace Twain.Core.CustomModules;

/// <summary>
/// Represents the results of compiling a custom module
/// or C# expression.
/// </summary>
public sealed class CustomModuleCompilationResult
{
    /// <summary>
    /// Gets the warnings and errors produced during compilation.
    /// </summary>
    public CustomModuleDiagnosticCollection Diagnostics { get; } =
        new();

    /// <summary>
    /// Gets or sets the compiled assembly when compilation
    /// completes successfully.
    /// </summary>
    public Assembly? CompiledAssembly { get; set; }

    /// <summary>
    /// Gets a value indicating whether compilation produced
    /// at least one error.
    /// </summary>
    public bool HasErrors =>
        Diagnostics.HasErrors;

    /// <summary>
    /// Gets a value indicating whether compilation produced
    /// at least one warning.
    /// </summary>
    public bool HasWarnings =>
        Diagnostics.HasWarnings;

    /// <summary>
    /// Gets a value indicating whether compilation successfully
    /// produced an assembly without compilation errors.
    /// </summary>
    public bool Success =>
        CompiledAssembly is not null &&
        !HasErrors;
}