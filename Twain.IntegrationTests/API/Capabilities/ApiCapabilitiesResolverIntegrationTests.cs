using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.API.Capabilities;

namespace Twain.IntegrationTests.API.Capabilities;

/// <summary>
/// Verifies API capability discovery against a live
/// MediaWiki API.
/// </summary>
/// <remarks>
/// These tests use public, read-only API requests.
/// Authentication and editing permissions are not required.
///
/// Expected API capabilities are specific to English
/// Wikipedia and may change as MediaWiki evolves.
/// </remarks>
[TestFixture]
[Category("Integration")]
[Category("LiveAPI")]
[Explicit("Requires access to a live MediaWiki API.")]
[NonParallelizable]
public sealed class ApiCapabilitiesResolverIntegrationTests
{
    private const string WikiUrl =
        "https://en.wikipedia.org/w/";

    private ApiCapabilitiesSnapshot _snapshot = null!;

    #region Setup

    /// <summary>
    /// Retrieves API capabilities once for the fixture
    /// to avoid unnecessary repeated network requests.
    /// </summary>
    [OneTimeSetUp]
    public async Task InitializeCapabilities()
    {
        Assert.That(
            Globals.UnitTestMode,
            Is.False,
            "Live integration tests require network access.");

        AsyncApiEditModern editor = CreateEditor();

        ApiCapabilitiesResolver resolver = new(editor);

        using CancellationTokenSource cancellation =
            CreateCancellationSource();

        _snapshot =
            await resolver.ResolveEditCapabilitiesAsync(
                cancellation.Token);
    }

    /// <summary>
    /// Creates an independent editor using the production
    /// API operations implementation.
    /// </summary>
    private static AsyncApiEditModern CreateEditor()
    {
        return new AsyncApiEditModern(
            new ApiEdit(WikiUrl),
            null!);
    }

    /// <summary>
    /// Provides a bounded cancellation period for
    /// live network requests.
    /// </summary>
    private static CancellationTokenSource
        CreateCancellationSource()
    {
        return new CancellationTokenSource(
            TimeSpan.FromSeconds(60));
    }

    #endregion

    #region General capability discovery

    [Test]
    public void ResolveEditCapabilities_PublicApi_ReturnsCapabilities()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                _snapshot.HasCapabilities,
                Is.True);

            Assert.That(
                _snapshot.Modules,
                Is.Not.Empty);

            Assert.That(
                _snapshot.ApiUrl,
                Is.EqualTo(
                    WikiUrl + "api.php"));
        });
    }

    [Test]
    public void ResolveEditCapabilities_ReturnsBothModules()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                _snapshot.Modules.Count,
                Is.EqualTo(2));

            Assert.That(
                _snapshot.Modules.ContainsKey("main"),
                Is.True);

            Assert.That(
                _snapshot.Modules.ContainsKey("edit"),
                Is.True);
        });
    }

    [TestCase("main")]
    [TestCase("edit")]
    public void ResolveEditCapabilities_ModuleContainsParameters(
        string moduleName)
    {
        bool found = _snapshot.TryGetModule(
            moduleName,
            out ApiModuleCapabilities? module);

        Assert.That(found, Is.True);
        Assert.That(module, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                module!.ModuleName,
                Is.EqualTo(moduleName));

            Assert.That(
                module.Parameters,
                Is.Not.Empty);
        });
    }

    #endregion

    #region Main module capabilities

    [TestCase("action")]
    [TestCase("format")]
    [TestCase("assert")]
    [TestCase("assertuser")]
    public void ResolveEditCapabilities_MainParameter_IsSupported(
        string parameterName)
    {
        Assert.That(
            _snapshot.Modules.ContainsKey("main"),
            Is.True);

        ApiModuleCapabilities module =
            _snapshot.Modules["main"];

        Assert.That(
            module.SupportsParameter(parameterName),
            Is.True,
            $"Expected main API parameter: {parameterName}");
    }

    #endregion

    #region Edit module capabilities

    [TestCase("title")]
    [TestCase("text")]
    [TestCase("summary")]
    [TestCase("token")]
    [TestCase("minor")]
    [TestCase("watchlist")]
    [TestCase("baserevid")]
    [TestCase("basetimestamp")]
    [TestCase("starttimestamp")]
    [TestCase("createonly")]
    [TestCase("nocreate")]
    public void ResolveEditCapabilities_EditParameter_IsSupported(
        string parameterName)
    {
        Assert.That(
            _snapshot.Modules.ContainsKey("edit"),
            Is.True);

        ApiModuleCapabilities module =
            _snapshot.Modules["edit"];

        Assert.That(
            module.SupportsParameter(parameterName),
            Is.True,
            $"Expected edit API parameter: {parameterName}");
    }

    [TestCase("captchaid")]
    [TestCase("captchaword")]
    public void ResolveEditCapabilities_CaptchaParameter_ReportsAvailability(
        string parameterName)
    {
        Assert.That(
            _snapshot.Modules.ContainsKey("edit"),
            Is.True);

        ApiModuleCapabilities module =
            _snapshot.Modules["edit"];

        bool supported =
            module.SupportsParameter(parameterName);

        TestContext.WriteLine(
            $"{parameterName}: " +
            (supported ? "Supported" : "Not advertised"));

        Assert.That(
            supported,
            Is.EqualTo(
                module.Parameters.Contains(parameterName)));
    }

    #endregion

    #region Module selection

    [Test]
    public async Task ResolveAsync_SingleModule_ReturnsRequestedModule()
    {
        AsyncApiEditModern editor = CreateEditor();

        ApiCapabilitiesResolver resolver = new(editor);

        using CancellationTokenSource cancellation =
            CreateCancellationSource();

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveAsync(
                new[] { "edit" },
                cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(
                snapshot.Modules.Count,
                Is.EqualTo(1));

            Assert.That(
                snapshot.Modules.ContainsKey("edit"),
                Is.True);

            Assert.That(
                snapshot.Modules.ContainsKey("main"),
                Is.False);
        });
    }

    [Test]
    public async Task ResolveAsync_QuerySubmodules_ReturnsCapabilities()
    {
        AsyncApiEditModern editor = CreateEditor();

        ApiCapabilitiesResolver resolver = new(editor);

        using CancellationTokenSource cancellation =
            CreateCancellationSource();

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveAsync(
                new[]
                {
                    "query+revisions",
                    "query+siteinfo"
                },
                cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(
                snapshot.Modules.Count,
                Is.EqualTo(2));

            Assert.That(
                snapshot.Modules.ContainsKey(
                    "query+revisions"),
                Is.True);

            Assert.That(
                snapshot.Modules.ContainsKey(
                    "query+siteinfo"),
                Is.True);
        });
    }

    [Test]
    public async Task ResolveAsync_UnknownModule_ReturnsEmptySnapshot()
    {
        AsyncApiEditModern editor = CreateEditor();

        ApiCapabilitiesResolver resolver = new(editor);

        using CancellationTokenSource cancellation =
            CreateCancellationSource();

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveAsync(
                new[] { "twainnonexistentmodule123456789" },
                cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(
                snapshot.HasCapabilities,
                Is.False);

            Assert.That(
                snapshot.Modules,
                Is.Empty);
        });
    }

    [Test]
    public async Task ResolveAsync_KnownAndUnknownModules_RetainsKnownModule()
    {
        AsyncApiEditModern editor = CreateEditor();

        ApiCapabilitiesResolver resolver = new(editor);

        using CancellationTokenSource cancellation =
            CreateCancellationSource();

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveAsync(
                new[]
                {
                    "edit",
                    "twainnonexistentmodule123456789"
                },
                cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(
                snapshot.Modules.Count,
                Is.EqualTo(1));

            Assert.That(
                snapshot.Modules.ContainsKey("edit"),
                Is.True);
        });
    }

    #endregion

    #region Editor context preservation

    [Test]
    public async Task ResolveEditCapabilities_PreservesExistingEditor()
    {
        AsyncApiEditModern editor = CreateEditor();

        ApiEdit originalEditor =
            editor.SynchronousEditor;

        var originalPage = editor.Page;

        string originalAction = editor.Action;

        ApiCapabilitiesResolver resolver = new(editor);

        using CancellationTokenSource cancellation =
            CreateCancellationSource();

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveEditCapabilitiesAsync(
                cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(
                snapshot.HasCapabilities,
                Is.True);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.Page,
                Is.SameAs(originalPage));

            Assert.That(
                editor.Action,
                Is.EqualTo(originalAction));

            Assert.That(
                editor.IsActive,
                Is.False);

            Assert.That(
                editor.State,
                Is.EqualTo(
                    AsyncApiEditModern.EditState.Ready));
        });
    }

    [Test]
    public async Task ResolveEditCapabilities_PreservesAuthenticationContext()
    {
        AsyncApiEditModern editor = CreateEditor();

        UserInfo originalUser = editor.User;

        Guid originalSessionId =
            editor.SynchronousEditor.AuthenticationSessionId;

        ApiCapabilitiesResolver resolver = new(editor);

        using CancellationTokenSource cancellation =
            CreateCancellationSource();

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveEditCapabilitiesAsync(
                cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(
                snapshot.HasCapabilities,
                Is.True);

            Assert.That(
                editor.User,
                Is.SameAs(originalUser));

            Assert.That(
                editor.User.IsLoggedIn,
                Is.False);

            Assert.That(
                editor.SynchronousEditor.AuthenticationSessionId,
                Is.EqualTo(originalSessionId));
        });
    }

    #endregion

    #region Cancellation

    [Test]
    public async Task ResolveEditCapabilities_WhenAlreadyCancelled_PropagatesCancellation()
    {
        AsyncApiEditModern editor = CreateEditor();

        ApiCapabilitiesResolver resolver = new(editor);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        await Assert.CatchAsync<OperationCanceledException>(
            async () =>
                await resolver.ResolveEditCapabilitiesAsync(
                    cancellation.Token));

        Assert.Multiple(() =>
        {
            Assert.That(
                editor.IsActive,
                Is.False);

            Assert.That(
                editor.State,
                Is.EqualTo(
                    AsyncApiEditModern.EditState.Ready));
        });
    }

    #endregion
}