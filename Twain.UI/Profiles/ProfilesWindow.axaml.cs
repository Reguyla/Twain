using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using System.Linq;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.Profiles;

namespace Twain.UI.Profiles;

/// <summary>
/// Displays and manages saved user profiles.
/// </summary>
public partial class ProfilesWindow : UserControl
{
    public ProfilesWindow()
    {
        InitializeComponent();
        LoadProfiles();
    }

    private Session? _session;

    /// <summary>
    /// Indicates whether profile authentication is currently in progress.
    /// </summary>
    private bool _isLoginInProgress;

    /// <summary>
    /// Raised when the user requests to leave the Profiles view.
    /// The boolean indicates whether login succeeded.
    /// </summary>
    public event EventHandler<bool>? Completed;

    /// <summary>
    /// Notifies the workspace that the Profiles view is finished.
    /// </summary>
    private void Complete(bool loggedIn)
    {
        Completed?.Invoke(this, loggedIn);
    }

    /// <summary>
    /// Gets the currently selected profile list item.
    /// </summary>
    private ProfileListItem? SelectedProfile =>
        ProfilesDataGrid.SelectedItem as ProfileListItem;

    /// <summary>
    /// Gets the window hosting this Profiles control.
    /// </summary>
    private Window? GetOwnerWindow()
    {
        return TopLevel.GetTopLevel(this) as Window;
    }

    /// <summary>
    /// Loads the saved profiles into the profile list.
    /// </summary>
    private void LoadProfiles()
    {
        ProfilesDataGrid.ItemsSource =
            ProfileManager
                .GetProfiles()
                .Select(profile => new ProfileListItem
                {
                    ID = profile.ID,

                    CredentialID = profile.CredentialID,

                    RevisionID = profile.RevisionID,

                    Username = profile.Username,

                    PasswordSaved =
                        profile.HasSavedPassword
                            ? "Yes"
                            : "No",

                    DefaultSettings = profile.DefaultSettings,

                    Notes = profile.Notes
                })
                .ToList();
    }

    /// <summary>
    /// Retrieves the stored profile associated with a
    /// selected profile list item.
    /// </summary>
    /// <remarks>
    /// Rejects stale or incompatible selections and
    /// refreshes the profile list when retrieval fails.
    /// </remarks>
    private async Task<Profile?> GetSelectedProfileAsync(
        ProfileListItem selectedProfile)
    {
        try
        {
            Profile? profile =
                ProfileManager.GetProfile(
                    selectedProfile.ID,
                    selectedProfile.CredentialID,
                    selectedProfile.RevisionID);

            if (profile is not null &&
                string.Equals(
                    profile.Username,
                    selectedProfile.Username,
                    StringComparison.Ordinal))
            {
                return profile;
            }
        }
        catch (Exception)
        {
            // Do not expose potentially sensitive
            // storage exception details.
        }

        await ShowMessageAsync(
            "Profile unavailable",
            "The selected profile could not be loaded. " +
            "It may have been changed or removed since " +
            "the profile list was loaded. " +
            "Please select the profile again.");

        try
        {
            LoadProfiles();
        }
        catch (Exception)
        {
            await ShowMessageAsync(
                "Profile refresh failed",
                "The saved profile list could not be refreshed.");
        }

        return null;
    }

    private void ProfilesDataGrid_SelectionChanged(
        object? sender,
        SelectionChangedEventArgs e)
    {
        bool hasSelection =
            ProfilesDataGrid.SelectedItem is ProfileListItem;

        EditButton.IsEnabled = hasSelection;
        DeleteButton.IsEnabled = hasSelection;
        LoginButton.IsEnabled = hasSelection;
    }

    /// <summary>
    /// Initiates login when the user double-clicks a saved profile.
    /// </summary>
    private void ProfilesDataGrid_DoubleTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (e.Source is not Visual source)
            return;

        DataGridRow? row =
            source as DataGridRow ??
            source.FindAncestorOfType<DataGridRow>();

        if (row?.DataContext is not ProfileListItem profile)
            return;

        ProfilesDataGrid.SelectedItem = profile;

        if (!LoginButton.IsEnabled)
            return;

        e.Handled = true;

        LoginButton_Click(LoginButton, e);
    }

    private void CloseButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        Complete(false);
    }

    private async void DeleteButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        ProfileListItem? selectedProfile = SelectedProfile;

        if (selectedProfile is null)
            return;

        bool confirmed =
            await ConfirmDeleteAsync(
                selectedProfile.Username);

        if (!confirmed)
            return;

        try
        {
            ProfileManager.DeleteProfile(
                selectedProfile.ID,
                selectedProfile.CredentialID,
                selectedProfile.RevisionID);
        }
        catch (Exception)
        {
            await ShowMessageAsync(
                "Profile deletion failed",
                "The selected profile could not be deleted. " +
                "It may have been changed or removed since " +
                "the profile list was loaded. " +
                "Refresh the list and try again.");
        }

        try
        {
            LoadProfiles();
        }
        catch (Exception)
        {
            await ShowMessageAsync(
                "Profile refresh failed",
                "The saved profile list could not be refreshed.");
        }
    }

    private async Task<bool> ConfirmDeleteAsync(
    string username)
    {
        Window confirmationWindow = new()
        {
            Title = "Delete profile?",
            Width = 400,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        bool confirmed = false;

        Button deleteButton = new()
        {
            Content = "Delete",
            MinWidth = 80
        };

        Button cancelButton = new()
        {
            Content = "Cancel",
            MinWidth = 80
        };

        deleteButton.Click += (_, _) =>
        {
            confirmed = true;
            confirmationWindow.Close();
        };

        cancelButton.Click += (_, _) =>
        {
            confirmationWindow.Close();
        };

        confirmationWindow.Content =
            new StackPanel
            {
                Margin = new Thickness(16),
                Spacing = 16,
                Children =
                {
                new TextBlock
                {
                    Text =
                        $"Delete the saved profile for \"{username}\"?",
                    TextWrapping = TextWrapping.Wrap
                },

                new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    HorizontalAlignment =
                        Avalonia.Layout.HorizontalAlignment.Right,
                    Spacing = 8,
                    Children =
                    {
                        cancelButton,
                        deleteButton
                    }
                }
                }
            };

        Window? owner = GetOwnerWindow();

        if (owner is null)
        {
            return false;
        }

        await confirmationWindow.ShowDialog(owner);

        return confirmed;
    }

    private async void AddButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        ProfileEditorWindow editor = new()
        {
            Title = "Add Profile"
        };

        Window? owner = GetOwnerWindow();

        if (owner is null)
        {
            return;
        }

        bool saved =
            await editor.ShowDialog<bool>(owner);

        if (!saved)
            return;

        Profile profile = new()
        {
            Username = editor.Username,
            Password = editor.Password,
            DefaultSettings = editor.DefaultSettings,
            Notes = editor.Notes
        };

        ProfileManager.SaveProfile(profile);

        LoadProfiles();
    }

    private async void EditButton_Click(
    object? sender,
    RoutedEventArgs e)
    {
        ProfileListItem? selectedProfile = SelectedProfile;

        if (selectedProfile is null)
            return;

        Profile? profile =
            await GetSelectedProfileAsync(selectedProfile);

        if (profile is null)
            return;

        ProfileEditorWindow editor = new(profile)
        {
            Title = "Edit Profile"
        };

        Window? owner = GetOwnerWindow();

        if (owner is null)
        {
            return;
        }

        bool saved =
            await editor.ShowDialog<bool>(owner);

        if (!saved)
            return;

        profile.Username = editor.Username;
        profile.DefaultSettings = editor.DefaultSettings;
        profile.Notes = editor.Notes;

        if (!string.IsNullOrEmpty(editor.Password))
        {
            profile.Password = editor.Password;
        }

        ProfileManager.SaveProfile(profile);

        LoadProfiles();
    }

    /// <summary>
    /// Initializes the profiles window for the specified wiki session.
    /// </summary>
    /// <param name="session">
    /// The wiki session used for authentication.
    /// </param>
    public ProfilesWindow(Session session)
        : this()
    {
        ArgumentNullException.ThrowIfNull(session);

        _session = session;
    }

    /// <summary>
    /// Authenticates the specified account asynchronously while
    /// preventing interaction with the profiles control.
    /// </summary>
    private async Task<ProfileLoginService.LoginResult> AuthenticateAsync(
        Session session,
        string username,
        string password)
    {
        _isLoginInProgress = true;
        IsEnabled = false;

        try
        {
            return await ProfileLoginService.LoginAsync(
                session,
                username,
                password,
                Variables.LoginDomain);
        }
        finally
        {
            _isLoginInProgress = false;
            IsEnabled = true;
        }
    }

    private async void LoginButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (_session is null || _isLoginInProgress)
            return;

        ProfileListItem? selectedProfile = SelectedProfile;

        if (selectedProfile is null)
            return;

        Profile? profile =
            await GetSelectedProfileAsync(selectedProfile);

        if (profile is null)
            return;

        try
        {
            ProfileManager.ApplyDefaultSettings(
                _session,
                profile);
        }
        catch (Exception ex)
        {
            await ShowMessageAsync(
                "Settings load failed",
                $"The default settings for {profile.Username} could not be loaded.\r\n\r\n{ex.Message}");

            return;
        }

        // Request a password when the selected profile does not
        // contain saved credentials.
        string password = profile.Password ?? string.Empty;

        if (string.IsNullOrEmpty(password))
        {
            Window? owner = GetOwnerWindow();

            if (owner is null)
                return;

            UserPasswordWindow passwordWindow =
                new(profile.Username);

            bool accepted =
                await passwordWindow.ShowDialog<bool>(owner);

            if (!accepted)
                return;

            password = passwordWindow.GetPassword;

            if (string.IsNullOrEmpty(password))
                return;
        }

        ProfileLoginService.LoginResult result =
            await AuthenticateAsync(
                _session,
                profile.Username,
                password);

        switch (result.Status)
        {
            case ProfileLoginService.LoginStatus.Success:
                Complete(true);
                break;

            case ProfileLoginService.LoginStatus.SessionBusy:
            case ProfileLoginService.LoginStatus.UriChanged:
            case ProfileLoginService.LoginStatus.LoginFailed:
            case ProfileLoginService.LoginStatus.NotRegistered:
            case ProfileLoginService.LoginStatus.RegistrationFailed:
                await ShowMessageAsync(
                    result.Title,
                    result.Message);
                break;
        }
    }

    private async Task ShowMessageAsync(
    string title,
    string message)
    {
        Window dialog = new()
        {
            Title = title,
            Width = 420,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        Button okButton = new()
        {
            Content = "OK",
            MinWidth = 80,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right
        };

        okButton.Click += (_, _) => dialog.Close();

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(16),
            Spacing = 16,
            Children =
        {
            new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap
            },
            okButton
        }
        };

        Window? owner = GetOwnerWindow();

        if (owner is null)
        {
            return;
        }

        await dialog.ShowDialog(owner);
    }

    public void SetSession(Session session)
    {
        ArgumentNullException.ThrowIfNull(session);
        _session = session;
    }

    /// <summary>
    /// Updates the quick-login controls when the username or password changes.
    /// </summary>
    private void QuickLoginCredentials_TextChanged(
        object? sender,
        TextChangedEventArgs e)
    {
        UpdateQuickLoginState();
    }

    /// <summary>
    /// Updates the quick-login controls when profile saving is enabled or disabled.
    /// </summary>
    private void SaveQuickLoginProfileCheckBox_IsCheckedChanged(
        object? sender,
        RoutedEventArgs e)
    {
        UpdateQuickLoginState();
    }

    /// <summary>
    /// Updates the enabled state of the quick-login controls.
    /// </summary>
    private void UpdateQuickLoginState()
    {
        QuickLoginButton.IsEnabled =
            !string.IsNullOrWhiteSpace(
                QuickLoginUsernameTextBox.Text) &&
            !string.IsNullOrEmpty(
                QuickLoginPasswordTextBox.Text);

        bool saveProfile =
            SaveQuickLoginProfileCheckBox.IsChecked == true;

        SaveQuickLoginPasswordCheckBox.IsEnabled =
            saveProfile;

        if (!saveProfile)
        {
            SaveQuickLoginPasswordCheckBox.IsChecked =
                false;
        }
    }

    /// <summary>
    /// Attempts to authenticate using the credentials entered in the
    /// quick-login controls and optionally saves them as a profile.
    /// </summary>
    private async void QuickLoginButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (_session is null || _isLoginInProgress)
            return;

        string username =
            QuickLoginUsernameTextBox.Text?.Trim() ??
            string.Empty;

        string password =
            QuickLoginPasswordTextBox.Text ??
            string.Empty;

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrEmpty(password))
        {
            return;
        }

        ProfileLoginService.LoginResult result =
            await AuthenticateAsync(
                _session,
                username,
                password);

        switch (result.Status)
        {
            case ProfileLoginService.LoginStatus.Success:
                SaveQuickLoginProfile(
                    username,
                    password);

                Complete(true);
                break;

            case ProfileLoginService.LoginStatus.SessionBusy:
            case ProfileLoginService.LoginStatus.UriChanged:
            case ProfileLoginService.LoginStatus.LoginFailed:
            case ProfileLoginService.LoginStatus.NotRegistered:
            case ProfileLoginService.LoginStatus.RegistrationFailed:
                await ShowMessageAsync(
                    result.Title,
                    result.Message);
                break;
        }
    }

    /// <summary>
    /// Saves the quick-login account when requested by the user.
    /// </summary>
    private void SaveQuickLoginProfile(
        string username,
        string password)
    {
        if (SaveQuickLoginProfileCheckBox.IsChecked != true)
            return;

        Profile? existingProfile =
            ProfileManager.GetProfile(username);

        if (existingProfile is not null)
            return;

        Profile profile = new()
        {
            Username = username,
            Password =
                SaveQuickLoginPasswordCheckBox.IsChecked == true
                    ? password
                    : string.Empty,
            DefaultSettings = string.Empty,
            Notes = string.Empty
        };

        ProfileManager.SaveProfile(profile);
    }
}