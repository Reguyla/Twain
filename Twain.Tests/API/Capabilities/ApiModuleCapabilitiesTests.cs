using System;
using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API.Capabilities;

namespace Twain.Tests.API.Capabilities;

[TestFixture]
public sealed class ApiModuleCapabilitiesTests
{
    #region Module identity

    [TestCase("main")]
    [TestCase("edit")]
    [TestCase("query+revisions")]
    [TestCase("query+siteinfo")]
    public void Constructor_PreservesModuleName(
        string moduleName)
    {
        ApiModuleCapabilities capabilities = new(
            moduleName,
            Array.Empty<string>());

        Assert.That(
            capabilities.ModuleName,
            Is.EqualTo(moduleName));
    }

    #endregion

    #region Parameter availability

    [TestCase("assert")]
    [TestCase("assertuser")]
    [TestCase("baserevid")]
    [TestCase("basetimestamp")]
    [TestCase("starttimestamp")]
    [TestCase("createonly")]
    [TestCase("nocreate")]
    public void SupportsParameter_WithAdvertisedParameter_ReturnsTrue(
        string parameterName)
    {
        ApiModuleCapabilities capabilities = new(
            "edit",
            new[] { parameterName });

        Assert.That(
            capabilities.SupportsParameter(parameterName),
            Is.True);
    }

    [TestCase("baserevid")]
    [TestCase("assertuser")]
    [TestCase("unknownparameter")]
    public void SupportsParameter_WithMissingParameter_ReturnsFalse(
        string parameterName)
    {
        ApiModuleCapabilities capabilities = new(
            "edit",
            new[] { "title", "text", "token" });

        Assert.That(
            capabilities.SupportsParameter(parameterName),
            Is.False);
    }

    [Test]
    public void SupportsParameter_IsCaseSensitive()
    {
        ApiModuleCapabilities capabilities = new(
            "edit",
            new[] { "baserevid" });

        Assert.Multiple(() =>
        {
            Assert.That(
                capabilities.SupportsParameter("baserevid"),
                Is.True);

            Assert.That(
                capabilities.SupportsParameter("BASEREVID"),
                Is.False);

            Assert.That(
                capabilities.SupportsParameter("BaseRevId"),
                Is.False);
        });
    }

    [Test]
    public void Constructor_WithEmptyParameters_CreatesEmptySnapshot()
    {
        ApiModuleCapabilities capabilities = new(
            "edit",
            Array.Empty<string>());

        Assert.Multiple(() =>
        {
            Assert.That(
                capabilities.Parameters,
                Is.Empty);

            Assert.That(
                capabilities.SupportsParameter("title"),
                Is.False);
        });
    }

    [Test]
    public void Constructor_WithDuplicateParameters_RemovesDuplicates()
    {
        ApiModuleCapabilities capabilities = new(
            "edit",
            new[]
            {
                "title",
                "text",
                "title",
                "token",
                "text"
            });

        Assert.That(
            capabilities.Parameters,
            Is.EquivalentTo(
                new[] { "title", "text", "token" }));
    }

    [Test]
    public void Constructor_PreservesDistinctParameterCasing()
    {
        ApiModuleCapabilities capabilities = new(
            "edit",
            new[] { "example", "Example" });

        Assert.That(
            capabilities.Parameters,
            Is.EquivalentTo(
                new[] { "example", "Example" }));
    }

    #endregion

    #region Immutability

    [Test]
    public void Constructor_CopiesOriginalParameterCollection()
    {
        List<string> parameters = new()
        {
            "title",
            "text",
            "token"
        };

        ApiModuleCapabilities capabilities = new(
            "edit",
            parameters);

        parameters.Clear();
        parameters.Add("baserevid");

        Assert.Multiple(() =>
        {
            Assert.That(
                capabilities.Parameters,
                Is.EquivalentTo(
                    new[] { "title", "text", "token" }));

            Assert.That(
                capabilities.SupportsParameter("title"),
                Is.True);

            Assert.That(
                capabilities.SupportsParameter("baserevid"),
                Is.False);
        });
    }

    [Test]
    public void Parameters_CannotBeModified()
    {
        ApiModuleCapabilities capabilities = new(
            "edit",
            new[] { "title", "text" });

        IList<string> parameters =
            (IList<string>)capabilities.Parameters;

        Assert.Throws<NotSupportedException>(() =>
            parameters.Add("baserevid"));

        Assert.Throws<NotSupportedException>(() =>
            parameters.Remove("title"));

        Assert.Throws<NotSupportedException>(() =>
            parameters[0] = "replacement");

        Assert.That(
            capabilities.Parameters,
            Is.EquivalentTo(
                new[] { "title", "text" }));
    }

    [Test]
    public void SeparateModules_DoNotShareParameterState()
    {
        ApiModuleCapabilities main = new(
            "main",
            new[] { "assert", "assertuser" });

        ApiModuleCapabilities edit = new(
            "edit",
            new[] { "baserevid", "createonly", "nocreate" });

        Assert.Multiple(() =>
        {
            Assert.That(
                main.SupportsParameter("assertuser"),
                Is.True);

            Assert.That(
                main.SupportsParameter("baserevid"),
                Is.False);

            Assert.That(
                edit.SupportsParameter("baserevid"),
                Is.True);

            Assert.That(
                edit.SupportsParameter("assertuser"),
                Is.False);
        });
    }

    #endregion

    #region Argument validation

    [Test]
    public void Constructor_WithNullModuleName_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ApiModuleCapabilities(
                null!,
                Array.Empty<string>()));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void Constructor_WithBlankModuleName_ThrowsArgumentException(
        string moduleName)
    {
        Assert.Throws<ArgumentException>(() =>
            new ApiModuleCapabilities(
                moduleName,
                Array.Empty<string>()));
    }

    [Test]
    public void Constructor_WithNullParameters_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ApiModuleCapabilities(
                "edit",
                null!));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void Constructor_WithInvalidParameter_ThrowsArgumentException(
        string? parameterName)
    {
        Assert.Throws<ArgumentException>(() =>
            new ApiModuleCapabilities(
                "edit",
                new[] { "title", parameterName! }));
    }

    [Test]
    public void SupportsParameter_WithNullName_ThrowsArgumentNullException()
    {
        ApiModuleCapabilities capabilities = new(
            "edit",
            new[] { "title" });

        Assert.Throws<ArgumentNullException>(() =>
            capabilities.SupportsParameter(null!));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void SupportsParameter_WithBlankName_ThrowsArgumentException(
        string parameterName)
    {
        ApiModuleCapabilities capabilities = new(
            "edit",
            new[] { "title" });

        Assert.Throws<ArgumentException>(() =>
            capabilities.SupportsParameter(parameterName));
    }

    #endregion
}