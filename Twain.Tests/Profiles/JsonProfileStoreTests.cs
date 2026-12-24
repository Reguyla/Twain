using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileStoreTests
{
    private string _directory = null!;

    private string _filePath = null!;

    private JsonProfileMetadataStore _metadataStore = null!;

    private InMemoryCredentialStore _credentialStore = null!;

    private JsonProfileStore _store = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileStoreTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        _filePath = Path.Combine(
            _directory,
            "profiles.json");

        _metadataStore = new JsonProfileMetadataStore(
            _filePath,
            _filePath + ".bak");

        _credentialStore =
            new InMemoryCredentialStore();

        _store = new JsonProfileStore(
            _metadataStore,
            _credentialStore);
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
    public void Constructor_NullMetadataStore_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new JsonProfileStore(
                null!,
                _credentialStore));
    }

    [Test]
    public void Constructor_NullCredentialStore_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new JsonProfileStore(
                _metadataStore,
                null!));
    }

    [Test]
    public void GetProfiles_NoProfiles_ReturnsEmptyCollection()
    {
        Assert.That(
            _store.GetProfiles(),
            Is.Empty);
    }

    [Test]
    public void GetProfiles_PreservesProfileMetadata()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser",
                "ExampleSettings.xml",
                "Example notes");

        SaveMetadata(metadata);

        Profile profile =
            _store.GetProfiles().Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.ID,
                Is.EqualTo(metadata.ID));

            Assert.That(
                profile.Username,
                Is.EqualTo(metadata.Username));

            Assert.That(
                profile.DefaultSettings,
                Is.EqualTo(metadata.DefaultSettings));

            Assert.That(
                profile.Notes,
                Is.EqualTo(metadata.Notes));

            Assert.That(
                profile.Password,
                Is.Empty);

            Assert.That(
                profile.HasSavedPassword,
                Is.False);
        });
    }

    [Test]
    public void GetProfiles_LoadsAssociatedCredentials()
    {
        ProfileMetadata first =
            ProfileMetadataFactory.Create(
                1,
                "FirstUser");

        ProfileMetadata second =
            ProfileMetadataFactory.Create(
                2,
                "SecondUser");

        SaveMetadata(first, second);

        _credentialStore.SetPassword(
            first.CredentialID,
            "FirstPassword");

        _credentialStore.SetPassword(
            second.CredentialID,
            "SecondPassword");

        IReadOnlyList<Profile> profiles =
            _store.GetProfiles();

        Assert.Multiple(() =>
        {
            Assert.That(
                profiles,
                Has.Count.EqualTo(2));

            Assert.That(
                profiles.Single(p => p.ID == 1).Password,
                Is.EqualTo("FirstPassword"));

            Assert.That(
                profiles.Single(p => p.ID == 2).Password,
                Is.EqualTo("SecondPassword"));

            Assert.That(
                profiles.All(p => p.HasSavedPassword),
                Is.True);
        });
    }

    [Test]
    public void GetProfile_ByID_ReturnsMatchingProfile()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "FirstUser"),

            ProfileMetadataFactory.Create(
                2,
                "SecondUser"));

        Profile? profile =
            _store.GetProfile(2);

        Assert.That(
            profile?.Username,
            Is.EqualTo("SecondUser"));
    }

    [Test]
    public void GetProfile_UnknownID_ReturnsNull()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        Assert.That(
            _store.GetProfile(99),
            Is.Null);
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void GetProfile_InvalidID_ReturnsNull(
        int id)
    {
        Assert.That(
            _store.GetProfile(id),
            Is.Null);
    }

    [Test]
    public void GetProfile_ByUsername_ReturnsMatchingProfile()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "FirstUser"),

            ProfileMetadataFactory.Create(
                2,
                "SecondUser"));

        Profile? profile =
            _store.GetProfile("SecondUser");

        Assert.That(
            profile?.ID,
            Is.EqualTo(2));
    }

    [Test]
    public void GetProfile_UsernameMatching_IsCaseSensitive()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile("ExampleUser"),
                Is.Not.Null);

            Assert.That(
                _store.GetProfile("exampleuser"),
                Is.Null);
        });
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("UnknownUser")]
    public void GetProfile_UnmatchedUsername_ReturnsNull(
        string username)
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        Assert.That(
            _store.GetProfile(username),
            Is.Null);
    }

    [Test]
    public void GetProfiles_DuplicateUsernames_KeepCredentialsSeparate()
    {
        ProfileMetadata first =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        ProfileMetadata second =
            ProfileMetadataFactory.Create(
                2,
                "ExampleUser");

        SaveMetadata(first, second);

        _credentialStore.SetPassword(
            first.CredentialID,
            "FirstPassword");

        _credentialStore.SetPassword(
            second.CredentialID,
            "SecondPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(1)?.Password,
                Is.EqualTo("FirstPassword"));

            Assert.That(
                _store.GetProfile(2)?.Password,
                Is.EqualTo("SecondPassword"));
        });
    }

    [Test]
    public void GetProfile_DuplicateUsername_ReturnsFirstMatch()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"),

            ProfileMetadataFactory.Create(
                2,
                "ExampleUser"));

        Assert.That(
            _store.GetProfile("ExampleUser")?.ID,
            Is.EqualTo(1));
    }

    [Test]
    public void GetUsername_ExistingProfile_ReturnsUsername()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        Assert.That(
            _store.GetUsername(1),
            Is.EqualTo("ExampleUser"));
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(99)]
    public void GetUsername_MissingProfile_ReturnsEmptyString(
        int id)
    {
        Assert.That(
            _store.GetUsername(id),
            Is.Empty);
    }

    [Test]
    public void GetPassword_ExistingCredential_ReturnsPassword()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        SaveMetadata(metadata);

        _credentialStore.SetPassword(
            metadata.CredentialID,
            "ExamplePassword");

        Assert.That(
            _store.GetPassword(1),
            Is.EqualTo("ExamplePassword"));
    }

    [Test]
    public void GetPassword_ProfileWithoutCredential_ReturnsEmptyString()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        Assert.That(
            _store.GetPassword(1),
            Is.Empty);
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(99)]
    public void GetPassword_MissingProfile_ReturnsEmptyString(
        int id)
    {
        Assert.That(
            _store.GetPassword(id),
            Is.Empty);
    }

    [Test]
    public void GetProfile_UnavailableCredentialStore_LoadsMetadata()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        JsonProfileStore store = new(
            _metadataStore,
            new UnavailableCredentialStore());

        Profile? profile =
            store.GetProfile(1);

        Assert.Multiple(() =>
        {
            Assert.That(
                profile?.Username,
                Is.EqualTo("ExampleUser"));

            Assert.That(
                profile?.Password,
                Is.Empty);

            Assert.That(
                profile?.HasSavedPassword,
                Is.False);
        });
    }

    [Test]
    public void GetProfile_ModifiedReturnedProfile_DoesNotModifyStorage()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "OriginalUser"));

        Profile profile =
            _store.GetProfile(1)!;

        profile.Username = "ModifiedUser";
        profile.Password = "ModifiedPassword";
        profile.Notes = "Modified notes";

        Profile reloaded =
            _store.GetProfile(1)!;

        Assert.Multiple(() =>
        {
            Assert.That(
                reloaded.Username,
                Is.EqualTo("OriginalUser"));

            Assert.That(
                reloaded.Password,
                Is.Empty);

            Assert.That(
                reloaded.Notes,
                Is.Empty);
        });
    }

    [Test]
    public void GetProfiles_InvalidMetadata_PropagatesFailure()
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
            () => _store.GetProfiles());
    }

    [Test]
    public void GetProfiles_DoesNotCreateMetadataFile()
    {
        _store.GetProfiles();

        Assert.That(
            File.Exists(_filePath),
            Is.False);
    }

    private void SaveMetadata(
        params ProfileMetadata[] profiles)
    {
        ProfileStorageDocument document = new()
        {
            SchemaVersion =
                ProfileStorageDocument.CurrentSchemaVersion,

            HighestAllocatedProfileID =
                profiles.Length == 0
                    ? 0
                    : profiles.Max(profile => profile.ID),

            Profiles = profiles.ToList()
        };

        _metadataStore.Save(document);
    }

    [Test]
    public void SaveProfile_NewProfile_AssignsIdentifier()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            DefaultSettings = "ExampleSettings.xml",
            Notes = "Example notes"
        };

        _store.SaveProfile(profile);

        Assert.That(
            profile.ID,
            Is.EqualTo(1));

        Profile? loaded =
            _store.GetProfile(profile.ID);

        Assert.Multiple(() =>
        {
            Assert.That(
                loaded?.Username,
                Is.EqualTo(profile.Username));

            Assert.That(
                loaded?.DefaultSettings,
                Is.EqualTo(profile.DefaultSettings));

            Assert.That(
                loaded?.Notes,
                Is.EqualTo(profile.Notes));

            Assert.That(
                loaded?.HasSavedPassword,
                Is.False);
        });
    }

    [Test]
    public void SaveProfile_MultipleNewProfiles_AssignsUniqueIdentifiers()
    {
        Profile first = new()
        {
            Username = "FirstUser"
        };

        Profile second = new()
        {
            Username = "SecondUser"
        };

        _store.SaveProfile(first);
        _store.SaveProfile(second);

        ProfileStorageDocument document =
            _metadataStore.Load();

        Assert.Multiple(() =>
        {
            Assert.That(first.ID, Is.EqualTo(1));

            Assert.That(second.ID, Is.EqualTo(2));

            Assert.That(
                document.HighestAllocatedProfileID,
                Is.EqualTo(2));

            Assert.That(
                document.Profiles[0].CredentialID,
                Is.Not.EqualTo(
                    document.Profiles[1].CredentialID));
        });
    }

    [Test]
    public void SaveProfile_NewProfileWithPassword_StoresSecureCredential()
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
                metadata.CredentialID,
                Is.Not.EqualTo(Guid.Empty));

            Assert.That(
                _credentialStore.GetPassword(
                    metadata.CredentialID),
                Is.EqualTo("ExamplePassword"));

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("ExamplePassword"));
        });
    }

    [Test]
    public void SaveProfile_PasswordIsNotWrittenToJson()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "UniqueSecretPassword123"
        };

        _store.SaveProfile(profile);

        string json = File.ReadAllText(_filePath);

        Assert.Multiple(() =>
        {
            Assert.That(
                json,
                Does.Not.Contain(profile.Password));

            Assert.That(
                json,
                Does.Not.Contain("\"Password\""));
        });
    }

    [Test]
    public void SaveProfile_ExistingProfile_UpdatesMetadata()
    {
        Profile profile = new()
        {
            Username = "OriginalUser"
        };

        _store.SaveProfile(profile);

        int originalId = profile.ID;

        Guid originalCredentialId =
            _metadataStore.Load()
                .Profiles.Single().CredentialID;

        profile.Username = "UpdatedUser";
        profile.DefaultSettings = "UpdatedSettings.xml";
        profile.Notes = "Updated notes";

        _store.SaveProfile(profile);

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
                Is.EqualTo("UpdatedUser"));

            Assert.That(
                metadata.DefaultSettings,
                Is.EqualTo("UpdatedSettings.xml"));

            Assert.That(
                metadata.Notes,
                Is.EqualTo("Updated notes"));
        });
    }

    [Test]
    public void SaveProfile_ExistingProfile_UpdatesPassword()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "OriginalPassword"
        };

        _store.SaveProfile(profile);

        Guid originalCredentialId =
            _metadataStore.Load()
                .Profiles.Single().CredentialID;

        profile.Password = "UpdatedPassword";

        _store.SaveProfile(profile);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("UpdatedPassword"));

            Assert.That(
                _metadataStore.Load()
                    .Profiles.Single().CredentialID,
                Is.EqualTo(originalCredentialId));
        });
    }

    [Test]
    public void SaveProfile_EmptyPassword_PreservesExistingCredential()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "OriginalPassword"
        };

        _store.SaveProfile(profile);

        profile.Password = string.Empty;
        profile.Notes = "Updated notes";

        _store.SaveProfile(profile);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("OriginalPassword"));

            Assert.That(
                _store.GetProfile(profile.ID)?.Notes,
                Is.EqualTo("Updated notes"));
        });
    }

    [Test]
    public void SaveProfile_DuplicateUsernames_KeepsCredentialsSeparate()
    {
        Profile first = new()
        {
            Username = "ExampleUser",
            Password = "FirstPassword"
        };

        Profile second = new()
        {
            Username = "ExampleUser",
            Password = "SecondPassword"
        };

        _store.SaveProfile(first);
        _store.SaveProfile(second);

        Assert.Multiple(() =>
        {
            Assert.That(
                first.ID,
                Is.Not.EqualTo(second.ID));

            Assert.That(
                _store.GetPassword(first.ID),
                Is.EqualTo("FirstPassword"));

            Assert.That(
                _store.GetPassword(second.ID),
                Is.EqualTo("SecondPassword"));
        });
    }

    [Test]
    public void SaveProfile_NullProfile_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => _store.SaveProfile(null!));
    }

    [TestCase(-2)]
    [TestCase(0)]
    public void SaveProfile_InvalidID_Throws(int id)
    {
        Profile profile = new()
        {
            ID = id,
            Username = "ExampleUser"
        };

        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.SaveProfile(profile));
    }

    [Test]
    public void SaveProfile_UnknownExistingID_Throws()
    {
        Profile profile = new()
        {
            ID = 99,
            Username = "ExampleUser"
        };

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(profile));

        Assert.That(
            File.Exists(_filePath),
            Is.False);
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("   ")]
    public void SaveProfile_InvalidUsername_Throws(
        string username)
    {
        Profile profile = new()
        {
            Username = username
        };

        Assert.Throws<ArgumentException>(
            () => _store.SaveProfile(profile));

        Assert.That(
            profile.ID,
            Is.EqualTo(-1));
    }

    [Test]
    public void SaveProfile_UnavailableCredentialStore_WithoutPassword_Succeeds()
    {
        JsonProfileStore store = new(
            _metadataStore,
            new UnavailableCredentialStore());

        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        store.SaveProfile(profile);

        Assert.That(
            store.GetProfile(profile.ID)?.Username,
            Is.EqualTo("ExampleUser"));
    }

    [Test]
    public void SaveProfile_UnavailableCredentialStore_WithPassword_Throws()
    {
        JsonProfileStore store = new(
            _metadataStore,
            new UnavailableCredentialStore());

        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        Assert.Throws<PlatformNotSupportedException>(
            () => store.SaveProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.ID,
                Is.EqualTo(-1));

            Assert.That(
                File.Exists(_filePath),
                Is.False);
        });
    }

    [Test]
    public void SaveProfile_InvalidExistingDocument_DoesNotOverwrite()
    {
        const string invalidJson =
            """
        {
          "SchemaVersion": 999,
          "Profiles": []
        }
        """;

        File.WriteAllText(
            _filePath,
            invalidJson);

        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        Assert.Throws<InvalidDataException>(
            () => _store.SaveProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.ID,
                Is.EqualTo(-1));

            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(invalidJson));
        });
    }

    [Test]
    public void SetPassword_ProfileWithoutCredential_CreatesCredential()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.SetPassword(
            profile.ID,
            "ExamplePassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("ExamplePassword"));

            Assert.That(
                _store.GetProfile(profile.ID)?.HasSavedPassword,
                Is.True);
        });
    }

    [Test]
    public void SetPassword_ExistingCredential_ReplacesPassword()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "OriginalPassword"
        };

        _store.SaveProfile(profile);

        _store.SetPassword(
            profile.ID,
            "UpdatedPassword");

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("UpdatedPassword"));
    }

    [Test]
    public void SetPassword_EmptyPassword_RemovesCredential()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "OriginalPassword"
        };

        _store.SaveProfile(profile);

        _store.SetPassword(
            profile.ID,
            string.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetPassword(profile.ID),
                Is.Empty);

            Assert.That(
                _store.GetProfile(profile.ID)?.HasSavedPassword,
                Is.False);

            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Not.Null);
        });
    }

    [Test]
    public void SetPassword_EmptyPasswordWithoutCredential_Succeeds()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        Assert.DoesNotThrow(
            () => _store.SetPassword(
                profile.ID,
                string.Empty));
    }

    [Test]
    public void SetPassword_DoesNotModifyMetadataFile()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        string originalJson =
            File.ReadAllText(_filePath);

        _store.SetPassword(
            profile.ID,
            "ExamplePassword");

        Assert.That(
            File.ReadAllText(_filePath),
            Is.EqualTo(originalJson));
    }

    [Test]
    public void SetPassword_DoesNotAffectOtherProfiles()
    {
        Profile first = new()
        {
            Username = "ExampleUser",
            Password = "FirstPassword"
        };

        Profile second = new()
        {
            Username = "ExampleUser",
            Password = "SecondPassword"
        };

        _store.SaveProfile(first);
        _store.SaveProfile(second);

        _store.SetPassword(
            first.ID,
            "UpdatedPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetPassword(first.ID),
                Is.EqualTo("UpdatedPassword"));

            Assert.That(
                _store.GetPassword(second.ID),
                Is.EqualTo("SecondPassword"));
        });
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void SetPassword_InvalidID_Throws(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.SetPassword(
                id,
                "ExamplePassword"));
    }

    [Test]
    public void SetPassword_UnknownProfile_Throws()
    {
        Assert.Throws<InvalidOperationException>(
            () => _store.SetPassword(
                99,
                "ExamplePassword"));
    }

    [Test]
    public void SetPassword_NullPassword_Throws()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        Assert.Throws<ArgumentNullException>(
            () => _store.SetPassword(
                profile.ID,
                null!));
    }

    [TestCase("ExamplePassword")]
    [TestCase("")]
    public void SetPassword_UnavailableCredentialStore_Throws(
        string password)
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "OriginalPassword"
        };

        _store.SaveProfile(profile);

        JsonProfileStore store = new(
            _metadataStore,
            new UnavailableCredentialStore());

        Assert.Throws<PlatformNotSupportedException>(
            () => store.SetPassword(
                profile.ID,
                password));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void DeleteProfile_ExistingProfile_RemovesMetadata()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.DeleteProfile(profile.ID);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Null);

            Assert.That(
                _store.GetProfiles(),
                Is.Empty);

            Assert.That(
                _metadataStore.Load().Profiles,
                Is.Empty);
        });
    }

    [Test]
    public void DeleteProfile_WithSavedPassword_RemovesCredential()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        _store.SaveProfile(profile);

        Guid credentialId =
            _metadataStore.Load()
                .Profiles.Single().CredentialID;

        _store.DeleteProfile(profile.ID);

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentialStore.HasPassword(credentialId),
                Is.False);

            Assert.That(
                _credentialStore.GetPassword(credentialId),
                Is.Null);

            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Null);
        });
    }

    [Test]
    public void DeleteProfile_DoesNotAffectOtherProfiles()
    {
        Profile first = new()
        {
            Username = "ExampleUser",
            Password = "FirstPassword"
        };

        Profile second = new()
        {
            Username = "ExampleUser",
            Password = "SecondPassword"
        };

        _store.SaveProfile(first);
        _store.SaveProfile(second);

        _store.DeleteProfile(first.ID);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(first.ID),
                Is.Null);

            Assert.That(
                _store.GetProfile(second.ID),
                Is.Not.Null);

            Assert.That(
                _store.GetPassword(second.ID),
                Is.EqualTo("SecondPassword"));

            Assert.That(
                _store.GetProfiles(),
                Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void DeleteProfile_LastUsedProfile_ClearsReference()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        ProfileStorageDocument document =
            _metadataStore.Load();

        document.LastUsedProfileID = profile.ID;

        _metadataStore.Save(document);

        _store.DeleteProfile(profile.ID);

        Assert.That(
            _metadataStore.Load().LastUsedProfileID,
            Is.Null);
    }

    [Test]
    public void DeleteProfile_OtherProfile_PreservesLastUsedReference()
    {
        Profile first = new()
        {
            Username = "FirstUser"
        };

        Profile second = new()
        {
            Username = "SecondUser"
        };

        _store.SaveProfile(first);
        _store.SaveProfile(second);

        ProfileStorageDocument document =
            _metadataStore.Load();

        document.LastUsedProfileID = second.ID;

        _metadataStore.Save(document);

        _store.DeleteProfile(first.ID);

        Assert.That(
            _metadataStore.Load().LastUsedProfileID,
            Is.EqualTo(second.ID));
    }

    [Test]
    public void DeleteProfile_PreservesHighestAllocatedID()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        int originalId = profile.ID;

        _store.DeleteProfile(profile.ID);

        Assert.That(
            _metadataStore.Load().HighestAllocatedProfileID,
            Is.EqualTo(originalId));
    }

    [Test]
    public void DeleteProfile_NewProfileDoesNotReuseDeletedID()
    {
        Profile original = new()
        {
            Username = "OriginalUser",
            Password = "OriginalPassword"
        };

        _store.SaveProfile(original);

        Guid originalCredentialId =
            _metadataStore.Load()
                .Profiles.Single().CredentialID;

        _store.DeleteProfile(original.ID);

        Profile replacement = new()
        {
            Username = "ReplacementUser"
        };

        _store.SaveProfile(replacement);

        Guid replacementCredentialId =
            _metadataStore.Load()
                .Profiles.Single().CredentialID;

        Assert.Multiple(() =>
        {
            Assert.That(
                replacement.ID,
                Is.GreaterThan(original.ID));

            Assert.That(
                replacementCredentialId,
                Is.Not.EqualTo(originalCredentialId));

            Assert.That(
                _store.GetPassword(replacement.ID),
                Is.Empty);

            Assert.That(
                _credentialStore.HasPassword(
                    originalCredentialId),
                Is.False);
        });
    }

    [Test]
    public void DeleteProfile_UnknownProfile_DoesNotCreateFile()
    {
        Assert.DoesNotThrow(
            () => _store.DeleteProfile(99));

        Assert.That(
            File.Exists(_filePath),
            Is.False);
    }

    [Test]
    public void DeleteProfile_AlreadyDeletedProfile_DoesNotThrow()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        _store.SaveProfile(profile);

        _store.DeleteProfile(profile.ID);

        Assert.DoesNotThrow(
            () => _store.DeleteProfile(profile.ID));
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void DeleteProfile_InvalidID_Throws(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.DeleteProfile(id));
    }

    [Test]
    public void DeleteProfile_UnavailableCredentialStore_PreservesProfile()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        _store.SaveProfile(profile);

        JsonProfileStore store = new(
            _metadataStore,
            new UnavailableCredentialStore());

        Assert.Throws<PlatformNotSupportedException>(
            () => store.DeleteProfile(profile.ID));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Not.Null);

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("ExamplePassword"));
        });
    }

    [Test]
    public void GetLastUsedProfileID_NoProfiles_ReturnsNull()
    {
        Assert.That(
            _store.GetLastUsedProfileID(),
            Is.Null);
    }

    [Test]
    public void GetLastUsedProfileID_NoSelection_ReturnsNull()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        Assert.That(
            _store.GetLastUsedProfileID(),
            Is.Null);
    }

    [Test]
    public void SetLastUsedProfileID_ExistingProfile_PersistsReference()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.SetLastUsedProfileID(profile.ID);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetLastUsedProfileID(),
                Is.EqualTo(profile.ID));

            Assert.That(
                _metadataStore.Load().LastUsedProfileID,
                Is.EqualTo(profile.ID));
        });
    }

    [Test]
    public void SetLastUsedProfileID_NewStoreInstance_PreservesReference()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.SetLastUsedProfileID(profile.ID);

        JsonProfileMetadataStore newMetadataStore = new(
            _filePath,
            _filePath + ".bak");

        JsonProfileStore newStore = new(
            newMetadataStore,
            _credentialStore);

        Assert.That(
            newStore.GetLastUsedProfileID(),
            Is.EqualTo(profile.ID));
    }

    [Test]
    public void SetLastUsedProfileID_Null_ClearsReference()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.SetLastUsedProfileID(profile.ID);

        _store.SetLastUsedProfileID(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetLastUsedProfileID(),
                Is.Null);

            Assert.That(
                _store.LastUsedAccount,
                Is.Empty);
        });
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void SetLastUsedProfileID_InvalidID_Throws(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.SetLastUsedProfileID(id));
    }

    [Test]
    public void SetLastUsedProfileID_UnknownProfile_Throws()
    {
        Assert.Throws<InvalidOperationException>(
            () => _store.SetLastUsedProfileID(99));

        Assert.That(
            File.Exists(_filePath),
            Is.False);
    }

    [Test]
    public void SetLastUsedProfileID_UnknownProfile_PreservesExistingReference()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.SetLastUsedProfileID(profile.ID);

        Assert.Throws<InvalidOperationException>(
            () => _store.SetLastUsedProfileID(99));

        Assert.That(
            _store.GetLastUsedProfileID(),
            Is.EqualTo(profile.ID));
    }

    [Test]
    public void LastUsedAccount_NoSelection_ReturnsEmptyString()
    {
        Assert.That(
            _store.LastUsedAccount,
            Is.Empty);
    }

    [Test]
    public void LastUsedAccount_SetUsername_PersistsProfileID()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.LastUsedAccount = "ExampleUser";

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetLastUsedProfileID(),
                Is.EqualTo(profile.ID));

            Assert.That(
                _store.LastUsedAccount,
                Is.EqualTo("ExampleUser"));
        });
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("UnknownUser")]
    public void LastUsedAccount_UnmatchedUsername_ClearsReference(
        string username)
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.SetLastUsedProfileID(profile.ID);

        _store.LastUsedAccount = username;

        Assert.That(
            _store.GetLastUsedProfileID(),
            Is.Null);
    }

    [Test]
    public void LastUsedAccount_UsernameMatching_IsCaseSensitive()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.LastUsedAccount = "exampleuser";

        Assert.That(
            _store.GetLastUsedProfileID(),
            Is.Null);
    }

    [Test]
    public void LastUsedAccount_DuplicateUsernames_SelectsFirstMatch()
    {
        Profile first = new()
        {
            Username = "ExampleUser"
        };

        Profile second = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(first);
        _store.SaveProfile(second);

        _store.LastUsedAccount = "ExampleUser";

        Assert.That(
            _store.GetLastUsedProfileID(),
            Is.EqualTo(first.ID));
    }

    [Test]
    public void SetLastUsedProfileID_DuplicateUsernames_SelectsExactProfile()
    {
        Profile first = new()
        {
            Username = "ExampleUser"
        };

        Profile second = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(first);
        _store.SaveProfile(second);

        _store.SetLastUsedProfileID(second.ID);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetLastUsedProfileID(),
                Is.EqualTo(second.ID));

            Assert.That(
                _store.LastUsedAccount,
                Is.EqualTo("ExampleUser"));
        });
    }

    [Test]
    public void SaveProfile_RenamedProfile_PreservesLastUsedReference()
    {
        Profile profile = new()
        {
            Username = "OriginalUser"
        };

        _store.SaveProfile(profile);

        _store.SetLastUsedProfileID(profile.ID);

        profile.Username = "UpdatedUser";

        _store.SaveProfile(profile);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetLastUsedProfileID(),
                Is.EqualTo(profile.ID));

            Assert.That(
                _store.LastUsedAccount,
                Is.EqualTo("UpdatedUser"));
        });
    }

    [Test]
    public void SetLastUsedProfileID_UnchangedReference_DoesNotRotateBackup()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.SetLastUsedProfileID(profile.ID);

        string originalBackup =
            File.ReadAllText(_filePath + ".bak");

        _store.SetLastUsedProfileID(profile.ID);

        Assert.That(
            File.ReadAllText(_filePath + ".bak"),
            Is.EqualTo(originalBackup));
    }

    [Test]
    public void SetLastUsedProfileID_NullWithoutProfiles_DoesNotCreateFile()
    {
        _store.SetLastUsedProfileID(null);

        Assert.That(
            File.Exists(_filePath),
            Is.False);
    }

    [Test]
    public void SetLastUsedProfileID_UnavailableCredentialStore_Succeeds()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        JsonProfileStore store = new(
            _metadataStore,
            new UnavailableCredentialStore());

        store.SetLastUsedProfileID(profile.ID);

        Assert.That(
            store.GetLastUsedProfileID(),
            Is.EqualTo(profile.ID));
    }


}