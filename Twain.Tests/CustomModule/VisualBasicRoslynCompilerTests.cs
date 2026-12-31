using NUnit.Framework;
using Twain.Core.CustomModules;

namespace Twain.Tests.CustomModules;

[TestFixture]
public class VisualBasicRoslynCompilerTests
{
    [Test]
    public void CompileModule_ValidSource_ReturnsSuccessfulResult()
    {
        const string source =
            """
            Public Class TestModule
                Public Function Evaluate() As Integer
                    Return 42
                End Function
            End Class
            """;

        CustomModuleCompilationResult result =
            VisualBasicRoslynCompiler.CompileModule(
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
            Public Class TestModule
                Public Function Evaluate() As Integer
                    Return UndefinedVariable
                End Function
            End Class
            """;

        CustomModuleCompilationResult result =
            VisualBasicRoslynCompiler.CompileModule(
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
                        diagnostic.ErrorNumber == "BC30451"),
                Is.True);
        });
    }

    [Test]
    public void CompileModule_SourceWithWarning_RemainsSuccessful()
    {
        const string source =
            """
            Public Class TestModule
                Public Function Evaluate() As Integer
                    Dim unusedVariable As Integer
                    Return 42
                End Function
            End Class
            """;

        CustomModuleCompilationResult result =
            VisualBasicRoslynCompiler.CompileModule(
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
            Public Class TestModule
                Public Function Evaluate() As Integer
                    Dim unusedVariable As Integer
                    Return 42
                End Function
            End Class
            """;

        CustomModuleCompilationOptions options = new()
        {
            TreatWarningsAsErrors = true
        };

        CustomModuleCompilationResult result =
            VisualBasicRoslynCompiler.CompileModule(
                source,
                options);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.HasErrors, Is.True);
            Assert.That(result.CompiledAssembly, Is.Null);
        });
    }

    [Test]
    public void CompileModule_DiagnosticPreservesSourceLocation()
    {
        const string source =
            """
            Public Class TestModule
                Public Function Evaluate() As Integer
                    Return UndefinedVariable
                End Function
            End Class
            """;

        CustomModuleCompilationResult result =
            VisualBasicRoslynCompiler.CompileModule(
                source,
                new CustomModuleCompilationOptions());

        CustomModuleDiagnostic diagnostic =
            result.Diagnostics.First(
                item => item.ErrorNumber == "BC30451");

        Assert.Multiple(() =>
        {
            Assert.That(diagnostic.IsError, Is.True);
            Assert.That(diagnostic.IsWarning, Is.False);
            Assert.That(diagnostic.Line, Is.EqualTo(3));
            Assert.That(diagnostic.Column, Is.EqualTo(16));
            Assert.That(diagnostic.ErrorText, Is.Not.Empty);
        });
    }
}