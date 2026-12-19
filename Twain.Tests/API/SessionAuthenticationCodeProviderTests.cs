using NUnit.Framework;
using System.Threading;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.API;
using Twain.Core.API.Authentication;
using Twain.Tests.Infrastructure;

namespace Twain.Tests.API;

/// <summary>
/// Tests authentication-code provider registration,
/// replacement, removal and preservation across
/// session editor initialization.
/// </summary>
[TestFixture]
[Category("Session")]
[Category("Authentication")]
[NonParallelizable]
public sealed class SessionAuthenticationCodeProviderTests
{
    #region Test infrastructure

    private const string WikiUrl =
        "https://example.invalid/w/";

    /// <summary>
    /// Creates a controlled session without contacting
    /// a live MediaWiki installation.
    /// </summary>
    private static Session CreateSession()
    {
        AsyncApiEdit editor = new(
            new ApiEdit(WikiUrl),
            null,
            new FakeApiEditModernOperations());

        return new Session(editor, null);
    }

    /// <summary>
    /// Provides a controlled authentication-code provider
    /// without displaying a user interface.
    /// </summary>
    private sealed class TestAuthenticationCodeProvider
        : IAuthenticationCodeProvider
    {
        public Task<string?> RequestCodeAsync(
            AuthenticationCodeRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult<string?>("123456");
        }
    }

    #endregion

    #region Initialization

    [Test]
    public void Constructor_WithoutProvider_InitializesEditor()
    {
        Session session = new();

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Editor,
                Is.Not.Null);

            Assert.That(
                session.Editor.SynchronousEditor,
                Is.Not.Null);

            Assert.That(
                session.AuthenticationCodeProvider,
                Is.Null);

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationCodeProvider,
                Is.Null);
        });
    }

    [Test]
    public void Constructor_WithExistingEditor_DefaultsToNoProvider()
    {
        Session session = CreateSession();

        Assert.Multiple(() =>
        {
            Assert.That(
                session.AuthenticationCodeProvider,
                Is.Null);

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationCodeProvider,
                Is.Null);
        });
    }

    #endregion

    #region Provider registration

    [Test]
    public void AuthenticationCodeProvider_WhenAssigned_UpdatesEditor()
    {
        Session session = CreateSession();

        TestAuthenticationCodeProvider provider = new();

        session.AuthenticationCodeProvider = provider;

        Assert.Multiple(() =>
        {
            Assert.That(
                session.AuthenticationCodeProvider,
                Is.SameAs(provider));

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationCodeProvider,
                Is.SameAs(provider));
        });
    }

    [Test]
    public void AuthenticationCodeProvider_WhenReplaced_UpdatesEditor()
    {
        Session session = CreateSession();

        TestAuthenticationCodeProvider first = new();
        TestAuthenticationCodeProvider second = new();

        session.AuthenticationCodeProvider = first;
        session.AuthenticationCodeProvider = second;

        Assert.Multiple(() =>
        {
            Assert.That(
                session.AuthenticationCodeProvider,
                Is.SameAs(second));

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationCodeProvider,
                Is.SameAs(second));
        });
    }

    [Test]
    public void AuthenticationCodeProvider_WhenRemoved_ClearsEditor()
    {
        Session session = CreateSession();

        session.AuthenticationCodeProvider =
            new TestAuthenticationCodeProvider();

        session.AuthenticationCodeProvider = null;

        Assert.Multiple(() =>
        {
            Assert.That(
                session.AuthenticationCodeProvider,
                Is.Null);

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationCodeProvider,
                Is.Null);
        });
    }

    [Test]
    public void AuthenticationCodeProvider_WhenAssigned_PreservesEditor()
    {
        Session session = CreateSession();

        AsyncApiEdit originalEditor = session.Editor;

        ApiEdit originalApiEditor =
            originalEditor.SynchronousEditor;

        session.AuthenticationCodeProvider =
            new TestAuthenticationCodeProvider();

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Editor,
                Is.SameAs(originalEditor));

            Assert.That(
                session.Editor.SynchronousEditor,
                Is.SameAs(originalApiEditor));
        });
    }

    #endregion

    #region Session isolation

    [Test]
    public void AuthenticationCodeProvider_IndependentSessionsRemainIsolated()
    {
        Session first = CreateSession();
        Session second = CreateSession();

        TestAuthenticationCodeProvider provider = new();

        first.AuthenticationCodeProvider = provider;

        Assert.Multiple(() =>
        {
            Assert.That(
                first.AuthenticationCodeProvider,
                Is.SameAs(provider));

            Assert.That(
                first.Editor.SynchronousEditor
                    .AuthenticationCodeProvider,
                Is.SameAs(provider));

            Assert.That(
                second.AuthenticationCodeProvider,
                Is.Null);

            Assert.That(
                second.Editor.SynchronousEditor
                    .AuthenticationCodeProvider,
                Is.Null);
        });
    }

    #endregion

    #region Editor lifecycle

    [Test]
    public void UpdateProject_WhenWikiUnchanged_PreservesEditorAndProvider()
    {
        Session session = new();

        AsyncApiEdit originalEditor = session.Editor;

        TestAuthenticationCodeProvider provider = new();

        session.AuthenticationCodeProvider = provider;

        session.UpdateProject(true);

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Editor,
                Is.SameAs(originalEditor));

            Assert.That(
                session.AuthenticationCodeProvider,
                Is.SameAs(provider));

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationCodeProvider,
                Is.SameAs(provider));
        });
    }

    [Test]
    public void UpdateProject_WhenEditorRecreated_PreservesProvider()
    {
        // The controlled editor uses a different wiki URL
        // from the globally configured project.
        Session session = CreateSession();

        AsyncApiEdit originalEditor = session.Editor;

        TestAuthenticationCodeProvider provider = new();

        session.AuthenticationCodeProvider = provider;

        session.UpdateProject(true);

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Editor,
                Is.Not.SameAs(originalEditor));

            Assert.That(
                session.Editor.URL,
                Is.EqualTo(Variables.URLLong));

            Assert.That(
                session.AuthenticationCodeProvider,
                Is.SameAs(provider));

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationCodeProvider,
                Is.SameAs(provider));
        });
    }

    [Test]
    public void UpdateProject_AfterProviderRemoved_NewEditorHasNoProvider()
    {
        Session session = CreateSession();

        AsyncApiEdit originalEditor = session.Editor;

        session.AuthenticationCodeProvider =
            new TestAuthenticationCodeProvider();

        session.AuthenticationCodeProvider = null;

        session.UpdateProject(true);

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Editor,
                Is.Not.SameAs(originalEditor));

            Assert.That(
                session.AuthenticationCodeProvider,
                Is.Null);

            Assert.That(
                session.Editor.SynchronousEditor
                    .AuthenticationCodeProvider,
                Is.Null);
        });
    }

    #endregion
}