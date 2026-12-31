using NUnit.Framework;
using Twain.Core.CustomModules;

namespace Twain.Tests.CustomModules;

[TestFixture]
public class RoslynCompilerTests
{
    [Test]
    public void CompileModule_ValidSource_ReturnsSuccessfulResult()
    {
        const string source =
            """
            public class TestModule
            {
                public int Evaluate() => 42;
            }
            """;

        CustomModuleCompilationResult result =
            RoslynCompiler.CompileModule(
                source,
                new CustomModuleCompilationOptions());

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.CompiledAssembly, Is.Not.Null);
            Assert.That(result.Diagnostics, Is.Empty);
        });
    }

    [Test]
    public void CompileModule_InvalidSource_ReturnsErrors()
    {
        const string source =
            """
            public class TestModule
            {
                public int Evaluate() => UndefinedVariable;
            }
            """;

        CustomModuleCompilationResult result =
            RoslynCompiler.CompileModule(
                source,
                new CustomModuleCompilationOptions());

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.HasErrors, Is.True);
            Assert.That(result.CompiledAssembly, Is.Null);

            Assert.That(
                result.Diagnostics.Any(
                    diagnostic =>
                        diagnostic.ErrorNumber == "CS0103"),
                Is.True);
        });
    }

    [Test]
    public void CompileModule_SourceWithWarning_RemainsSuccessful()
    {
        const string source =
            """
            #warning Test compilation warning

            public class TestModule
            {
            }
            """;

        CustomModuleCompilationResult result =
            RoslynCompiler.CompileModule(
                source,
                new CustomModuleCompilationOptions());

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.HasWarnings, Is.True);
            Assert.That(result.CompiledAssembly, Is.Not.Null);
        });
    }

    [Test]
    public void CompileModule_TreatWarningsAsErrors_PreventsSuccess()
    {
        const string source =
            """
            #warning Test compilation warning

            public class TestModule
            {
            }
            """;

        CustomModuleCompilationOptions options = new()
        {
            TreatWarningsAsErrors = true
        };

        CustomModuleCompilationResult result =
            RoslynCompiler.CompileModule(
                source,
                options);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.HasErrors, Is.True);
            Assert.That(result.CompiledAssembly, Is.Null);
        });
    }
}