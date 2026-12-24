using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileMetadataRecoveryTests
{
    private string _directory = null!;
    private string _filePath = null!;
    private string _backupFilePath = null!;

    private JsonProfileMetadataStore _store = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileMetadataRecoveryTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        _filePath = Path.Combine(
            _directory,
            "profiles.json");

        _backupFilePath = _filePath + ".bak";

        _store = new JsonProfileMetadataStore(
            _filePath,
            _backupFilePath);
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
    public void RestoreFromBackup_MissingPrimary_RestoresProfiles()
    {
        CreateBackup();

        File.Delete(_filePath);

        ProfileStorageRecoveryResult result =
            _store.RestoreFromBackup();

        ProfileStorageDocument document =
            _store.Load();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.RestoredProfileCount,
                Is.EqualTo(1));

            Assert.That(
                result.PreservedPrimaryFilePath,
                Is.Null);

            Assert.That(
                document.Profiles.Single().Username,
                Is.EqualTo("ExampleUser"));

            Assert.That(
                document.Profiles.Single().Notes,
                Is.EqualTo("Original notes"));
        });
    }

    [Test]
    public void RestoreFromBackup_InvalidPrimary_PreservesDamagedFile()
    {
        CreateBackup();

        const string damagedContent =
            "{invalid profile metadata";

        File.WriteAllText(
            _filePath,
            damagedContent);

        ProfileStorageRecoveryResult result =
            _store.RestoreFromBackup();

        Assert.That(
            result.PreservedPrimaryFilePath,
            Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                File.Exists(
                    result.PreservedPrimaryFilePath),
                Is.True);

            Assert.That(
                File.ReadAllText(
                    result.PreservedPrimaryFilePath!),
                Is.EqualTo(damagedContent));

            Assert.That(
                _store.InspectStorage().IsPrimaryValid,
                Is.True);
        });
    }

    [Test]
    public void RestoreFromBackup_PreservesOriginalBackup()
    {
        CreateBackup();

        string originalBackup =
            File.ReadAllText(_backupFilePath);

        File.Delete(_filePath);

        _store.RestoreFromBackup();

        Assert.That(
            File.ReadAllText(_backupFilePath),
            Is.EqualTo(originalBackup));
    }

    [Test]
    public void RestoreFromBackup_RegeneratesRevisionIdentifiers()
    {
        ProfileStorageDocument original =
            CreateBackup();

        Guid originalRevision =
            original.Profiles.Single().RevisionID;

        File.Delete(_filePath);

        _store.RestoreFromBackup();

        ProfileMetadata restored =
            _store.Load().Profiles.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                restored.RevisionID,
                Is.Not.EqualTo(Guid.Empty));

            Assert.That(
                restored.RevisionID,
                Is.Not.EqualTo(originalRevision));
        });
    }

    [Test]
    public void RestoreFromBackup_PreservesProfileIdentity()
    {
        ProfileStorageDocument original =
            CreateBackup();

        ProfileMetadata originalProfile =
            original.Profiles.Single();

        File.Delete(_filePath);

        _store.RestoreFromBackup();

        ProfileMetadata restored =
            _store.Load().Profiles.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                restored.ID,
                Is.EqualTo(originalProfile.ID));

            Assert.That(
                restored.CredentialID,
                Is.EqualTo(originalProfile.CredentialID));

            Assert.That(
                restored.Username,
                Is.EqualTo(originalProfile.Username));

            Assert.That(
                restored.DefaultSettings,
                Is.EqualTo(originalProfile.DefaultSettings));

            Assert.That(
                restored.Notes,
                Is.EqualTo(originalProfile.Notes));
        });
    }

    [Test]
    public void RestoreFromBackup_PreservesLastUsedProfile()
    {
        CreateBackup();

        File.Delete(_filePath);

        _store.RestoreFromBackup();

        Assert.That(
            _store.Load().LastUsedProfileID,
            Is.EqualTo(1));
    }

    [Test]
    public void RestoreFromBackup_PreservesBackupHighWaterMark()
    {
        CreateBackup();

        File.Delete(_filePath);

        _store.RestoreFromBackup();

        Assert.That(
            _store.Load().HighestAllocatedProfileID,
            Is.EqualTo(10));
    }

    [Test]
    public void RestoreFromBackup_ValidPrimary_RejectsRestoration()
    {
        CreateBackup();

        string primaryBefore =
            File.ReadAllText(_filePath);

        string backupBefore =
            File.ReadAllText(_backupFilePath);

        Assert.Throws<InvalidOperationException>(
            () => _store.RestoreFromBackup());

        Assert.Multiple(() =>
        {
            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(primaryBefore));

            Assert.That(
                File.ReadAllText(_backupFilePath),
                Is.EqualTo(backupBefore));
        });
    }

    [Test]
    public void RestoreFromBackup_MissingBackup_RejectsRestoration()
    {
        Assert.Throws<InvalidOperationException>(
            () => _store.RestoreFromBackup());

        Assert.Multiple(() =>
        {
            Assert.That(
                File.Exists(_filePath),
                Is.False);

            Assert.That(
                File.Exists(_backupFilePath),
                Is.False);
        });
    }

    [Test]
    public void RestoreFromBackup_InvalidBackup_RejectsRestoration()
    {
        const string damagedPrimary =
            "{invalid primary";

        const string damagedBackup =
            "{invalid backup";

        File.WriteAllText(
            _filePath,
            damagedPrimary);

        File.WriteAllText(
            _backupFilePath,
            damagedBackup);

        Assert.Throws<InvalidOperationException>(
            () => _store.RestoreFromBackup());

        Assert.Multiple(() =>
        {
            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(damagedPrimary));

            Assert.That(
                File.ReadAllText(_backupFilePath),
                Is.EqualTo(damagedBackup));
        });
    }

    [Test]
    public void RestoreFromBackup_LeavesNoRecoveryTemporaryFiles()
    {
        CreateBackup();

        File.Delete(_filePath);

        _store.RestoreFromBackup();

        Assert.That(
            Directory.GetFiles(
                _directory,
                "*.recovery.tmp"),
            Is.Empty);
    }

    [Test]
    public void RestoreFromBackup_SecondRestorationIsRejected()
    {
        CreateBackup();

        File.Delete(_filePath);

        _store.RestoreFromBackup();

        Assert.Throws<InvalidOperationException>(
            () => _store.RestoreFromBackup());
    }

    private ProfileStorageDocument CreateBackup()
    {
        ProfileStorageDocument document = new()
        {
            SchemaVersion =
                ProfileStorageDocument.CurrentSchemaVersion,

            HighestAllocatedProfileID = 10,

            LastUsedProfileID = 1,

            Profiles =
            {
                ProfileMetadataFactory.Create(
                    1,
                    "ExampleUser",
                    "ExampleSettings.xml",
                    "Original notes")
            }
        };

        _store.Save(document);

        document.Profiles.Single().Notes =
            "Updated notes";

        _store.Save(document);

        document.Profiles.Single().Notes =
            "Original notes";

        return document;
    }

    [TestCase("""{"Profiles":[]}""")]
    [TestCase("""{"SchemaVersion":0,"Profiles":[]}""")]
    [TestCase("""{"SchemaVersion":-1,"Profiles":[]}""")]
    [TestCase("""{"SchemaVersion":"1","Profiles":[]}""")]
    [TestCase("""{"SchemaVersion":null,"Profiles":[]}""")]
    [TestCase("""{"SchemaVersion":1.5,"Profiles":[]}""")]
    [TestCase("""{"SchemaVersion":{},"Profiles":[]}""")]
    [TestCase("""[]""")]
    [TestCase("""null""")]
    public void InspectStorage_InvalidSchemaMetadata_ReturnsInvalid(
    string json)
    {
        File.WriteAllText(
            _filePath,
            json);

        ProfileStorageHealth health =
            _store.InspectStorage();

        Assert.That(
            health.PrimaryStatus,
            Is.EqualTo(
                ProfileStorageFileStatus.Invalid));
    }

    [Test]
    public void RestoreFromBackup_UnsupportedPrimary_PreservesBothFiles()
    {
        CreateBackup();

        const string futureMetadata =
            """
        {
            "SchemaVersion": 999,
            "Profiles": []
        }
        """;

        File.WriteAllText(
            _filePath,
            futureMetadata);

        string backupBefore =
            File.ReadAllText(_backupFilePath);

        Assert.Throws<InvalidOperationException>(
            () => _store.RestoreFromBackup());

        Assert.Multiple(() =>
        {
            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(futureMetadata));

            Assert.That(
                File.ReadAllText(_backupFilePath),
                Is.EqualTo(backupBefore));

            Assert.That(
                Directory.GetFiles(
                    _directory,
                    "*.corrupt-*"),
                Is.Empty);
        });
    }

    [Test]
    public void RestoreFromBackup_UnsupportedBackup_PreservesBothFiles()
    {
        const string damagedPrimary =
            "{invalid primary";

        const string futureBackup =
            """
        {
            "SchemaVersion": 999,
            "Profiles": []
        }
        """;

        File.WriteAllText(
            _filePath,
            damagedPrimary);

        File.WriteAllText(
            _backupFilePath,
            futureBackup);

        Assert.Throws<InvalidOperationException>(
            () => _store.RestoreFromBackup());

        Assert.Multiple(() =>
        {
            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(damagedPrimary));

            Assert.That(
                File.ReadAllText(_backupFilePath),
                Is.EqualTo(futureBackup));
        });
    }


    [Test]
    public void InspectStorage_UnsupportedSchema_ReturnsUnsupportedSchema()
    {
        File.WriteAllText(
            _filePath,
            """
        {
            "SchemaVersion": 999,
            "Profiles": []
        }
        """);

        ProfileStorageHealth health =
            _store.InspectStorage();

        Assert.Multiple(() =>
        {
            Assert.That(
                health.PrimaryStatus,
                Is.EqualTo(
                    ProfileStorageFileStatus.UnsupportedSchema));

            Assert.That(
                health.HasUnsupportedSchema,
                Is.True);

            Assert.That(
                health.CanRecoverFromBackup,
                Is.False);
        });
    }

    [Test]
    public void InspectStorage_FutureSchemaWithDifferentStructure_IsDetected()
    {
        File.WriteAllText(
            _filePath,
            """
        {
            "SchemaVersion": 999,
            "Profiles": {
                "Accounts": [],
                "Sites": []
            }
        }
        """);

        ProfileStorageHealth health =
            _store.InspectStorage();

        Assert.That(
            health.PrimaryStatus,
            Is.EqualTo(
                ProfileStorageFileStatus.UnsupportedSchema));
    }
}