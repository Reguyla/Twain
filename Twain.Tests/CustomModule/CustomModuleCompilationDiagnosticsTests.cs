using NUnit.Framework;
using Twain.Core.CustomModules;

namespace Twain.Tests.CustomModules;

[TestFixture]
public class CustomModuleCompilationDiagnosticsTests
{
    [Test]
    public void HasErrors_EmptyResults_ReturnsFalse()
    {
        CustomModuleCompilationResult results = new();

        Assert.That(
            CustomModuleCompilationDiagnostics.HasErrors(results),
            Is.False);
    }

    [Test]
    public void HasErrors_WarningsOnly_ReturnsFalse()
    {
        CustomModuleCompilationResult results = new();

        results.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                IsWarning = true
            });

        Assert.That(
            CustomModuleCompilationDiagnostics.HasErrors(results),
            Is.False);
    }

    [Test]
    public void HasErrors_ContainsError_ReturnsTrue()
    {
        CustomModuleCompilationResult results = new();

        results.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                IsWarning = false
            });

        Assert.That(
            CustomModuleCompilationDiagnostics.HasErrors(results),
            Is.True);
    }

    [Test]
    public void Format_EmptyResults_ReturnsEmptyString()
    {
        CustomModuleCompilationResult results = new();

        Assert.That(
            CustomModuleCompilationDiagnostics.Format(results),
            Is.Empty);
    }

    [Test]
    public void Format_PreservesLocationIdentifierAndMessage()
    {
        CustomModuleCompilationResult results = new();

        results.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                FileName = "CustomModule.cs",
                Line = 12,
                Column = 8,
                ErrorNumber = "CS1002",
                ErrorText = "; expected"
            });

        string formatted =
            CustomModuleCompilationDiagnostics.Format(results);

        Assert.That(
            formatted,
            Is.EqualTo(
                "Line 12, col 8: [CS1002] ; expected" +
                Environment.NewLine));
    }

    [Test]
    public void Format_WithoutSourceLocation_OmitsLocation()
    {
        CustomModuleCompilationResult results = new();

        results.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                ErrorNumber = "CS0006",
                ErrorText = "Metadata file could not be found"
            });

        string formatted =
            CustomModuleCompilationDiagnostics.Format(results);

        Assert.That(
            formatted,
            Is.EqualTo(
                "[CS0006] Metadata file could not be found" +
                Environment.NewLine));
    }

    [Test]
    public void FormatDetailed_EmptyResults_ReturnsEmptyString()
    {
        CustomModuleCompilationResult results = new();

        Assert.That(
            CustomModuleCompilationDiagnostics.FormatDetailed(
                results),
            Is.Empty);
    }

    [TestCase(false, "error")]
    [TestCase(true, "warning")]
    public void FormatDetailed_IncludesSeverity(
        bool isWarning,
        string expectedSeverity)
    {
        CustomModuleCompilationResult results = new();

        results.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                FileName = "CustomModule.cs",
                Line = 12,
                Column = 8,
                ErrorNumber = "TEST001",
                ErrorText = "Test diagnostic",
                IsWarning = isWarning
            });

        string formatted =
            CustomModuleCompilationDiagnostics.FormatDetailed(
                results);

        Assert.That(
            formatted,
            Is.EqualTo(
                $"CustomModule.cs(12,8) : " +
                $"{expectedSeverity} TEST001: Test diagnostic" +
                Environment.NewLine));
    }

    [Test]
    public void FormatDetailed_PreservesDiagnosticOrder()
    {
        CustomModuleCompilationResult results = new();

        results.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                ErrorNumber = "TEST001",
                ErrorText = "First diagnostic"
            });

        results.Diagnostics.Add(
            new CustomModuleDiagnostic
            {
                ErrorNumber = "TEST002",
                ErrorText = "Second diagnostic",
                IsWarning = true
            });

        string formatted =
            CustomModuleCompilationDiagnostics.FormatDetailed(
                results);

        Assert.That(
            formatted,
            Is.EqualTo(
                "(0,0) : error TEST001: First diagnostic" +
                Environment.NewLine +
                "(0,0) : warning TEST002: Second diagnostic" +
                Environment.NewLine));
    }
}