using NUnit.Framework;
using Twain.Core.CustomModules;

namespace Twain.Tests.CustomModules;

[TestFixture]
public class CustomModuleCompilationResultTests
{
    [Test]
    public void Constructor_UsesExpectedDefaults()
    {
        CustomModuleCompilationResult result = new();

        Assert.Multiple(() =>
        {
            Assert.That(result.Diagnostics, Is.Empty);
            Assert.That(result.CompiledAssembly, Is.Null);
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.HasWarnings, Is.False);
            Assert.That(result.Success, Is.False);
        });
    }

    [Test]
    public void CompiledAssembly_WithoutDiagnostics_IsSuccessful()
    {
        CustomModuleCompilationResult result = new()
        {
            CompiledAssembly =
                typeof(CustomModuleCompilationResult).Assembly
        };

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.HasWarnings, Is.False);
        });
    }

    [Test]
    public void CompiledAssembly_WithWarnings_IsSuccessful()
    {
        CustomModuleCompilationResult result = new()
        {
            CompiledAssembly =
                typeof(CustomModuleCompilationResult).Assembly
        };

        result.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                ErrorNumber = "CS0168",
                IsWarning = true
            });

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.HasWarnings, Is.True);
        });
    }

    [Test]
    public void CompilationErrors_PreventSuccess()
    {
        CustomModuleCompilationResult result = new();

        result.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                ErrorNumber = "CS1002",
                IsWarning = false
            });

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.HasErrors, Is.True);
            Assert.That(result.HasWarnings, Is.False);
        });
    }

    [Test]
    public void CompiledAssembly_WithErrors_IsNotSuccessful()
    {
        CustomModuleCompilationResult result = new()
        {
            CompiledAssembly =
                typeof(CustomModuleCompilationResult).Assembly
        };

        result.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                IsWarning = false
            });

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.HasErrors, Is.True);
        });
    }

    [Test]
    public void Warnings_WithoutCompiledAssembly_AreNotSuccessful()
    {
        CustomModuleCompilationResult result = new();

        result.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                IsWarning = true
            });

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.HasWarnings, Is.True);
            Assert.That(result.HasErrors, Is.False);
        });
    }

    [Test]
    public void Results_MaintainIndependentDiagnosticCollections()
    {
        CustomModuleCompilationResult first = new();
        CustomModuleCompilationResult second = new();

        first.Diagnostics.Add(
            new CustomModuleDiagnostic());

        Assert.Multiple(() =>
        {
            Assert.That(first.Diagnostics.Count, Is.EqualTo(1));
            Assert.That(second.Diagnostics, Is.Empty);
            Assert.That(first.HasErrors, Is.True);
            Assert.That(second.HasErrors, Is.False);
        });
    }
}