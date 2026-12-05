using NUnit.Framework;
using Twain.Core.Workspaces;
using Twain.Core.Workspaces.Layouts;
using Twain.Core.Workspaces.Panes;
using Twain.UI.Options;
using Twain.UI.ViewModels.Workspaces;

namespace Twain.Tests.Workspaces;

/// <summary>
/// Verifies workspace pane presentation state and administrative
/// permission handling.
/// </summary>
[TestFixture]
public sealed class PaneViewModelTests
{
    /// <summary>
    /// Verifies that administrative actions are unavailable
    /// when no administrative options have been assigned.
    /// </summary>
    [Test]
    public void AdministrativeActionsUnavailableByDefault()
    {
        PaneViewModel pane = CreatePane();

        Assert.Multiple(() =>
        {
            Assert.That(
                pane.AdministrativeOptions,
                Is.Null);

            Assert.That(
                pane.HasAdministrativeActions,
                Is.False);
        });
    }

    /// <summary>
    /// Verifies that all administrative permissions default
    /// to false when administrative options are unavailable.
    /// </summary>
    [Test]
    public void AdministrativePermissionsDefaultToFalse()
    {
        PaneViewModel pane = CreatePane();

        AssertAdministrativePermissions(
            pane,
            canDelete: false,
            canMove: false,
            canProtect: false);
    }

    /// <summary>
    /// Verifies that assigning administrative options makes
    /// administrative actions available without granting permissions.
    /// </summary>
    [Test]
    public void AssigningAdministrativeOptionsEnablesAvailability()
    {
        PaneViewModel pane = CreatePane();
        OptionsViewModel options = new();

        pane.AdministrativeOptions = options;

        Assert.Multiple(() =>
        {
            Assert.That(
                pane.AdministrativeOptions,
                Is.SameAs(options));

            Assert.That(
                pane.HasAdministrativeActions,
                Is.True);
        });

        AssertAdministrativePermissions(
            pane,
            canDelete: false,
            canMove: false,
            canProtect: false);
    }

    /// <summary>
    /// Verifies that the pane reflects existing administrative
    /// permission values when options are assigned.
    /// </summary>
    [Test]
    public void AdministrativePermissionsReflectOptions()
    {
        PaneViewModel pane = CreatePane();

        pane.AdministrativeOptions = new OptionsViewModel
        {
            CanDeleteCurrentPage = true,
            CanMoveCurrentPage = false,
            CanProtectCurrentPage = true
        };

        AssertAdministrativePermissions(
            pane,
            canDelete: true,
            canMove: false,
            canProtect: true);
    }

    /// <summary>
    /// Verifies that granting administrative permissions
    /// updates the pane and raises the required notifications.
    /// </summary>
    [Test]
    public void GrantingAdministrativePermissionsRaisesNotifications()
    {
        PaneViewModel pane = CreatePane();
        OptionsViewModel options = new();

        pane.AdministrativeOptions = options;

        List<string> notifications =
            CaptureNotifications(pane);

        options.CanDeleteCurrentPage = true;
        options.CanMoveCurrentPage = true;
        options.CanProtectCurrentPage = true;

        AssertAdministrativePermissions(
            pane,
            canDelete: true,
            canMove: true,
            canProtect: true);

        Assert.That(
            notifications,
            Is.EquivalentTo(
                AdministrativePermissionPropertyNames()));
    }

    /// <summary>
    /// Verifies that revoking administrative permissions
    /// updates the pane and raises disabling notifications.
    /// </summary>
    [Test]
    public void RevokingAdministrativePermissionsRaisesNotifications()
    {
        PaneViewModel pane = CreatePane();

        OptionsViewModel options = new()
        {
            CanDeleteCurrentPage = true,
            CanMoveCurrentPage = true,
            CanProtectCurrentPage = true
        };

        pane.AdministrativeOptions = options;

        List<string> notifications =
            CaptureNotifications(pane);

        options.CanDeleteCurrentPage = false;
        options.CanMoveCurrentPage = false;
        options.CanProtectCurrentPage = false;

        AssertAdministrativePermissions(
            pane,
            canDelete: false,
            canMove: false,
            canProtect: false);

        Assert.That(
            notifications,
            Is.EquivalentTo(
                AdministrativePermissionPropertyNames()));
    }

    /// <summary>
    /// Verifies that changing one administrative permission
    /// only raises the corresponding pane notification.
    /// </summary>
    [TestCase(nameof(PaneViewModel.CanDeleteCurrentPage))]
    [TestCase(nameof(PaneViewModel.CanMoveCurrentPage))]
    [TestCase(nameof(PaneViewModel.CanProtectCurrentPage))]
    public void AdministrativePermissionChangeRaisesOnlyMatchingNotification(
        string propertyName)
    {
        PaneViewModel pane = CreatePane();
        OptionsViewModel options = new();

        pane.AdministrativeOptions = options;

        List<string> notifications =
            CaptureNotifications(pane);

        switch (propertyName)
        {
            case nameof(PaneViewModel.CanDeleteCurrentPage):
                options.CanDeleteCurrentPage = true;
                break;

            case nameof(PaneViewModel.CanMoveCurrentPage):
                options.CanMoveCurrentPage = true;
                break;

            case nameof(PaneViewModel.CanProtectCurrentPage):
                options.CanProtectCurrentPage = true;
                break;
        }

        Assert.That(
            notifications,
            Is.EqualTo(new[] { propertyName }));
    }

    /// <summary>
    /// Verifies that clearing administrative options resets
    /// availability and all administrative permissions.
    /// </summary>
    [Test]
    public void ClearingAdministrativeOptionsResetsPermissions()
    {
        PaneViewModel pane = CreatePane();

        pane.AdministrativeOptions = new OptionsViewModel
        {
            CanDeleteCurrentPage = true,
            CanMoveCurrentPage = true,
            CanProtectCurrentPage = true
        };

        List<string> notifications =
            CaptureNotifications(pane);

        pane.AdministrativeOptions = null;

        Assert.Multiple(() =>
        {
            Assert.That(
                pane.AdministrativeOptions,
                Is.Null);

            Assert.That(
                pane.HasAdministrativeActions,
                Is.False);

            Assert.That(
                notifications,
                Is.EquivalentTo(
                    AdministrativeOptionsPropertyNames()));
        });

        AssertAdministrativePermissions(
            pane,
            canDelete: false,
            canMove: false,
            canProtect: false);
    }

    /// <summary>
    /// Verifies that replacing administrative options updates
    /// the pane to reflect the replacement permission values.
    /// </summary>
    [Test]
    public void ReplacingAdministrativeOptionsUpdatesPermissions()
    {
        PaneViewModel pane = CreatePane();

        pane.AdministrativeOptions = new OptionsViewModel
        {
            CanDeleteCurrentPage = true,
            CanMoveCurrentPage = false,
            CanProtectCurrentPage = true
        };

        OptionsViewModel replacement = new()
        {
            CanDeleteCurrentPage = false,
            CanMoveCurrentPage = true,
            CanProtectCurrentPage = false
        };

        List<string> notifications =
            CaptureNotifications(pane);

        pane.AdministrativeOptions = replacement;

        Assert.Multiple(() =>
        {
            Assert.That(
                pane.AdministrativeOptions,
                Is.SameAs(replacement));

            Assert.That(
                pane.HasAdministrativeActions,
                Is.True);

            Assert.That(
                notifications,
                Is.EquivalentTo(
                    AdministrativeOptionsPropertyNames()));
        });

        AssertAdministrativePermissions(
            pane,
            canDelete: false,
            canMove: true,
            canProtect: false);
    }

    /// <summary>
    /// Verifies that replacing administrative options removes
    /// the previous property-change subscription and subscribes
    /// to the replacement options.
    /// </summary>
    [Test]
    public void ReplacingAdministrativeOptionsUnsubscribesPreviousOptions()
    {
        PaneViewModel pane = CreatePane();

        OptionsViewModel original = new();
        OptionsViewModel replacement = new();

        pane.AdministrativeOptions = original;
        pane.AdministrativeOptions = replacement;

        List<string> notifications =
            CaptureNotifications(pane);

        original.CanDeleteCurrentPage = true;
        original.CanMoveCurrentPage = true;
        original.CanProtectCurrentPage = true;

        Assert.That(
            notifications,
            Is.Empty);

        AssertAdministrativePermissions(
            pane,
            canDelete: false,
            canMove: false,
            canProtect: false);

        replacement.CanDeleteCurrentPage = true;
        replacement.CanMoveCurrentPage = true;
        replacement.CanProtectCurrentPage = true;

        AssertAdministrativePermissions(
            pane,
            canDelete: true,
            canMove: true,
            canProtect: true);

        Assert.That(
            notifications,
            Is.EquivalentTo(
                AdministrativePermissionPropertyNames()));
    }

    /// <summary>
    /// Verifies that assigning the same administrative options
    /// instance does not create duplicate event subscriptions
    /// or unnecessary property-change notifications.
    /// </summary>
    [Test]
    public void AssigningSameAdministrativeOptionsDoesNotDuplicateSubscriptions()
    {
        PaneViewModel pane = CreatePane();
        OptionsViewModel options = new();

        pane.AdministrativeOptions = options;

        List<string> notifications =
            CaptureNotifications(pane);

        pane.AdministrativeOptions = options;
        pane.AdministrativeOptions = options;

        Assert.That(
            notifications,
            Is.Empty);

        options.CanDeleteCurrentPage = true;
        options.CanMoveCurrentPage = true;
        options.CanProtectCurrentPage = true;

        Assert.That(
            notifications,
            Is.EquivalentTo(
                AdministrativePermissionPropertyNames()));
    }

    /// <summary>
    /// Verifies that clearing administrative options removes
    /// the previous property-change subscription.
    /// </summary>
    [Test]
    public void ClearingAdministrativeOptionsUnsubscribesPreviousOptions()
    {
        PaneViewModel pane = CreatePane();
        OptionsViewModel options = new();

        pane.AdministrativeOptions = options;
        pane.AdministrativeOptions = null;

        List<string> notifications =
            CaptureNotifications(pane);

        options.CanDeleteCurrentPage = true;
        options.CanMoveCurrentPage = true;
        options.CanProtectCurrentPage = true;

        Assert.Multiple(() =>
        {
            Assert.That(
                notifications,
                Is.Empty);

            Assert.That(
                pane.HasAdministrativeActions,
                Is.False);
        });

        AssertAdministrativePermissions(
            pane,
            canDelete: false,
            canMove: false,
            canProtect: false);
    }

    /// <summary>
    /// Creates an isolated pane view model using the built-in
    /// article editor pane state.
    /// </summary>
    private static PaneViewModel CreatePane()
    {
        WorkspaceLayout layout =
            BuiltInWorkspaceLayouts.CreateDefaultEditing();

        PaneState state = layout.Panes.Single(
            pane =>
                pane.DefinitionId ==
                BuiltInPaneIds.ArticleEditor);

        PaneDefinition definition = new(
            BuiltInPaneIds.ArticleEditor,
            "Article Editor",
            default,
            default,
            default,
            true);

        return new PaneViewModel(
            definition,
            state,
            new object());
    }

    /// <summary>
    /// Captures property-change notifications raised by the pane.
    /// </summary>
    private static List<string> CaptureNotifications(
        PaneViewModel pane)
    {
        List<string> notifications = [];

        pane.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is string propertyName)
            {
                notifications.Add(propertyName);
            }
        };

        return notifications;
    }

    /// <summary>
    /// Gets the administrative permission property names.
    /// </summary>
    private static string[] AdministrativePermissionPropertyNames()
    {
        return
        [
            nameof(PaneViewModel.CanDeleteCurrentPage),
            nameof(PaneViewModel.CanMoveCurrentPage),
            nameof(PaneViewModel.CanProtectCurrentPage)
        ];
    }

    /// <summary>
    /// Gets the property names affected by assigning,
    /// replacing or clearing administrative options.
    /// </summary>
    private static string[] AdministrativeOptionsPropertyNames()
    {
        return
        [
            nameof(PaneViewModel.AdministrativeOptions),
            nameof(PaneViewModel.HasAdministrativeActions),
            .. AdministrativePermissionPropertyNames()
        ];
    }

    /// <summary>
    /// Verifies all three administrative permission values.
    /// </summary>
    private static void AssertAdministrativePermissions(
        PaneViewModel pane,
        bool canDelete,
        bool canMove,
        bool canProtect)
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                pane.CanDeleteCurrentPage,
                Is.EqualTo(canDelete));

            Assert.That(
                pane.CanMoveCurrentPage,
                Is.EqualTo(canMove));

            Assert.That(
                pane.CanProtectCurrentPage,
                Is.EqualTo(canProtect));
        });
    }
}