using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileRecoveryPreviewTests
{
    private string _directory = null!;
    private string _filePath = null!;
    private string _backupFilePath = null!;

    private JsonProfileMetadataStore _store = null!;
    private InMemoryCredentialStore _credentials = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileRecoveryPreviewTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        _filePath = Path.Combine(
            _directory,
            "profiles.json");

        _backupFilePath = _filePath + ".bak";

        _store = new JsonProfileMetadataStore(
            _filePath,
            _backupFilePath);

        _credentials = new InMemoryCredentialStore();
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
    public void PreviewRecovery_NullCredentialStore_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => _store.PreviewRecovery(null!));
    }

    [Test]
    public void PreviewRecovery_MissingPrimary_ReturnsProfiles()
    {
        CreateRecoverableBackup();

        ProfileStorageRecoveryPreview preview =
            _store.PreviewRecovery(_credentials);

        Assert.Multiple(() =>
        {
            Assert.That(
                preview.ProfileCount,
                Is.EqualTo(3));

            Assert.That(
                preview.StorageHealth.CanRecoverFromBackup,
                Is.True);

            Assert.That(
                preview.Profiles.Select(
                    profile => profile.Username),
                Is.EqualTo(new[]
                {
                    "FirstUser",
                    "SecondUser",
                    "ThirdUser"
                }));
        });
    }

    [Test]
    public void PreviewRecovery_PreservesProfileIdentifiers()
    {
        ProfileStorageDocument original =
            CreateRecoverableBackup();

        ProfileStorageRecoveryPreview preview =
            _store.PreviewRecovery(_credentials);

        Assert.Multiple(() =>
        {
            Assert.That(
                preview.Profiles.Select(
                    profile => profile.ProfileID),
                Is.EqualTo(
                    original.Profiles.Select(
                        profile => profile.ID)));

            Assert.That(
                preview.Profiles.Select(
                    profile => profile.CredentialID),
                Is.EqualTo(
                    original.Profiles.Select(
                        profile => profile.CredentialID)));
        });
    }

    [Test]
    public void PreviewRecovery_ReturnsCredentialAvailability()
    {
        ProfileStorageDocument document =
            CreateRecoverableBackup();

        _credentials.SetPassword(
            document.Profiles[0].CredentialID,
            "FirstPassword");

        _credentials.SetPassword(
            document.Profiles[2].CredentialID,
            "ThirdPassword");

        ProfileStorageRecoveryPreview preview =
            _store.PreviewRecovery(_credentials);

        Assert.Multiple(() =>
        {
            Assert.That(
                preview.PresentCredentialCount,
                Is.EqualTo(2));

            Assert.That(
                preview.MissingCredentialCount,
                Is.EqualTo(1));

            Assert.That(
                preview.UnavailableCredentialCount,
                Is.Zero);

            Assert.That(
                preview.FailedVerificationCount,
                Is.Zero);

            Assert.That(
                preview.Profiles[0].Status,
                Is.EqualTo(
                    ProfileCredentialStatus.PresentUnverified));

            Assert.That(
                preview.Profiles[1].Status,
                Is.EqualTo(
                    ProfileCredentialStatus.Missing));

            Assert.That(
                preview.Profiles[2].Status,
                Is.EqualTo(
                    ProfileCredentialStatus.PresentUnverified));
        });
    }

    [Test]
    public void PreviewRecovery_UnavailableProvider_ReturnsStatuses()
    {
        CreateRecoverableBackup();

        ProfileStorageRecoveryPreview preview =
            _store.PreviewRecovery(
                new UnavailableCredentialStore());

        Assert.Multiple(() =>
        {
            Assert.That(
                preview.UnavailableCredentialCount,
                Is.EqualTo(3));

            Assert.That(
                preview.PresentCredentialCount,
                Is.Zero);

            Assert.That(
                preview.MissingCredentialCount,
                Is.Zero);

            Assert.That(
                preview.FailedVerificationCount,
                Is.Zero);
        });
    }

    [Test]
    public void PreviewRecovery_ReturnsLastUsedProfile()
    {
        CreateRecoverableBackup();

        ProfileStorageRecoveryPreview preview =
            _store.PreviewRecovery(_credentials);

        Assert.That(
            preview.LastUsedProfileID,
            Is.EqualTo(2));
    }

    [Test]
    public void PreviewRecovery_ReturnsHighWaterMark()
    {
        CreateRecoverableBackup();

        ProfileStorageRecoveryPreview preview =
            _store.PreviewRecovery(_credentials);

        Assert.That(
            preview.HighestAllocatedProfileID,
            Is.EqualTo(10));
    }

    [Test]
    public void PreviewRecovery_DoesNotRestoreMissingPrimary()
    {
        CreateRecoverableBackup();

        _store.PreviewRecovery(_credentials);

        Assert.That(
            File.Exists(_filePath),
            Is.False);
    }

    [Test]
    public void PreviewRecovery_DoesNotModifyDamagedPrimary()
    {
        CreateRecoverableBackup();

        const string damagedContent =
            "{invalid primary metadata";

        File.WriteAllText(
            _filePath,
            damagedContent);

        ProfileStorageRecoveryPreview preview =
            _store.PreviewRecovery(_credentials);

        Assert.Multiple(() =>
        {
            Assert.That(
                preview.StorageHealth.PrimaryStatus,
                Is.EqualTo(
                    ProfileStorageFileStatus.Invalid));

            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(damagedContent));
        });
    }

    [Test]
    public void PreviewRecovery_DoesNotModifyBackup()
    {
        CreateRecoverableBackup();

        string originalBackup =
            File.ReadAllText(_backupFilePath);

        _store.PreviewRecovery(_credentials);

        Assert.That(
            File.ReadAllText(_backupFilePath),
            Is.EqualTo(originalBackup));
    }

    [Test]
    public void PreviewRecovery_DoesNotRetrieveOrModifyPasswords()
    {
        ProfileStorageDocument document =
            CreateRecoverableBackup();

        _credentials.SetPassword(
            document.Profiles[0].CredentialID,
            "ExamplePassword");

        int readsBefore =
            _credentials.GetPasswordAttempts;

        int writesBefore =
            _credentials.SetPasswordAttempts;

        int deletesBefore =
            _credentials.DeletePasswordAttempts;

        _store.PreviewRecovery(_credentials);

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

            Assert.That(
                _credentials.CredentialCount,
                Is.EqualTo(1));
        });
    }

    [Test]
    public void PreviewRecovery_ValidPrimary_Throws()
    {
        CreateRecoverableBackup();

        File.Copy(
            _backupFilePath,
            _filePath);

        Assert.Throws<InvalidOperationException>(
            () => _store.PreviewRecovery(_credentials));
    }

    [Test]
    public void PreviewRecovery_MissingBackup_Throws()
    {
        Assert.Throws<InvalidOperationException>(
            () => _store.PreviewRecovery(_credentials));
    }

    [Test]
    public void PreviewRecovery_InvalidBackup_Throws()
    {
        File.WriteAllText(
            _backupFilePath,
            "{invalid backup");

        Assert.Throws<InvalidOperationException>(
            () => _store.PreviewRecovery(_credentials));
    }

    [Test]
    public void PreviewRecovery_UnsupportedPrimarySchema_Throws()
    {
        CreateRecoverableBackup();

        File.WriteAllText(
            _filePath,
            """
            {
                "SchemaVersion": 999,
                "Profiles": []
            }
            """);

        Assert.Throws<InvalidOperationException>(
            () => _store.PreviewRecovery(_credentials));
    }

    [Test]
    public void PreviewRecovery_UnsupportedBackupSchema_Throws()
    {
        File.WriteAllText(
            _backupFilePath,
            """
            {
                "SchemaVersion": 999,
                "Profiles": []
            }
            """);

        Assert.Throws<InvalidOperationException>(
            () => _store.PreviewRecovery(_credentials));
    }

    private ProfileStorageDocument CreateRecoverableBackup()
    {
        ProfileStorageDocument document = new()
        {
            SchemaVersion =
                ProfileStorageDocument.CurrentSchemaVersion,

            HighestAllocatedProfileID = 10,

            LastUsedProfileID = 2,

            Profiles =
            {
                ProfileMetadataFactory.Create(
                    1,
                    "FirstUser"),

                ProfileMetadataFactory.Create(
                    2,
                    "SecondUser"),

                ProfileMetadataFactory.Create(
                    3,
                    "ThirdUser")
            }
        };

        _store.Save(document);
        _store.Save(document);

        File.Delete(_filePath);

        return document;
    }
}