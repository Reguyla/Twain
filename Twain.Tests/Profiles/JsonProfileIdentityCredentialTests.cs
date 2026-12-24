using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileIdentityCredentialTests
{
    private string _directory = null!;
    private string _filePath = null!;

    private JsonProfileMetadataStore _metadataStore = null!;

    private InMemoryCredentialStore _credentials = null!;

    private JsonProfileStore _store = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileIdentityCredentialTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        _filePath = Path.Combine(
            _directory,
            "profiles.json");

        _metadataStore = new JsonProfileMetadataStore(
            _filePath,
            _filePath + ".bak");

        _credentials = new InMemoryCredentialStore();

        _store = new JsonProfileStore(
            _metadataStore,
            _credentials);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(
                _directory,
                recursive: true);
        }
    }

    [Test]
    public void SetPassword_ValidIdentity_UpdatesCredential()
    {
        Profile profile = CreateProfile();

        _store.SetPassword(
            profile,
            "UpdatedPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("UpdatedPassword"));

            Assert.That(
                profile.Password,
                Is.EqualTo("UpdatedPassword"));

            Assert.That(
                profile.OriginalSavedPassword,
                Is.EqualTo("UpdatedPassword"));
        });
    }

    [Test]
    public void SetPassword_EmptyPassword_RemovesCredential()
    {
        Profile profile = CreateProfile();

        _store.SetPassword(
            profile,
            string.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentials.HasPassword(
                    profile.CredentialID),
                Is.False);

            Assert.That(
                profile.Password,
                Is.Empty);

            Assert.That(
                profile.OriginalSavedPassword,
                Is.Null);

            Assert.That(
                profile.HasSavedPassword,
                Is.False);
        });
    }

    [Test]
    public void SetPassword_MissingCredential_CreatesCredential()
    {
        Profile profile = CreateProfile(
            password: string.Empty);

        _store.SetPassword(
            profile,
            "NewPassword");

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("NewPassword"));
    }

    [Test]
    public void SetPassword_PreservesMetadata()
    {
        Profile profile = CreateProfile();

        string originalMetadata =
            File.ReadAllText(_filePath);

        Guid originalRevision =
            profile.RevisionID;

        _store.SetPassword(
            profile,
            "UpdatedPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(originalMetadata));

            Assert.That(
                profile.RevisionID,
                Is.EqualTo(originalRevision));
        });
    }

    [Test]
    public void SetPassword_UpdatedSnapshot_CanBeSaved()
    {
        Profile profile = CreateProfile();

        _store.SetPassword(
            profile,
            "UpdatedPassword");

        profile.Notes = "Updated notes";

        Assert.DoesNotThrow(
            () => _store.SaveProfile(profile));

        Assert.That(
            _store.GetProfile(profile.ID)?.Notes,
            Is.EqualTo("Updated notes"));
    }

    [Test]
    public void SetPassword_RemovedCredential_SnapshotCanBeSaved()
    {
        Profile profile = CreateProfile();

        _store.SetPassword(
            profile,
            string.Empty);

        profile.Notes = "Updated notes";

        Assert.DoesNotThrow(
            () => _store.SaveProfile(profile));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.Empty);
    }

    [Test]
    public void SetPassword_NullProfile_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => _store.SetPassword(
                null!,
                "UpdatedPassword"));
    }

    [Test]
    public void SetPassword_NullPassword_Throws()
    {
        Profile profile = CreateProfile();

        Assert.Throws<ArgumentNullException>(
            () => _store.SetPassword(
                profile,
                null!));
    }

    [Test]
    public void SetPassword_UnsavedProfile_Throws()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.SetPassword(
                profile,
                "UpdatedPassword"));
    }

    [Test]
    public void SetPassword_MissingProfile_Throws()
    {
        Profile profile = CreateProfile();

        _store.DeleteProfile(profile);

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                profile,
                "UpdatedPassword"));
    }

    [Test]
    public void SetPassword_EmptyCredentialID_Throws()
    {
        Profile profile = CreateProfile();

        profile.CredentialID = Guid.Empty;

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                profile,
                "UpdatedPassword"));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void SetPassword_MismatchedIdentity_Throws()
    {
        Profile profile = CreateProfile();

        profile.CredentialID = Guid.NewGuid();

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                profile,
                "UpdatedPassword"));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void SetPassword_EmptyRevision_Throws()
    {
        Profile profile = CreateProfile();

        profile.RevisionID = Guid.Empty;

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                profile,
                "UpdatedPassword"));
    }

    [Test]
    public void SetPassword_StaleMetadataRevision_Throws()
    {
        Profile profile = CreateProfile();

        Profile updatedProfile =
            _store.GetProfile(profile.ID)!;

        updatedProfile.Notes = "Updated notes";

        _store.SaveProfile(updatedProfile);

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                profile,
                "UpdatedPassword"));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void SetPassword_StaleCredential_Throws()
    {
        Profile profile = CreateProfile();

        Profile updatedProfile =
            _store.GetProfile(profile.ID)!;

        _store.SetPassword(
            updatedProfile,
            "NewerPassword");

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                profile,
                "StalePassword"));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("NewerPassword"));
    }

    [Test]
    public void SetPassword_StaleCredential_CannotRemoveNewerPassword()
    {
        Profile profile = CreateProfile();

        Profile updatedProfile =
            _store.GetProfile(profile.ID)!;

        _store.SetPassword(
            updatedProfile,
            "NewerPassword");

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                profile,
                string.Empty));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("NewerPassword"));
    }

    [Test]
    public void SetPassword_UnsavedUsernameChange_Throws()
    {
        Profile profile = CreateProfile();

        profile.Username = "DifferentUser";

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                profile,
                "UpdatedPassword"));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void SetPassword_InvalidIdentity_DoesNotAccessCredentials()
    {
        Profile profile = CreateProfile();

        profile.CredentialID = Guid.NewGuid();

        int readsBefore =
            _credentials.GetPasswordAttempts;

        int writesBefore =
            _credentials.SetPasswordAttempts;

        int deletesBefore =
            _credentials.DeletePasswordAttempts;

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                profile,
                "UpdatedPassword"));

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentials.GetPasswordAttempts,
                Is.EqualTo(readsBefore));

            Assert.That(
                _credentials.SetPasswordAttempts,
                Is.EqualTo(writesBefore));

            Assert.That(
                _credentials.DeletePasswordAttempts,
                Is.EqualTo(deletesBefore));
        });
    }

    [Test]
    public void SetPassword_UnavailableProvider_Throws()
    {
        Profile profile = CreateProfile();

        JsonProfileStore unavailableStore = new(
            _metadataStore,
            new UnavailableCredentialStore());

        Assert.Throws<PlatformNotSupportedException>(
            () => unavailableStore.SetPassword(
                profile,
                "UpdatedPassword"));

        Assert.That(
            profile.Password,
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void SetPassword_CredentialWriteFailure_PreservesSnapshot()
    {
        Profile profile = CreateProfile();

        _credentials.SetPasswordException =
            new IOException(
                "Simulated credential write failure.");

        Assert.Throws<IOException>(
            () => _store.SetPassword(
                profile,
                "UpdatedPassword"));

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.Password,
                Is.EqualTo("OriginalPassword"));

            Assert.That(
                profile.OriginalSavedPassword,
                Is.EqualTo("OriginalPassword"));

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("OriginalPassword"));
        });
    }

    [Test]
    public void SetPassword_CredentialDeletionFailure_PreservesSnapshot()
    {
        Profile profile = CreateProfile();

        _credentials.DeletePasswordException =
            new IOException(
                "Simulated credential deletion failure.");

        Assert.Throws<IOException>(
            () => _store.SetPassword(
                profile,
                string.Empty));

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.Password,
                Is.EqualTo("OriginalPassword"));

            Assert.That(
                profile.OriginalSavedPassword,
                Is.EqualTo("OriginalPassword"));

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("OriginalPassword"));
        });
    }

    [TestCase("UpdatedPassword")]
    [TestCase("")]
    public void SetPassword_RecoveredProfile_Throws(
        string password)
    {
        Profile profile = CreateProfile();

        ProfileStorageDocument document =
            _metadataStore.Load();

        _metadataStore.Save(document);

        File.Delete(_filePath);

        _metadataStore.RestoreFromBackup();

        Profile recoveredProfile =
            _store.GetProfile(profile.ID)!;

        int readsBefore =
            _credentials.GetPasswordAttempts;

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                recoveredProfile,
                password));

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentials.GetPasswordAttempts,
                Is.EqualTo(readsBefore));

            Assert.That(
                _metadataStore.Load()
                    .Profiles.Single()
                    .RequiresCredentialVerification,
                Is.True);

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.Empty);
        });
    }

    [Test]
    public void SetPassword_PreRecoverySnapshot_Throws()
    {
        Profile profile = CreateProfile();

        ProfileStorageDocument document =
            _metadataStore.Load();

        _metadataStore.Save(document);

        File.Delete(_filePath);

        _metadataStore.RestoreFromBackup();

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                profile,
                "UpdatedPassword"));

        Assert.That(
            _credentials.GetPassword(
                profile.CredentialID),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void SetPassword_ReusedNumericID_DoesNotModifyNewProfile()
    {
        CreateProfile("FirstUser");

        ProfileStorageDocument originalDocument =
            _metadataStore.Load();

        _metadataStore.Save(originalDocument);

        Profile previousProfile =
            CreateProfile("PreviousUser");

        File.Delete(_filePath);

        _metadataStore.RestoreFromBackup();

        Profile replacementProfile =
            CreateProfile(
                "ReplacementUser",
                "ReplacementPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                replacementProfile.ID,
                Is.EqualTo(previousProfile.ID));

            Assert.That(
                replacementProfile.CredentialID,
                Is.Not.EqualTo(
                    previousProfile.CredentialID));
        });

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                previousProfile,
                "IncorrectPassword"));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetPassword(
                    replacementProfile.ID),
                Is.EqualTo("ReplacementPassword"));

            Assert.That(
                _credentials.GetPassword(
                    previousProfile.CredentialID),
                Is.EqualTo("OriginalPassword"));
        });
    }

    private Profile CreateProfile(
        string username = "ExampleUser",
        string password = "OriginalPassword")
    {
        Profile profile = new()
        {
            Username = username,
            Password = password
        };

        _store.SaveProfile(profile);

        return profile;
    }
}