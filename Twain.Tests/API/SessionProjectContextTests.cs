using NUnit.Framework;
using Twain.Core;
using Twain.Core.API;
using Session = Twain.Core.Session;

namespace Twain.Tests.API;

/// <summary>
/// Tests project-context transitions, editor preservation
/// and registration invalidation without requiring live
/// wiki connections.
/// </summary>
[TestFixture]
[NonParallelizable]
[Category("Session")]
[Category("Registration")]
[Category("ProjectContext")]
public sealed class SessionProjectContextTests
{
    #region Test infrastructure

    private const string OriginalWikiUrl =
        "https://en.wikipedia.org/w/";

    private const string DifferentWikiUrl =
        "https://de.wikipedia.org/w/";

    private const ProjectEnum OriginalProject =
        ProjectEnum.wikipedia;

    private const string OriginalLoginDomain = "";

    /// <summary>
    /// Creates a session with an established project context
    /// and previously verified registration.
    /// </summary>
    private static Session CreateSession()
    {
        AsyncApiEdit editor = new(OriginalWikiUrl);

        return new Session(
            editor,
            null,
            WikiStatusResult.Registered,
            OriginalProject,
            OriginalLoginDomain);
    }

    #endregion

    #region Unchanged project context

    [TestCase("")]
    [TestCase(null)]
    public void UpdateProjectContext_WhenUnchanged_PreservesRegistrationAndEditor(
        string? loginDomain)
    {
        Session session = CreateSession();

        AsyncApiEdit originalEditor = session.Editor;

        session.UpdateProjectContext(
            OriginalWikiUrl,
            OriginalProject,
            loginDomain);

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Status,
                Is.EqualTo(WikiStatusResult.Registered));

            Assert.That(
                ReferenceEquals(session.Editor, originalEditor),
                Is.True);
        });
    }

    #endregion

    #region Changed wiki URL

    [Test]
    public void UpdateProjectContext_WhenWikiUrlChanges_InvalidatesRegistrationAndReplacesEditor()
    {
        Session session = CreateSession();

        AsyncApiEdit originalEditor = session.Editor;

        session.UpdateProjectContext(
            DifferentWikiUrl,
            OriginalProject,
            OriginalLoginDomain);

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Status,
                Is.EqualTo(WikiStatusResult.PendingUpdate));

            Assert.That(
                ReferenceEquals(session.Editor, originalEditor),
                Is.False);

            Assert.That(
                session.Editor.URL,
                Is.EqualTo(DifferentWikiUrl));

            Assert.That(
                session.IsBot,
                Is.False);
        });
    }

    #endregion

    #region Changed project classification

    [Test]
    public void UpdateProjectContext_WhenProjectClassificationChanges_InvalidatesRegistrationAndRetainsEditor()
    {
        Session session = CreateSession();

        AsyncApiEdit originalEditor = session.Editor;

        session.UpdateProjectContext(
            OriginalWikiUrl,
            ProjectEnum.custom,
            OriginalLoginDomain);

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Status,
                Is.EqualTo(WikiStatusResult.PendingUpdate));

            Assert.That(
                ReferenceEquals(session.Editor, originalEditor),
                Is.True);

            Assert.That(
                session.IsBot,
                Is.False);
        });
    }

    #endregion

    #region Changed authentication domain

    [Test]
    public void UpdateProjectContext_WhenLoginDomainChanges_InvalidatesRegistrationAndReplacesEditor()
    {
        Session session = CreateSession();

        AsyncApiEdit originalEditor = session.Editor;

        session.UpdateProjectContext(
            OriginalWikiUrl,
            OriginalProject,
            "ExampleDomain");

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Status,
                Is.EqualTo(WikiStatusResult.PendingUpdate));

            Assert.That(
                ReferenceEquals(session.Editor, originalEditor),
                Is.False);

            Assert.That(
                session.Editor.URL,
                Is.EqualTo(OriginalWikiUrl));

            Assert.That(
                session.IsBot,
                Is.False);
        });
    }

    #endregion

    #region Repeated project configuration

    [Test]
    public void UpdateProjectContext_WhenChangedContextReapplied_RetainsNewEditor()
    {
        Session session = CreateSession();

        session.UpdateProjectContext(
            DifferentWikiUrl,
            OriginalProject,
            OriginalLoginDomain);

        AsyncApiEdit replacementEditor = session.Editor;

        session.UpdateProjectContext(
            DifferentWikiUrl,
            OriginalProject,
            OriginalLoginDomain);

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Status,
                Is.EqualTo(WikiStatusResult.PendingUpdate));

            Assert.That(
                ReferenceEquals(session.Editor, replacementEditor),
                Is.True);
        });
    }

    [Test]
    public void UpdateProjectContext_WhenChangedLoginDomainReapplied_RetainsNewEditor()
    {
        Session session = CreateSession();

        session.UpdateProjectContext(
            OriginalWikiUrl,
            OriginalProject,
            "ExampleDomain");

        AsyncApiEdit replacementEditor = session.Editor;

        session.UpdateProjectContext(
            OriginalWikiUrl,
            OriginalProject,
            "ExampleDomain");

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Status,
                Is.EqualTo(WikiStatusResult.PendingUpdate));

            Assert.That(
                ReferenceEquals(session.Editor, replacementEditor),
                Is.True);
        });
    }

    #endregion

    #region Explicit registration invalidation

    [Test]
    public void RequireUpdate_WhenRegistered_InvalidatesRegistrationAndRetainsEditor()
    {
        Session session = CreateSession();

        AsyncApiEdit originalEditor = session.Editor;

        session.RequireUpdate();

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Status,
                Is.EqualTo(WikiStatusResult.PendingUpdate));

            Assert.That(
                session.IsBot,
                Is.False);

            Assert.That(
                session.CheckPageJSONText,
                Is.Null);

            Assert.That(
                ReferenceEquals(session.Editor, originalEditor),
                Is.True);
        });
    }

    [Test]
    public void UpdateProjectContext_AfterExplicitInvalidation_DoesNotRestoreRegistration()
    {
        Session session = CreateSession();

        AsyncApiEdit originalEditor = session.Editor;

        session.RequireUpdate();

        session.UpdateProjectContext(
            OriginalWikiUrl,
            OriginalProject,
            OriginalLoginDomain);

        Assert.Multiple(() =>
        {
            Assert.That(
                session.Status,
                Is.EqualTo(WikiStatusResult.PendingUpdate));

            Assert.That(
                ReferenceEquals(session.Editor, originalEditor),
                Is.True);
        });
    }

    #endregion
}