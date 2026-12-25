using System;
using System.IO;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileIdentityRetrievalTests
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
            "TwainProfileIdentityRetrievalTests",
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
    public void GetProfile_ValidIdentity_ReturnsProfile()
    {
        Profile profile = CreateProfile();

        Profile retrieved = RetrieveProfile(profile);

        Assert.Multiple(() =>
        {
            Assert.That(
                retrieved.ID,
                Is.EqualTo(profile.ID));

            Assert.That(
                retrieved.CredentialID,
                Is.EqualTo(profile.CredentialID));

            Assert.That(
                retrieved.RevisionID,
                Is.EqualTo(profile.RevisionID));

            Assert.That(
                retrieved.Username,
                Is.EqualTo(profile.Username));

            Assert.That(
                retrieved.Password,
                Is.EqualTo("ExamplePassword"));
        });
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void GetProfile_InvalidID_Throws(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.GetProfile(
                id,
                Guid.NewGuid(),
                Guid.NewGuid()));
    }

    [Test]
    public void GetProfile_MissingProfile_Throws()
    {
        Profile profile = CreateProfile();

        _store.DeleteProfile(profile);

        Assert.Throws<InvalidOperationException>(
            () => RetrieveProfile(profile));
    }

    [Test]
    public void GetProfile_EmptyCredentialID_Throws()
    {
        Profile profile = CreateProfile();

        Assert.Throws<InvalidOperationException>(
            () => _store.GetProfile(
                profile.ID,
                Guid.Empty,
                profile.RevisionID));
    }

    [Test]
    public void GetProfile_MismatchedIdentity_Throws()
    {
        Profile profile = CreateProfile();

        Assert.Throws<InvalidOperationException>(
            () => _store.GetProfile(
                profile.ID,
                Guid.NewGuid(),
                profile.RevisionID));
    }

    [Test]
    public void GetProfile_EmptyRevision_Throws()
    {
        Profile profile = CreateProfile();

        Assert.Throws<InvalidOperationException>(
            () => _store.GetProfile(
                profile.ID,
                profile.CredentialID,
                Guid.Empty));
    }

    [Test]
    public void GetProfile_StaleRevision_Throws()
    {
        Profile profile = CreateProfile();

        Profile updatedProfile =
            RetrieveProfile(profile);

        updatedProfile.Notes = "Updated notes";

        _store.SaveProfile(updatedProfile);

        Assert.Throws<InvalidOperationException>(
            () => RetrieveProfile(profile));
    }

    [Test]
    public void GetProfile_InvalidIdentity_DoesNotReadCredential()
    {
        Profile profile = CreateProfile();

        int readsBefore =
            _credentials.GetPasswordAttempts;

        Assert.Throws<InvalidOperationException>(
            () => _store.GetProfile(
                profile.ID,
                Guid.NewGuid(),
                profile.RevisionID));

        Assert.That(
            _credentials.GetPasswordAttempts,
            Is.EqualTo(readsBefore));
    }

    [Test]
    public void GetProfile_StaleRevision_DoesNotReadCredential()
    {
        Profile profile = CreateProfile();

        Profile updatedProfile =
            RetrieveProfile(profile);

        updatedProfile.Notes = "Updated notes";

        _store.SaveProfile(updatedProfile);

        int readsBefore =
            _credentials.GetPasswordAttempts;

        Assert.Throws<InvalidOperationException>(
            () => RetrieveProfile(profile));

        Assert.That(
            _credentials.GetPasswordAttempts,
            Is.EqualTo(readsBefore));
    }

    [Test]
    public void GetProfile_UpdatedCredential_ReturnsCurrentPassword()
    {
        Profile profile = CreateProfile();

        Profile updatedProfile =
            RetrieveProfile(profile);

        _store.SetPassword(
            updatedProfile,
            "UpdatedPassword");

        Profile retrieved =
            RetrieveProfile(profile);

        Assert.That(
            retrieved.Password,
            Is.EqualTo("UpdatedPassword"));
    }

    [Test]
    public void GetProfile_RecoveredProfile_DoesNotExposeCredential()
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

        Profile retrieved =
            RetrieveProfile(recoveredProfile);

        Assert.Multiple(() =>
        {
            Assert.That(
                retrieved.Password,
                Is.Empty);

            Assert.That(
                retrieved.HasSavedPassword,
                Is.False);

            Assert.That(
                _credentials.GetPasswordAttempts,
                Is.EqualTo(readsBefore));
        });
    }

    [Test]
    public void GetProfile_PreRecoverySnapshot_Throws()
    {
        Profile profile = CreateProfile();

        ProfileStorageDocument document =
            _metadataStore.Load();

        _metadataStore.Save(document);

        File.Delete(_filePath);

        _metadataStore.RestoreFromBackup();

        int readsBefore =
            _credentials.GetPasswordAttempts;

        Assert.Throws<InvalidOperationException>(
            () => RetrieveProfile(profile));

        Assert.That(
            _credentials.GetPasswordAttempts,
            Is.EqualTo(readsBefore));
    }

    [Test]
    public void GetProfile_ReusedNumericID_RejectsPreviousIdentity()
    {
        CreateProfile("FirstUser");

        ProfileStorageDocument document =
            _metadataStore.Load();

        _metadataStore.Save(document);

        Profile previousProfile =
            CreateProfile("PreviousUser");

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

        int readsBefore =
            _credentials.GetPasswordAttempts;

        Assert.Throws<InvalidOperationException>(
            () => RetrieveProfile(previousProfile));

        Assert.That(
            _credentials.GetPasswordAttempts,
            Is.EqualTo(readsBefore));

        Assert.That(
            RetrieveProfile(replacementProfile).Username,
            Is.EqualTo("ReplacementUser"));
    }

    [Test]
    public void GetProfile_UnavailableProvider_ReturnsMetadata()
    {
        Profile profile = CreateProfile();

        JsonProfileStore unavailableStore = new(
            _metadataStore,
            new UnavailableCredentialStore());

        Profile retrieved =
            unavailableStore.GetProfile(
                profile.ID,
                profile.CredentialID,
                profile.RevisionID);

        Assert.Multiple(() =>
        {
            Assert.That(
                retrieved.Username,
                Is.EqualTo(profile.Username));

            Assert.That(
                retrieved.CredentialID,
                Is.EqualTo(profile.CredentialID));

            Assert.That(
                retrieved.Password,
                Is.Empty);
        });
    }

    private Profile RetrieveProfile(Profile profile) =>
        _store.GetProfile(
            profile.ID,
            profile.CredentialID,
            profile.RevisionID);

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
}