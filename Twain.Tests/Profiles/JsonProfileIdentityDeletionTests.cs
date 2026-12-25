using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileIdentityDeletionTests
{
    private string _directory = null!;
    private string _filePath = null!;

    private JsonProfileMetadataStore _metadataStore = null!;

    private FaultInjectingProfileMetadataStore
        _faultingMetadataStore = null!;

    private InMemoryCredentialStore _credentials = null!;

    private JsonProfileStore _store = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileIdentityDeletionTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        _filePath = Path.Combine(
            _directory,
            "profiles.json");

        _metadataStore = new JsonProfileMetadataStore(
            _filePath,
            _filePath + ".bak");

        _faultingMetadataStore =
            new FaultInjectingProfileMetadataStore(
                _metadataStore);

        _credentials = new InMemoryCredentialStore();

        _store = new JsonProfileStore(
            _faultingMetadataStore,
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
    public void DeleteProfile_ValidIdentity_RemovesProfile()
    {
        Profile profile = CreateProfile();

        _store.DeleteProfile(profile);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Null);

            Assert.That(
                _credentials.HasPassword(
                    profile.CredentialID),
                Is.False);
        });
    }

    [Test]
    public void DeleteProfile_NullProfile_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => _store.DeleteProfile(null!));
    }

    [Test]
    public void DeleteProfile_UnsavedProfile_Throws()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.DeleteProfile(profile));
    }

    [Test]
    public void DeleteProfile_MissingProfile_Throws()
    {
        Profile profile = CreateProfile();

        _store.DeleteProfile(profile);

        Assert.Throws<InvalidOperationException>(
            () => _store.DeleteProfile(profile));
    }

    [Test]
    public void DeleteProfile_EmptyCredentialID_Throws()
    {
        Profile profile = CreateProfile();

        Guid originalCredentialId =
            profile.CredentialID;

        profile.CredentialID = Guid.Empty;

        Assert.Throws<InvalidOperationException>(
            () => _store.DeleteProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Not.Null);

            Assert.That(
                _credentials.HasPassword(
                    originalCredentialId),
                Is.True);
        });
    }

    [Test]
    public void DeleteProfile_MismatchedIdentity_Throws()
    {
        Profile profile = CreateProfile();

        Guid originalCredentialId =
            profile.CredentialID;

        profile.CredentialID = Guid.NewGuid();

        Assert.Throws<InvalidOperationException>(
            () => _store.DeleteProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Not.Null);

            Assert.That(
                _credentials.HasPassword(
                    originalCredentialId),
                Is.True);
        });
    }

    [Test]
    public void DeleteProfile_EmptyRevision_Throws()
    {
        Profile profile = CreateProfile();

        profile.RevisionID = Guid.Empty;

        Assert.Throws<InvalidOperationException>(
            () => _store.DeleteProfile(profile));

        Assert.That(
            _store.GetProfile(profile.ID),
            Is.Not.Null);
    }

    [Test]
    public void DeleteProfile_StaleRevision_Throws()
    {
        Profile profile = CreateProfile();

        Profile updatedProfile =
            _store.GetProfile(profile.ID)!;

        updatedProfile.Notes = "Updated notes";

        _store.SaveProfile(updatedProfile);

        Assert.Throws<InvalidOperationException>(
            () => _store.DeleteProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID)?.Notes,
                Is.EqualTo("Updated notes"));

            Assert.That(
                _credentials.HasPassword(
                    profile.CredentialID),
                Is.True);
        });
    }

    [Test]
    public void DeleteProfile_InvalidIdentity_DoesNotAccessCredentials()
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
            () => _store.DeleteProfile(profile));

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
    public void DeleteProfile_LastUsedProfile_ClearsReference()
    {
        Profile profile = CreateProfile();

        _store.SetLastUsedProfileID(profile.ID);

        _store.DeleteProfile(profile);

        Assert.That(
            _store.GetLastUsedProfileID(),
            Is.Null);
    }

    [Test]
    public void DeleteProfile_OtherProfile_PreservesLastUsedReference()
    {
        Profile first = CreateProfile("FirstUser");

        Profile second = CreateProfile("SecondUser");

        _store.SetLastUsedProfileID(first.ID);

        _store.DeleteProfile(second);

        Assert.That(
            _store.GetLastUsedProfileID(),
            Is.EqualTo(first.ID));
    }

    [Test]
    public void DeleteProfile_PreservesHighWaterMark()
    {
        Profile profile = CreateProfile();

        int highestAllocatedId =
            _metadataStore.Load()
                .HighestAllocatedProfileID;

        _store.DeleteProfile(profile);

        Assert.That(
            _metadataStore.Load()
                .HighestAllocatedProfileID,
            Is.EqualTo(highestAllocatedId));
    }

    [Test]
    public void DeleteProfile_MetadataFailure_RestoresCredential()
    {
        Profile profile = CreateProfile();

        _store.SetLastUsedProfileID(profile.ID);

        _faultingMetadataStore.SaveException =
            new IOException(
                "Simulated metadata persistence failure.");

        Assert.Throws<IOException>(
            () => _store.DeleteProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Not.Null);

            Assert.That(
                _credentials.GetPassword(
                    profile.CredentialID),
                Is.EqualTo("ExamplePassword"));

            Assert.That(
                _store.GetLastUsedProfileID(),
                Is.EqualTo(profile.ID));
        });
    }

    [Test]
    public void DeleteProfile_UnavailableCredentialProvider_Throws()
    {
        Profile profile = CreateProfile();

        JsonProfileStore unavailableStore = new(
            _metadataStore,
            new UnavailableCredentialStore());

        Assert.Throws<PlatformNotSupportedException>(
            () => unavailableStore.DeleteProfile(profile));

        Assert.That(
            _store.GetProfile(profile.ID),
            Is.Not.Null);
    }

    [Test]
    public void DeleteProfile_ReusedNumericID_DoesNotDeleteNewProfile()
    {
        CreateProfile("FirstUser");

        ProfileStorageDocument originalDocument =
            _metadataStore.Load();

        _metadataStore.Save(originalDocument);

        Profile previousProfile =
            CreateProfile("PreviousUser");

        // Restore a backup created before the second
        // profile was allocated.
        File.Delete(_filePath);

        _metadataStore.RestoreFromBackup();

        Profile replacementProfile =
            CreateProfile("ReplacementUser");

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
            () => _store.DeleteProfile(previousProfile));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(
                    replacementProfile.ID)?.Username,
                Is.EqualTo("ReplacementUser"));

            Assert.That(
                _credentials.HasPassword(
                    replacementProfile.CredentialID),
                Is.True);

            Assert.That(
                _credentials.HasPassword(
                    previousProfile.CredentialID),
                Is.True);
        });
    }

    [Test]
    public void DeleteProfile_PreRecoverySnapshot_Throws()
    {
        Profile profile = CreateProfile();

        ProfileStorageDocument document =
            _metadataStore.Load();

        _metadataStore.Save(document);

        File.Delete(_filePath);

        _metadataStore.RestoreFromBackup();

        Assert.Throws<InvalidOperationException>(
            () => _store.DeleteProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Not.Null);

            Assert.That(
                _credentials.HasPassword(
                    profile.CredentialID),
                Is.True);
        });
    }

    private Profile CreateProfile(
        string username = "ExampleUser")
    {
        Profile profile = new()
        {
            Username = username,
            Password = "ExamplePassword"
        };

        _store.SaveProfile(profile);

        return profile;
    }

    [Test]
    public void DeleteProfile_ExplicitIdentity_RemovesProfile()
    {
        Profile profile = CreateProfile();

        _store.DeleteProfile(
            profile.ID,
            profile.CredentialID,
            profile.RevisionID);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Null);

            Assert.That(
                _credentials.HasPassword(
                    profile.CredentialID),
                Is.False);
        });
    }

    [Test]
    public void DeleteProfile_ExplicitEmptyIdentity_Throws()
    {
        Profile profile = CreateProfile();

        Assert.Throws<InvalidOperationException>(
            () => _store.DeleteProfile(
                profile.ID,
                Guid.Empty,
                Guid.Empty));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Not.Null);

            Assert.That(
                _credentials.HasPassword(
                    profile.CredentialID),
                Is.True);
        });
    }

    [Test]
    public void DeleteProfile_ExplicitStaleRevision_Throws()
    {
        Profile profile = CreateProfile();

        Guid previousRevision = profile.RevisionID;

        profile.Notes = "Updated notes";

        _store.SaveProfile(profile);

        Assert.Throws<InvalidOperationException>(
            () => _store.DeleteProfile(
                profile.ID,
                profile.CredentialID,
                previousRevision));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID)?.Notes,
                Is.EqualTo("Updated notes"));

            Assert.That(
                _credentials.HasPassword(
                    profile.CredentialID),
                Is.True);
        });
    }
}