namespace Twain.Core.CustomModules;

/// <summary>
/// Provides temporary compatibility between legacy CodeDOM
/// compiler parameters and Twain compilation options.
/// </summary>
/// <remarks>
/// Remove this adapter once all custom-module compilation
/// consumers have migrated away from CodeDOM.
/// </remarks>
internal static class CustomModuleCompilationOptionsAdapter
{
    /// <summary>
    /// Converts legacy compiler parameters into Twain
    /// compilation options.
    /// </summary>
    internal static CustomModuleCompilationOptions FromLegacy(
        CompilerParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        CustomModuleCompilationOptions options = new()
        {
            IncludeDebugInformation =
                parameters.IncludeDebugInformation,

            TreatWarningsAsErrors =
                parameters.TreatWarningsAsErrors,

            WarningLevel =
                parameters.WarningLevel,

            GenerateExecutable =
                parameters.GenerateExecutable
        };

        foreach (string reference in
                 parameters.ReferencedAssemblies)
        {
            options.ReferencedAssemblies.Add(reference);
        }

        return options;
    }
}