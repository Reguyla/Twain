using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileRecoveredCredentialTests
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
            "TwainRecoveredCredentialTests",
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
    public void NormalProfile_DoesNotRequireVerification()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        _store.SaveProfile(profile);

        ProfileMetadata metadata =
            _metadataStore.Load().Profiles.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.RequiresCredentialVerification,
                Is.False);

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("ExamplePassword"));
        });
    }

    [Test]
    public void RestoreFromBackup_RequiresCredentialVerification()
    {
        CreateRecoveredProfile();

        ProfileMetadata metadata =
            _metadataStore.Load().Profiles.Single();

        Assert.That(
            metadata.RequiresCredentialVerification,
            Is.True);
    }

    [Test]
    public void GetProfile_ByID_DoesNotExposeRecoveredPassword()
    {
        ProfileMetadata metadata =
            CreateRecoveredProfile();

        Profile? profile =
            _store.GetProfile(metadata.ID);

        Assert.Multiple(() =>
        {
            Assert.That(
                profile,
                Is.Not.Null);

            Assert.That(
                profile?.Password,
                Is.Empty);

            Assert.That(
                profile?.HasSavedPassword,
                Is.False);
        });
    }

    [Test]
    public void GetProfile_ByUsername_DoesNotExposeRecoveredPassword()
    {
        CreateRecoveredProfile();

        Profile? profile =
            _store.GetProfile("ExampleUser");

        Assert.That(
            profile?.Password,
            Is.Empty);
    }

    [Test]
    public void GetProfiles_DoesNotExposeRecoveredPassword()
    {
        CreateRecoveredProfile();

        Profile profile =
            _store.GetProfiles().Single();

        Assert.That(
            profile.Password,
            Is.Empty);
    }

    [Test]
    public void GetPassword_RecoveredProfile_ReturnsEmpty()
    {
        ProfileMetadata metadata =
            CreateRecoveredProfile();

        Assert.That(
            _store.GetPassword(metadata.ID),
            Is.Empty);
    }

    [Test]
    public void RecoveredProfile_DoesNotRetrieveStoredCredential()
    {
        ProfileMetadata metadata =
            CreateRecoveredProfile();

        int readsBefore =
            _credentials.GetPasswordAttempts;

        _store.GetProfile(metadata.ID);
        _store.GetProfile(metadata.Username);
        _store.GetProfiles();
        _store.GetPassword(metadata.ID);

        Assert.That(
            _credentials.GetPasswordAttempts,
            Is.EqualTo(readsBefore));
    }

    [Test]
    public void RestoreFromBackup_PreservesStoredCredential()
    {
        ProfileMetadata metadata =
            CreateRecoveredProfile();

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentials.HasPassword(
                    metadata.CredentialID),
                Is.True);

            Assert.That(
                _credentials.GetPassword(
                    metadata.CredentialID),
                Is.EqualTo("OriginalPassword"));
        });
    }

    [Test]
    public void RecoveredProfile_RestrictionSurvivesNewStoreInstance()
    {
        ProfileMetadata metadata =
            CreateRecoveredProfile();

        JsonProfileMetadataStore reopenedMetadataStore =
            new(
                _filePath,
                _filePath + ".bak");

        JsonProfileStore reopenedStore = new(
            reopenedMetadataStore,
            _credentials);

        Assert.Multiple(() =>
        {
            Assert.That(
                reopenedMetadataStore.Load()
                    .Profiles.Single()
                    .RequiresCredentialVerification,
                Is.True);

            Assert.That(
                reopenedStore.GetPassword(metadata.ID),
                Is.Empty);
        });
    }

    [Test]
    public void SaveProfile_RecoveredMetadata_CanBeUpdated()
    {
        ProfileMetadata metadata =
            CreateRecoveredProfile();

        Profile profile =
            _store.GetProfile(metadata.ID)!;

        profile.Notes = "Updated recovered notes";

        _store.SaveProfile(profile);

        ProfileMetadata saved =
            _metadataStore.Load().Profiles.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                saved.Notes,
                Is.EqualTo("Updated recovered notes"));

            Assert.That(
                saved.RequiresCredentialVerification,
                Is.True);

            Assert.That(
                _store.GetPassword(metadata.ID),
                Is.Empty);
        });
    }

    [Test]
    public void SaveProfile_RecoveredMetadata_DoesNotAccessCredential()
    {
        ProfileMetadata metadata =
            CreateRecoveredProfile();

        Profile profile =
            _store.GetProfile(metadata.ID)!;

        int readsBefore =
            _credentials.GetPasswordAttempts;

        int writesBefore =
            _credentials.SetPasswordAttempts;

        int deletesBefore =
            _credentials.DeletePasswordAttempts;

        profile.Notes = "Updated notes";

        _store.SaveProfile(profile);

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
    public void SaveProfile_RecoveredProfileWithPassword_Throws()
    {
        ProfileMetadata metadata =
            CreateRecoveredProfile();

        Profile profile =
            _store.GetProfile(metadata.ID)!;

        profile.Password = "ReplacementPassword";

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(profile));

        Assert.That(
            _credentials.GetPassword(metadata.CredentialID),
            Is.EqualTo("OriginalPassword"));
    }

    [TestCase("")]
    [TestCase("ReplacementPassword")]
    public void SetPassword_RecoveredProfile_Throws(
        string password)
    {
        ProfileMetadata metadata =
            CreateRecoveredProfile();

        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                metadata.ID,
                password));

        Assert.That(
            _credentials.GetPassword(metadata.CredentialID),
            Is.EqualTo("OriginalPassword"));
    }

    private ProfileMetadata CreateRecoveredProfile()
    {
        ProfileStorageDocument document = new()
        {
            SchemaVersion =
                ProfileStorageDocument.CurrentSchemaVersion,

            HighestAllocatedProfileID = 1,

            Profiles =
            {
                ProfileMetadataFactory.Create(
                    1,
                    "ExampleUser")
            }
        };

        ProfileMetadata metadata =
            document.Profiles.Single();

        _credentials.SetPassword(
            metadata.CredentialID,
            "OriginalPassword");

        _metadataStore.Save(document);
        _metadataStore.Save(document);

        File.Delete(_filePath);

        _metadataStore.RestoreFromBackup();

        return _metadataStore.Load()
            .Profiles.Single();
    }
}