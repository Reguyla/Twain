using System;
using System.IO;
using System.Text.Json;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileMetadataStoreTests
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
            "TwainTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        _filePath = Path.Combine(
            _directory,
            "profiles.json");

        _backupFilePath = Path.Combine(
            _directory,
            "profiles.json.bak");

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
    public void Load_NoExistingFiles_ReturnsEmptyDocument()
    {
        ProfileStorageDocument document = _store.Load();

        Assert.Multiple(() =>
        {
            Assert.That(
                document.SchemaVersion,
                Is.EqualTo(
                    ProfileStorageDocument.CurrentSchemaVersion));

            Assert.That(document.Profiles, Is.Empty);

            Assert.That(
                document.LastUsedProfileID,
                Is.Null);

            Assert.That(
                File.Exists(_filePath),
                Is.False);
        });
    }

    [Test]
    public void Save_NewDocument_CreatesPrimaryFile()
    {
        _store.Save(CreateDocument());

        Assert.Multiple(() =>
        {
            Assert.That(
                File.Exists(_filePath),
                Is.True);

            Assert.That(
                File.Exists(_backupFilePath),
                Is.False);
        });
    }

    [Test]
    public void SaveAndLoad_PreservesProfileMetadata()
    {
        ProfileStorageDocument original =
            CreateDocument();

        _store.Save(original);

        ProfileStorageDocument loaded =
            _store.Load();

        ProfileMetadata profile =
            loaded.Profiles[0];

        Assert.Multiple(() =>
        {
            Assert.That(
                loaded.SchemaVersion,
                Is.EqualTo(original.SchemaVersion));

            Assert.That(
                loaded.LastUsedProfileID,
                Is.EqualTo(original.LastUsedProfileID));

            Assert.That(
                loaded.Profiles,
                Has.Count.EqualTo(1));

            Assert.That(
                profile.ID,
                Is.EqualTo(1));

            Assert.That(
                profile.Username,
                Is.EqualTo("ExampleUser"));

            Assert.That(
                profile.DefaultSettings,
                Is.EqualTo("ExampleSettings.xml"));

            Assert.That(
                profile.Notes,
                Is.EqualTo("Example profile"));
        });
    }

    [Test]
    public void Load_NewStoreInstance_PreservesSavedProfiles()
    {
        _store.Save(CreateDocument());

        JsonProfileMetadataStore newStore =
            new(
                _filePath,
                _backupFilePath);

        ProfileStorageDocument loaded =
            newStore.Load();

        Assert.That(
            loaded.Profiles[0].Username,
            Is.EqualTo("ExampleUser"));
    }

    [Test]
    public void Save_ExistingDocument_CreatesBackup()
    {
        ProfileStorageDocument document =
            CreateDocument();

        _store.Save(document);

        string originalJson =
            File.ReadAllText(_filePath);

        document.Profiles[0].Notes =
            "Updated notes";

        _store.Save(document);

        Assert.Multiple(() =>
        {
            Assert.That(
                File.Exists(_backupFilePath),
                Is.True);

            Assert.That(
                File.ReadAllText(_backupFilePath),
                Is.EqualTo(originalJson));

            Assert.That(
                _store.Load().Profiles[0].Notes,
                Is.EqualTo("Updated notes"));
        });
    }

    [Test]
    public void Save_ThirdVersion_UpdatesRecoveryBackup()
    {
        ProfileStorageDocument document =
            CreateDocument();

        _store.Save(document);

        document.Profiles[0].Notes =
            "Second version";

        _store.Save(document);

        string secondVersion =
            File.ReadAllText(_filePath);

        document.Profiles[0].Notes =
            "Third version";

        _store.Save(document);

        Assert.Multiple(() =>
        {
            Assert.That(
                File.ReadAllText(_backupFilePath),
                Is.EqualTo(secondVersion));

            Assert.That(
                _store.Load().Profiles[0].Notes,
                Is.EqualTo("Third version"));
        });
    }

    [Test]
    public void Save_DuplicateUsernames_ArePermitted()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles.Add(
            ProfileMetadataFactory.Create(
                2,
                "ExampleUser"));

        document.HighestAllocatedProfileID = 2;

        _store.Save(document);

        Assert.That(
            _store.Load().Profiles,
            Has.Count.EqualTo(2));
    }

    [Test]
    public void Save_DuplicateProfileIdentifiers_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles.Add(
            ProfileMetadataFactory.Create(
                1,
                "AnotherUser"));

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void Save_InvalidProfileIdentifier_Throws(
        int profileId)
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles[0].ID =
            profileId;

        document.LastUsedProfileID =
            null;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("   ")]
    public void Save_EmptyUsername_Throws(
        string username)
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles[0].Username =
            username;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [Test]
    public void Save_NullProfileCollection_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles = null!;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [Test]
    public void Save_NullProfileEntry_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles.Add(null!);

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [Test]
    public void Save_NullDefaultSettings_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles[0].DefaultSettings =
            null!;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [Test]
    public void Save_NullNotes_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles[0].Notes =
            null!;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [Test]
    public void Save_InvalidLastUsedProfileIdentifier_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.LastUsedProfileID = 999;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(999)]
    public void Save_UnsupportedSchemaVersion_Throws(
        int schemaVersion)
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.SchemaVersion =
            schemaVersion;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [Test]
    public void Load_UnsupportedSchemaVersion_Throws()
    {
        File.WriteAllText(
            _filePath,
            """
            {
              "SchemaVersion": 999,
              "Profiles": []
            }
            """);

        Assert.Throws<InvalidDataException>(
            () => _store.Load());
    }

    [Test]
    public void Load_MissingSchemaVersion_Throws()
    {
        File.WriteAllText(
            _filePath,
            """
            {
              "Profiles": []
            }
            """);

        Assert.Throws<InvalidDataException>(
            () => _store.Load());
    }

    [Test]
    public void Load_MalformedJson_Throws()
    {
        File.WriteAllText(
            _filePath,
            "{ invalid JSON");

        Assert.Throws<JsonException>(
            () => _store.Load());
    }

    [Test]
    public void Load_NullDocument_Throws()
    {
        File.WriteAllText(
            _filePath,
            "null");

        Assert.Throws<InvalidDataException>(
            () => _store.Load());
    }

    [Test]
    public void Save_CorruptExistingFile_DoesNotOverwrite()
    {
        const string corruptJson =
            "{ invalid JSON";

        File.WriteAllText(
            _filePath,
            corruptJson);

        Assert.Throws<JsonException>(
            () => _store.Save(CreateDocument()));

        Assert.Multiple(() =>
        {
            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(corruptJson));

            Assert.That(
                File.Exists(_backupFilePath),
                Is.False);
        });
    }

    [Test]
    public void Save_UnsupportedExistingSchema_DoesNotOverwrite()
    {
        const string originalJson =
            """
            {
              "SchemaVersion": 999,
              "Profiles": []
            }
            """;

        File.WriteAllText(
            _filePath,
            originalJson);

        Assert.Throws<InvalidDataException>(
            () => _store.Save(CreateDocument()));

        Assert.That(
            File.ReadAllText(_filePath),
            Is.EqualTo(originalJson));
    }

    [Test]
    public void Load_MissingPrimaryWithExistingBackup_Throws()
    {
        _store.Save(CreateDocument());
        _store.Save(CreateDocument());

        File.Delete(_filePath);

        Assert.Throws<InvalidDataException>(
            () => _store.Load());
    }

    [Test]
    public void Save_MissingPrimaryWithExistingBackup_PreservesBackup()
    {
        _store.Save(CreateDocument());
        _store.Save(CreateDocument());

        string originalBackup =
            File.ReadAllText(_backupFilePath);

        File.Delete(_filePath);

        Assert.Throws<InvalidDataException>(
            () => _store.Save(CreateDocument()));

        Assert.Multiple(() =>
        {
            Assert.That(
                File.Exists(_filePath),
                Is.False);

            Assert.That(
                File.ReadAllText(_backupFilePath),
                Is.EqualTo(originalBackup));
        });
    }

    [Test]
    public void Save_InvalidDocument_PreservesExistingFile()
    {
        ProfileStorageDocument document =
            CreateDocument();

        _store.Save(document);

        string originalJson =
            File.ReadAllText(_filePath);

        document.Profiles[0].Username =
            string.Empty;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));

        Assert.That(
            File.ReadAllText(_filePath),
            Is.EqualTo(originalJson));
    }

    [Test]
    public void Save_DoesNotSerializeCredentialProperties()
    {
        _store.Save(CreateDocument());

        using JsonDocument document =
            JsonDocument.Parse(
                File.ReadAllText(_filePath));

        JsonElement profile =
            document.RootElement
                .GetProperty("Profiles")[0];

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.TryGetProperty(
                    "Password",
                    out _),
                Is.False);

            Assert.That(
                profile.TryGetProperty(
                    "HasSavedPassword",
                    out _),
                Is.False);

            Assert.That(
                profile.TryGetProperty(
                    "Token",
                    out _),
                Is.False);
        });
    }

    [Test]
    public void Save_SuccessfulWrite_LeavesNoTemporaryFiles()
    {
        _store.Save(CreateDocument());
        _store.Save(CreateDocument());

        Assert.That(
            Directory.GetFiles(
                _directory,
                "*.tmp"),
            Is.Empty);
    }

    [Test]
    public void Constructor_IdenticalPaths_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new JsonProfileMetadataStore(
                _filePath,
                _filePath));
    }

    private static ProfileStorageDocument CreateDocument() =>
        new()
        {
            SchemaVersion =
                ProfileStorageDocument.CurrentSchemaVersion,

            LastUsedProfileID = 1,

            HighestAllocatedProfileID = 1,

            Profiles = new()
            {
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser",
                "ExampleSettings.xml",
                "Example profile")
            }
        };

    [Test]
    public void SaveAndLoad_PreservesHighestAllocatedProfileID()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.HighestAllocatedProfileID = 25;

        _store.Save(document);

        Assert.That(
            _store.Load().HighestAllocatedProfileID,
            Is.EqualTo(25));
    }

    [Test]
    public void Save_NegativeHighestAllocatedProfileID_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.HighestAllocatedProfileID = -1;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [Test]
    public void SaveAndLoad_PreservesCredentialID()
    {
        ProfileStorageDocument document =
            CreateDocument();

        Guid credentialId = Guid.NewGuid();

        document.Profiles[0].CredentialID =
            credentialId;

        _store.Save(document);

        Assert.That(
            _store.Load().Profiles[0].CredentialID,
            Is.EqualTo(credentialId));
    }

    [Test]
    public void Save_EmptyCredentialID_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles[0].CredentialID =
            Guid.Empty;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [Test]
    public void Save_DuplicateCredentialIDs_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        ProfileMetadata secondProfile =
            ProfileMetadataFactory.Create(
                2,
                "AnotherUser");

        secondProfile.CredentialID =
            document.Profiles[0].CredentialID;

        document.Profiles.Add(secondProfile);

        document.HighestAllocatedProfileID = 2;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [Test]
    public void Save_UniqueCredentialIDs_PreservesBothProfiles()
    {
        ProfileStorageDocument document =
            CreateDocument();

        ProfileMetadata secondProfile =
            ProfileMetadataFactory.Create(
                2,
                "AnotherUser");

        document.Profiles.Add(secondProfile);

        document.HighestAllocatedProfileID = 2;

        _store.Save(document);

        ProfileStorageDocument loaded =
            _store.Load();

        Assert.Multiple(() =>
        {
            Assert.That(
                loaded.Profiles,
                Has.Count.EqualTo(2));

            Assert.That(
                loaded.Profiles[0].CredentialID,
                Is.EqualTo(
                    document.Profiles[0].CredentialID));

            Assert.That(
                loaded.Profiles[1].CredentialID,
                Is.EqualTo(secondProfile.CredentialID));

            Assert.That(
                loaded.Profiles[0].CredentialID,
                Is.Not.EqualTo(
                    loaded.Profiles[1].CredentialID));
        });
    }

    [Test]
    public void Load_MissingCredentialID_Throws()
    {
        File.WriteAllText(
            _filePath,
            """
        {
          "SchemaVersion": 1,
          "HighestAllocatedProfileID": 1,
          "Profiles": [
            {
              "ID": 1,
              "Username": "ExampleUser",
              "DefaultSettings": "",
              "Notes": ""
            }
          ]
        }
        """);

        Assert.Throws<InvalidDataException>(
            () => _store.Load());
    }

    [Test]
    public void Load_DuplicateCredentialIDs_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        ProfileMetadata secondProfile =
            ProfileMetadataFactory.Create(
                2,
                "AnotherUser");

        secondProfile.CredentialID =
            document.Profiles[0].CredentialID;

        document.Profiles.Add(secondProfile);

        document.HighestAllocatedProfileID = 2;

        // Bypass normal save validation to simulate
        // an invalid persisted document.
        File.WriteAllText(
            _filePath,
            JsonSerializer.Serialize(document));

        Assert.Throws<InvalidDataException>(
            () => _store.Load());
    }

    [Test]
    public void Save_InvalidCredentialID_PreservesExistingFile()
    {
        ProfileStorageDocument document =
            CreateDocument();

        _store.Save(document);

        string originalJson =
            File.ReadAllText(_filePath);

        document.Profiles[0].CredentialID =
            Guid.Empty;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));

        Assert.That(
            File.ReadAllText(_filePath),
            Is.EqualTo(originalJson));
    }

    [Test]
    public void InspectStorage_NoFiles_ReturnsUninitialized()
    {
        ProfileStorageHealth health =
            _store.InspectStorage();

        Assert.Multiple(() =>
        {
            Assert.That(health.IsUninitialized, Is.True);
            Assert.That(File.Exists(_filePath), Is.False);
            Assert.That(File.Exists(_filePath + ".bak"), Is.False);
        });
    }

    [Test]
    public void InspectStorage_ValidPrimary_ReturnsValid()
    {
        _store.Save(CreateDocument());

        ProfileStorageHealth health =
            _store.InspectStorage();

        Assert.Multiple(() =>
        {
            Assert.That(
                health.PrimaryStatus,
                Is.EqualTo(ProfileStorageFileStatus.Valid));

            Assert.That(
                health.BackupStatus,
                Is.EqualTo(ProfileStorageFileStatus.Missing));
        });
    }

    [Test]
    public void InspectStorage_ValidPrimaryAndBackup_ReturnsValid()
    {
        _store.Save(CreateDocument());
        _store.Save(CreateDocument());

        ProfileStorageHealth health =
            _store.InspectStorage();

        Assert.Multiple(() =>
        {
            Assert.That(health.IsPrimaryValid, Is.True);
            Assert.That(health.IsBackupValid, Is.True);
        });
    }

    [Test]
    public void InspectStorage_CorruptPrimary_ValidBackup_CanRecover()
    {
        _store.Save(CreateDocument());
        _store.Save(CreateDocument());

        File.WriteAllText(_filePath, "{invalid json");

        ProfileStorageHealth health =
            _store.InspectStorage();

        Assert.Multiple(() =>
        {
            Assert.That(
                health.PrimaryStatus,
                Is.EqualTo(ProfileStorageFileStatus.Invalid));

            Assert.That(health.IsBackupValid, Is.True);
            Assert.That(health.CanRecoverFromBackup, Is.True);
        });
    }

    [Test]
    public void InspectStorage_MissingPrimary_ValidBackup_CanRecover()
    {
        _store.Save(CreateDocument());
        _store.Save(CreateDocument());

        File.Delete(_filePath);

        ProfileStorageHealth health =
            _store.InspectStorage();

        Assert.Multiple(() =>
        {
            Assert.That(
                health.PrimaryStatus,
                Is.EqualTo(ProfileStorageFileStatus.Missing));

            Assert.That(health.IsBackupValid, Is.True);
            Assert.That(health.CanRecoverFromBackup, Is.True);
            Assert.That(File.Exists(_filePath), Is.False);
        });
    }

    [Test]
    public void InspectStorage_BothFilesCorrupt_CannotRecover()
    {
        _store.Save(CreateDocument());
        _store.Save(CreateDocument());

        File.WriteAllText(_filePath, "{invalid primary");
        File.WriteAllText(_filePath + ".bak", "{invalid backup");

        ProfileStorageHealth health =
            _store.InspectStorage();

        Assert.Multiple(() =>
        {
            Assert.That(
                health.PrimaryStatus,
                Is.EqualTo(ProfileStorageFileStatus.Invalid));

            Assert.That(
                health.BackupStatus,
                Is.EqualTo(ProfileStorageFileStatus.Invalid));

            Assert.That(health.CanRecoverFromBackup, Is.False);
        });
    }

    [Test]
    public void InspectStorage_DoesNotModifyEitherFile()
    {
        _store.Save(CreateDocument());
        _store.Save(CreateDocument());

        string primaryBefore =
            File.ReadAllText(_filePath);

        string backupBefore =
            File.ReadAllText(_filePath + ".bak");

        _store.InspectStorage();

        Assert.Multiple(() =>
        {
            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(primaryBefore));

            Assert.That(
                File.ReadAllText(_filePath + ".bak"),
                Is.EqualTo(backupBefore));
        });
    }

    [Test]
    public void InspectStorage_UnsupportedBackupSchema_IsDetected()
    {
        _store.Save(CreateDocument());

        File.WriteAllText(
            _filePath + ".bak",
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
                health.IsPrimaryValid,
                Is.True);

            Assert.That(
                health.BackupStatus,
                Is.EqualTo(
                    ProfileStorageFileStatus.UnsupportedSchema));

            Assert.That(
                health.HasUnsupportedSchema,
                Is.True);
        });
    }

    [Test]
    public void Save_EmptyRevisionID_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles[0].RevisionID =
            Guid.Empty;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));

        Assert.That(
            File.Exists(_filePath),
            Is.False);
    }

    [Test]
    public void Save_DuplicateRevisionIDs_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        ProfileMetadata second =
            ProfileMetadataFactory.Create(
                2,
                "SecondUser");

        second.RevisionID =
            document.Profiles[0].RevisionID;

        document.Profiles.Add(second);

        document.HighestAllocatedProfileID = 2;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));
    }

    [Test]
    public void SaveAndLoad_PreservesRevisionID()
    {
        ProfileStorageDocument document =
            CreateDocument();

        Guid expectedRevision =
            document.Profiles[0].RevisionID;

        _store.Save(document);

        ProfileStorageDocument loaded =
            _store.Load();

        Assert.That(
            loaded.Profiles[0].RevisionID,
            Is.EqualTo(expectedRevision));
    }

    [Test]
    public void Load_MissingRevisionID_Throws()
    {
        File.WriteAllText(
            _filePath,
            """
        {
            "SchemaVersion": 1,
            "HighestAllocatedProfileID": 1,
            "Profiles": [
                {
                    "ID": 1,
                    "CredentialID": "11111111-1111-1111-1111-111111111111",
                    "Username": "ExampleUser",
                    "DefaultSettings": "",
                    "Notes": ""
                }
            ]
        }
        """);

        Assert.Throws<InvalidDataException>(
            () => _store.Load());
    }

    [Test]
    public void Load_EmptyRevisionID_Throws()
    {
        File.WriteAllText(
            _filePath,
            """
        {
            "SchemaVersion": 1,
            "HighestAllocatedProfileID": 1,
            "Profiles": [
                {
                    "ID": 1,
                    "CredentialID": "11111111-1111-1111-1111-111111111111",
                    "RevisionID": "00000000-0000-0000-0000-000000000000",
                    "Username": "ExampleUser",
                    "DefaultSettings": "",
                    "Notes": ""
                }
            ]
        }
        """);

        Assert.Throws<InvalidDataException>(
            () => _store.Load());
    }

    [Test]
    public void Save_InvalidRevisionID_PreservesExistingFile()
    {
        ProfileStorageDocument document =
            CreateDocument();

        _store.Save(document);

        string originalContent =
            File.ReadAllText(_filePath);

        document.Profiles[0].RevisionID =
            Guid.Empty;

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));

        Assert.That(
            File.ReadAllText(_filePath),
            Is.EqualTo(originalContent));
    }

    [Test]
    public void Save_UnsupportedBackupSchema_PreservesBothFiles()
    {
        ProfileStorageDocument document =
            CreateDocument();

        _store.Save(document);

        string originalPrimary =
            File.ReadAllText(_filePath);

        const string unsupportedBackup =
            """
        {
            "SchemaVersion": 999,
            "Profiles": [],
            "FutureMetadata": "Preserve this information"
        }
        """;

        File.WriteAllText(
            _backupFilePath,
            unsupportedBackup);

        document.Profiles[0].Notes =
            "Updated notes";

        Assert.Throws<InvalidDataException>(
            () => _store.Save(document));

        Assert.Multiple(() =>
        {
            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(originalPrimary));

            Assert.That(
                File.ReadAllText(_backupFilePath),
                Is.EqualTo(unsupportedBackup));
        });
    }

    [Test]
    public void Save_MissingPrimaryWithUnsupportedBackup_PreservesBackup()
    {
        const string unsupportedBackup =
            """
        {
            "SchemaVersion": 999,
            "Profiles": []
        }
        """;

        File.WriteAllText(
            _backupFilePath,
            unsupportedBackup);

        Assert.Throws<InvalidDataException>(
            () => _store.Save(CreateDocument()));

        Assert.Multiple(() =>
        {
            Assert.That(
                File.Exists(_filePath),
                Is.False);

            Assert.That(
                File.ReadAllText(_backupFilePath),
                Is.EqualTo(unsupportedBackup));
        });
    }

    [Test]
    [Platform("Win")]
    public void Save_InaccessibleBackup_PreservesBothFiles()
    {
        ProfileStorageDocument document =
            CreateDocument();

        _store.Save(document);

        document.Profiles[0].Notes =
            "Second version";

        _store.Save(document);

        string originalPrimary =
            File.ReadAllText(_filePath);

        string originalBackup =
            File.ReadAllText(_backupFilePath);

        document.Profiles[0].Notes =
            "Third version";

        using (FileStream lockedBackup = new(
            _backupFilePath,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None))
        {
            Assert.Throws<IOException>(
                () => _store.Save(document));

            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(originalPrimary));
        }

        Assert.That(
            File.ReadAllText(_backupFilePath),
            Is.EqualTo(originalBackup));
    }

    [Test]
    public void Save_InvalidBackup_ReplacesBackupWithValidPrimary()
    {
        ProfileStorageDocument document =
            CreateDocument();

        _store.Save(document);

        string originalPrimary =
            File.ReadAllText(_filePath);

        File.WriteAllText(
            _backupFilePath,
            "{ invalid backup");

        document.Profiles[0].Notes =
            "Updated notes";

        _store.Save(document);

        ProfileStorageHealth health =
            _store.InspectStorage();

        Assert.Multiple(() =>
        {
            Assert.That(
                health.IsPrimaryValid,
                Is.True);

            Assert.That(
                health.IsBackupValid,
                Is.True);

            Assert.That(
                File.ReadAllText(_backupFilePath),
                Is.EqualTo(originalPrimary));

            Assert.That(
                _store.Load().Profiles[0].Notes,
                Is.EqualTo("Updated notes"));
        });
    }

    [Test]
    public void Save_UnsupportedBackupSchema_LeavesNoTemporaryFiles()
    {
        _store.Save(CreateDocument());

        File.WriteAllText(
            _backupFilePath,
            """
        {
            "SchemaVersion": 999,
            "Profiles": []
        }
        """);

        Assert.Throws<InvalidDataException>(
            () => _store.Save(CreateDocument()));

        Assert.That(
            Directory.GetFiles(
                _directory,
                "*.tmp"),
            Is.Empty);
    }
}