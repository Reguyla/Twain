namespace Twain.Core.CustomModules;

/// <summary>
/// Defines the compilation settings used when compiling
/// custom modules and C# expressions.
/// </summary>
/// <remarks>
/// Provides a compiler-independent replacement for the legacy
/// CodeDOM compilation parameters.
/// </remarks>
public sealed class CustomModuleCompilationOptions
{
    /// <summary>
    /// Gets the assembly names or file paths explicitly referenced
    /// by the compilation.
    /// </summary>
    public List<string> ReferencedAssemblies { get; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether the compiler should
    /// use debug optimization settings.
    /// </summary>
    /// <remarks>
    /// This option does not currently cause debugging symbols
    /// to be emitted.
    /// </remarks>
    public bool IncludeDebugInformation { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether compilation warnings
    /// should be treated as errors.
    /// </summary>
    public bool TreatWarningsAsErrors { get; set; }

    /// <summary>
    /// Gets or sets the warning level requested for compilation.
    /// </summary>
    /// <remarks>
    /// Currently used by the C# compiler.
    /// </remarks>
    public int WarningLevel { get; set; } = 4;

    /// <summary>
    /// Gets or sets a value indicating whether executable output
    /// is requested instead of a dynamic-link library.
    /// </summary>
    /// <remarks>
    /// Currently supported only by the Visual Basic compiler.
    /// Custom modules normally compile as dynamic-link libraries.
    /// </remarks>
    public bool GenerateExecutable { get; set; }
}