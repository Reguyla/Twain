using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileCredentialReplacementTests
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
            "TwainCredentialReplacementTests",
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
    public void ReplaceRecoveredCredential_ClearsRestriction()
    {
        Profile profile = CreateRecoveredProfile();

        _store.ReplaceRecoveredCredential(
            profile,
            "ReplacementPassword");

        ProfileMetadata metadata =
            _metadataStore.Load().Profiles.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.RequiresCredentialVerification,
                Is.False);

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("ReplacementPassword"));

            Assert.That(
                profile.HasSavedPassword,
                Is.True);
        });
    }

    [Test]
    public void ReplaceRecoveredCredential_PreservesIdentity()
    {
        Profile profile = CreateRecoveredProfile();

        int originalId = profile.ID;
        Guid originalCredentialId = profile.CredentialID;

        _store.ReplaceRecoveredCredential(
            profile,
            "ReplacementPassword");

        ProfileMetadata metadata =
            _metadataStore.Load().Profiles.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.ID,
                Is.EqualTo(originalId));

            Assert.That(
                metadata.CredentialID,
                Is.EqualTo(originalCredentialId));

            Assert.That(
                metadata.Username,
                Is.EqualTo("ExampleUser"));
        });
    }

    [Test]
    public void ReplaceRecoveredCredential_GeneratesNewRevision()
    {
        Profile profile = CreateRecoveredProfile();

        Guid previousRevision = profile.RevisionID;

        _store.ReplaceRecoveredCredential(
            profile,
            "ReplacementPassword");

        ProfileMetadata metadata =
            _metadataStore.Load().Profiles.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.RevisionID,
                Is.Not.EqualTo(previousRevision));

            Assert.That(
                profile.RevisionID,
                Is.EqualTo(metadata.RevisionID));
        });
    }

    [Test]
    public void ReplaceRecoveredCredential_UpdatesProfileSnapshot()
    {
        Profile profile = CreateRecoveredProfile();

        _store.ReplaceRecoveredCredential(
            profile,
            "ReplacementPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.Password,
                Is.EqualTo("ReplacementPassword"));

            Assert.That(
                profile.OriginalSavedPassword,
                Is.EqualTo("ReplacementPassword"));
        });

        profile.Notes = "Updated notes";

        Assert.DoesNotThrow(
            () => _store.SaveProfile(profile));
    }

    [Test]
    public void ReplaceRecoveredCredential_MissingCredential_CreatesPassword()
    {
        Profile profile = CreateRecoveredProfile(
            saveOriginalPassword: false);

        _store.ReplaceRecoveredCredential(
            profile,
            "ReplacementPassword");

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("ReplacementPassword"));
    }

    [Test]
    public void ReplaceRecoveredCredential_SamePassword_ClearsRestriction()
    {
        Profile profile = CreateRecoveredProfile();

        _store.ReplaceRecoveredCredential(
            profile,
            "OriginalPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                _metadataStore.Load()
                    .Profiles.Single()
                    .RequiresCredentialVerification,
                Is.False);

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("OriginalPassword"));
        });
    }

    [Test]
    public void ReplaceRecoveredCredential_RestrictionRemainsClearedAfterReload()
    {
        Profile profile = CreateRecoveredProfile();

        _store.ReplaceRecoveredCredential(
            profile,
            "ReplacementPassword");

        JsonProfileStore reopenedStore = new(
            new JsonProfileMetadataStore(
                _filePath,
                _filePath + ".bak"),
            _credentials);

        Assert.That(
            reopenedStore.GetPassword(profile.ID),
            Is.EqualTo("ReplacementPassword"));
    }

    [Test]
    public void ReplaceRecoveredCredential_NormalProfile_Throws()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "OriginalPassword"
        };

        _store.SaveProfile(profile);

        Assert.Throws<InvalidOperationException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void ReplaceRecoveredCredential_NullProfile_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => _store.ReplaceRecoveredCredential(
                null!,
                "ReplacementPassword"));
    }

    [Test]
    public void ReplaceRecoveredCredential_NullPassword_Throws()
    {
        Profile profile = CreateRecoveredProfile();

        Assert.Throws<ArgumentNullException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                null!));
    }

    [Test]
    public void ReplaceRecoveredCredential_EmptyPassword_Throws()
    {
        Profile profile = CreateRecoveredProfile();

        Assert.Throws<ArgumentException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                string.Empty));
    }

    [Test]
    public void ReplaceRecoveredCredential_UnsavedProfile_Throws()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));
    }

    [Test]
    public void ReplaceRecoveredCredential_StaleRevision_Throws()
    {
        Profile profile = CreateRecoveredProfile();

        Profile newerProfile =
            _store.GetProfile(profile.ID)!;

        newerProfile.Notes = "Updated notes";

        _store.SaveProfile(newerProfile);

        Assert.Throws<InvalidOperationException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.Empty);
    }

    [Test]
    public void ReplaceRecoveredCredential_InvalidIdentity_Throws()
    {
        Profile profile = CreateRecoveredProfile();

        profile.CredentialID = Guid.NewGuid();

        Assert.Throws<InvalidOperationException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));
    }

    [Test]
    public void ReplaceRecoveredCredential_UnavailableProvider_Throws()
    {
        Profile profile = CreateRecoveredProfile();

        JsonProfileStore unavailableStore = new(
            _metadataStore,
            new UnavailableCredentialStore());

        Assert.Throws<PlatformNotSupportedException>(
            () => unavailableStore.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));

        Assert.That(
            _metadataStore.Load()
                .Profiles.Single()
                .RequiresCredentialVerification,
            Is.True);
    }

    [Test]
    public void ReplaceRecoveredCredential_CredentialFailure_PreservesRestriction()
    {
        Profile profile = CreateRecoveredProfile();

        _credentials.SetPasswordException =
            new IOException(
                "Simulated credential write failure.");

        Assert.Throws<IOException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));

        Assert.Multiple(() =>
        {
            Assert.That(
                _metadataStore.Load()
                    .Profiles.Single()
                    .RequiresCredentialVerification,
                Is.True);

            Assert.That(
                profile.Password,
                Is.Empty);

            Assert.That(
                _credentials.GetPassword(
                    profile.CredentialID),
                Is.EqualTo("OriginalPassword"));
        });
    }

    [Test]
    public void ReplaceRecoveredCredential_MetadataFailure_RestoresPreviousCredential()
    {
        Profile profile = CreateRecoveredProfile();

        Guid previousRevision = profile.RevisionID;

        string originalMetadata =
            File.ReadAllText(_filePath);

        _faultingMetadataStore.SaveException =
            new IOException(
                "Simulated metadata persistence failure.");

        Assert.Throws<IOException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentials.GetPassword(
                    profile.CredentialID),
                Is.EqualTo("OriginalPassword"));

            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(originalMetadata));

            Assert.That(
                profile.RevisionID,
                Is.EqualTo(previousRevision));

            Assert.That(
                profile.Password,
                Is.Empty);

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.Empty);
        });
    }

    [Test]
    public void ReplaceRecoveredCredential_MetadataFailure_RemovesNewCredential()
    {
        Profile profile = CreateRecoveredProfile(
            saveOriginalPassword: false);

        _faultingMetadataStore.SaveException =
            new IOException(
                "Simulated metadata persistence failure.");

        Assert.Throws<IOException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentials.HasPassword(
                    profile.CredentialID),
                Is.False);

            Assert.That(
                _metadataStore.Load()
                    .Profiles.Single()
                    .RequiresCredentialVerification,
                Is.True);
        });
    }

    [Test]
    public void ReplaceRecoveredCredential_FailedPersistence_CanRetry()
    {
        Profile profile = CreateRecoveredProfile();

        _faultingMetadataStore.SaveException =
            new IOException(
                "Simulated metadata persistence failure.");

        Assert.Throws<IOException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));

        _faultingMetadataStore.SaveException = null;

        Assert.DoesNotThrow(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("ReplacementPassword"));
    }

    [Test]
    public void ReplaceRecoveredCredential_SecondReplacement_Throws()
    {
        Profile profile = CreateRecoveredProfile();

        _store.ReplaceRecoveredCredential(
            profile,
            "ReplacementPassword");

        Assert.Throws<InvalidOperationException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "AnotherPassword"));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("ReplacementPassword"));
    }

    private Profile CreateRecoveredProfile(
        bool saveOriginalPassword = true)
    {
        Profile profile = new()
        {
            Username = "ExampleUser",

            Password = saveOriginalPassword
                ? "OriginalPassword"
                : string.Empty
        };

        _store.SaveProfile(profile);

        ProfileStorageDocument document =
            _metadataStore.Load();

        _metadataStore.Save(document);

        File.Delete(_filePath);

        _metadataStore.RestoreFromBackup();

        return _store.GetProfile(profile.ID)!;
    }

    [Test]
    public void ReplaceRecoveredCredential_UnsavedUsernameChange_Throws()
    {
        Profile profile = CreateRecoveredProfile();

        profile.Username = "DifferentUser";

        int readsBefore =
            _credentials.GetPasswordAttempts;

        int writesBefore =
            _credentials.SetPasswordAttempts;

        Assert.Throws<InvalidOperationException>(
            () => _store.ReplaceRecoveredCredential(
                profile,
                "ReplacementPassword"));

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentials.GetPasswordAttempts,
                Is.EqualTo(readsBefore));

            Assert.That(
                _credentials.SetPasswordAttempts,
                Is.EqualTo(writesBefore));

            Assert.That(
                _metadataStore.Load()
                    .Profiles.Single()
                    .RequiresCredentialVerification,
                Is.True);

            Assert.That(
                profile.Password,
                Is.Empty);
        });
    }
}