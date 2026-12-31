using NUnit.Framework;
using Twain.Core.CustomModules;

namespace Twain.Tests.CustomModules;

[TestFixture]
public class CustomModuleDiagnosticTests
{
    [Test]
    public void Constructor_UsesExpectedDefaults()
    {
        CustomModuleDiagnostic diagnostic = new();

        Assert.Multiple(() =>
        {
            Assert.That(
                diagnostic.FileName,
                Is.Empty);

            Assert.That(
                diagnostic.Line,
                Is.Zero);

            Assert.That(
                diagnostic.Column,
                Is.Zero);

            Assert.That(
                diagnostic.ErrorNumber,
                Is.Empty);

            Assert.That(
                diagnostic.ErrorText,
                Is.Empty);

            Assert.That(
                diagnostic.IsWarning,
                Is.False);

            Assert.That(
                diagnostic.IsError,
                Is.True);
        });
    }

    [Test]
    public void Diagnostic_PreservesSourceLocationAndMessage()
    {
        CustomModuleDiagnostic diagnostic = new()
        {
            FileName = "CustomModule.cs",
            Line = 12,
            Column = 8,
            ErrorNumber = "CS1002",
            ErrorText = "; expected",
            IsWarning = false
        };

        Assert.Multiple(() =>
        {
            Assert.That(
                diagnostic.FileName,
                Is.EqualTo("CustomModule.cs"));

            Assert.That(
                diagnostic.Line,
                Is.EqualTo(12));

            Assert.That(
                diagnostic.Column,
                Is.EqualTo(8));

            Assert.That(
                diagnostic.ErrorNumber,
                Is.EqualTo("CS1002"));

            Assert.That(
                diagnostic.ErrorText,
                Is.EqualTo("; expected"));

            Assert.That(
                diagnostic.IsError,
                Is.True);
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public void IsError_IsInverseOfIsWarning(
        bool isWarning)
    {
        CustomModuleDiagnostic diagnostic = new()
        {
            IsWarning = isWarning
        };

        Assert.Multiple(() =>
        {
            Assert.That(
                diagnostic.IsWarning,
                Is.EqualTo(isWarning));

            Assert.That(
                diagnostic.IsError,
                Is.EqualTo(!isWarning));
        });
    }
}