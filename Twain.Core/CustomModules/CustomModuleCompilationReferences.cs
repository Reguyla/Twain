using System.Reflection;

namespace Twain.Core.CustomModules;

/// <summary>
/// Provides assembly-reference setup for dynamically compiled custom code.
/// </summary>
public static class CustomModuleCompilationReferences
{
    /// <summary>
    /// Adds references for assemblies currently loaded by the application
    /// to legacy CodeDOM compilation parameters.
    /// </summary>
    /// <remarks>
    /// Temporary compatibility overload. Remove once all callers
    /// have migrated to Twain compilation options.
    /// </remarks>
    public static void AddLoadedAssemblyReferences(
        CompilerParameters parameters,
        params Assembly[] requiredAssemblies)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        foreach (string referencePath in
                 GetLoadedAssemblyReferences(requiredAssemblies))
        {
            parameters.ReferencedAssemblies.Add(
                referencePath);
        }
    }

    /// <summary>
    /// Adds references for assemblies currently loaded by the application
    /// to Twain compilation options.
    /// </summary>
    public static void AddLoadedAssemblyReferences(
        CustomModuleCompilationOptions options,
        params Assembly[] requiredAssemblies)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.ReferencedAssemblies.AddRange(
            GetLoadedAssemblyReferences(requiredAssemblies));
    }

    /// <summary>
    /// Collects unique assembly reference paths from explicitly
    /// requested assemblies and assemblies currently loaded
    /// by the application.
    /// </summary>
    private static IReadOnlyCollection<string>
        GetLoadedAssemblyReferences(
            params Assembly[] requiredAssemblies)
    {
        ArgumentNullException.ThrowIfNull(requiredAssemblies);

        HashSet<string> referencePaths =
            new(StringComparer.OrdinalIgnoreCase);

        foreach (Assembly assembly in requiredAssemblies)
        {
            AddAssemblyReference(
                referencePaths,
                assembly);
        }

        foreach (Assembly assembly in
                 AppDomain.CurrentDomain.GetAssemblies())
        {
            AddAssemblyReference(
                referencePaths,
                assembly);
        }

        return referencePaths;
    }

    /// <summary>
    /// Adds a loadable assembly location to the reference collection.
    /// </summary>
    private static void AddAssemblyReference(
        ISet<string> referencePaths,
        Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(referencePaths);
        ArgumentNullException.ThrowIfNull(assembly);

        if (assembly.IsDynamic)
        {
            return;
        }

        if (assembly.FullName?.Contains(
                "Microsoft.GeneratedCode",
                StringComparison.OrdinalIgnoreCase) == true)
        {
            return;
        }

        string location;

        try
        {
            location = assembly.Location;
        }
        catch (NotSupportedException)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            return;
        }

        string fileName =
            Path.GetFileName(location);

        if (string.Equals(
                fileName,
                "mscorlib.dll",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (File.Exists(location))
        {
            referencePaths.Add(location);
        }
    }
}