using NUnit.Framework;
using Twain.Core.CustomModules;

namespace Twain.Tests.CustomModules;

[TestFixture]
public class CustomModuleCompilationOptionsTests
{
    [Test]
    public void Constructor_UsesExpectedDefaults()
    {
        CustomModuleCompilationOptions options = new();

        Assert.Multiple(() =>
        {
            Assert.That(
                options.ReferencedAssemblies,
                Is.Empty);

            Assert.That(
                options.IncludeDebugInformation,
                Is.False);

            Assert.That(
                options.TreatWarningsAsErrors,
                Is.False);

            Assert.That(
                options.WarningLevel,
                Is.EqualTo(4));

            Assert.That(
                options.GenerateExecutable,
                Is.False);
        });
    }

    [Test]
    public void ReferencedAssemblies_AllowsAddingReferences()
    {
        CustomModuleCompilationOptions options = new();

        options.ReferencedAssemblies.Add("Twain.Core.dll");
        options.ReferencedAssemblies.Add("System.Runtime.dll");

        Assert.That(
            options.ReferencedAssemblies,
            Is.EqualTo(new[]
            {
                "Twain.Core.dll",
                "System.Runtime.dll"
            }));
    }

    [Test]
    public void ReferencedAssemblies_AreIndependentBetweenInstances()
    {
        CustomModuleCompilationOptions first = new();
        CustomModuleCompilationOptions second = new();

        first.ReferencedAssemblies.Add("Twain.Core.dll");

        Assert.Multiple(() =>
        {
            Assert.That(
                first.ReferencedAssemblies,
                Has.Count.EqualTo(1));

            Assert.That(
                second.ReferencedAssemblies,
                Is.Empty);
        });
    }

    [Test]
    public void CompilationOptions_CanBeConfigured()
    {
        CustomModuleCompilationOptions options = new()
        {
            IncludeDebugInformation = true,
            TreatWarningsAsErrors = true,
            WarningLevel = 2,
            GenerateExecutable = true
        };

        Assert.Multiple(() =>
        {
            Assert.That(
                options.IncludeDebugInformation,
                Is.True);

            Assert.That(
                options.TreatWarningsAsErrors,
                Is.True);

            Assert.That(
                options.WarningLevel,
                Is.EqualTo(2));

            Assert.That(
                options.GenerateExecutable,
                Is.True);
        });
    }
}