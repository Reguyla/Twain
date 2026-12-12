using System;
using System.Collections.Generic;
using NUnit.Framework;
using Twain.Core.API.Capabilities;

namespace Twain.Tests.API.Capabilities;

[TestFixture]
public class ApiCapabilitiesSnapshotTests
{
    private const string ApiUrl =
        "https://example.invalid/w/api.php";

    private static ApiModuleCapabilities CreateMainModule()
    {
        return new ApiModuleCapabilities(
            "main",
            new[] { "assert", "assertuser" });
    }

    private static ApiModuleCapabilities CreateEditModule()
    {
        return new ApiModuleCapabilities(
            "edit",
            new[]
            {
                "baserevid",
                "basetimestamp",
                "starttimestamp",
                "createonly",
                "nocreate",
                "captchaid",
                "captchaword"
            });
    }

    #region Snapshot initialization

    [TestCase("https://example.invalid/w/api.php")]
    [TestCase("http://example.invalid/w/api.php")]
    [TestCase("https://example.invalid/api.php")]
    [TestCase("https://example.invalid:8443/w/api.php")]
    public void Constructor_PreservesApiUrl(string apiUrl)
    {
        ApiCapabilitiesSnapshot snapshot = new(
            apiUrl,
            Array.Empty<ApiModuleCapabilities>());

        Assert.That(snapshot.ApiUrl, Is.EqualTo(apiUrl));
    }

    [Test]
    public void Constructor_WithNoModules_CreatesEmptySnapshot()
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            Array.Empty<ApiModuleCapabilities>());

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Modules, Is.Empty);
            Assert.That(snapshot.HasCapabilities, Is.False);
        });
    }

    [Test]
    public void Constructor_WithOneModule_CreatesPartialSnapshot()
    {
        ApiModuleCapabilities main = CreateMainModule();

        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[] { main });

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.HasCapabilities, Is.True);
            Assert.That(snapshot.Modules.Count, Is.EqualTo(1));
            Assert.That(snapshot.Modules["main"], Is.SameAs(main));
            Assert.That(
                snapshot.Modules.ContainsKey("edit"),
                Is.False);
        });
    }

    [Test]
    public void Constructor_WithMultipleModules_PreservesModules()
    {
        ApiModuleCapabilities main = CreateMainModule();
        ApiModuleCapabilities edit = CreateEditModule();

        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[] { main, edit });

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.HasCapabilities, Is.True);
            Assert.That(snapshot.Modules.Count, Is.EqualTo(2));
            Assert.That(snapshot.Modules["main"], Is.SameAs(main));
            Assert.That(snapshot.Modules["edit"], Is.SameAs(edit));
        });
    }

    [Test]
    public void Constructor_WithEmptyModuleParameters_RetainsModule()
    {
        ApiModuleCapabilities module = new(
            "edit",
            Array.Empty<string>());

        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[] { module });

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.HasCapabilities, Is.True);
            Assert.That(snapshot.Modules.Count, Is.EqualTo(1));
            Assert.That(snapshot.Modules["edit"].Parameters, Is.Empty);
        });
    }

    #endregion

    #region Endpoint matching

    [Test]
    public void MatchesEndpoint_WithOriginalEndpoint_ReturnsTrue()
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[] { CreateMainModule() });

        Assert.That(
            snapshot.MatchesEndpoint(ApiUrl),
            Is.True);
    }

    [TestCase("https://another.invalid/w/api.php")]
    [TestCase("http://example.invalid/w/api.php")]
    [TestCase("https://example.invalid/api.php")]
    [TestCase("https://example.invalid/w2/api.php")]
    [TestCase("https://example.invalid:8443/w/api.php")]
    [TestCase("https://example.invalid/w/API.php")]
    [TestCase("https://example.invalid/w/api.php/")]
    [TestCase("https://EXAMPLE.invalid/w/api.php")]
    public void MatchesEndpoint_WithDifferentEndpoint_ReturnsFalse(
        string apiUrl)
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[] { CreateMainModule() });

        Assert.That(
            snapshot.MatchesEndpoint(apiUrl),
            Is.False);
    }

    [Test]
    public void MatchesEndpoint_WithEmptySnapshot_ReturnsTrue()
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            Array.Empty<ApiModuleCapabilities>());

        Assert.That(
            snapshot.MatchesEndpoint(ApiUrl),
            Is.True);
    }

    #endregion

    #region Module lookup

    [TestCase("main")]
    [TestCase("edit")]
    public void TryGetModule_WithKnownModule_ReturnsCapabilities(
        string moduleName)
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[]
            {
                CreateMainModule(),
                CreateEditModule()
            });

        bool found = snapshot.TryGetModule(
            moduleName,
            out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(
                capabilities,
                Is.SameAs(snapshot.Modules[moduleName]));
        });
    }

    [TestCase("query")]
    [TestCase("unknown")]
    [TestCase("Main")]
    [TestCase("EDIT")]
    public void TryGetModule_WithUnknownModule_ReturnsFalse(
        string moduleName)
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[]
            {
                CreateMainModule(),
                CreateEditModule()
            });

        bool found = snapshot.TryGetModule(
            moduleName,
            out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    [Test]
    public void TryGetModule_WithEmptySnapshot_ReturnsFalse()
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            Array.Empty<ApiModuleCapabilities>());

        bool found = snapshot.TryGetModule(
            "edit",
            out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    [Test]
    public void TryGetModule_WhenLookupFails_ClearsPreviousResult()
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[] { CreateMainModule() });

        bool initialResult = snapshot.TryGetModule(
            "main",
            out ApiModuleCapabilities? capabilities);

        Assert.That(initialResult, Is.True);
        Assert.That(capabilities, Is.Not.Null);

        bool subsequentResult = snapshot.TryGetModule(
            "edit",
            out capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(subsequentResult, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    [Test]
    public void TryGetModule_PreservesModuleParameterCapabilities()
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[]
            {
                CreateMainModule(),
                CreateEditModule()
            });

        bool found = snapshot.TryGetModule(
            "edit",
            out ApiModuleCapabilities? capabilities);

        Assert.That(found, Is.True);
        Assert.That(capabilities, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                capabilities!.SupportsParameter("baserevid"),
                Is.True);

            Assert.That(
                capabilities.SupportsParameter("captchaid"),
                Is.True);

            Assert.That(
                capabilities.SupportsParameter("assertuser"),
                Is.False);
        });
    }

    #endregion

    #region Snapshot immutability

    [Test]
    public void Constructor_CopiesSourceCollection()
    {
        ApiModuleCapabilities main = CreateMainModule();

        List<ApiModuleCapabilities> source = new()
        {
            main
        };

        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            source);

        source.Clear();
        source.Add(CreateEditModule());

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Modules.Count, Is.EqualTo(1));
            Assert.That(snapshot.Modules["main"], Is.SameAs(main));
            Assert.That(
                snapshot.Modules.ContainsKey("edit"),
                Is.False);
        });
    }

    [Test]
    public void Modules_CannotBeModified()
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[] { CreateMainModule() });

        IDictionary<string, ApiModuleCapabilities> modules =
            (IDictionary<string, ApiModuleCapabilities>)
                snapshot.Modules;

        Assert.Throws<NotSupportedException>(
            () => modules.Add("edit", CreateEditModule()));

        Assert.Throws<NotSupportedException>(
            () => modules.Remove("main"));

        Assert.Throws<NotSupportedException>(
            () => modules.Clear());

        Assert.Throws<NotSupportedException>(
            () => modules["main"] = CreateMainModule());

        Assert.That(snapshot.Modules.Count, Is.EqualTo(1));
    }

    [Test]
    public void SeparateSnapshots_RetainIndependentModules()
    {
        ApiCapabilitiesSnapshot first = new(
            ApiUrl,
            new[] { CreateMainModule() });

        ApiCapabilitiesSnapshot second = new(
            "https://another.invalid/w/api.php",
            new[] { CreateEditModule() });

        Assert.Multiple(() =>
        {
            Assert.That(
                first.Modules.ContainsKey("main"),
                Is.True);

            Assert.That(
                first.Modules.ContainsKey("edit"),
                Is.False);

            Assert.That(
                second.Modules.ContainsKey("main"),
                Is.False);

            Assert.That(
                second.Modules.ContainsKey("edit"),
                Is.True);
        });
    }

    #endregion

    #region Constructor validation

    [Test]
    public void Constructor_WithNullApiUrl_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ApiCapabilitiesSnapshot(
                null!,
                Array.Empty<ApiModuleCapabilities>()));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void Constructor_WithBlankApiUrl_Throws(string apiUrl)
    {
        Assert.Throws<ArgumentException>(
            () => new ApiCapabilitiesSnapshot(
                apiUrl,
                Array.Empty<ApiModuleCapabilities>()));
    }

    [TestCase("api.php")]
    [TestCase("/w/api.php")]
    [TestCase("not a URL")]
    [TestCase("ftp://example.invalid/api.php")]
    [TestCase("file:///api.php")]
    public void Constructor_WithInvalidApiUrl_Throws(string apiUrl)
    {
        Assert.Throws<ArgumentException>(
            () => new ApiCapabilitiesSnapshot(
                apiUrl,
                Array.Empty<ApiModuleCapabilities>()));
    }

    [Test]
    public void Constructor_WithNullModules_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ApiCapabilitiesSnapshot(
                ApiUrl,
                null!));
    }

    [Test]
    public void Constructor_WithNullModule_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new ApiCapabilitiesSnapshot(
                ApiUrl,
                new ApiModuleCapabilities[]
                {
                    CreateMainModule(),
                    null!
                }));
    }

    [Test]
    public void Constructor_WithDuplicateModuleNames_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new ApiCapabilitiesSnapshot(
                ApiUrl,
                new[]
                {
                    CreateMainModule(),
                    CreateMainModule()
                }));
    }

    [Test]
    public void Constructor_WithSameModuleInstanceTwice_Throws()
    {
        ApiModuleCapabilities module = CreateMainModule();

        Assert.Throws<ArgumentException>(
            () => new ApiCapabilitiesSnapshot(
                ApiUrl,
                new[] { module, module }));
    }

    [Test]
    public void Constructor_WithDifferentlyCasedNames_RetainsBoth()
    {
        ApiModuleCapabilities first = new(
            "edit",
            new[] { "baserevid" });

        ApiModuleCapabilities second = new(
            "EDIT",
            new[] { "captchaid" });

        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            new[] { first, second });

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Modules.Count, Is.EqualTo(2));
            Assert.That(snapshot.Modules["edit"], Is.SameAs(first));
            Assert.That(snapshot.Modules["EDIT"], Is.SameAs(second));
        });
    }

    #endregion

    #region Lookup argument validation

    [Test]
    public void MatchesEndpoint_WithNullEndpoint_Throws()
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            Array.Empty<ApiModuleCapabilities>());

        Assert.Throws<ArgumentNullException>(
            () => snapshot.MatchesEndpoint(null!));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void MatchesEndpoint_WithBlankEndpoint_Throws(
        string apiUrl)
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            Array.Empty<ApiModuleCapabilities>());

        Assert.Throws<ArgumentException>(
            () => snapshot.MatchesEndpoint(apiUrl));
    }

    [Test]
    public void TryGetModule_WithNullModuleName_Throws()
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            Array.Empty<ApiModuleCapabilities>());

        Assert.Throws<ArgumentNullException>(
            () => snapshot.TryGetModule(null!, out _));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void TryGetModule_WithBlankModuleName_Throws(
        string moduleName)
    {
        ApiCapabilitiesSnapshot snapshot = new(
            ApiUrl,
            Array.Empty<ApiModuleCapabilities>());

        Assert.Throws<ArgumentException>(
            () => snapshot.TryGetModule(moduleName, out _));
    }

    #endregion
}