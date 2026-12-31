using NUnit.Framework;
using Twain.Core.CustomModules;

namespace Twain.Tests.CustomModules;

[TestFixture]
public class CustomModuleDiagnosticCollectionTests
{
    [Test]
    public void Constructor_CreatesEmptyCollection()
    {
        CustomModuleDiagnosticCollection diagnostics = new();

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics.Count, Is.Zero);
            Assert.That(diagnostics.HasErrors, Is.False);
            Assert.That(diagnostics.HasWarnings, Is.False);
        });
    }

    [Test]
    public void Add_ErrorSetsHasErrors()
    {
        CustomModuleDiagnosticCollection diagnostics = new();

        diagnostics.Add(
            new CustomModuleDiagnostic
            {
                ErrorNumber = "CS1002",
                ErrorText = "; expected",
                IsWarning = false
            });

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics.Count, Is.EqualTo(1));
            Assert.That(diagnostics.HasErrors, Is.True);
            Assert.That(diagnostics.HasWarnings, Is.False);
        });
    }

    [Test]
    public void Add_WarningSetsHasWarnings()
    {
        CustomModuleDiagnosticCollection diagnostics = new();

        diagnostics.Add(
            new CustomModuleDiagnostic
            {
                ErrorNumber = "CS0168",
                ErrorText = "Variable declared but never used",
                IsWarning = true
            });

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics.Count, Is.EqualTo(1));
            Assert.That(diagnostics.HasErrors, Is.False);
            Assert.That(diagnostics.HasWarnings, Is.True);
        });
    }

    [Test]
    public void Add_MixedDiagnosticsReportsErrorsAndWarnings()
    {
        CustomModuleDiagnosticCollection diagnostics = new();

        diagnostics.Add(
            new CustomModuleDiagnostic
            {
                IsWarning = false
            });

        diagnostics.Add(
            new CustomModuleDiagnostic
            {
                IsWarning = true
            });

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics.Count, Is.EqualTo(2));
            Assert.That(diagnostics.HasErrors, Is.True);
            Assert.That(diagnostics.HasWarnings, Is.True);
        });
    }

    [Test]
    public void Add_PreservesInsertionOrder()
    {
        CustomModuleDiagnosticCollection diagnostics = new();

        CustomModuleDiagnostic first = new()
        {
            ErrorNumber = "CS1002"
        };

        CustomModuleDiagnostic second = new()
        {
            ErrorNumber = "CS0168",
            IsWarning = true
        };

        diagnostics.Add(first);
        diagnostics.Add(second);

        Assert.Multiple(() =>
        {
            Assert.That(
                diagnostics[0],
                Is.SameAs(first));

            Assert.That(
                diagnostics[1],
                Is.SameAs(second));

            Assert.That(
                diagnostics,
                Is.EqualTo(new[] { first, second }));
        });
    }

    [Test]
    public void Add_RejectsNullDiagnostic()
    {
        CustomModuleDiagnosticCollection diagnostics = new();

        Assert.Throws<ArgumentNullException>(() =>
            diagnostics.Add(null!));

        Assert.That(diagnostics.Count, Is.Zero);
    }

    [Test]
    public void Collections_MaintainIndependentDiagnostics()
    {
        CustomModuleDiagnosticCollection first = new();
        CustomModuleDiagnosticCollection second = new();

        first.Add(new CustomModuleDiagnostic());

        Assert.Multiple(() =>
        {
            Assert.That(first.Count, Is.EqualTo(1));
            Assert.That(second.Count, Is.Zero);
        });
    }
}