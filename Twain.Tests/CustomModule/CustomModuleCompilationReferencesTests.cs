using NUnit.Framework;
using Twain.Core.CustomModules;

namespace Twain.Tests.CustomModules;

[TestFixture]
public class CustomModuleCompilationReferencesTests
{
    [Test]
    public void AddLoadedAssemblyReferences_AddsRequiredAssembly()
    {
        CustomModuleCompilationOptions options = new();

        var assembly =
            typeof(CustomModuleCompilationOptions).Assembly;

        CustomModuleCompilationReferences
            .AddLoadedAssemblyReferences(
                options,
                assembly);

        Assert.That(
            options.ReferencedAssemblies,
            Does.Contain(assembly.Location));
    }

    [Test]
    public void AddLoadedAssemblyReferences_DoesNotDuplicateRequiredAssembly()
    {
        CustomModuleCompilationOptions options = new();

        var assembly =
            typeof(CustomModuleCompilationOptions).Assembly;

        CustomModuleCompilationReferences
            .AddLoadedAssemblyReferences(
                options,
                assembly,
                assembly);

        Assert.That(
            options.ReferencedAssemblies.Count(
                path => string.Equals(
                    path,
                    assembly.Location,
                    StringComparison.OrdinalIgnoreCase)),
            Is.EqualTo(1));
    }

    [Test]
    public void AddLoadedAssemblyReferences_PreservesExistingReferences()
    {
        CustomModuleCompilationOptions options = new();

        const string existingReference =
            "ExistingReference.dll";

        options.ReferencedAssemblies.Add(
            existingReference);

        CustomModuleCompilationReferences
            .AddLoadedAssemblyReferences(options);

        Assert.That(
            options.ReferencedAssemblies,
            Does.Contain(existingReference));
    }

    [Test]
    public void AddLoadedAssemblyReferences_RejectsNullOptions()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CustomModuleCompilationReferences
                .AddLoadedAssemblyReferences(
                    (CustomModuleCompilationOptions)null!));
    }
}