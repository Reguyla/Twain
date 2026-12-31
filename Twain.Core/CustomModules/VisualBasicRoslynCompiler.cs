using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;
using Microsoft.CodeAnalysis.VisualBasic;
using System.Reflection;
using System.Runtime.Loader;

namespace Twain.Core.CustomModules;

/// <summary>
/// Compiles Visual Basic custom-module source code using Roslyn.
/// </summary>
/// <remarks>
/// Compilation uses Twain-owned compilation options,
/// diagnostics and results.
/// Legacy CodeDOM compilation results are temporarily supported
/// through a compatibility entry point.
/// </remarks>
internal static class VisualBasicRoslynCompiler
{
    /// <summary>
    /// Compiles the supplied Visual Basic source code and returns
    /// legacy-compatible compilation results.
    /// </summary>
    /// <remarks>
    /// Temporary compatibility entry point. Remove once all
    /// callers consume Twain compilation results.
    /// </remarks>
    internal static CompilerResults Compile(
        string sourceCode,
        CustomModuleCompilationOptions options)
    {
        return CustomModuleCompilationResultAdapter.ToLegacy(
            CompileModule(
                sourceCode,
                options));
    }

    /// <summary>
    /// Compiles the supplied Visual Basic source code using Twain
    /// compilation options and returns Twain compilation results.
    /// </summary>
    internal static CustomModuleCompilationResult CompileModule(
        string sourceCode,
        CustomModuleCompilationOptions options)
    {
        ArgumentNullException.ThrowIfNull(sourceCode);
        ArgumentNullException.ThrowIfNull(options);

        CustomModuleCompilationResult results = new();

        VisualBasicParseOptions parseOptions =
            new VisualBasicParseOptions(
                languageVersion: LanguageVersion.VisualBasic16_9);

        SyntaxTree syntaxTree =
            VisualBasicSyntaxTree.ParseText(
                SourceText.From(
                    sourceCode,
                    Encoding.UTF8),
                parseOptions,
                path: "CustomModule.vb");

        IReadOnlyList<MetadataReference> references =
            CreateMetadataReferences(
                options.ReferencedAssemblies);

        OutputKind outputKind =
            options.GenerateExecutable
                ? OutputKind.ConsoleApplication
                : OutputKind.DynamicallyLinkedLibrary;

        VisualBasicCompilationOptions compilationOptions =
            new(
                outputKind: outputKind,
                optionStrict: OptionStrict.Off,
                optionInfer: true,
                optionExplicit: true,
                optionCompareText: false,
                optimizationLevel:
                    options.IncludeDebugInformation
                        ? OptimizationLevel.Debug
                        : OptimizationLevel.Release,
                generalDiagnosticOption:
                    options.TreatWarningsAsErrors
                        ? ReportDiagnostic.Error
                        : ReportDiagnostic.Default);

        VisualBasicCompilation compilation =
            VisualBasicCompilation.Create(
            assemblyName:
                $"Twain.VisualBasicCustomModule.{Guid.NewGuid():N}",
                syntaxTrees:
                [
                    syntaxTree
                ],
                references:
                    references,
                options:
                    compilationOptions);

        using MemoryStream assemblyStream =
            new();

        EmitResult emitResult =
            compilation.Emit(
                assemblyStream);

        AddDiagnostics(
            results,
            emitResult.Diagnostics);

        if (!emitResult.Success)
        {
            return results;
        }

        assemblyStream.Position = 0;

        results.CompiledAssembly =
            AssemblyLoadContext.Default.LoadFromStream(
                assemblyStream);

        return results;
    }

    /// <summary>
    /// Creates Roslyn metadata references from framework assemblies,
    /// loaded assemblies, and caller-provided references.
    /// </summary>
    private static IReadOnlyList<MetadataReference>
        CreateMetadataReferences(
            IEnumerable<string> referencedAssemblies)
    {
        HashSet<string> referencePaths =
            new(StringComparer.OrdinalIgnoreCase);

        AddTrustedPlatformAssemblies(
            referencePaths);

        AddLoadedAssemblyReferences(
            referencePaths);

        AddExplicitReferences(
            referencePaths,
            referencedAssemblies);

        return referencePaths
            .Select(
                path =>
                    MetadataReference.CreateFromFile(
                        path))
            .Cast<MetadataReference>()
            .ToList();
    }

    /// <summary>
    /// Adds the runtime's trusted platform assemblies.
    /// </summary>
    private static void AddTrustedPlatformAssemblies(
        ISet<string> referencePaths)
    {
        string? trustedPlatformAssemblies =
            AppContext.GetData(
                "TRUSTED_PLATFORM_ASSEMBLIES")
            as string;

        if (string.IsNullOrWhiteSpace(
                trustedPlatformAssemblies))
        {
            return;
        }

        foreach (string path in
                 trustedPlatformAssemblies.Split(
                     Path.PathSeparator,
                     StringSplitOptions.RemoveEmptyEntries))
        {
            if (File.Exists(path))
            {
                referencePaths.Add(path);
            }
        }
    }

    /// <summary>
    /// Adds assemblies already loaded by the current Twain process.
    /// </summary>
    private static void AddLoadedAssemblyReferences(
        ISet<string> referencePaths)
    {
        foreach (Assembly assembly in
                 AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic)
            {
                continue;
            }

            string? location =
                GetAssemblyLocation(
                    assembly);

            if (!string.IsNullOrWhiteSpace(location) &&
                File.Exists(location))
            {
                referencePaths.Add(location);
            }
        }
    }

    /// <summary>
    /// Adds references supplied through the custom-module
    /// compilation options.
    /// </summary>
    private static void AddExplicitReferences(
        ISet<string> referencePaths,
        IEnumerable<string> referencedAssemblies)
    {
        foreach (string reference in
                 referencedAssemblies)
        {
            string? resolvedPath =
                ResolveReferencePath(
                    reference);

            if (!string.IsNullOrWhiteSpace(
                    resolvedPath))
            {
                referencePaths.Add(
                    resolvedPath);
            }
        }
    }

    /// <summary>
    /// Resolves a reference that may be either a full path or an
    /// assembly filename.
    /// </summary>
    private static string? ResolveReferencePath(
        string reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            return null;
        }

        if (Path.IsPathFullyQualified(reference) &&
            File.Exists(reference))
        {
            return Path.GetFullPath(reference);
        }

        if (File.Exists(reference))
        {
            return Path.GetFullPath(reference);
        }

        string requestedFileName =
            Path.GetFileName(reference);

        foreach (Assembly assembly in
                 AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic)
            {
                continue;
            }

            string? location =
                GetAssemblyLocation(
                    assembly);

            if (string.IsNullOrWhiteSpace(location))
            {
                continue;
            }

            if (string.Equals(
                    Path.GetFileName(location),
                    requestedFileName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return location;
            }
        }

        return null;
    }

    /// <summary>
    /// Safely retrieves the physical path of an assembly.
    /// </summary>
    private static string? GetAssemblyLocation(
        Assembly assembly)
    {
        try
        {
            return string.IsNullOrWhiteSpace(
                    assembly.Location)
                ? null
                : assembly.Location;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>
    /// Adds Roslyn compilation warnings and errors to the supplied
    /// Twain compilation results.
    /// </summary>
    /// <param name="results">
    /// The compilation results that receive the converted diagnostics.
    /// </param>
    /// <param name="diagnostics">
    /// The Roslyn diagnostics produced while compiling the custom module.
    /// </param>
    private static void AddDiagnostics(
        CustomModuleCompilationResult results,
        IEnumerable<Diagnostic> diagnostics)
    {
        foreach (Diagnostic diagnostic in diagnostics)
        {
            if (diagnostic.Severity is not
                DiagnosticSeverity.Warning and not
                DiagnosticSeverity.Error)
            {
                continue;
            }

            string fileName = string.Empty;
            int line = 0;
            int column = 0;

            if (diagnostic.Location.IsInSource)
            {
                FileLinePositionSpan lineSpan =
                    diagnostic.Location.GetLineSpan();

                fileName = lineSpan.Path;
                line = lineSpan.StartLinePosition.Line + 1;
                column = lineSpan.StartLinePosition.Character + 1;
            }

            CustomModuleDiagnostic moduleDiagnostic = new()
            {
                FileName = fileName,
                Line = line,
                Column = column,
                ErrorNumber = diagnostic.Id,
                ErrorText = diagnostic.GetMessage(),
                IsWarning =
                    diagnostic.Severity ==
                    DiagnosticSeverity.Warning
            };

            results.Diagnostics.Add(moduleDiagnostic);
        }
    }
}