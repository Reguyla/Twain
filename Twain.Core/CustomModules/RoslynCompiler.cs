using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using System.Reflection;
using System.Runtime.Loader;

namespace Twain.Core.CustomModules;

/// <summary>
/// Compiles C# source code for a custom module by using the
/// Roslyn compiler platform.
/// </summary>
/// <remarks>
/// <para>
/// Custom modules are always compiled as in-memory dynamic-link
/// libraries and loaded into the application's default assembly
/// load context.
/// </para>
/// <para>
/// Compilation uses Twain-owned compilation options,
/// diagnostics and results.
/// Legacy CodeDOM compilation results are temporarily supported
/// through a compatibility entry point.
/// </para>
/// </remarks>
public static class RoslynCompiler
{
    /// <summary>
    /// Compiles the supplied C# source code and returns
    /// legacy-compatible compilation results.
    /// </summary>
    /// <remarks>
    /// Temporary compatibility entry point. Remove once all
    /// callers consume Twain compilation results.
    /// </remarks>
    public static CompilerResults Compile(
        string sourceCode,
        CustomModuleCompilationOptions options)
    {
        return CustomModuleCompilationResultAdapter.ToLegacy(
            CompileModule(
                sourceCode,
                options));
    }

    /// <summary>
    /// Compiles the supplied C# source code using Twain
    /// compilation options and returns Twain compilation results.
    /// </summary>
    public static CustomModuleCompilationResult CompileModule(
        string sourceCode,
        CustomModuleCompilationOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceCode);
        ArgumentNullException.ThrowIfNull(options);

        CustomModuleCompilationResult results = new();

        SyntaxTree syntaxTree =
            CSharpSyntaxTree.ParseText(
                sourceCode,
                new CSharpParseOptions(
                    LanguageVersion.CSharp14),
                path: "CustomModule.cs",
                encoding: Encoding.UTF8);

        List<MetadataReference> references =
            CreateMetadataReferences(
                options.ReferencedAssemblies);

        int warningLevel =
            options.WarningLevel is >= 0 and <= 4
                ? options.WarningLevel
                : 4;

        CSharpCompilation compilation =
            CSharpCompilation.Create(
                $"AWBCustomModule_{Guid.NewGuid():N}",
                syntaxTrees: new[] { syntaxTree },
                references: references,
                options: new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    optimizationLevel:
                        options.IncludeDebugInformation
                            ? OptimizationLevel.Debug
                            : OptimizationLevel.Release,
                    warningLevel: warningLevel,
                    generalDiagnosticOption:
                        options.TreatWarningsAsErrors
                            ? ReportDiagnostic.Error
                            : ReportDiagnostic.Default));

        using MemoryStream assemblyStream = new();

        // TODO: Emit a portable PDB when IncludeDebugInformation is enabled.
        // The current implementation selects Debug optimization but does not
        // generate a separate debugging-symbol stream.
        EmitResult emitResult =
            compilation.Emit(assemblyStream);

        AddDiagnostics(
            results,
            emitResult.Diagnostics);

        if (!emitResult.Success)
        {
            return results;
        }

        assemblyStream.Position = 0;

        // TODO: Consider loading custom modules into a collectible
        // AssemblyLoadContext so superseded compilations can be unloaded.
        results.CompiledAssembly =
            AssemblyLoadContext.Default.LoadFromStream(
                assemblyStream);

        return results;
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
                    diagnostic.Location.GetMappedLineSpan();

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

    /// <summary>
    /// Creates the metadata references required to compile a custom module.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The returned collection includes the trusted platform assemblies supplied
    /// by the current .NET runtime together with assemblies explicitly requested
    /// through <paramref name="referencedAssemblies"/>.
    /// </para>
    /// <para>
    /// Duplicate reference paths are removed using a case-insensitive comparison.
    /// </para>
    /// </remarks>
    /// <param name="referencedAssemblies">
    /// The assembly names or paths requested by the custom-module compiler.
    /// </param>
    /// <returns>
    /// A list of metadata references for assemblies that could be resolved and
    /// whose files currently exist.
    /// </returns>
    private static List<MetadataReference>
        CreateMetadataReferences(
            IEnumerable<string> referencedAssemblies)
    {
        HashSet<string> paths =
            new(StringComparer.OrdinalIgnoreCase);

        string? trustedPlatformAssemblies =
            AppContext.GetData(
                "TRUSTED_PLATFORM_ASSEMBLIES")
            as string;

        if (!string.IsNullOrWhiteSpace(
                trustedPlatformAssemblies))
        {
            foreach (string path in
                     trustedPlatformAssemblies.Split(
                         Path.PathSeparator,
                         StringSplitOptions.RemoveEmptyEntries))
            {
                paths.Add(path);
            }
        }

        foreach (string reference in referencedAssemblies)
        {
            string? resolvedPath =
                ResolveReferencePath(reference);

            if (resolvedPath is not null)
            {
                paths.Add(resolvedPath);
            }

            // TODO: Report references that cannot be resolved instead of silently
            // omitting them and relying on later compiler diagnostics.
        }

        // TODO: Consider whether custom modules should eventually compile against
        // a restricted reference set rather than every trusted platform assembly.
        return paths
            .Where(File.Exists)
            .Select(
                path =>
                    (MetadataReference)
                    MetadataReference.CreateFromFile(path))
            .ToList();
    }

    // TODO: Consider resolving references by assembly identity
    // (name/version/public key token) instead of file name alone if
    // custom-module dependency resolution is expanded in the future.
    /// <summary>
    /// Resolves an assembly reference to a physical file path.
    /// </summary>
    /// <remarks>
    /// References are resolved by checking:
    /// <list type="number">
    /// <item>
    /// A fully-qualified path supplied by the caller.
    /// </item>
    /// <item>
    /// The application's installation directory.
    /// </item>
    /// <item>
    /// Assemblies already loaded into the current application domain.
    /// </item>
    /// </list>
    /// </remarks>
    /// <param name="reference">
    /// The assembly name or file path to resolve.
    /// </param>
    /// <returns>
    /// The resolved assembly path, or <see langword="null"/> if the reference
    /// could not be resolved.
    /// </returns>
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

        string fileName =
            Path.GetFileName(reference);

        string applicationPath =
            Path.Combine(
                AppContext.BaseDirectory,
                fileName);

        if (File.Exists(applicationPath))
        {
            return applicationPath;
        }

        foreach (Assembly assembly in
                 AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic)
            {
                continue;
            }

            string location;

            try
            {
                location = assembly.Location;
            }
            catch (NotSupportedException)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(location))
            {
                continue;
            }

            if (string.Equals(
                    Path.GetFileName(location),
                    fileName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return location;
            }
        }

        return null;
    }
}