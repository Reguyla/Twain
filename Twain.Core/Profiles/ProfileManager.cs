using Twain.Core.TwainSettings;

namespace Twain.Core.Profiles;

/// <summary>
/// Provides access to saved user profiles.
/// </summary>
public static class ProfileManager
{
    private static readonly IProfileStore _profileStore =
        new RegistryProfileStore();

    /// <summary>
    /// Gets all saved profiles.
    /// </summary>
    /// <returns>The saved profiles that could be loaded successfully.</returns>
    public static List<Profile> GetProfiles() =>
        _profileStore.GetProfiles().ToList();

    /// <summary>
    /// Retrieves a selected profile using its stored
    /// identity and revision information.
    /// </summary>
    /// <remarks>
    /// Legacy Registry profiles do not contain permanent
    /// identity or revision identifiers.
    /// </remarks>
    public static Profile? GetProfile(
        int id,
        Guid credentialId,
        Guid revisionId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        if (_profileStore is JsonProfileStore jsonStore)
        {
            return jsonStore.GetProfile(
                id,
                credentialId,
                revisionId);
        }

        if (_profileStore is RegistryProfileStore &&
            credentialId == Guid.Empty &&
            revisionId == Guid.Empty)
        {
            return _profileStore.GetProfile(id);
        }

        throw new InvalidOperationException(
            "The selected profile is incompatible with " +
            "the current profile storage provider.");
    }

    /// <summary>
    /// Gets a profile by username.
    /// </summary>
    /// <param name="userName">The profile username.</param>
    /// <returns>
    /// The matching profile, or <see langword="null"/> if no profile matches.
    /// </returns>
    public static Profile? GetProfile(string userName) =>
        _profileStore.GetProfile(userName);

    /// <summary>
    /// Saves a new or modified profile.
    /// </summary>
    /// <param name="profile">The profile to save.</param>
    public static void SaveProfile(Profile profile) =>
        _profileStore.SaveProfile(profile);

    /// <summary>
    /// Deletes the selected profile using its stored identity
    /// and revision information.
    /// </summary>
    /// <remarks>
    /// Legacy Registry profiles do not contain permanent
    /// identity or revision identifiers.
    /// </remarks>
    public static void DeleteProfile(
        int id,
        Guid credentialId,
        Guid revisionId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        if (_profileStore is JsonProfileStore jsonStore)
        {
            jsonStore.DeleteProfile(
                id,
                credentialId,
                revisionId);

            return;
        }

        if (_profileStore is RegistryProfileStore &&
            credentialId == Guid.Empty &&
            revisionId == Guid.Empty)
        {
            _profileStore.DeleteProfile(id);

            return;
        }

        throw new InvalidOperationException(
            "The selected profile is incompatible with " +
            "the current profile storage provider.");
    }

    /// <summary>
    /// Applies the wiki connection settings associated with the specified profile.
    /// </summary>
    /// <param name="session">
    /// The wiki session to update after applying the profile settings.
    /// </param>
    /// <param name="profile">
    /// The profile whose default settings should be applied.
    /// </param>
    public static void ApplyDefaultSettings(
        Session session,
        Profile profile)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(profile);

        if (string.IsNullOrWhiteSpace(profile.DefaultSettings))
            return;

        UserPrefs preferences =
            UserPrefs.LoadPrefs(profile.DefaultSettings);

        Variables.SetProject(
            preferences.LanguageCode,
            preferences.Project,
            preferences.CustomProject,
            preferences.Protocol);

        Variables.LoginDomain =
            preferences.LoginDomain;

        session.UpdateProject(true);
    }
}