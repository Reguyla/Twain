namespace Twain.Core.CustomModules;

/// <summary>
/// Provides shared interpretation and formatting of custom-module compiler
/// diagnostics.
/// </summary>
public static class CustomModuleCompilationDiagnostics
{
    /// <summary>
    /// Determines whether the supplied compilation results contain errors.
    /// </summary>
    public static bool HasErrors(
        CustomModuleCompilationResult results)
    {
        ArgumentNullException.ThrowIfNull(results);

        return results.HasErrors;
    }

    /// <summary>
    /// Formats compiler errors and warnings for display.
    /// </summary>
    public static string Format(
        CustomModuleCompilationResult results)
    {
        ArgumentNullException.ThrowIfNull(results);

        StringBuilder builder = new();

        foreach (CustomModuleDiagnostic diagnostic in
                 results.Diagnostics)
        {
            if (diagnostic.Line > 0)
            {
                builder.AppendFormat(
                    "Line {0}, col {1}: ",
                    diagnostic.Line,
                    diagnostic.Column);
            }

            if (!string.IsNullOrEmpty(
                    diagnostic.ErrorNumber))
            {
                builder.AppendFormat(
                    "[{0}] ",
                    diagnostic.ErrorNumber);
            }

            builder.Append(
                diagnostic.ErrorText);

            builder.AppendLine();
        }

        return builder.ToString();
    }

    /// <summary>
    /// Formats compiler errors and warnings with detailed source
    /// location and severity information.
    /// </summary>
    /// <param name="results">
    /// The compilation results containing the diagnostics to format.
    /// </param>
    /// <returns>
    /// The formatted compilation diagnostics.
    /// </returns>
    public static string FormatDetailed(
        CustomModuleCompilationResult results)
    {
        ArgumentNullException.ThrowIfNull(results);

        StringBuilder builder = new();

        foreach (CustomModuleDiagnostic diagnostic in
                 results.Diagnostics)
        {
            builder.AppendLine(
                $"{diagnostic.FileName}({diagnostic.Line}," +
                $"{diagnostic.Column}) : " +
                $"{(diagnostic.IsWarning ? "warning" : "error")} " +
                $"{diagnostic.ErrorNumber}: " +
                diagnostic.ErrorText);
        }

        return builder.ToString();
    }
}