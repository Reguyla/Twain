namespace Twain.Core.CustomModules;

/// <summary>
/// Provides temporary compatibility between Twain compilation
/// results and legacy CodeDOM compilation results.
/// </summary>
/// <remarks>
/// Remove this adapter once all compilation result consumers
/// have migrated away from CodeDOM.
/// </remarks>
internal static class CustomModuleCompilationResultAdapter
{
    /// <summary>
    /// Converts Twain compilation results into legacy
    /// CodeDOM compilation results.
    /// </summary>
    internal static CompilerResults ToLegacy(
        CustomModuleCompilationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        CompilerResults legacyResults =
            new(new TempFileCollection());

        foreach (CustomModuleDiagnostic diagnostic in
                 result.Diagnostics)
        {
            CompilerError error = new(
                diagnostic.FileName,
                diagnostic.Line,
                diagnostic.Column,
                diagnostic.ErrorNumber,
                diagnostic.ErrorText)
            {
                IsWarning = diagnostic.IsWarning
            };

            legacyResults.Errors.Add(error);
        }

        if (result.CompiledAssembly is not null)
        {
            legacyResults.CompiledAssembly =
                result.CompiledAssembly;
        }

        legacyResults.NativeCompilerReturnValue =
            result.Success ? 0 : 1;

        return legacyResults;
    }
}